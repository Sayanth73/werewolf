using System;
using System.Diagnostics;
using System.Threading;
using UnityEngine;

namespace Werewolf.Multiplayer
{
    // The scene thread is the sole producer; Unity's PCM callback is the sole consumer.
    public sealed class VoicePlayback : MonoBehaviour
    {
        const int MaximumSources = 11;
        const int BlocksPerSource = 8;
        const int StartBlocks = 3;
        const int SamplesPerBlock = VoiceCodec.SamplesPerBlock;
        static readonly long MaximumAgeTicks = Stopwatch.Frequency / 5;

        sealed class Stream
        {
            public Guid Sender;
            public int Active;
            public readonly short[][] Pcm = new short[BlocksPerSource][];
            public readonly uint[] Sequence = new uint[BlocksPerSource];
            public readonly long[] ReceivedAt = new long[BlocksPerSource];
            public int Written;
            public int Read;
            public uint LastEnqueued;
            public bool HasLastEnqueued;
            public uint Expected;
            public bool HasExpected;
            public int Offset;
            public int GapSamples;
            public bool Started;

            public Stream()
            {
                for (int i = 0; i < BlocksPerSource; i++) Pcm[i] = new short[SamplesPerBlock];
            }
        }

        sealed class Generation
        {
            public readonly long Epoch;
            public readonly Stream[] Streams = new Stream[MaximumSources];
            public Generation(long epoch)
            {
                Epoch = epoch;
                for (int i = 0; i < Streams.Length; i++) Streams[i] = new Stream();
            }
        }

        Generation current;
        Guid localId;
        AudioSource source;
        AudioClip clip;
        float volume = 1f;
        int observedNonzero;
        int callbackCount;

        public int ObservedNonzeroSamples => Volatile.Read(ref observedNonzero);
        public int CallbackCount => Volatile.Read(ref callbackCount);
        public int SourceCount
        {
            get
            {
                var generation = Volatile.Read(ref current);
                if (generation == null) return 0;
                int count = 0;
                foreach (var stream in generation.Streams) if (Volatile.Read(ref stream.Active) != 0) count++;
                return count;
            }
        }

        public void Initialize(Guid ownId)
        {
            Stop();
            localId = ownId;
            Volatile.Write(ref current, new Generation(1));
            clip = AudioClip.Create("Voice playback", 16000, 1, 16000, true, FillAudio);
            source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.spatialBlend = 0f;
            source.playOnAwake = false;
        }

        public void Enqueue(Guid sender, long epoch, uint sequence, short[] pcm)
        {
            var generation = Volatile.Read(ref current);
            if (generation == null || generation.Epoch != epoch || sender == Guid.Empty || sender == localId ||
                pcm == null || pcm.Length != SamplesPerBlock) return;
            Stream stream = null;
            for (int i = 0; i < MaximumSources; i++)
            {
                var candidate = generation.Streams[i];
                if (Volatile.Read(ref candidate.Active) != 0 && candidate.Sender == sender) { stream = candidate; break; }
            }
            if (stream == null)
            {
                for (int i = 0; i < MaximumSources; i++)
                {
                    var candidate = generation.Streams[i];
                    if (Volatile.Read(ref candidate.Active) == 0)
                    {
                        candidate.Sender = sender;
                        stream = candidate;
                        Volatile.Write(ref candidate.Active, 1);
                        break;
                    }
                }
            }
            if (stream == null || (stream.HasLastEnqueued && sequence <= stream.LastEnqueued)) return;
            int written = Volatile.Read(ref stream.Written);
            if (written - Volatile.Read(ref stream.Read) >= BlocksPerSource) return;
            int slot = written % BlocksPerSource;
            Array.Copy(pcm, stream.Pcm[slot], SamplesPerBlock);
            stream.Sequence[slot] = sequence;
            stream.ReceivedAt[slot] = Stopwatch.GetTimestamp();
            stream.LastEnqueued = sequence;
            stream.HasLastEnqueued = true;
            Volatile.Write(ref stream.Written, written + 1);
            if (source != null && !source.isPlaying && written + 1 - Volatile.Read(ref stream.Read) >= StartBlocks)
                source.Play();
        }

        public int BufferedBlocks(Guid sender)
        {
            var generation = Volatile.Read(ref current);
            if (generation == null) return 0;
            foreach (var stream in generation.Streams)
                if (Volatile.Read(ref stream.Active) != 0 && stream.Sender == sender)
                    return Math.Max(0, Volatile.Read(ref stream.Written) - Volatile.Read(ref stream.Read));
            return 0;
        }

        public void Reset(long epoch)
        {
            if (Volatile.Read(ref current) != null) Volatile.Write(ref current, new Generation(epoch));
        }

        public void SetVolume(float gain) => Volatile.Write(ref volume,
            float.IsNaN(gain) || float.IsInfinity(gain) ? 0f : Mathf.Clamp01(gain));

        void FillAudio(float[] data)
        {
            Interlocked.Increment(ref callbackCount);
            int nonzero = 0;
            for (int sample = 0; sample < data.Length; sample++)
            {
                var generation = Volatile.Read(ref current);
                float mixed = 0f;
                if (generation != null)
                {
                    long now = Stopwatch.GetTimestamp();
                    foreach (var stream in generation.Streams)
                    {
                        if (Volatile.Read(ref stream.Active) == 0) continue;
                        int read = Volatile.Read(ref stream.Read);
                        int written = Volatile.Read(ref stream.Written);
                        if (!stream.Started)
                        {
                            if (written - read < StartBlocks) continue;
                            stream.Started = true;
                        }
                        if (stream.GapSamples > 0) { stream.GapSamples--; continue; }
                        while (read < written && now - stream.ReceivedAt[read % BlocksPerSource] > MaximumAgeTicks)
                        {
                            read++;
                            stream.Offset = 0;
                            Volatile.Write(ref stream.Read, read);
                        }
                        if (read >= written) continue;
                        int slot = read % BlocksPerSource;
                        uint nextSequence = stream.Sequence[slot];
                        if (stream.HasExpected && nextSequence > stream.Expected)
                        {
                            stream.Expected = nextSequence;
                            stream.GapSamples = SamplesPerBlock - 1;
                            continue;
                        }
                        if (stream.Offset == 0) { stream.Expected = nextSequence + 1; stream.HasExpected = true; }
                        mixed += stream.Pcm[slot][stream.Offset] / (32768f * MaximumSources);
                        if (++stream.Offset == SamplesPerBlock)
                        {
                            stream.Offset = 0;
                            Volatile.Write(ref stream.Read, read + 1);
                        }
                    }
                }
                float value = Mathf.Clamp(mixed * Volatile.Read(ref volume), -1f, 1f);
                data[sample] = value;
                if (value != 0f) nonzero++;
            }
            if (nonzero != 0) Interlocked.Add(ref observedNonzero, nonzero);
        }

        public void Stop()
        {
            Volatile.Write(ref current, null);
            if (source != null)
            {
                source.Stop();
                source.clip = null;
                Destroy(source);
                source = null;
            }
            if (clip != null) { Destroy(clip); clip = null; }
        }

        void OnDestroy() => Stop();
    }
}
