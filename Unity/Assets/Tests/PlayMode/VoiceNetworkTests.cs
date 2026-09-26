using System;
using NUnit.Framework;
using Werewolf.Multiplayer;
using System.Collections;
using System.Threading;
using UnityEngine;
using UnityEngine.TestTools;
using System.Reflection;
using System.Threading.Tasks;
using System.Linq;
using Werewolf.Game;

namespace Werewolf.Multiplayer.Tests
{
    public sealed class VoiceNetworkTests
    {
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }
        sealed class Random : IGameRandom { public int NextExclusive(int upperBound) => 0; }
        static System.Collections.IList VoiceQueue(LobbySession session, string name) =>
            (System.Collections.IList)typeof(LobbySession).GetField(name,
                BindingFlags.NonPublic | BindingFlags.Instance).GetValue(session);

        static void AddQueuedVoice(System.Collections.IList queue, Guid author, long epoch, uint sequence)
        {
            var type = queue.GetType().GetGenericArguments()[0];
            var args = type.GetGenericArguments().Length == 5
                ? new object[] { author, epoch, sequence, new byte[VoiceWire.BlockBytes],
                    System.Diagnostics.Stopwatch.GetTimestamp() }
                : new object[] { author, epoch, sequence, new byte[VoiceWire.BlockBytes] };
            queue.Add(Activator.CreateInstance(type, args));
        }

        [UnityTest]
        public IEnumerator NewAccessEpochAcceptsFirstSequenceAndStillRejectsDuplicate()
        {
            var host = new LobbySession(); var sender = new LobbySession();
            var receiver = new LobbySession(); var newcomer = new LobbySession();
            var opening = host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            try
            {
                foreach (var guest in new[] { sender, receiver })
                {
                    var joining = guest.JoinAsync(host.HostInvitation, guest == sender ? "Sender" : "Receiver", CancellationToken.None);
                    var until = DateTime.UtcNow.AddSeconds(10);
                    while (!joining.IsCompleted && DateTime.UtcNow < until)
                    { host.Pump(); sender.Pump(); receiver.Pump(); yield return null; }
                    Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                }
                var frames = new System.Collections.Generic.List<(long epoch, uint sequence)>();
                receiver.VoiceReceived += (_, epoch, sequence, __) => frames.Add((epoch, sequence));
                var deadline = DateTime.UtcNow.AddSeconds(5);
                while ((sender.VoiceEpoch != host.VoiceEpoch || receiver.VoiceEpoch != host.VoiceEpoch) && DateTime.UtcNow < deadline)
                { host.Pump(); sender.Pump(); receiver.Pump(); yield return null; }
                var oldEpoch = host.VoiceEpoch;
                for (int i = 0; i < 4; i++)
                {
                    Assert.That(sender.TrySendVoice(new byte[VoiceWire.BlockBytes]), Is.True);
                    host.Pump(); sender.Pump(); receiver.Pump();
                    yield return new WaitForSecondsRealtime(0.02f);
                }
                deadline = DateTime.UtcNow.AddSeconds(3);
                while (!frames.Any(f => f.epoch == oldEpoch && f.sequence == 4) && DateTime.UtcNow < deadline)
                { host.Pump(); sender.Pump(); receiver.Pump(); yield return null; }
                Assert.That(frames.Any(f => f.epoch == oldEpoch && f.sequence == 4), Is.True);
                var joiningNew = newcomer.JoinAsync(host.HostInvitation, "Newcomer", CancellationToken.None);
                deadline = DateTime.UtcNow.AddSeconds(10);
                while ((!joiningNew.IsCompleted || sender.VoiceEpoch != host.VoiceEpoch ||
                    receiver.VoiceEpoch != host.VoiceEpoch || host.VoiceEpoch == oldEpoch) && DateTime.UtcNow < deadline)
                { host.Pump(); sender.Pump(); receiver.Pump(); newcomer.Pump(); yield return null; }
                Assert.That(newcomer.State, Is.EqualTo(LobbyState.Joined));
                Assert.That(sender.VoiceEpoch, Is.EqualTo(receiver.VoiceEpoch));
                var newEpoch = sender.VoiceEpoch;
                Assert.That(newEpoch, Is.GreaterThan(oldEpoch));
                Assert.That(sender.TrySendVoice(new byte[VoiceWire.BlockBytes]), Is.True);
                deadline = DateTime.UtcNow.AddSeconds(3);
                while (!frames.Any(f => f.epoch == newEpoch && f.sequence == 1) && DateTime.UtcNow < deadline)
                { host.Pump(); sender.Pump(); receiver.Pump(); newcomer.Pump(); yield return null; }
                Assert.That(frames.Any(f => f.epoch == newEpoch && f.sequence == 1), Is.True,
                    "The first valid frame after access renewal must not inherit the old replay counter");
                var peer = (TlsPeer)typeof(LobbySession).GetField("upstream", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(sender);
                var duplicate = peer.SendAsync(FrameType.VoiceIntent,
                    VoiceWire.WriteIntent(newEpoch, 1, new byte[VoiceWire.BlockBytes]), CancellationToken.None);
                var count = frames.Count;
                yield return new WaitForSecondsRealtime(0.1f);
                host.Pump(); receiver.Pump(); newcomer.Pump();
                Assert.That(duplicate.IsFaulted, Is.False);
                Assert.That(frames.Count, Is.EqualTo(count), "A duplicate within one epoch is still rejected");
                var leaving = newcomer.LeaveAsync();
                deadline = DateTime.UtcNow.AddSeconds(5);
                while ((!leaving.IsCompleted || host.VoiceEpoch == newEpoch ||
                    sender.VoiceEpoch != host.VoiceEpoch || receiver.VoiceEpoch != host.VoiceEpoch) &&
                    DateTime.UtcNow < deadline)
                { host.Pump(); sender.Pump(); receiver.Pump(); yield return null; }
                Assert.That(host.VoiceEpoch, Is.GreaterThan(newEpoch));
                Assert.That(sender.TrySendVoice(new byte[VoiceWire.BlockBytes]), Is.True,
                    "Departure must regrant surviving lobby members after revocation");
                deadline = DateTime.UtcNow.AddSeconds(3);
                while (!frames.Any(f => f.epoch == host.VoiceEpoch) && DateTime.UtcNow < deadline)
                { host.Pump(); sender.Pump(); receiver.Pump(); yield return null; }
                Assert.That(frames.Any(f => f.epoch == host.VoiceEpoch), Is.True);
            }
            finally { newcomer.Dispose(); receiver.Dispose(); sender.Dispose(); host.Dispose(); }
        }

        [UnityTest]
        public IEnumerator PumpSharesTwentyFourVoiceSlotsAndRotatesAuthors()
        {
            var host = new LobbySession();
            var opening = host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            try
            {
                var incoming = VoiceQueue(host, "voiceIncoming");
                var intents = VoiceQueue(host, "voiceIntents");
                var audible = (System.Collections.Generic.HashSet<Guid>)typeof(LobbySession).GetField("localVoiceAudible",
                    BindingFlags.NonPublic | BindingFlags.Instance).GetValue(host);
                var authors = Enumerable.Range(0, 12).Select(_ => Guid.NewGuid()).ToArray();
                foreach (var author in authors)
                {
                    audible.Add(author);
                    for (uint sequence = 1; sequence <= 4; sequence++)
                        AddQueuedVoice(incoming, author, host.VoiceEpoch, sequence);
                }
                var observed = new System.Collections.Generic.List<Guid>();
                host.VoiceReceived += (author, _, __, ___) => observed.Add(author);
                host.Pump();
                Assert.That(observed.Count, Is.GreaterThanOrEqualTo(4));
                Assert.That(observed.Take(4).Distinct().Count(), Is.EqualTo(4),
                    "Grouped frames must rotate authors instead of draining one author first");
                incoming.Clear(); observed.Clear();
                for (int i = 0; i < 24; i++) AddQueuedVoice(intents, host.LocalPlayerId, host.VoiceEpoch, (uint)(i + 1));
                foreach (var author in authors.Take(6))
                    for (uint sequence = 1; sequence <= 4; sequence++)
                        AddQueuedVoice(incoming, author, host.VoiceEpoch, sequence);
                var initial = intents.Count + incoming.Count;
                host.Pump();
                Assert.That(initial - intents.Count - incoming.Count, Is.LessThanOrEqualTo(24),
                    "Intent routing and local delivery share one per-Pump audio budget");
            }
            finally { host.Dispose(); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator AudioWaitingBeyondTwoHundredMillisecondsNeverReachesListener()
        {
            var host = new LobbySession(); var sender = new LobbySession(); var receiver = new LobbySession();
            var opening = host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            try
            {
                foreach (var guest in new[] { sender, receiver })
                {
                    var joining = guest.JoinAsync(host.HostInvitation, guest == sender ? "Sender" : "Receiver", CancellationToken.None);
                    var until = DateTime.UtcNow.AddSeconds(10);
                    while (!joining.IsCompleted && DateTime.UtcNow < until)
                    { host.Pump(); sender.Pump(); receiver.Pump(); yield return null; }
                    Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                }
                var untilAccess = DateTime.UtcNow.AddSeconds(5);
                while ((sender.VoiceEpoch != host.VoiceEpoch || receiver.VoiceEpoch != host.VoiceEpoch) &&
                    DateTime.UtcNow < untilAccess)
                { host.Pump(); sender.Pump(); receiver.Pump(); yield return null; }
                var heard = 0;
                receiver.VoiceReceived += (_, __, ___, ____) => heard++;
                Assert.That(sender.TrySendVoice(new byte[VoiceWire.BlockBytes]), Is.True);
                var intents = VoiceQueue(host, "voiceIntents");
                var untilQueued = DateTime.UtcNow.AddSeconds(3);
                while (intents.Count == 0 && DateTime.UtcNow < untilQueued) yield return null;
                Assert.That(intents.Count, Is.GreaterThan(0));
                yield return new WaitForSecondsRealtime(0.26f);
                host.Pump(); receiver.Pump();
                Assert.That(heard, Is.Zero, "The authority must discard stale network intentions before forwarding");
                Assert.That(intents.Count, Is.Zero);
                Assert.That(host.TrySendVoice(new byte[VoiceWire.BlockBytes]), Is.True);
                var incoming = VoiceQueue(receiver, "voiceIncoming");
                untilQueued = DateTime.UtcNow.AddSeconds(3);
                while (incoming.Count == 0 && DateTime.UtcNow < untilQueued) yield return null;
                Assert.That(incoming.Count, Is.GreaterThan(0));
                yield return new WaitForSecondsRealtime(0.26f);
                receiver.Pump();
                Assert.That(heard, Is.Zero, "The recipient must discard stale buffered audio before playback");
            }
            finally { receiver.Dispose(); sender.Dispose(); host.Dispose(); }
        }

        [UnityTest]
        public IEnumerator HeldWriterPurgeAndAlreadyWrittenOldEpochCannotReachPlayback()
        {
            var host = new LobbySession(); var sender = new LobbySession(); var receiver = new LobbySession();
            var opening = host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            SemaphoreSlim held = null;
            try
            {
                foreach (var guest in new[] { sender, receiver })
                {
                    var joining = guest.JoinAsync(host.HostInvitation, guest == sender ? "Sender" : "Receiver", CancellationToken.None);
                    var deadline = DateTime.UtcNow.AddSeconds(8);
                    while (!joining.IsCompleted && DateTime.UtcNow < deadline)
                    { host.Pump(); sender.Pump(); receiver.Pump(); yield return null; }
                    Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                }
                var ready = DateTime.UtcNow.AddSeconds(5);
                while ((sender.VoiceEpoch != host.VoiceEpoch || receiver.VoiceEpoch != host.VoiceEpoch) && DateTime.UtcNow < ready)
                { host.Pump(); sender.Pump(); receiver.Pump(); yield return null; }
                var previous = host.VoiceEpoch;
                var senderPeer = (TlsPeer)typeof(LobbySession).GetField("upstream", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(sender);
                held = (SemaphoreSlim)typeof(TlsPeer).GetField("writer", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(senderPeer);
                Assert.That(held.Wait(0), Is.True);
                var seenAtSocket = 0; var heard = 0;
                var receiverPeer = (TlsPeer)typeof(LobbySession).GetField("upstream", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(receiver);
                receiverPeer.ReceivedPayload += (type, _) => { if (type == FrameType.VoiceFrame) Interlocked.Increment(ref seenAtSocket); };
                receiver.VoiceReceived += (_, __, ___, ____) => heard++;
                Assert.That(sender.TrySendVoice(new byte[VoiceWire.BlockBytes]), Is.True);
                Assert.That(senderPeer.PendingVoiceCount, Is.EqualTo(1));
                sender.PurgeLocalVoiceSend();
                Assert.That(senderPeer.PendingVoiceCount, Is.Zero);
                held.Release(); held = null;
                for (int i = 0; i < 5; i++) { host.Pump(); sender.Pump(); receiver.Pump(); yield return null; }
                Assert.That(seenAtSocket, Is.Zero, "Mute must purge audio before the held writer can write it");
                Assert.That(heard, Is.Zero);

                // These bytes were already written by an authenticated host. A newer Access
                // must still reject their old epoch before they enter the local audio queue.
                Assert.That(host.TrySetNightVoiceSilence(true), Is.True);
                ready = DateTime.UtcNow.AddSeconds(5);
                while (receiver.VoiceEpoch == previous && DateTime.UtcNow < ready)
                { host.Pump(); sender.Pump(); receiver.Pump(); yield return null; }
                Assert.That(receiver.VoiceEpoch, Is.GreaterThan(previous));
                var hostMembers = (System.Collections.IEnumerable)typeof(LobbySession).GetField("members", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(host);
                var receiverMember = hostMembers.Cast<object>().First(m =>
                    (Guid)m.GetType().GetField("Id").GetValue(m) == receiver.LocalPlayerId);
                var hostPeer = (TlsPeer)receiverMember.GetType().GetField("Peer").GetValue(receiverMember);
                var late = hostPeer.SendAsync(FrameType.VoiceFrame,
                    VoiceWire.WriteFrame(sender.LocalPlayerId, previous, 99, new byte[VoiceWire.BlockBytes]), CancellationToken.None);
                ready = DateTime.UtcNow.AddSeconds(3);
                while (!late.IsCompleted && DateTime.UtcNow < ready) yield return null;
                for (int i = 0; i < 5; i++) { receiver.Pump(); yield return null; }
                Assert.That(late.IsFaulted, Is.False);
                Assert.That(seenAtSocket, Is.EqualTo(1), "Wire observer proves the old bytes really arrived");
                Assert.That(heard, Is.Zero, "Old epoch must be rejected after Access");
                Assert.That(receiver.QueuedVoiceCount, Is.Zero);
            }
            finally { held?.Release(); receiver.Dispose(); sender.Dispose(); host.Dispose(); }
        }
        [UnityTest]
        public IEnumerator ReplayedAcceptedStartKeepsFirstNightVoiceAccess()
        {
            var host = new LobbySession();
            var guests = new System.Collections.Generic.List<LobbySession>();
            var opening = host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            try
            {
                for (int i = 0; i < 5; i++)
                {
                    var guest = new LobbySession(); guests.Add(guest);
                    var joining = guest.JoinAsync(host.HostInvitation, "Guest" + i, CancellationToken.None);
                    var deadline = DateTime.UtcNow.AddSeconds(10);
                    while (!joining.IsCompleted && DateTime.UtcNow < deadline)
                    { host.Pump(); foreach (var member in guests) member.Pump(); yield return null; }
                    Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                }
                var commandId = Guid.NewGuid();
                Assert.That(host.TryStartGame(commandId), Is.True);
                var ready = DateTime.UtcNow.AddSeconds(8);
                while (guests.Exists(g => g.LocalGameView == null || g.VoiceEpoch != host.VoiceEpoch) &&
                    DateTime.UtcNow < ready)
                { host.Pump(); foreach (var member in guests) member.Pump(); yield return null; }
                Assert.That(guests.TrueForAll(g => g.LocalGameView != null), Is.True);
                var epoch = host.VoiceEpoch;
                Assert.That(host.LocalVoiceCanSend, Is.True);
                Assert.That(host.TryStartGame(commandId), Is.True, "Idempotent accepted Start is replayed");
                Assert.That(host.VoiceEpoch, Is.EqualTo(epoch), "Replay must preserve voice generation");
                Assert.That(host.LocalVoiceCanSend, Is.True, "Replay must preserve host send rights");
                Assert.That(host.TrySendVoice(new byte[VoiceWire.BlockBytes]), Is.True);
            }
            finally { foreach (var guest in guests) guest.Dispose(); host.Dispose(); }
        }

        [UnityTest]
        public IEnumerator StartingGamePublishesFirstNightVoicePermissions()
        {
            var host = new LobbySession();
            var guests = new System.Collections.Generic.List<LobbySession>();
            var opening = host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            try
            {
                for (int i = 0; i < 5; i++)
                {
                    var guest = new LobbySession(); guests.Add(guest);
                    var joining = guest.JoinAsync(host.HostInvitation, "Guest" + i, CancellationToken.None);
                    var until = DateTime.UtcNow.AddSeconds(10);
                    while (!joining.IsCompleted && DateTime.UtcNow < until)
                    { host.Pump(); foreach (var existing in guests) existing.Pump(); yield return null; }
                    Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                }
                var ready = DateTime.UtcNow.AddSeconds(5);
                while (guests.Exists(g => g.VoiceEpoch != host.VoiceEpoch) && DateTime.UtcNow < ready)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                var untilView = DateTime.UtcNow.AddSeconds(10);
                while (guests.Exists(g => g.LocalGameView == null) && DateTime.UtcNow < untilView)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                Assert.That(guests.TrueForAll(g => g.LocalGameView != null), Is.True);
                var block = new byte[VoiceWire.BlockBytes];
                var firstNightHeard = 0;
                guests[1].VoiceReceived += (author, _, __, ___) =>
                { if (author == host.LocalPlayerId) firstNightHeard++; };
                var access = DateTime.UtcNow.AddSeconds(5);
                while (guests.Exists(g => g.VoiceEpoch != host.VoiceEpoch) && DateTime.UtcNow < access)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                Assert.That(host.TrySendVoice(block), Is.True);
                foreach (var guest in guests) Assert.That(guest.TrySendVoice(block), Is.True);
                var untilAudio = DateTime.UtcNow.AddSeconds(3);
                while (firstNightHeard == 0 && DateTime.UtcNow < untilAudio)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                Assert.That(firstNightHeard, Is.GreaterThan(0), "First-night voice must cross TLS");
            }
            finally { foreach (var guest in guests) guest.Dispose(); host.Dispose(); }
        }
        [UnityTest]
        public IEnumerator SilentFirstNightBlocksLivingAndDawnReopensAfterPublicTransition()
        {
            var host = new LobbySession(); var guests = new System.Collections.Generic.List<LobbySession>();
            var clock = new Clock(); host.GameClockFactory = () => clock;
            host.GameRandomFactory = () => new Random();
            var opening = host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            try
            {
                for (int i = 0; i < 5; i++)
                {
                    var guest = new LobbySession(); guests.Add(guest);
                    var joining = guest.JoinAsync(host.HostInvitation, "Guest" + i, CancellationToken.None);
                    var until = DateTime.UtcNow.AddSeconds(8);
                    while (!joining.IsCompleted && DateTime.UtcNow < until)
                    { host.Pump(); foreach (var peer in guests) peer.Pump(); yield return null; }
                    Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                }
                Assert.That(host.TrySetNightVoiceSilence(true), Is.True);
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                var all = new[] { host }.Concat(guests).ToArray();
                var ready = DateTime.UtcNow.AddSeconds(8);
                while (all.Any(s => s.LocalGameView == null || s.VoiceEpoch != host.VoiceEpoch) &&
                    DateTime.UtcNow < ready)
                { foreach (var peer in all) peer.Pump(); yield return null; }
                Assert.That(all.All(s => s.PublicSnapshot.SilenceVoiceAtNight), Is.True);
                Assert.That(host.TrySetNightVoiceSilence(false), Is.False,
                    "Authority locks the choice at launch");
                Assert.That(guests[0].TrySetNightVoiceSilence(false), Is.False);
                Assert.That(all.All(s => !s.TrySendVoice(new byte[VoiceWire.BlockBytes])), Is.True);
                clock.NowSeconds = 110; host.Pump();
                clock.NowSeconds = 113; host.Pump();
                Assert.That(host.LocalGameView.Phase, Is.EqualTo(GamePhase.Wolves));
                Assert.That(all.All(s => !s.TrySendVoice(new byte[VoiceWire.BlockBytes])), Is.True);
                clock.NowSeconds = 143; host.Pump();
                clock.NowSeconds = 146; host.Pump();
                Assert.That(host.LocalGameView.Phase, Is.EqualTo(GamePhase.PreDay));
                ready = DateTime.UtcNow.AddSeconds(8);
                while (all.Any(s => s.LocalGameView?.Phase != GamePhase.PreDay ||
                    s.VoiceEpoch != host.VoiceEpoch) && DateTime.UtcNow < ready)
                { foreach (var peer in all) peer.Pump(); yield return null; }
                Assert.That(all.All(s => s.TrySendVoice(new byte[VoiceWire.BlockBytes])), Is.True);
                var dayEpoch = host.VoiceEpoch;
                foreach (var wolf in all.Where(s => s.LocalGameView.Role == GameRole.Wolf).ToArray())
                {
                    var wolfId = wolf.LocalPlayerId;
                    var leaving = wolf.LeaveAsync();
                    while (!leaving.IsCompleted) { host.Pump(); yield return null; }
                    ready = DateTime.UtcNow.AddSeconds(5);
                    while (host.LocalGameView?.Seats.First(s => s.PlayerId == wolfId).Connected == true &&
                        DateTime.UtcNow < ready)
                    { host.Pump(); yield return null; }
                }
                Assert.That(host.LocalGameView.Phase, Is.EqualTo(GamePhase.Result));
                Assert.That(host.VoiceEpoch, Is.GreaterThan(dayEpoch));
                Assert.That(host.TrySendVoice(new byte[VoiceWire.BlockBytes]), Is.True);
                var resultEpoch = host.VoiceEpoch;
                Assert.That(host.TryReturnToLobby(), Is.True);
                Assert.That(host.PublicSnapshot.SilenceVoiceAtNight, Is.True);
                Assert.That(host.VoiceEpoch, Is.GreaterThan(resultEpoch));
                foreach (var former in guests.Where(s => s.State == LobbyState.Joined))
                { ready = DateTime.UtcNow.AddSeconds(5);
                  while (former.LocalGameView != null && DateTime.UtcNow < ready)
                  { host.Pump(); former.Pump(); yield return null; }
                  Assert.That(former.LocalGameView, Is.Null); }
                for (int i = 0; i < 2; i++)
                {
                    var replacement = new LobbySession(); guests.Add(replacement);
                    var joining = replacement.JoinAsync(host.HostInvitation, "Replay" + i, CancellationToken.None);
                    ready = DateTime.UtcNow.AddSeconds(8);
                    while (!joining.IsCompleted && DateTime.UtcNow < ready)
                    { host.Pump(); foreach (var peer in guests) peer.Pump(); yield return null; }
                    Assert.That(replacement.State, Is.EqualTo(LobbyState.Joined));
                }
                Assert.That(host.PublicSnapshot.Players.Count, Is.EqualTo(6));
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                Assert.That(host.VoiceEpoch, Is.GreaterThan(resultEpoch));
                Assert.That(host.TrySendVoice(new byte[VoiceWire.BlockBytes]), Is.False,
                    "The retained host choice applies to a new first night");
            }
            finally { foreach (var guest in guests) guest.Dispose(); host.Dispose(); }
        }

        [UnityTest]
        public IEnumerator PublicWolfDeathRevokesHeldVoiceButDeadHostStillHearsLiving()
        {
            var host = new LobbySession(); var guests = new System.Collections.Generic.List<LobbySession>();
            var clock = new Clock(); host.GameClockFactory = () => clock;
            host.GameRandomFactory = () => new Random();
            var opening = host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            SemaphoreSlim heldWriter = null;
            try
            {
                for (int i = 0; i < 5; i++)
                {
                    var guest = new LobbySession(); guests.Add(guest);
                    var joining = guest.JoinAsync(host.HostInvitation, "Guest" + i, CancellationToken.None);
                    var until = DateTime.UtcNow.AddSeconds(8);
                    while (!joining.IsCompleted && DateTime.UtcNow < until)
                    { host.Pump(); foreach (var peer in guests) peer.Pump(); yield return null; }
                    Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                }
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                var all = new[] { host }.Concat(guests).ToArray();
                var ready = DateTime.UtcNow.AddSeconds(8);
                while (all.Any(s => s.LocalGameView == null || s.VoiceEpoch != host.VoiceEpoch) &&
                    DateTime.UtcNow < ready)
                { foreach (var peer in all) peer.Pump(); yield return null; }
                Assert.That(host.LocalGameView.Role, Is.EqualTo(GameRole.Villager));
                clock.NowSeconds = 110; host.Pump(); clock.NowSeconds = 113; host.Pump();
                ready = DateTime.UtcNow.AddSeconds(8);
                while (all.Any(s => s.LocalGameView?.Phase != GamePhase.Wolves ||
                    s.VoiceEpoch != host.VoiceEpoch) && DateTime.UtcNow < ready)
                { foreach (var peer in all) peer.Pump(); yield return null; }
                var wolf = all.First(s => s.LocalGameView.Role == GameRole.Wolf);
                var living = guests.First(s => s.LocalGameView.Role == GameRole.Villager);
                var epochBeforeVote = host.VoiceEpoch;
                Assert.That(wolf.TryVote(host.LocalPlayerId, out _), Is.True);
                for (int i = 0; i < 5; i++)
                { foreach (var peer in all) peer.Pump(); yield return null; }
                Assert.That(host.VoiceEpoch, Is.EqualTo(epochBeforeVote), "Private wolf vote is not a voice signal");
                var members = (System.Collections.IEnumerable)typeof(LobbySession).GetField("members",
                    BindingFlags.NonPublic | BindingFlags.Instance).GetValue(host);
                var member = members.Cast<object>().First(m =>
                    (Guid)m.GetType().GetField("Id").GetValue(m) == living.LocalPlayerId);
                var receiverTls = (TlsPeer)member.GetType().GetField("Peer").GetValue(member);
                heldWriter = (SemaphoreSlim)typeof(TlsPeer).GetField("writer",
                    BindingFlags.NonPublic | BindingFlags.Instance).GetValue(receiverTls);
                Assert.That(heldWriter.Wait(0), Is.True);
                var leaked = 0; var heardLiving = 0;
                living.VoiceReceived += (author, _, __, ___) =>
                { if (author == host.LocalPlayerId) leaked++; };
                host.VoiceReceived += (author, _, __, ___) =>
                { if (author == living.LocalPlayerId) heardLiving++; };
                Assert.That(host.TrySendVoice(new byte[VoiceWire.BlockBytes]), Is.True);
                clock.NowSeconds = 143; host.Pump(); clock.NowSeconds = 146; host.Pump();
                Assert.That(host.LocalGameView.Seats.First(s => s.PlayerId == host.LocalPlayerId).Alive, Is.False);
                Assert.That(host.VoiceEpoch, Is.GreaterThan(epochBeforeVote));
                heldWriter.Release(); heldWriter = null;
                ready = DateTime.UtcNow.AddSeconds(8);
                while (all.Any(s => s.LocalGameView?.Phase != GamePhase.PreDay ||
                    s.VoiceEpoch != host.VoiceEpoch) && DateTime.UtcNow < ready)
                { foreach (var session in all) session.Pump(); yield return null; }
                Assert.That(host.TrySendVoice(new byte[VoiceWire.BlockBytes]), Is.True);
                Assert.That(living.TrySendVoice(new byte[VoiceWire.BlockBytes]), Is.True);
                ready = DateTime.UtcNow.AddSeconds(3);
                while (heardLiving == 0 && DateTime.UtcNow < ready)
                { foreach (var session in all) session.Pump(); yield return null; }
                Assert.That(heardLiving, Is.GreaterThan(0));
                Assert.That(leaked, Is.Zero, "Living recipient must receive neither old nor dead-host voice");
                var secondDead = guests.First(s => s != living &&
                    s.LocalGameView.Role == GameRole.Villager);
                var heardDead = 0;
                secondDead.VoiceReceived += (author, _, __, ___) =>
                { if (author == host.LocalPlayerId) heardDead++; };
                clock.NowSeconds = 148; host.Pump();
                clock.NowSeconds = 328; host.Pump();
                ready = DateTime.UtcNow.AddSeconds(8);
                while (all.Any(s => s.LocalGameView?.Phase != GamePhase.VillageVote ||
                    s.VoiceEpoch != host.VoiceEpoch) && DateTime.UtcNow < ready)
                { foreach (var session in all) session.Pump(); yield return null; }
                Assert.That(living.TryVote(secondDead.LocalPlayerId, out _), Is.True);
                for (int i = 0; i < 5; i++)
                { foreach (var session in all) session.Pump(); yield return null; }
                clock.NowSeconds = 508; host.Pump();
                ready = DateTime.UtcNow.AddSeconds(8);
                while (all.Any(s => s.LocalGameView?.Seats.First(p =>
                    p.PlayerId == secondDead.LocalPlayerId).Alive == true ||
                    s.VoiceEpoch != host.VoiceEpoch) && DateTime.UtcNow < ready)
                { foreach (var session in all) session.Pump(); yield return null; }
                Assert.That(secondDead.LocalGameView.Seats.First(s =>
                    s.PlayerId == secondDead.LocalPlayerId).Alive, Is.False);
                Assert.That(host.TrySendVoice(new byte[VoiceWire.BlockBytes]), Is.True);
                ready = DateTime.UtcNow.AddSeconds(3);
                while (heardDead == 0 && DateTime.UtcNow < ready)
                { foreach (var session in all) session.Pump(); yield return null; }
                Assert.That(heardDead, Is.GreaterThan(0), "Two dead participants can speak over TLS");
                Assert.That(leaked, Is.Zero, "Dead channel remains absent from living payloads");
            }
            finally
            { heldWriter?.Release(); foreach (var guest in guests) guest.Dispose(); host.Dispose(); }
        }
        [Test]
        public void AccessAndAudioRejectMalformedLengthsEpochAndCodec()
        {
            var block = new byte[VoiceWire.BlockBytes];
            var valid = VoiceWire.WriteIntent(4, 1, block);
            var badIndex = (byte[])valid.Clone(); badIndex[14] = 89;
            Assert.That(VoiceWire.TryReadIntent(badIndex, out _, out _, out _), Is.False);
            var badReserved = (byte[])valid.Clone(); badReserved[15] = 1;
            Assert.That(VoiceWire.TryReadIntent(badReserved, out _, out _, out _), Is.False);
            Assert.That(VoiceWire.TryReadIntent(new byte[177], out _, out _, out _), Is.False);
            Assert.That(VoiceWire.TryReadIntent(new byte[176], out _, out _, out _), Is.False);
            var access = VoiceWire.WriteAccess(4, true, new[] { Guid.NewGuid() });
            Assert.That(VoiceWire.TryReadAccess(access, out var epoch, out var canSend, out var audible), Is.True);
            Assert.That(epoch, Is.EqualTo(4)); Assert.That(canSend, Is.True); Assert.That(audible.Length, Is.EqualTo(1));
            Assert.That(VoiceWire.TryReadAccess(new byte[187], out _, out _, out _), Is.False);
        }

        [UnityTest]
        public IEnumerator DuplicateSequenceIsIgnoredAndForgedProjectionDisconnects()
        {
            var host = new LobbySession(); var guest = new LobbySession();
            var opening = host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            try
            {
                var joining = guest.JoinAsync(host.HostInvitation, "Guest", CancellationToken.None);
                var until = DateTime.UtcNow.AddSeconds(10);
                while (!joining.IsCompleted && DateTime.UtcNow < until) { host.Pump(); yield return null; }
                Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                while (guest.VoiceEpoch != host.VoiceEpoch && DateTime.UtcNow < until)
                { host.Pump(); guest.Pump(); yield return null; }
                Assert.That(guest.VoiceEpoch, Is.EqualTo(host.VoiceEpoch));
                var peer = (TlsPeer)typeof(LobbySession).GetField("upstream",
                    BindingFlags.NonPublic | BindingFlags.Instance).GetValue(guest);
                var received = 0;
                host.VoiceReceived += (_, __, ___, ____) => received++;
                var intent = VoiceWire.WriteIntent(host.VoiceEpoch, 1, new byte[VoiceWire.BlockBytes]);
                var first = peer.SendAsync(FrameType.VoiceIntent, intent, CancellationToken.None);
                var repeated = peer.SendAsync(FrameType.VoiceIntent, intent, CancellationToken.None);
                until = DateTime.UtcNow.AddSeconds(3);
                while (received == 0 && DateTime.UtcNow < until)
                { host.Pump(); guest.Pump(); yield return null; }
                Assert.That(first.IsFaulted || repeated.IsFaulted, Is.False);
                Assert.That(received, Is.EqualTo(1));
                var forged = VoiceWire.WriteFrame(guest.LocalPlayerId, host.VoiceEpoch, 2,
                    new byte[VoiceWire.BlockBytes]);
                var send = peer.SendAsync(FrameType.VoiceFrame, forged, CancellationToken.None);
                until = DateTime.UtcNow.AddSeconds(3);
                while (host.PublicSnapshot.Players.Count != 1 && DateTime.UtcNow < until)
                { host.Pump(); guest.Pump(); yield return null; }
                Assert.That(host.PublicSnapshot.Players.Count, Is.EqualTo(1));
            }
            finally { guest.Dispose(); host.Dispose(); }
        }
        [UnityTest]
        public IEnumerator SyntheticPcmCrossesTlsIntoRealAudioSourceWithoutSelfEcho()
        {
            var host = new LobbySession(); var sender = new LobbySession();
            var playbackObject = new GameObject("SyntheticVoicePlayback");
            playbackObject.AddComponent<AudioListener>();
            var bootstrap = playbackObject.AddComponent<MultiplayerBootstrap>();
            bootstrap.StartMultiplayer();
            var receiver = bootstrap.Session;
            var playback = bootstrap.VoicePlayback;
            var opening = host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            try
            {
                foreach (var guest in new[] { sender, receiver })
                {
                    var joining = guest.JoinAsync(host.HostInvitation, guest == sender ? "Sender" : "Receiver",
                        CancellationToken.None);
                    var deadline = DateTime.UtcNow.AddSeconds(10);
                    while (!joining.IsCompleted && DateTime.UtcNow < deadline)
                    { host.Pump(); sender.Pump(); receiver.Pump(); yield return null; }
                    Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                }
                int hostFrames = 0, receiverFrames = 0, selfFrames = 0;
                host.VoiceReceived += (_, __, ___, ____) => hostFrames++;
                sender.VoiceReceived += (_, __, ___, ____) => selfFrames++;
                receiver.VoiceReceived += (author, epoch, sequence, block) => receiverFrames++;
                var until = DateTime.UtcNow.AddSeconds(5);
                while (receiver.VoiceEpoch == 0 || sender.VoiceEpoch == 0 ||
                    sender.VoiceEpoch != receiver.VoiceEpoch)
                {
                    Assert.That(DateTime.UtcNow, Is.LessThan(until), "Voice access never arrived");
                    host.Pump(); sender.Pump(); receiver.Pump(); yield return null;
                }
                var pcm = new short[VoiceCodec.SamplesPerBlock];
                for (int i = 0; i < pcm.Length; i++) pcm[i] = (short)(Math.Sin(i * 0.11) * 12000);
                var encoded = VoiceCodec.Encode321(pcm);
                Assert.That(Array.Exists(VoiceCodec.DecodeBlock(encoded), sample => sample != 0), Is.True);
                var audioDeadline = DateTime.UtcNow.AddSeconds(3);
                while (playback.ObservedNonzeroSamples == 0 && DateTime.UtcNow < audioDeadline)
                {
                    Assert.That(sender.TrySendVoice(encoded), Is.True);
                    host.Pump(); sender.Pump(); receiver.Pump();
                    yield return new WaitForSecondsRealtime(0.02f);
                }
                until = DateTime.UtcNow.AddSeconds(5);
                while ((receiverFrames < 3 || hostFrames < 3 || playback.ObservedNonzeroSamples == 0) &&
                    DateTime.UtcNow < until)
                { host.Pump(); sender.Pump(); receiver.Pump(); yield return null; }
                Assert.That(receiverFrames, Is.GreaterThanOrEqualTo(3));
                Assert.That(hostFrames, Is.GreaterThanOrEqualTo(3));
                Assert.That(selfFrames, Is.Zero);
                Assert.That(playback.GetComponent<AudioSource>(), Is.Not.Null);
                var generation = typeof(VoicePlayback).GetField("current", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(playback);
                var streams = (Array)generation.GetType().GetField("Streams").GetValue(generation);
                var voiceStream = streams.GetValue(0);
                var streamType = voiceStream.GetType();
                string field(string name) => streamType.GetField(name).GetValue(voiceStream).ToString();
                Assert.That(playback.ObservedNonzeroSamples, Is.GreaterThan(0),
                    $"callbacks={playback.CallbackCount} sources={playback.SourceCount} " +
                    $"buffered={playback.BufferedBlocks(sender.LocalPlayerId)} receiver={receiverFrames} " +
                    $"read={field("Read")} written={field("Written")} started={field("Started")} " +
                    $"gap={field("GapSamples")} offset={field("Offset")} expected={field("Expected")} " +
                    $"stale={playback.StaleBlocks} ageMs={playback.LastStaleMilliseconds:F0}");
            }
            finally { playback.Stop(); UnityEngine.Object.Destroy(playbackObject); receiver.Dispose(); sender.Dispose(); host.Dispose(); }
        }
        [Test]
        public void VoiceWireAcceptsOnlyExactBoundedAudioAndAuthenticatedProjection()
        {
            var block = new byte[VoiceWire.BlockBytes];
            block[4] = 91;
            var intent = VoiceWire.WriteIntent(7, 1, block);
            Assert.That(intent.Length, Is.EqualTo(176));
            Assert.That(VoiceWire.TryReadIntent(intent, out var epoch, out var sequence, out var decoded), Is.True);
            Assert.That(epoch, Is.EqualTo(7));
            Assert.That(sequence, Is.EqualTo(1));
            Assert.That(decoded, Is.EqualTo(block));
            Assert.That(VoiceWire.TryReadIntent(new byte[177], out _, out _, out _), Is.False);
            var author = Guid.NewGuid();
            var frame = VoiceWire.WriteFrame(author, epoch, sequence, block);
            Assert.That(VoiceWire.TryReadFrame(frame, out var actual, out _, out _, out _), Is.True);
            Assert.That(actual, Is.EqualTo(author));
            Assert.That(VoiceWire.TryReadFrame(intent, out _, out _, out _, out _), Is.False);
        }
    }
}
