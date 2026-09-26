using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class VoicePlaybackTests
    {
        [UnityTest]
        public IEnumerator EncodedToneReachesRealAudioSourceCallback()
        {
            var go = new GameObject("voice-test");
            go.AddComponent<AudioListener>();
            var playback = go.AddComponent<VoicePlayback>();
            var local = Guid.NewGuid(); var sender = Guid.NewGuid();
            try
            {
                playback.Initialize(local);
                Assert.That(go.GetComponent<AudioSource>(), Is.Not.Null);
                for (uint b = 0; b < 5; b++)
                {
                    var tone = new short[321];
                    for (var i = 0; i < tone.Length; i++) tone[i] = (short)(8192 * Math.Sin(2 * Math.PI * 440 * (b * 321 + i) / 16000));
                    playback.Enqueue(sender, 1, b, VoiceCodec.DecodeBlock(VoiceCodec.Encode321(tone)));
                }
                playback.Enqueue(local, 1, 100, new short[321]);
                var until = Time.realtimeSinceStartup + 1.5f;
                uint next = 5;
                while (playback.ObservedNonzeroSamples == 0 && Time.realtimeSinceStartup < until)
                {
                    var tone = new short[321];
                    for (var i = 0; i < tone.Length; i++) tone[i] = (short)(8192 * Math.Sin(2 * Math.PI * 440 * (next * 321 + i) / 16000));
                    playback.Enqueue(sender, 1, next++, VoiceCodec.DecodeBlock(VoiceCodec.Encode321(tone)));
                    yield return null;
                }
                Assert.That(playback.ObservedNonzeroSamples, Is.GreaterThan(0),
                    "sourcePlaying=" + go.GetComponent<AudioSource>().isPlaying +
                    " dsp=" + AudioSettings.dspTime + " queued=" + playback.BufferedBlocks(sender) +
                    " callbacks=" + playback.CallbackCount);
                Assert.That(playback.CallbackCount, Is.GreaterThan(0));
                Assert.That(playback.SourceCount, Is.EqualTo(1));
                playback.Reset(2);
                var beforeResetSilence = playback.ObservedNonzeroSamples;
                yield return new WaitForSecondsRealtime(0.25f);
                Assert.That(playback.ObservedNonzeroSamples, Is.EqualTo(beforeResetSilence));
                playback.Stop();
                yield return null;
                Assert.That(go.GetComponent<AudioSource>(), Is.Null);
            }
            finally { UnityEngine.Object.Destroy(go); }
        }

        [UnityTest]
        public IEnumerator BufferAndSourceCapsAndReset()
        {
            var go = new GameObject("voice-bounds"); var playback = go.AddComponent<VoicePlayback>();
            var local = Guid.NewGuid(); playback.Initialize(local);
            try
            {
                var first = Guid.NewGuid();
                for (uint i = 0; i < 30; i++) playback.Enqueue(first, 1, i, new short[321]);
                Assert.That(playback.BufferedBlocks(first), Is.EqualTo(8));
                for (var i = 0; i < 20; i++) playback.Enqueue(Guid.NewGuid(), 1, 0, new short[321]);
                Assert.That(playback.SourceCount, Is.EqualTo(11));
                playback.Reset(2);
                Assert.That(playback.BufferedBlocks(first), Is.Zero);
                Assert.That(playback.SourceCount, Is.Zero);
                playback.Enqueue(first, 1, 31, new short[321]);
                Assert.That(playback.BufferedBlocks(first), Is.Zero);
                playback.Enqueue(first, 2, 4, new short[321]);
                playback.Enqueue(first, 2, 4, new short[321]);
                playback.Enqueue(first, 2, 3, new short[321]);
                Assert.That(playback.BufferedBlocks(first), Is.EqualTo(1));
                yield return null;
            }
            finally { playback.Stop(); UnityEngine.Object.Destroy(go); }
        }
    }
}
