using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class VoiceCodecTests
    {
        static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
        static string Vectors => Path.Combine(Root, "artifacts/voice-preflight/codec-oracle-vectors");

        [Test]
        public void SixIndependentFfmpegBlocksDecodeExactlyAndReset()
        {
            foreach (var name in new[] { "silence", "limits", "voice_band_tones" })
            {
                var expected = File.ReadAllBytes(Path.Combine(Vectors, name + ".decoded.s16le"));
                var actual = new byte[expected.Length];
                for (var part = 0; part < 2; part++)
                {
                    var decoded = VoiceCodec.DecodeBlock(File.ReadAllBytes(Path.Combine(Vectors, name + ".block" + part + ".bin")));
                    Assert.That(decoded.Length, Is.EqualTo(505));
                    Buffer.BlockCopy(decoded, 0, actual, part * 1010, 1010);
                }
                Assert.That(actual, Is.EqualTo(expected), name);
            }
        }

        [Test]
        public void InvalidBlocksAreRejected()
        {
            Assert.Throws<ArgumentException>(() => VoiceCodec.DecodeBlock(new byte[3]));
            var block = new byte[164]; block[2] = 89;
            Assert.Throws<ArgumentException>(() => VoiceCodec.DecodeBlock(block));
            block[2] = 0; block[3] = 1;
            Assert.Throws<ArgumentException>(() => VoiceCodec.DecodeBlock(block));
        }

        [Test]
        public void EncodedToneExportsIndependentOracleInputs()
        {
            var dir = Path.Combine(Root, "artifacts/voice-preflight/csharp-encoded");
            Directory.CreateDirectory(dir);
            var source = new short[16000];
            for (var i = 0; i < source.Length; i++)
                source[i] = (short)Math.Round(8192 * Math.Sin(2 * Math.PI * 440 * i / 16000));
            var blocks = source.Length / 321;
            var decoded = new short[blocks * 321];
            using (var output = File.Create(Path.Combine(dir, "tone.blocks.bin")))
                for (var b = 0; b < blocks; b++)
                {
                    var pcm = new short[321]; Array.Copy(source, b * 321, pcm, 0, 321);
                    var encoded = VoiceCodec.Encode321(pcm);
                    Assert.That(encoded.Length, Is.EqualTo(164));
                    output.Write(encoded, 0, encoded.Length);
                    var result = VoiceCodec.DecodeBlock(encoded);
                    Array.Copy(result, 0, decoded, b * 321, 321);
                }
            var sourceBytes = new byte[decoded.Length * 2];
            Buffer.BlockCopy(source, 0, sourceBytes, 0, sourceBytes.Length);
            File.WriteAllBytes(Path.Combine(dir, "tone.source.s16le"), sourceBytes);
            var decodedBytes = new byte[decoded.Length * 2];
            Buffer.BlockCopy(decoded, 0, decodedBytes, 0, decodedBytes.Length);
            File.WriteAllBytes(Path.Combine(dir, "tone.csharp.s16le"), decodedBytes);
        }
    }
}
