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
            public sealed class Block
            {
                public readonly short[] Pcm;
                public readonly uint Sequence;
                public readonly long ReceivedAt;
                public Block(short[] pcm, uint sequence)
                { Pcm = (short[])pcm.Clone(); Sequence = sequence; ReceivedAt = Stopwatch.GetTimestamp(); }
            }
            public Guid Sender;
            public int Active;
            public readonly object Gate = new object();
            public readonly Block[] Blocks = new Block[BlocksPerSource];
            public int Written;
            public int Read;
            public uint LastEnqueued;
            public bool HasLastEnqueued;
            public uint Expected;
            public bool HasExpected;
            public int Offset;
            public int GapSamples;
            public bool Started;
            public Block Playing;
            public long LastAudibleTicks;
            public double SpeechEnergy;
            public int SpeechSamples;
            public float SpeechLevel;
            public long LastSpeechTicks;
            public int LastPlayedSequence;
            public long LastPlayedAt;
            public int LastPlayedVersion;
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
        public float ListeningVolume => Volatile.Read(ref volume);
        // Energy of this sender's PCM consumed by the local audio callback, never queued PCM.
        // The owner still applies avatar visibility; a muted or absent stream reports zero.
        public float SpeechLevel(Guid sender)
        {
            if (sender == Guid.Empty || Volatile.Read(ref volume) <= 0f ||
                source == null || !source.isActiveAndEnabled || !source.isPlaying) return 0f;
            var generation = Volatile.Read(ref current);
            if (generation == null) return 0f;
            foreach (var stream in generation.Streams)
            {
                if (Volatile.Read(ref stream.Active) == 0 || stream.Sender != sender) continue;
                var at = Volatile.Read(ref stream.LastSpeechTicks);
                if (at == 0 || Stopwatch.GetTimestamp() - at > Stopwatch.Frequency / 10 ||
                    !ReferenceEquals(generation, Volatile.Read(ref current))) return 0f;
                return Volatile.Read(ref stream.SpeechLevel);
            }
            return 0f;
        }
        public bool HeardRecently(Guid sender)
        {
            if (sender == Guid.Empty || Volatile.Read(ref volume) <= 0f) return false;
            var generation = Volatile.Read(ref current);
            if (generation == null) return false;
            foreach (var stream in generation.Streams)
                if (Volatile.Read(ref stream.Active) != 0 && stream.Sender == sender)
                {
                    var at = Volatile.Read(ref stream.LastAudibleTicks);
                    return at != 0 && Stopwatch.GetTimestamp() - at <= Stopwatch.Frequency / 3;
                }
            return false;
        }
        int observedNonzero;
        int callbackCount;
        int staleBlocks;
        long lastStaleTicks;

        public int ObservedNonzeroSamples => Volatile.Read(ref observedNonzero);
        public int CallbackCount => Volatile.Read(ref callbackCount);
        public int StaleBlocks => Volatile.Read(ref staleBlocks);
        public double LastStaleMilliseconds => Volatile.Read(ref lastStaleTicks) * 1000.0 / Stopwatch.Frequency;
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

        // Monotonic metadata for local latency probes; no PCM or identity leaves this component.
        public bool TryGetLastPlayed(Guid sender, out uint sequence, out long playedAt)
        {
            sequence = 0; playedAt = 0;
            var generation = Volatile.Read(ref current);
            if (generation == null) return false;
            foreach (var stream in generation.Streams)
                if (Volatile.Read(ref stream.Active) != 0 && stream.Sender == sender)
                {
                    for (var attempt = 0; attempt < 3; attempt++)
                    {
                        var before = Volatile.Read(ref stream.LastPlayedVersion);
                        if ((before & 1) != 0) continue;
                        var candidateSequence = Volatile.Read(ref stream.LastPlayedSequence);
                        var candidateTime = Volatile.Read(ref stream.LastPlayedAt);
                        if (before != Volatile.Read(ref stream.LastPlayedVersion)) continue;
                        if (!ReferenceEquals(generation, Volatile.Read(ref current))) return false;
                        sequence = unchecked((uint)candidateSequence);
                        playedAt = candidateTime;
                        return sequence != 0 && playedAt != 0;
                    }
                    return false;
                }
            return false;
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
            bool ready;
            lock (stream.Gate)
            {
                if (stream.HasLastEnqueued && sequence <= stream.LastEnqueued) return;
                if (stream.Written - stream.Read >= BlocksPerSource) stream.Read++;
                stream.Blocks[stream.Written % BlocksPerSource] = new Stream.Block(pcm, sequence);
                stream.LastEnqueued = sequence; stream.HasLastEnqueued = true;
                stream.Written++;
                ready = stream.Written - stream.Read >= StartBlocks;
            }
            if (source != null && !source.isPlaying && ready) source.Play();
        }

        public int BufferedBlocks(Guid sender)
        {
            var generation = Volatile.Read(ref current);
            if (generation == null) return 0;
            foreach (var stream in generation.Streams)
                if (Volatile.Read(ref stream.Active) != 0 && stream.Sender == sender)
                    { lock (stream.Gate) return Math.Max(0, stream.Written - stream.Read); }
            return 0;
        }

        public void Reset(long epoch)
        {
            if (Volatile.Read(ref current) != null) Volatile.Write(ref current, new Generation(epoch));
        }

        public void SetVolume(float gain)
        {
            var next = float.IsNaN(gain) || float.IsInfinity(gain) ? 0f : Mathf.Clamp01(gain);
            Volatile.Write(ref volume, next);
            if (next > 0f) return;
            var generation = Volatile.Read(ref current);
            if (generation == null) return;
            foreach (var stream in generation.Streams)
            {
                Volatile.Write(ref stream.SpeechLevel, 0f);
                Volatile.Write(ref stream.LastSpeechTicks, 0);
            }
        }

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
                        if (stream.GapSamples > 0) { stream.GapSamples--; continue; }
                        if (stream.Playing == null)
                        {
                            if (!Monitor.TryEnter(stream.Gate)) continue;
                            try
                            {
                                if (!stream.Started && stream.Written - stream.Read >= StartBlocks)
                                    stream.Started = true;
                                if (stream.Started)
                                {
                                    while (stream.Read < stream.Written &&
                                        now - stream.Blocks[stream.Read % BlocksPerSource].ReceivedAt > MaximumAgeTicks)
                                    {
                                        Volatile.Write(ref lastStaleTicks,
                                            now - stream.Blocks[stream.Read % BlocksPerSource].ReceivedAt);
                                        Interlocked.Increment(ref staleBlocks);
                                        stream.Read++;
                                    }
                                    if (stream.Read < stream.Written)
                                        stream.Playing = stream.Blocks[stream.Read++ % BlocksPerSource];
                                }
                            }
                            finally { Monitor.Exit(stream.Gate); }
                        }
                        var playing = stream.Playing;
                        if (playing == null) continue;
                        uint nextSequence = playing.Sequence;
                        if (stream.HasExpected && nextSequence > stream.Expected)
                        {
                            stream.Expected = nextSequence;
                            stream.GapSamples = SamplesPerBlock - 1;
                            continue;
                        }
                        if (stream.Offset == 0) { stream.Expected = nextSequence + 1; stream.HasExpected = true; }
                        var pcm = playing.Pcm[stream.Offset];
                        if (stream.Offset == 0)
                        {
                            var version = Volatile.Read(ref stream.LastPlayedVersion);
                            if ((version & 1) == 0 &&
                                Interlocked.CompareExchange(ref stream.LastPlayedVersion, version + 1, version) == version)
                            {
                                Volatile.Write(ref stream.LastPlayedAt, now);
                                Volatile.Write(ref stream.LastPlayedSequence, unchecked((int)nextSequence));
                                Volatile.Write(ref stream.LastPlayedVersion, version + 2);
                            }
                        }
                        mixed += pcm / (32768f * MaximumSources);
                        if (pcm != 0 && Volatile.Read(ref volume) > 0f)
                            Volatile.Write(ref stream.LastAudibleTicks, now);
                        if (Volatile.Read(ref volume) > 0f)
                        {
                            stream.SpeechEnergy += (double)pcm * pcm;
                            if (++stream.SpeechSamples == VoiceSpeechEnvelope.WindowSamples)
                            {
                                var measured = VoiceSpeechEnvelope.FromEnergy(stream.SpeechEnergy,
                                    stream.SpeechSamples);
                                Volatile.Write(ref stream.SpeechLevel,
                                    VoiceSpeechEnvelope.Follow(stream.SpeechLevel, measured));
                                Volatile.Write(ref stream.LastSpeechTicks, now);
                                stream.SpeechSamples = 0; stream.SpeechEnergy = 0;
                            }
                        }
                        if (++stream.Offset == SamplesPerBlock)
                        {
                            stream.Offset = 0;
                            stream.Playing = null;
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
