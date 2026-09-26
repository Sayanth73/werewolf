using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Werewolf.Game;
using Werewolf.Multiplayer;

namespace Werewolf.Multiplayer.Tests
{
    public sealed class VoiceStressTests
    {
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }
        sealed class Random : IGameRandom { public int NextExclusive(int upperBound) => 0; }
        sealed class ToneClip : IVoiceClip
        {
            readonly int tone;
            public ToneClip(int toneHz) { tone = toneHz; }
            public int Frequency => 16000;
            public int Channels => 1;
            public int Frames => 16000;
            public bool GetData(float[] data, int offsetFrames)
            {
                for (int i = 0; i < data.Length; i++)
                    data[i] = (float)(.25 * Math.Sin(2 * Math.PI * tone * ((offsetFrames + i) % Frames) / Frequency));
                return true;
            }
        }
        sealed class ToneInput : IVoiceInput
        {
            readonly ToneClip clip;
            public int Position;
            public ToneInput(int tone) { clip = new ToneClip(tone); }
            public string[] Devices => new[] { "synthetic" };
            public void GetDeviceCaps(string _, out int minimum, out int maximum)
            { minimum = 16000; maximum = 16000; }
            public IVoiceClip Start(string _, int frequency) => clip;
            public int GetPosition(string _) => Position;
            public void Stop(string _) { }
        }
        static TlsPeer Upstream(LobbySession session) => (TlsPeer)typeof(LobbySession)
            .GetField("upstream", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(session);
        static int PendingIntents(LobbySession session) => ((IList)typeof(LobbySession)
            .GetField("voiceIntents", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(session)).Count;
        static readonly FieldInfo LocalVoiceSequence = typeof(LobbySession)
            .GetField("localVoiceSequence", BindingFlags.NonPublic | BindingFlags.Instance);
        static TlsPeer HostPeer(LobbySession host, Guid id)
        {
            var members = (IEnumerable)typeof(LobbySession).GetField("members",
                BindingFlags.NonPublic | BindingFlags.Instance).GetValue(host);
            var member = members.Cast<object>().First(m => (Guid)m.GetType().GetField("Id").GetValue(m) == id);
            return (TlsPeer)member.GetType().GetField("Peer").GetValue(member);
        }

        [UnityTest]
        public IEnumerator PlaybackMixAndEightyRestartsRemainBounded()
        {
            var audio = new GameObject("Synthetic playback lifecycle");
            audio.AddComponent<AudioListener>();
            var playback = audio.AddComponent<VoicePlayback>();
            var beforeClips = Resources.FindObjectsOfTypeAll<AudioClip>()
                .Count(clip => clip.name == "Voice playback");
            try
            {
                for (int cycle = 0; cycle < 80; cycle++)
                {
                    playback.Initialize(Guid.NewGuid());
                    if (cycle == 0)
                    {
                        var pcm = Enumerable.Repeat((short)short.MaxValue, VoiceCodec.SamplesPerBlock).ToArray();
                        for (int source = 0; source < 11; source++)
                        {
                            var id = Guid.NewGuid();
                            for (uint sequence = 1; sequence <= 3; sequence++)
                                playback.Enqueue(id, 1, sequence, pcm);
                        }
                        Assert.That(playback.SourceCount, Is.EqualTo(11));
                        var callback = typeof(VoicePlayback).GetMethod("FillAudio",
                            BindingFlags.NonPublic | BindingFlags.Instance);
                        var samples = new float[VoiceCodec.SamplesPerBlock];
                        var elapsed = Stopwatch.StartNew();
                        callback.Invoke(playback, new object[] { samples });
                        elapsed.Stop();
                        Assert.That(samples.All(value => !float.IsNaN(value) && !float.IsInfinity(value) &&
                            value >= -1f && value <= 1f), Is.True);
                        Assert.That(elapsed.ElapsedMilliseconds, Is.LessThan(20),
                            "Eleven-source PCM callback must finish without waiting for scene or network");
                    }
                    playback.Stop();
                    yield return null;
                    Assert.That(audio.GetComponents<AudioSource>().Length, Is.Zero, "AudioSource leaked at cycle " + cycle);
                }
                yield return null;
                var afterClips = Resources.FindObjectsOfTypeAll<AudioClip>()
                    .Count(clip => clip.name == "Voice playback");
                Assert.That(afterClips, Is.LessThanOrEqualTo(beforeClips));
            }
            finally { playback.Stop(); UnityEngine.Object.Destroy(audio); }
        }

        [UnityTest]
        public IEnumerator TwelveSyntheticCapturesKeepVotesAndCallbacksWithinBudgets()
        {
            var host = new LobbySession(); var guests = new List<LobbySession>();
            var clock = new Clock(); host.GameClockFactory = () => clock; host.GameRandomFactory = () => new Random();
            var audio = new GameObject("Synthetic 12 voice stress");
            audio.AddComponent<AudioListener>();
            var playback = audio.AddComponent<VoicePlayback>();
            var sessions = new List<LobbySession> { host };
            var inputs = new List<ToneInput>(); var captures = new List<VoiceCapture>();
            var sentAt = new Dictionary<Guid, Dictionary<uint, long>>();
            var lastSeen = new Dictionary<Guid, uint>();
            var latencies = new List<double>();
            var received = new Dictionary<Guid, int>();
            var hostFrames = 0; var bytes = 0L; var totalProduced = 0; var maximumQueue = 0; var maximumWriter = 0;
            var peakMemory = 0L; var warmMemory = 0L; var endMemory = 0L;
            var pendingVotes = new Dictionary<Guid, long>(); var voteAcks = new List<double>();
            SemaphoreSlim heldWriter = null; TlsPeer heldPeer = null;
            long writerHeldAt = 0, writerReleasedAt = 0, firstFreshAfterRelease = 0;
            var opening = host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            try
            {
                for (int i = 0; i < 11; i++)
                {
                    var guest = new LobbySession(); guests.Add(guest); sessions.Add(guest);
                    var joining = guest.JoinAsync(host.HostInvitation, "Synthetic" + i, CancellationToken.None);
                    var deadline = DateTime.UtcNow.AddSeconds(10);
                    while (!joining.IsCompleted && DateTime.UtcNow < deadline)
                    { foreach (var session in sessions) session.Pump(); yield return null; }
                    Assert.That(guest.State, Is.EqualTo(LobbyState.Joined), "TLS participant " + i);
                }
                var ready = DateTime.UtcNow.AddSeconds(8);
                while (sessions.Any(s => s.VoiceEpoch != host.VoiceEpoch) && DateTime.UtcNow < ready)
                { foreach (var session in sessions) session.Pump(); yield return null; }
                Assert.That(sessions.Count, Is.EqualTo(12));
                playback.Initialize(host.LocalPlayerId);
                host.VoiceAccessChanged += (epoch, _) => { playback.Reset(epoch); lastSeen.Clear(); };
                host.VoiceReceived += (author, epoch, sequence, block) =>
                { received[author] = received.TryGetValue(author, out var n) ? n + 1 : 1;
                    hostFrames++; playback.Enqueue(author, epoch, sequence, VoiceCodec.DecodeBlock(block)); };
                foreach (var session in sessions)
                {
                    session.GameResultChanged += result =>
                    {
                        if (pendingVotes.TryGetValue(result.CommandId, out var submitted))
                        { voteAcks.Add((Stopwatch.GetTimestamp() - submitted) * 1000.0 / Stopwatch.Frequency);
                            pendingVotes.Remove(result.CommandId);
                            Assert.That(result.Status, Is.EqualTo(GameCommandStatus.Accepted)); }
                    };
                    sentAt[session.LocalPlayerId] = new Dictionary<uint, long>();
                    var input = new ToneInput(320 + inputs.Count * 37); inputs.Add(input);
                    var capture = new VoiceCapture(input); captures.Add(capture);
                    Assert.That(capture.Start("synthetic"), Is.True);
                }
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                ready = DateTime.UtcNow.AddSeconds(8);
                while (sessions.Any(s => s.LocalGameView == null || s.VoiceEpoch != host.VoiceEpoch) && DateTime.UtcNow < ready)
                { foreach (var session in sessions) session.Pump(); yield return null; }
                Assert.That(sessions.All(s => s.LocalGameView != null), Is.True);
                var stopwatch = Stopwatch.StartNew();
                var nextFrame = 0.0; var tick = 0; var epochs = new long[12];
                void SendTracked(int index, byte[] block)
                {
                    var session = sessions[index];
                    var id = session.LocalPlayerId;
                    var epoch = session.VoiceEpoch;
                    if (epochs[index] != epoch)
                    {
                        epochs[index] = epoch;
                        sentAt[id].Clear();
                    }
                    totalProduced++; bytes += block.Length;
                    var producedAt = Stopwatch.GetTimestamp();
                    if (session.TrySendVoice(block))
                    {
                        var sequence = (uint)LocalVoiceSequence.GetValue(session);
                        sentAt[id][sequence] = producedAt;
                    }
                }
                var wolf = sessions.First(s => s.LocalGameView.Role == GameRole.Wolf);
                var villagers = sessions.Where(s => s.LocalGameView.Role == GameRole.Villager).ToArray();
                var phasePumps = 0; var lastVoteTick = 0;
                var blockedReceiver = guests[0];
                blockedReceiver.VoiceReceived += (_, __, ___, ____) =>
                { if (writerReleasedAt != 0 && firstFreshAfterRelease == 0)
                    firstFreshAfterRelease = Stopwatch.GetTimestamp(); };
                heldPeer = HostPeer(host, blockedReceiver.LocalPlayerId);
                while (stopwatch.Elapsed.TotalSeconds < 30)
                {
                    var elapsed = stopwatch.Elapsed.TotalSeconds;
                    // Fifty production frames per second, all signals generated before VoiceCapture.
                    if (elapsed >= nextFrame)
                    {
                        tick++; nextFrame += .02;
                        for (int i = 0; i < sessions.Count; i++)
                        {
                            inputs[i].Position = tick * 320 % 16000;
                            var index = i;
                            captures[i].Tick(block => SendTracked(index, block));
                        }
                    }
                    // Concurrent authoritative transition while traffic is already flowing.
                    if (tick == 100 && phasePumps == 0)
                    { clock.NowSeconds = 110; host.Pump(); phasePumps++; }
                    if (tick == 105 && phasePumps == 1)
                    { clock.NowSeconds = 113; host.Pump(); phasePumps++;
                        Assert.That(host.LocalGameView.Phase, Is.EqualTo(GamePhase.Wolves)); }
                    if ((tick == 250 || tick == 265 || tick == 280) && tick != lastVoteTick)
                    {
                        lastVoteTick = tick;
                        Guid? target = tick == 280 ? (Guid?)null :
                            tick == 250 ? villagers[0].LocalPlayerId : villagers[1].LocalPlayerId;
                        Assert.That(wolf.TryVote(target, out var commandId), Is.True);
                        pendingVotes[commandId] = Stopwatch.GetTimestamp();
                    }
                    if (tick >= 500 && heldWriter == null && writerHeldAt == 0)
                    {
                        var candidate = (SemaphoreSlim)typeof(TlsPeer).GetField("writer",
                            BindingFlags.NonPublic | BindingFlags.Instance).GetValue(heldPeer);
                        if (candidate.Wait(0)) { heldWriter = candidate; writerHeldAt = Stopwatch.GetTimestamp(); }
                    }
                    if (heldWriter != null && (Stopwatch.GetTimestamp() - writerHeldAt) * 1000.0 / Stopwatch.Frequency >= 300)
                    { writerReleasedAt = Stopwatch.GetTimestamp(); heldWriter.Release(); heldWriter = null; }
                    if (heldWriter != null && tick >= 500 && tick < 515)
                        for (int burst = 0; burst < 10; burst++)
                            SendTracked(1, VoiceCodec.Encode321(new short[VoiceCodec.SamplesPerBlock]));
                    foreach (var session in sessions) session.Pump();
                    maximumQueue = Math.Max(maximumQueue, PendingIntents(host));
                    maximumWriter = Math.Max(maximumWriter, guests.Max(g => Upstream(g).PendingVoiceCount));
                    foreach (var sender in guests)
                    {
                        var id = sender.LocalPlayerId;
                        if (!playback.TryGetLastPlayed(id, out var seq, out var played) ||
                            lastSeen.TryGetValue(id, out var last) && seq == last) continue;
                        lastSeen[id] = seq;
                        if (sentAt[id].TryGetValue(seq, out var at))
                            latencies.Add((played - at) * 1000.0 / Stopwatch.Frequency);
                    }
                    if (tick == 250) warmMemory = GC.GetTotalMemory(false);
                    peakMemory = Math.Max(peakMemory, GC.GetTotalMemory(false));
                    yield return null;
                }
                endMemory = GC.GetTotalMemory(false);
                latencies.Sort();
                var p50 = latencies.Count == 0 ? double.NaN : latencies[latencies.Count / 2];
                var p95 = latencies.Count == 0 ? double.NaN : latencies[(int)Math.Floor((latencies.Count - 1) * .95)];
                var max = latencies.Count == 0 ? double.NaN : latencies[latencies.Count - 1];
                var ackMax = voteAcks.Count == 0 ? double.NaN : voteAcks.Max();
                var resumeMs = writerReleasedAt == 0 || firstFreshAfterRelease == 0 ? double.NaN :
                    (firstFreshAfterRelease - writerReleasedAt) * 1000.0 / Stopwatch.Frequency;
                UnityEngine.Debug.Log($"VOICE_STRESS seconds={stopwatch.Elapsed.TotalSeconds:F2} tls={sessions.Count} " +
                    $"produced={totalProduced} hostFrames={hostFrames} played={playback.ObservedNonzeroSamples} " +
                    $"bytes={bytes} inputPeak={maximumQueue}/48 writerPeak={maximumWriter}/44 " +
                    $"latencyMs p50={p50:F1} p95={p95:F1} max={max:F1} samples={latencies.Count} " +
                    $"memory warm={warmMemory} peak={peakMemory} end={endMemory} " +
                    $"voteAcks={voteAcks.Count} ackMaxMs={ackMax:F1} phasePumps={phasePumps} " +
                    $"writerHeldMs={(writerReleasedAt - writerHeldAt) * 1000.0 / Stopwatch.Frequency:F1} " +
                    $"writerDrops={heldPeer.VoiceOverflowDrops}/{heldPeer.VoiceAgeDrops}/{heldPeer.VoiceRevocationDrops} " +
                    $"resumeMs={resumeMs:F1}");
                Assert.That(stopwatch.Elapsed.TotalSeconds, Is.LessThan(40));
                Assert.That(received.Count, Is.EqualTo(11));
                Assert.That(playback.SourceCount, Is.EqualTo(11));
                Assert.That(playback.ObservedNonzeroSamples, Is.GreaterThan(0));
                Assert.That(maximumQueue, Is.LessThanOrEqualTo(48));
                Assert.That(maximumWriter, Is.LessThanOrEqualTo(44));
                Assert.That(latencies.Count, Is.GreaterThan(20));
                Assert.That(latencies.Count, Is.GreaterThanOrEqualTo(500));
                Assert.That(latencies.All(milliseconds => !double.IsNaN(milliseconds) && milliseconds >= 0), Is.True,
                    "Every measured playback timestamp must follow its own tracked production");
                Assert.That(p95, Is.LessThanOrEqualTo(250));
                Assert.That(voteAcks.Count, Is.EqualTo(3));
                Assert.That(ackMax, Is.LessThanOrEqualTo(500));
                Assert.That(phasePumps, Is.LessThanOrEqualTo(2));
                Assert.That(writerReleasedAt, Is.GreaterThan(writerHeldAt));
                Assert.That(heldPeer.VoiceOverflowDrops + heldPeer.VoiceAgeDrops, Is.GreaterThan(0));
                Assert.That(resumeMs, Is.LessThanOrEqualTo(500));
            }
            finally
            { heldWriter?.Release(); foreach (var capture in captures) capture.Stop(); playback.Stop(); UnityEngine.Object.Destroy(audio);
                foreach (var guest in guests) guest.Dispose(); host.Dispose(); }
        }
    }
}
