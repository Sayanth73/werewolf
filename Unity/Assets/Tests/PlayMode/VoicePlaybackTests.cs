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
                yield return new WaitForSecondsRealtime(0.25f);
                Assert.That(playback.ObservedNonzeroSamples, Is.GreaterThan(0));
                Assert.That(playback.SourceCount, Is.EqualTo(1));
                playback.Stop();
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
                for (uint i = 0; i < 30; i++) playback.Enqueue(first, 2, i, new short[321]);
                Assert.That(playback.BufferedBlocks(first), Is.LessThanOrEqualTo(8));
                for (var i = 0; i < 20; i++) playback.Enqueue(Guid.NewGuid(), 2, 0, new short[321]);
                Assert.That(playback.SourceCount, Is.LessThanOrEqualTo(11));
                playback.Reset(3);
                Assert.That(playback.BufferedBlocks(first), Is.Zero);
                playback.Enqueue(first, 2, 31, new short[321]);
                Assert.That(playback.BufferedBlocks(first), Is.Zero);
                yield return null;
            }
            finally { playback.Stop(); UnityEngine.Object.Destroy(go); }
        }
    }
}
