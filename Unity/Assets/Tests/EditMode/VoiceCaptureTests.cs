using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class VoiceCaptureTests
    {
        sealed class Clip : IVoiceClip
        {
            public int Frequency { get; set; } = 48000;
            public int Channels { get; set; } = 2;
            public int Frames { get; set; } = 48000;
            public int ToneHz { get; set; } = 440;
            public bool GetData(float[] data, int offsetFrames)
            {
                for (int i = 0; i < data.Length; i++)
                    data[i] = (float)(.3 * Math.Sin(2 * Math.PI * ToneHz * (offsetFrames + i / Channels) / Frequency));
                return true;
            }
        }
        sealed class Input : IVoiceInput
        {
            public readonly Clip Clip = new Clip();
            public int Position, Starts, Stops;
            public bool ReturnNull;
            public string[] Devices => new[] { "fake" };
            public void GetDeviceCaps(string device, out int minimum, out int maximum)
            { minimum = 0; maximum = 0; }
            public IVoiceClip Start(string device, int frequency) { Starts++; return ReturnNull ? null : Clip; }
            public int GetPosition(string device) => Position;
            public void Stop(string device) { Stops++; }
        }

        [TestCase(48000, 2)]
        [TestCase(44100, 1)]
        public void ConvertsContinuousCaptureToCodecBlocks(int frequency, int channels)
        {
            var input = new Input(); input.Clip.Frequency = frequency; input.Clip.Channels = channels;
            var capture = new VoiceCapture(input);
            var blocks = new List<byte[]>();
            Assert.That(capture.Start("fake"), Is.True);
            input.Position = frequency / 10;
            capture.Tick(blocks.Add);
            Assert.That(capture.Active, Is.True);
            Assert.That(blocks.Count, Is.GreaterThan(0));
            Assert.That(blocks[0].Length, Is.EqualTo(164));
            Assert.That(VoiceCodec.DecodeBlock(blocks[0]).Length, Is.EqualTo(321));
            capture.Stop();
            Assert.That(input.Stops, Is.EqualTo(1));
        }

        [Test]
        public void NullClipAndNoPositionNeverBecomeActive()
        {
            var input = new Input { ReturnNull = true };
            var capture = new VoiceCapture(input);
            Assert.That(capture.Start("fake"), Is.False);
            Assert.That(capture.Failed, Is.True);
            input.ReturnNull = false;
            double now = 0;
            capture = new VoiceCapture(input, () => now);
            Assert.That(capture.Start("fake"), Is.True);
            now = 2.1;
            capture.Tick(_ => Assert.Fail("No frames may be sent without cursor progress"));
            Assert.That(capture.Active, Is.False);
            Assert.That(capture.Failed, Is.True);
            Assert.That(input.Stops, Is.GreaterThan(0));
        }

        [Test]
        public void MuteAndWholeRingGapDiscardOldSamples()
        {
            var input = new Input(); double now = 0;
            var capture = new VoiceCapture(input, () => now);
            var sent = new List<byte[]>();
            Assert.That(capture.Start("fake"), Is.True);
            input.Position = 4800; now = .1; capture.Tick(sent.Add);
            Assert.That(sent.Count, Is.GreaterThan(0));
            capture.Stop(); sent.Clear();
            input.Position = 0; now = .2;
            Assert.That(capture.Start("fake"), Is.True);
            now = 1.35; input.Position = 6000;
            capture.Tick(sent.Add);
            Assert.That(sent, Is.Empty, "A missed whole wrap must not replay stale PCM");
            now = 1.40; input.Position = 8400;
            capture.Tick(sent.Add);
            Assert.That(sent.Count, Is.GreaterThan(0));
        }

        [Test]
        public void DownsamplingSuppressesHighFrequencyAlias()
        {
            var input = new Input(); input.Clip.ToneHz = 12000;
            var capture = new VoiceCapture(input);
            var blocks = new List<byte[]>();
            Assert.That(capture.Start("fake"), Is.True);
            input.Position = 4800; capture.Tick(blocks.Add);
            Assert.That(blocks.Count, Is.GreaterThan(0));
            var pcm = VoiceCodec.DecodeBlock(blocks[0]);
            double energy = 0;
            foreach (var sample in pcm) energy += sample * (double)sample;
            var rms = Math.Sqrt(energy / pcm.Length);
            Assert.That(rms, Is.LessThan(2000), "12 kHz input must not alias into audible 4 kHz output");
        }

        [Test]
        public void ActiveCursorThatStopsForTwoSecondsReleasesCapture()
        {
            var input = new Input(); double now = 0;
            var capture = new VoiceCapture(input, () => now);
            Assert.That(capture.Start("fake"), Is.True);
            now = .1; input.Position = 4800; capture.Tick(_ => { });
            Assert.That(capture.Active, Is.True);
            now = 1.2; capture.Tick(_ => { });
            Assert.That(capture.Active, Is.True, "A single delayed poll is not device failure");
            now = 2.2; capture.Tick(_ => Assert.Fail("Stale audio must not be sent"));
            Assert.That(capture.Active, Is.False);
            Assert.That(capture.Failed, Is.True);
            Assert.That(input.Stops, Is.EqualTo(1));
        }

        [Test]
        public void UnityAdapterReleasesEveryOwnedSyntheticClip()
        {
            var created = new List<AudioClip>();
            var released = new List<AudioClip>();
            var ends = 0;
            var adapter = new UnityVoiceInput((_, __) =>
            {
                var clip = AudioClip.Create("synthetic-owned-clip", 48000, 1, 48000, false);
                created.Add(clip); return clip;
            }, _ => ends++, clip => { released.Add(clip); UnityEngine.Object.DestroyImmediate(clip); });
            Assert.That(adapter.Start("fake", 48000), Is.Not.Null);
            Assert.That(adapter.Start("fake", 48000), Is.Not.Null);
            adapter.Stop("fake"); adapter.Stop("fake");
            Assert.That(ends, Is.EqualTo(2));
            Assert.That(released, Is.EquivalentTo(created));
            Assert.That(created.TrueForAll(clip => clip == null), Is.True);
        }
    }
}
