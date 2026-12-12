using System;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace Werewolf.Multiplayer
{
    public enum FrameType : byte { Hello = 1, Welcome = 2, Snapshot = 3, Reject = 4, Ping = 5, Pong = 6, Leave = 7, GazeIntent = 8, GazeView = 9, GameCommand = 10, GameView = 11, GameResult = 12, LobbyReset = 13, ChatCommand = 14, ChatAccess = 15, ChatPage = 16, ChatAck = 17, VoiceAccess = 18, VoiceIntent = 19, VoiceFrame = 20, GestureIntent = 21, GestureView = 22 }

    public sealed class TlsPeer : IDisposable
    {
        // Optional in-memory observer for integration tests. The callback sees the
        // authenticated payload before the session parses it and is never logged.
        public Action<FrameType, byte[]> ReceivedPayload;
        private readonly Stream stream;
        private readonly Func<bool> isConnected;
        private readonly Action closeConnection;
        private readonly SemaphoreSlim writer = new SemaphoreSlim(1, 1);
        private readonly object queueGate = new object();
        private sealed class VoicePending
        {
            public FrameType Type; public byte[] Payload; public Func<bool> Permit;
            public Guid Sender; public long Epoch; public long Enqueued;
        }
        private readonly List<VoicePending> voiceQueue = new List<VoicePending>();
        private bool voiceRunner;
        private int pendingWrites;
        private int pendingBytes;
        private long lastReceiveTicks = DateTime.UtcNow.Ticks;
        private int sendSequence;
        private int receiveSequence;
        private int closed;
        private int voiceOverflowDrops, voiceAgeDrops, voiceRevocationDrops;
        public TlsPeer(TcpClient socket, SslStream stream)
            : this(stream, () => socket != null && socket.Connected, () => socket?.Close())
        {
            if (socket == null) throw new ArgumentNullException(nameof(socket));
        }

        // An ordered, reliable duplex byte stream can reuse the exact TLS frame
        // scheduler and permission checks. The owner supplies connection state and
        // closure because a non-TCP transport need not expose a Socket.
        public TlsPeer(Stream stream, Func<bool> isConnected, Action closeConnection)
        {
            this.stream = stream ?? throw new ArgumentNullException(nameof(stream));
            this.isConnected = isConnected ?? throw new ArgumentNullException(nameof(isConnected));
            this.closeConnection = closeConnection ?? throw new ArgumentNullException(nameof(closeConnection));
            if (!stream.CanRead || !stream.CanWrite) throw new ArgumentException("A duplex stream is required", nameof(stream));
        }

        public bool Connected => Volatile.Read(ref closed) == 0 && isConnected();
        public TimeSpan SinceLastReceive => TimeSpan.FromTicks(Math.Max(0, DateTime.UtcNow.Ticks - Interlocked.Read(ref lastReceiveTicks)));
        public int PendingVoiceCount { get { lock (queueGate) return voiceQueue.Count; } }
        public int VoiceOverflowDrops => Volatile.Read(ref voiceOverflowDrops);
        public int VoiceAgeDrops => Volatile.Read(ref voiceAgeDrops);
        public int VoiceRevocationDrops => Volatile.Read(ref voiceRevocationDrops);
        public bool TryQueueVoice(FrameType type, byte[] payload, Func<bool> permit, Guid senderKey, long epoch)
        {
            if ((type != FrameType.VoiceIntent && type != FrameType.VoiceFrame) ||
                payload == null || payload.Length != (type == FrameType.VoiceIntent ? VoiceWire.IntentBytes : VoiceWire.FrameBytes) ||
                permit == null || senderKey == Guid.Empty || epoch <= 0 || Volatile.Read(ref closed) != 0)
                return false;
            lock (queueGate)
            {
                if (Volatile.Read(ref closed) != 0) return false;
                var same = 0;
                for (var i = 0; i < voiceQueue.Count; i++) if (voiceQueue[i].Sender == senderKey) same++;
                if (same >= 4)
                {
                    var index = voiceQueue.FindIndex(v => v.Sender == senderKey);
                    if (index >= 0) { voiceQueue.RemoveAt(index); Interlocked.Increment(ref voiceOverflowDrops); }
                }
                if (voiceQueue.Count >= 44)
                { voiceQueue.RemoveAt(0); Interlocked.Increment(ref voiceOverflowDrops); }
                voiceQueue.Add(new VoicePending { Type = type, Payload = (byte[])payload.Clone(), Permit = permit,
                    Sender = senderKey, Epoch = epoch, Enqueued = Stopwatch.GetTimestamp() });
                if (!voiceRunner) { voiceRunner = true; _ = DrainVoice(); }
                return true;
            }
        }
        public void PurgeVoice()
        { lock (queueGate) { Interlocked.Add(ref voiceRevocationDrops, voiceQueue.Count); voiceQueue.Clear(); } }
        public void PurgeVoice(Guid sender)
        { lock (queueGate) Interlocked.Add(ref voiceRevocationDrops,
            voiceQueue.RemoveAll(pending => pending.Sender == sender)); }
        private async Task DrainVoice()
        {
            try
            {
                while (Volatile.Read(ref closed) == 0)
                {
                    lock (queueGate)
                        if (voiceQueue.Count == 0) { voiceRunner = false; return; }
                    await writer.WaitAsync().ConfigureAwait(false);
                    try
                    {
                        if (stream is IPermittedFrameStream dispatched)
                        {
                            await dispatched.WritePermittedAsync(BuildVoiceBatch,
                                () => Volatile.Read(ref closed) == 0, CancellationToken.None).ConfigureAwait(false);
                            continue;
                        }
                        VoicePending pending = null;
                        lock (queueGate)
                        {
                            if (pendingWrites == 0 && voiceQueue.Count != 0)
                            { pending = voiceQueue[0]; voiceQueue.RemoveAt(0); }
                        }
                        if (pending != null)
                        {
                            if (Stopwatch.GetTimestamp() - pending.Enqueued > Stopwatch.Frequency / 10)
                                Interlocked.Increment(ref voiceAgeDrops);
                            else if (Volatile.Read(ref closed) != 0 || !pending.Permit())
                                Interlocked.Increment(ref voiceRevocationDrops);
                            else await WriteFrame(pending.Type, pending.Payload, CancellationToken.None,
                                () => Volatile.Read(ref closed) == 0 && pending.Permit() &&
                                    Stopwatch.GetTimestamp() - pending.Enqueued <= Stopwatch.Frequency / 10).ConfigureAwait(false);
                        }
                    }
                    finally { writer.Release(); }
                    // Let already queued reliable senders acquire the writer.
                    await Task.Delay(1).ConfigureAwait(false);
                }
            }
            catch { Dispose(); }
            finally { if (Volatile.Read(ref closed) != 0) lock (queueGate) { voiceQueue.Clear(); voiceRunner = false; } }
        }

        public async Task SendAsync(FrameType type, byte[] payload, CancellationToken token)
        { await SendIfAsync(type, payload, token, null).ConfigureAwait(false); }

        // permit runs while holding the writer, before allocating a frame sequence.
        // A revoked gaze is silently dropped without a sequence hole or a peer close.
        public async Task<bool> SendIfAsync(FrameType type, byte[] payload, CancellationToken token, Func<bool> permit)
        {
            if (payload == null || payload.Length > LobbyProtocol.MaxFrame - 6) throw new InvalidDataException("Frame exceeds limit");
            lock (queueGate)
            {
                if (pendingWrites >= 64 || pendingBytes + payload.Length > 256 * 1024)
                { Dispose(); throw new InvalidDataException("Outbound queue full"); }
                pendingWrites++; pendingBytes += payload.Length;
            }
            var entered = false;
            try
            {
                await writer.WaitAsync(token).ConfigureAwait(false);
                entered = true;
                if (Volatile.Read(ref closed) != 0) throw new ObjectDisposedException(nameof(TlsPeer));
                if (permit != null && !permit()) return false;
                return await WriteFrame(type, payload, token, permit).ConfigureAwait(false);
            }
            finally
            {
                if (entered) writer.Release();
                lock (queueGate) { pendingWrites--; pendingBytes -= payload.Length; }
            }
        }

        private byte[] BuildVoiceBatch()
        {
            VoicePending[] batch;
            lock (queueGate)
            {
                // A reliable transition always wins over voice awaiting the next render frame.
                if (pendingWrites != 0) return Array.Empty<byte>();
                batch = voiceQueue.ToArray(); voiceQueue.Clear();
            }
            using (var output = new MemoryStream())
            {
                foreach (var pending in batch)
                {
                    if (Stopwatch.GetTimestamp() - pending.Enqueued > Stopwatch.Frequency / 10)
                    { Interlocked.Increment(ref voiceAgeDrops); continue; }
                    if (Volatile.Read(ref closed) != 0 || !pending.Permit())
                    { Interlocked.Increment(ref voiceRevocationDrops); continue; }
                    var frame = BuildFrame(pending.Type, pending.Payload);
                    output.Write(frame, 0, frame.Length);
                }
                return output.ToArray();
            }
        }
        private byte[] BuildFrame(FrameType type, byte[] payload)
        {
            var length = payload.Length + 6;
            var frame = new byte[length + 4];
            frame[0] = (byte)(length >> 24); frame[1] = (byte)(length >> 16); frame[2] = (byte)(length >> 8); frame[3] = (byte)length;
            frame[4] = LobbyProtocol.Version; frame[5] = (byte)type;
            var sequence = ++sendSequence;
            frame[6] = (byte)(sequence >> 24); frame[7] = (byte)(sequence >> 16); frame[8] = (byte)(sequence >> 8); frame[9] = (byte)sequence;
            Buffer.BlockCopy(payload, 0, frame, 10, payload.Length);
            return frame;
        }

        private async Task<bool> WriteFrame(FrameType type, byte[] payload, CancellationToken token, Func<bool> permit = null)
        {
            using (token.Register(Dispose))
            {
                // Steam is pumped on Unity's thread: recheck the permission there,
                // before assigning a sequence, so a revoked queued view cannot escape.
                if (stream is IPermittedFrameStream dispatched)
                    return await dispatched.WritePermittedAsync(() => BuildFrame(type, payload), permit, token).ConfigureAwait(false);
                if (permit != null && !permit()) return false;
                var bytes = BuildFrame(type, payload);
                await stream.WriteAsync(bytes, 0, bytes.Length, token).ConfigureAwait(false);
                return true;
            }
        }

        public async Task<(FrameType Type, byte[] Payload)> ReceiveAsync(CancellationToken token)
        {
            var prefix = new byte[4];
            await ReadExact(prefix, token).ConfigureAwait(false);
            var length = (prefix[0] << 24) | (prefix[1] << 16) | (prefix[2] << 8) | prefix[3];
            if (length < 6 || length > LobbyProtocol.MaxFrame) throw new InvalidDataException("Invalid frame length");
            var frame = new byte[length];
            await ReadExact(frame, token).ConfigureAwait(false);
            if (frame[0] != LobbyProtocol.Version || frame[1] < 1 || frame[1] > (byte)FrameType.GestureView)
                throw new InvalidDataException("Invalid frame envelope");
            var sequence = (frame[2] << 24) | (frame[3] << 16) | (frame[4] << 8) | frame[5];
            if (sequence != receiveSequence + 1) throw new InvalidDataException("Invalid frame sequence");
            receiveSequence = sequence;
            Interlocked.Exchange(ref lastReceiveTicks, DateTime.UtcNow.Ticks);
            var payload = new byte[length - 6];
            Buffer.BlockCopy(frame, 6, payload, 0, payload.Length);
            ReceivedPayload?.Invoke((FrameType)frame[1], payload);
            return ((FrameType)frame[1], payload);
        }

        private async Task ReadExact(byte[] target, CancellationToken token)
        {
            var offset = 0;
            using (token.Register(Dispose))
                while (offset < target.Length)
                {
                    var count = await stream.ReadAsync(target, offset, target.Length - offset, token).ConfigureAwait(false);
                    if (count == 0) throw new EndOfStreamException("Peer closed");
                    offset += count;
                }
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref closed, 1) != 0) return;
            PurgeVoice();
            try { closeConnection(); } catch (ObjectDisposedException) { }
            try { stream.Dispose(); } catch (ObjectDisposedException) { }
        }
    }

    public static class TlsTransport
    {
        public static async Task<TlsPeer> ConnectAsync(string host, int port, byte[] fingerprint, CancellationToken token)
        {
            // One dual-mode socket accepts DNS answers and literal IPv4/IPv6 endpoints.
            var socket = new TcpClient(AddressFamily.InterNetworkV6);
            socket.Client.DualMode = true;
            SslStream ssl = null;
            var pinMismatch = false;
            try
            {
                await WithTimeout(socket.ConnectAsync(host, port), socket, token).ConfigureAwait(false);
                ssl = new SslStream(socket.GetStream(), false, (sender, certificate, chain, errors) =>
                {
                    if (certificate == null || fingerprint == null || fingerprint.Length != 32)
                    { pinMismatch = true; return false; }
                    using (var sha = SHA256.Create())
                    {
                        var valid = LobbyProtocol.FixedTimeEquals(sha.ComputeHash(certificate.GetRawCertData()), fingerprint);
                        if (!valid) pinMismatch = true;
                        return valid;
                    }
                });
                await WithTimeout(ssl.AuthenticateAsClientAsync(host, null, SslProtocols.Tls12, false), socket, token).ConfigureAwait(false);
                return new TlsPeer(socket, ssl);
            }
            catch (Exception error)
            {
                ssl?.Dispose(); socket.Close();
                if (pinMismatch) throw new AuthenticationException("Pinned host certificate mismatch", error);
                throw;
            }
        }

        public static async Task<TlsPeer> AuthenticateServerAsync(TcpClient socket, SessionCertificate certificate, CancellationToken token)
        {
            SslStream ssl = null;
            try
            {
                ssl = new SslStream(socket.GetStream(), false);
                await WithTimeout(ssl.AuthenticateAsServerAsync(certificate.Certificate, false, SslProtocols.Tls12, false), socket, token).ConfigureAwait(false);
                return new TlsPeer(socket, ssl);
            }
            catch { ssl?.Dispose(); socket.Close(); throw; }
        }

        private static async Task WithTimeout(Task task, TcpClient socket, CancellationToken token)
        {
            using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(token))
            {
                timeout.CancelAfter(TimeSpan.FromSeconds(5));
                var completion = await Task.WhenAny(task, Task.Delay(Timeout.Infinite, timeout.Token)).ConfigureAwait(false);
                if (completion != task)
                {
                    socket.Close();
                    token.ThrowIfCancellationRequested();
                    throw new TimeoutException("Connection or TLS deadline exceeded");
                }
                await task.ConfigureAwait(false);
            }
        }
    }
}
