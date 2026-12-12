using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class VoiceSpeechPlaybackTests
    {
        [UnityTest]
        public IEnumerator QueuedBlocksStaySilentUntilConsumedAndResetClosesLevel()
        {
            var owner = new GameObject("speech-playback-test");
            owner.AddComponent<AudioListener>();
            var playback = owner.AddComponent<VoicePlayback>();
            var local = Guid.NewGuid(); var sender = Guid.NewGuid();
            try
            {
                playback.Initialize(local);
                var tone = new short[VoiceCodec.SamplesPerBlock];
                for (var i = 0; i < tone.Length; i++)
                    tone[i] = (short)(10000 * Math.Sin(2 * Math.PI * 440 * i / 16000));
                playback.Enqueue(sender, 1, 1, tone);
                playback.Enqueue(sender, 1, 2, tone);
                Assert.That(playback.SpeechLevel(sender), Is.Zero, "queueing alone is not playback");
                var until = Time.realtimeSinceStartup + 1.5f;
                uint sequence = 3;
                while (playback.SpeechLevel(sender) <= 0f && Time.realtimeSinceStartup < until)
                {
                    playback.Enqueue(sender, 1, sequence++, tone);
                    yield return null;
                }
                Assert.That(playback.SpeechLevel(sender), Is.GreaterThan(0f),
                    "callback=" + playback.CallbackCount + " output=" + playback.ObservedNonzeroSamples +
                    " sourcePlaying=" + owner.GetComponent<AudioSource>().isPlaying +
                    " buffered=" + playback.BufferedBlocks(sender));
                Assert.That(playback.SpeechLevel(Guid.NewGuid()), Is.Zero);
                owner.GetComponent<AudioSource>().Pause();
                Assert.That(playback.SpeechLevel(sender), Is.Zero, "an inactive speaker cannot animate speech");
                owner.GetComponent<AudioSource>().UnPause();
                playback.SetVolume(0f);
                Assert.That(playback.SpeechLevel(sender), Is.Zero);
                playback.SetVolume(1f);
                Assert.That(playback.SpeechLevel(sender), Is.Zero, "unmuting must not revive old energy");
                playback.Reset(2);
                Assert.That(playback.SpeechLevel(sender), Is.Zero);
                playback.Stop();
                Assert.That(playback.SpeechLevel(sender), Is.Zero);
            }
            finally { playback.Stop(); UnityEngine.Object.DestroyImmediate(owner); }
        }
    }
}
