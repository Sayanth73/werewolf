using System;
using NUnit.Framework;
using Werewolf.Multiplayer;

namespace Werewolf.Multiplayer.Tests
{
    public sealed class VoiceNetworkTests
    {
        [Test]
        public void VoiceWireAcceptsOnlyExactBoundedAudioAndAuthenticatedProjection()
        {
            var block = new byte[VoiceWire.BlockBytes];
            block[4] = 91;
            var intent = VoiceWire.WriteIntent(7, 1, block);
            Assert.That(intent.Length, Is.EqualTo(176));
            Assert.That(VoiceWire.TryReadIntent(intent, out var epoch, out var sequence, out var decoded), Is.True);
            Assert.That(epoch, Is.EqualTo(7));
            Assert.That(sequence, Is.EqualTo(1));
            Assert.That(decoded, Is.EqualTo(block));
            Assert.That(VoiceWire.TryReadIntent(new byte[177], out _, out _, out _), Is.False);
            var author = Guid.NewGuid();
            var frame = VoiceWire.WriteFrame(author, epoch, sequence, block);
            Assert.That(VoiceWire.TryReadFrame(frame, out var actual, out _, out _, out _), Is.True);
            Assert.That(actual, Is.EqualTo(author));
            Assert.That(VoiceWire.TryReadFrame(intent, out _, out _, out _, out _), Is.False);
        }
    }
}
