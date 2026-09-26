using System;
using System.Collections.Generic;
using NUnit.Framework;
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
            public bool GetData(float[] data, int offsetFrames)
            {
                for (int i = 0; i < data.Length; i++)
                    data[i] = (float)(.3 * Math.Sin(2 * Math.PI * 440 * (offsetFrames + i / Channels) / Frequency));
                return true;
            }
        }
        sealed class Input : IVoiceInput
        {
            public readonly Clip Clip = new Clip();
            public int Position, Starts, Stops;
            public string[] Devices => new[] { "fake" };
            public void GetDeviceCaps(string device, out int minimum, out int maximum)
            { minimum = 0; maximum = 0; }
            public IVoiceClip Start(string device, int frequency) { Starts++; return Clip; }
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
    }
}
