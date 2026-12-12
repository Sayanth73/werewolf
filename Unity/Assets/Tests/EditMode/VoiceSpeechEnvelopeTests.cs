using NUnit.Framework;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class VoiceSpeechEnvelopeTests
    {
        [Test]
        public void SilenceAndOpenMicrophoneNoiseDoNotOpenMouth()
        {
            Assert.That(VoiceSpeechEnvelope.FromPcm(new short[VoiceCodec.SamplesPerBlock]), Is.Zero);
            var noise = new short[VoiceCodec.SamplesPerBlock];
            for (var i = 0; i < noise.Length; i++) noise[i] = (short)(i % 2 == 0 ? 300 : -300);
            Assert.That(VoiceSpeechEnvelope.FromPcm(noise), Is.Zero);
        }

        [Test]
        public void VoiceEnergyIsBoundedAndFallsOnSilence()
        {
            var voice = new short[VoiceCodec.SamplesPerBlock];
            for (var i = 0; i < voice.Length; i++) voice[i] = (short)(i % 2 == 0 ? 12000 : -12000);
            var measured = VoiceSpeechEnvelope.FromPcm(voice);
            Assert.That(measured, Is.InRange(0.1f, 1f));
            var followed = VoiceSpeechEnvelope.Follow(0f, measured);
            Assert.That(followed, Is.InRange(0f, 1f));
            for (var i = 0; i < 5; i++) followed = VoiceSpeechEnvelope.Follow(followed, 0f);
            Assert.That(followed, Is.LessThan(0.01f));
        }
    }
}
