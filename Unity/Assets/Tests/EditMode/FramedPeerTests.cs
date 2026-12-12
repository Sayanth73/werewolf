using System;
using System.IO;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Werewolf.Multiplayer;

namespace Werewolf.Multiplayer.Tests
{
    public sealed class FramedPeerTests
    {
        // Models a transport that queues a frame on a worker and dispatches it later
        // on its owning thread, as SteamOnline does.
        sealed class DelayedFrameStream : Stream, IPermittedFrameStream
        {
            sealed class Pending
            {
                public Func<byte[]> Factory;
                public Func<bool> Permit;
                public CancellationToken Token;
                public TaskCompletionSource<bool> Completion;
            }

            readonly Queue<Pending> waiting = new Queue<Pending>();
            readonly MemoryStream wire = new MemoryStream();
            readonly object gate = new object();
            bool closed;
            public int PendingCount { get { lock (gate) return waiting.Count; } }
            public long WireLength => wire.Length;
            public int NativeWrites { get; private set; }
            public void Rewind() { wire.Position = 0; }

            public Task<bool> WritePermittedAsync(Func<byte[]> frameFactory, Func<bool> permit, CancellationToken token)
            {
                var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                lock (gate)
                {
                    if (closed) throw new ObjectDisposedException(nameof(DelayedFrameStream));
                    waiting.Enqueue(new Pending { Factory = frameFactory, Permit = permit, Token = token, Completion = completion });
                }
                return completion.Task;
            }

            public void DispatchNext()
            {
                Pending pending;
                lock (gate) pending = waiting.Dequeue();
                if (pending.Token.IsCancellationRequested || closed) { pending.Completion.TrySetCanceled(); return; }
                if (pending.Permit != null && !pending.Permit()) { pending.Completion.TrySetResult(false); return; }
                var frame = pending.Factory();
                if (frame.Length != 0) { wire.Write(frame, 0, frame.Length); NativeWrites++; }
                pending.Completion.TrySetResult(true);
            }

            protected override void Dispose(bool disposing)
            {
                lock (gate)
                {
                    closed = true;
                    while (waiting.Count != 0) waiting.Dequeue().Completion.TrySetCanceled();
                }
                base.Dispose(disposing);
            }
            public override int Read(byte[] buffer, int offset, int count) => wire.Read(buffer, offset, count);
            public override void Write(byte[] buffer, int offset, int count) => wire.Write(buffer, offset, count);
            public override bool CanRead => !closed;
            public override bool CanWrite => !closed;
            public override bool CanSeek => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
            public override void Flush() { }
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
        }

        [Test]
        public async Task DuplexStreamUsesExistingEnvelopeAndChecksPermissionAtSend()
        {
            var stream = new MemoryStream();
            var connected = true;
            var closed = 0;
            var sender = new TlsPeer(stream, () => connected, () => { connected = false; closed++; });
            Assert.IsTrue(sender.Connected);
            Assert.IsFalse(await sender.SendIfAsync(FrameType.ChatPage, new byte[] { 1 }, CancellationToken.None, () => false));
            Assert.AreEqual(0, stream.Length, "Revoked private payload must not enter the transport");
            Assert.IsTrue(await sender.SendIfAsync(FrameType.ChatPage, new byte[] { 2, 3 }, CancellationToken.None, () => true));

            stream.Position = 0;
            var receiver = new TlsPeer(stream, () => true, () => { });
            var frame = await receiver.ReceiveAsync(CancellationToken.None);
            Assert.AreEqual(FrameType.ChatPage, frame.Type);
            CollectionAssert.AreEqual(new byte[] { 2, 3 }, frame.Payload);
            sender.Dispose();
            sender.Dispose();
            Assert.AreEqual(1, closed);
            Assert.IsFalse(sender.Connected);
            receiver.Dispose();
        }

        [Test]
        public async Task DelayedDispatchRechecksPermissionWithoutSequenceGap()
        {
            var stream = new DelayedFrameStream();
            var sender = new TlsPeer(stream, () => true, () => { });
            var permitted = true;
            var revoked = sender.SendIfAsync(FrameType.GameView, new byte[] { 7 }, CancellationToken.None, () => permitted);
            Assert.AreEqual(1, stream.PendingCount);
            permitted = false;
            stream.DispatchNext();
            Assert.IsFalse(await revoked);
            Assert.AreEqual(0, stream.WireLength, "Revoked private view must never reach the wire");

            var allowed = sender.SendIfAsync(FrameType.GameView, new byte[] { 8 }, CancellationToken.None, () => true);
            Assert.AreEqual(1, stream.PendingCount);
            stream.DispatchNext();
            Assert.IsTrue(await allowed);
            stream.Rewind();
            var receiver = new TlsPeer(stream, () => true, () => { });
            var frame = await receiver.ReceiveAsync(CancellationToken.None);
            Assert.AreEqual(FrameType.GameView, frame.Type);
            CollectionAssert.AreEqual(new byte[] { 8 }, frame.Payload);
            sender.Dispose();
            receiver.Dispose();
        }

        [Test]
        public async Task CanceledDispatchDoesNotWritePayload()
        {
            var stream = new DelayedFrameStream();
            var sender = new TlsPeer(stream, () => true, () => { });
            using (var cancel = new CancellationTokenSource())
            {
                var pending = sender.SendIfAsync(FrameType.ChatPage, new byte[] { 9 }, cancel.Token, () => true);
                Assert.AreEqual(1, stream.PendingCount);
                cancel.Cancel();
                try { await pending; Assert.Fail("Canceled frame unexpectedly sent"); }
                catch (OperationCanceledException) { }
                Assert.AreEqual(0, stream.WireLength);
            }
            sender.Dispose();
        }

        [Test]
        public async Task ElevenVoiceAuthorsShareOneNativeWriteWithContiguousFrames()
        {
            var stream = new DelayedFrameStream();
            var sender = new TlsPeer(stream, () => true, () => { });
            for (var i = 0; i < 11; i++)
            {
                var payload = new byte[VoiceWire.IntentBytes];
                payload[0] = (byte)(i + 1);
                Assert.IsTrue(sender.TryQueueVoice(FrameType.VoiceIntent, payload, () => true,
                    Guid.NewGuid(), 1));
            }
            Assert.AreEqual(1, stream.PendingCount);
            stream.DispatchNext();
            Assert.AreEqual(1, stream.NativeWrites);
            Assert.AreEqual(0, sender.PendingVoiceCount);

            stream.Rewind();
            var receiver = new TlsPeer(stream, () => true, () => { });
            for (var i = 0; i < 11; i++)
            {
                var frame = await receiver.ReceiveAsync(CancellationToken.None);
                Assert.AreEqual(FrameType.VoiceIntent, frame.Type);
                Assert.AreEqual(i + 1, frame.Payload[0]);
            }
            sender.Dispose();
            receiver.Dispose();
        }

        [Test]
        public async Task BatchedVoiceExcludesOnlyAuthorsRevokedBeforeDispatch()
        {
            var stream = new DelayedFrameStream();
            var sender = new TlsPeer(stream, () => true, () => { });
            var allowed = new bool[11];
            for (var i = 0; i < allowed.Length; i++)
            {
                var index = i;
                allowed[index] = true;
                var payload = new byte[VoiceWire.IntentBytes];
                payload[0] = (byte)(index + 1);
                Assert.IsTrue(sender.TryQueueVoice(FrameType.VoiceIntent, payload, () => allowed[index],
                    Guid.NewGuid(), 1));
            }
            allowed[2] = allowed[5] = allowed[9] = false;
            stream.DispatchNext();
            Assert.AreEqual(1, stream.NativeWrites);
            Assert.AreEqual(3, sender.VoiceRevocationDrops);

            stream.Rewind();
            var receiver = new TlsPeer(stream, () => true, () => { });
            for (var i = 0; i < allowed.Length; i++)
            {
                if (!allowed[i]) continue;
                var frame = await receiver.ReceiveAsync(CancellationToken.None);
                Assert.AreEqual(FrameType.VoiceIntent, frame.Type);
                Assert.AreEqual(i + 1, frame.Payload[0]);
            }
            sender.Dispose();
            receiver.Dispose();
        }

        [Test]
        public async Task PendingReliableFrameTakesPriorityOverVoiceBatch()
        {
            var stream = new DelayedFrameStream();
            var sender = new TlsPeer(stream, () => true, () => { });
            Assert.IsTrue(sender.TryQueueVoice(FrameType.VoiceIntent, new byte[VoiceWire.IntentBytes],
                () => true, Guid.NewGuid(), 1));
            var reliable = sender.SendIfAsync(FrameType.ChatPage, new byte[] { 42 },
                CancellationToken.None, () => true);
            Assert.AreEqual(1, stream.PendingCount);
            stream.DispatchNext(); // Voice batch yields without a native write or sequence.
            Assert.AreEqual(0, stream.NativeWrites);
            Assert.AreEqual(1, sender.PendingVoiceCount);

            for (var i = 0; i < 100 && stream.PendingCount == 0; i++) await Task.Delay(1);
            Assert.AreEqual(1, stream.PendingCount, "Reliable sender should acquire the writer next");
            stream.DispatchNext();
            Assert.IsTrue(await reliable);
            Assert.AreEqual(1, stream.NativeWrites);
            stream.Rewind();
            var receiver = new TlsPeer(stream, () => true, () => { });
            var frame = await receiver.ReceiveAsync(CancellationToken.None);
            Assert.AreEqual(FrameType.ChatPage, frame.Type);
            CollectionAssert.AreEqual(new byte[] { 42 }, frame.Payload);
            sender.Dispose();
            receiver.Dispose();
        }
    }
}
