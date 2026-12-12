using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Steamworks;

namespace Werewolf.Multiplayer
{
    public interface IPermittedFrameStream
    {
        Task<bool> WritePermittedAsync(Func<byte[]> frameFactory, Func<bool> permit, CancellationToken token);
    }

    // SteamNetworkingSockets messages form an ordered reliable byte stream for TlsPeer.
    // Native Steam calls are made by SteamOnline.Update only. Read/Write may run on workers.
    internal sealed class SteamStream : Stream, IPermittedFrameStream
    {
        const int Capacity = 256 * 1024;
        readonly object gate = new object();
        readonly Queue<byte[]> received = new Queue<byte[]>();
        readonly Queue<byte[]> outgoing = new Queue<byte[]>();
        readonly Queue<PendingFrame> permitted = new Queue<PendingFrame>();
        internal sealed class PendingFrame
        {
            internal Func<byte[]> Factory;
            internal Func<bool> Permit;
            internal CancellationToken Token;
            internal TaskCompletionSource<bool> Completion;
        }
        readonly SemaphoreSlim readable = new SemaphoreSlim(0);
        byte[] current;
        int offset, inboundBytes, outboundBytes;
        bool closed;
        internal readonly HSteamNetConnection Connection;
        internal readonly ulong RemoteId;
        internal bool Connected { get { lock (gate) return !closed; } }
        internal SteamStream(HSteamNetConnection connection, ulong remoteId)
        { Connection = connection; RemoteId = remoteId; }
        internal bool Receive(byte[] bytes)
        {
            lock (gate)
            {
                if (closed || bytes == null || bytes.Length == 0 || inboundBytes + bytes.Length > Capacity) return false;
                received.Enqueue(bytes); inboundBytes += bytes.Length; readable.Release(); return true;
            }
        }
        internal bool TryTakeOutgoing(out byte[] bytes)
        {
            lock (gate)
            {
                if (closed || outgoing.Count == 0) { bytes = null; return false; }
                bytes = outgoing.Dequeue(); outboundBytes -= bytes.Length; return true;
            }
        }
        public Task<bool> WritePermittedAsync(Func<byte[]> frameFactory, Func<bool> permit, CancellationToken token)
        {
            if (frameFactory == null) throw new ArgumentNullException(nameof(frameFactory));
            token.ThrowIfCancellationRequested();
            var frame = new PendingFrame { Factory = frameFactory, Permit = permit, Token = token,
                Completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously) };
            lock (gate)
            {
                if (closed) throw new IOException("Steam connection closed");
                // Reserve the maximum allowed frame; never let queued factories grow without bound.
                if (permitted.Count >= Capacity / LobbyProtocol.MaxFrame)
                    throw new IOException("Steam send queue full");
                permitted.Enqueue(frame);
            }
            return frame.Completion.Task;
        }
        internal bool TryTakePermitted(out PendingFrame frame)
        {
            lock (gate)
            {
                if (closed || permitted.Count == 0) { frame = null; return false; }
                frame = permitted.Dequeue(); return true;
            }
        }
        internal void CloseFromOwner()
        {
            lock (gate)
            {
                if (closed) return;
                closed = true; received.Clear(); outgoing.Clear(); current = null;
                while (permitted.Count != 0)
                    permitted.Dequeue().Completion.TrySetException(new IOException("Steam connection closed"));
                inboundBytes = outboundBytes = 0; readable.Release();
            }
        }
        public override int Read(byte[] buffer, int readOffset, int count)
        {
            Validate(buffer, readOffset, count);
            if (count == 0) return 0;
            while (true)
            {
                lock (gate)
                {
                    if (current == null && received.Count != 0) { current = received.Dequeue(); offset = 0; }
                    if (current != null)
                    {
                        var n = Math.Min(count, current.Length - offset);
                        Buffer.BlockCopy(current, offset, buffer, readOffset, n);
                        offset += n; inboundBytes -= n;
                        if (offset == current.Length) current = null;
                        return n;
                    }
                    if (closed) return 0;
                }
                readable.Wait();
            }
        }
        public override void Write(byte[] buffer, int writeOffset, int count)
        {
            Validate(buffer, writeOffset, count);
            if (count == 0) return;
            if (count > Capacity) throw new IOException("Steam message exceeds transport capacity");
            var copy = new byte[count]; Buffer.BlockCopy(buffer, writeOffset, copy, 0, count);
            lock (gate)
            {
                if (closed) throw new IOException("Steam connection closed");
                if (outboundBytes + count > Capacity) throw new IOException("Steam send queue full");
                outgoing.Enqueue(copy); outboundBytes += count;
            }
        }
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        { return Task.Run(() => { cancellationToken.ThrowIfCancellationRequested(); return Read(buffer, offset, count); }, cancellationToken); }
        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        { cancellationToken.ThrowIfCancellationRequested(); Write(buffer, offset, count); return Task.CompletedTask; }
        static void Validate(byte[] buffer, int offset, int count)
        { if (buffer == null) throw new ArgumentNullException(nameof(buffer)); if (offset < 0 || count < 0 || offset > buffer.Length - count) throw new ArgumentOutOfRangeException(); }
        protected override void Dispose(bool disposing) { CloseFromOwner(); base.Dispose(disposing); }
        public override bool CanRead => Connected;
        public override bool CanWrite => Connected;
        public override bool CanSeek => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
    }
}
