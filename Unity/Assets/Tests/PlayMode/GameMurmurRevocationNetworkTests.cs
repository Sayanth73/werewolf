using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using NUnit.Framework;
using UnityEngine.TestTools;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    // Plugin: reference-plugin/02-roles-village-et-liens.md §Petite Fille and
    // 04-visibilite-chats-et-interactions.md §§2–4: text-only, anonymous wolf listening.
    // Unity adaptation: 04-CONTEXT D-03 and 04-PERMISSION-MATRIX revoke pending pages.
    public sealed class GameMurmurRevocationNetworkTests
    {
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }
        sealed class GirlAtFirstGuest : IGameRandom
        {
            bool first = true;
            public int NextExclusive(int count)
            {
                if (first) { first = false; return 1; }
                return count - 1;
            }
        }
        static void Pump(LobbySession host, IEnumerable<LobbySession> guests)
        { host.Pump(); foreach (var guest in guests) guest.Pump(); }
        static IEnumerator Until(Func<bool> ready, LobbySession host, List<LobbySession> guests)
        {
            var limit = DateTime.UtcNow.AddSeconds(12);
            while (!ready() && DateTime.UtcNow < limit) { Pump(host, guests); yield return null; }
            Assert.That(ready(), Is.True, "Production TLS state did not converge");
        }
        static IEnumerator Open(LobbySession host, List<LobbySession> guests, int count)
        {
            var opening = host.HostAsync(new HostOptions { Nickname = "Hote", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            for (var i = 1; i < count; i++)
            {
                var guest = new LobbySession(); guests.Add(guest);
                var joining = guest.JoinAsync(host.HostInvitation, "Invite" + i, CancellationToken.None);
                var limit = DateTime.UtcNow.AddSeconds(12);
                while (!joining.IsCompleted && DateTime.UtcNow < limit) { host.Pump(); yield return null; }
                Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
            }
            Assert.That(host.PublicSnapshot.Players.Count, Is.EqualTo(count));
        }
        static IEnumerator Start(LobbySession host, List<LobbySession> guests, int wolves)
        {
            var count = guests.Count + 1;
            Assert.That(host.TrySetComposition(new GameComposition(count - wolves - 1, wolves, 0, 0, 1,
                CompositionMode.Custom)), Is.True);
            Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
            yield return Until(() => guests.All(g => g.LocalGameView != null), host, guests);
            Assert.That(guests[0].LocalGameView.Role, Is.EqualTo(GameRole.LittleGirl));
        }
        static IEnumerator Reach(LobbySession host, List<LobbySession> guests, Clock clock,
            Func<GameView, bool> reached)
        {
            for (var i = 0; i < 16 && !reached(host.LocalGameView); i++)
            {
                Assert.That(host.LocalGameView.Phase, Is.Not.EqualTo(GamePhase.Result));
                clock.NowSeconds = Math.Max(clock.NowSeconds + .01, host.LocalGameView.Deadline + .01);
                host.Pump();
                yield return Until(() => guests.Where(g => g.State == LobbyState.Joined)
                    .All(g => g.LocalGameView?.TurnId == host.LocalGameView.TurnId &&
                        g.LocalGameView?.Phase == host.LocalGameView.Phase), host, guests);
            }
            Assert.That(reached(host.LocalGameView), Is.True, "Expected phase was not reached");
        }
        static GameChat Authority(LobbySession host) => (GameChat)typeof(LobbySession)
            .GetField("chat", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host);
        static GameRules Rules(LobbySession host) => (GameRules)typeof(LobbySession)
            .GetField("gameRules", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host);
        static TlsPeer PeerFor(LobbySession host, Guid id)
        {
            var members = (IEnumerable)typeof(LobbySession).GetField("members",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host);
            foreach (var member in members)
                if ((Guid)member.GetType().GetField("Id").GetValue(member) == id)
                    return (TlsPeer)member.GetType().GetField("Peer").GetValue(member);
            return null;
        }
        static SemaphoreSlim Writer(TlsPeer peer) => (SemaphoreSlim)typeof(TlsPeer)
            .GetField("writer", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(peer);
        static int SentFrames(TlsPeer peer) => (int)typeof(TlsPeer)
            .GetField("sendSequence", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(peer);
        static ConcurrentQueue<byte[]> Watch(LobbySession guest)
        {
            var frames = new ConcurrentQueue<byte[]>();
            var upstream = (TlsPeer)typeof(LobbySession).GetField("upstream",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(guest);
            upstream.ReceivedPayload = (type, payload) =>
            { if (type == FrameType.ChatPage) frames.Enqueue((byte[])payload.Clone()); };
            return frames;
        }
        static bool HasMurmur(ConcurrentQueue<byte[]> frames, string text) => frames
            .Select(GameChatWire.ReadPage).Where(p => p.Channel == ChatChannel.Murmurs)
            .SelectMany(p => p.Murmurs).Any(m => m.Text == text);
        static IEnumerator Settle(LobbySession host, List<LobbySession> guests, int frames = 5)
        { for (var i = 0; i < frames; i++) { Pump(host, guests); yield return null; } }

        [UnityTest]
        public IEnumerator GirlKilledAtDawnReceivesNeitherHeldPageNorNextNightMurmurs()
        {
            var host = new LobbySession(); var guests = new List<LobbySession>(); var clock = new Clock();
            host.GameClockFactory = () => clock; host.GameRandomFactory = () => new GirlAtFirstGuest();
            SemaphoreSlim held = null;
            try
            {
                yield return Open(host, guests, 6);
                yield return Start(host, guests, 2);
                var girl = guests[0]; var frames = Watch(girl);
                yield return Reach(host, guests, clock, v => v.Phase == GamePhase.Wolves);
                var wolves = new[] { host }.Concat(guests).Where(s => s.LocalGameView.Role == GameRole.Wolf).ToArray();
                yield return Until(() => wolves.All(w => w.LocalChatPermissions.CanWrite(ChatChannel.Wolves)) &&
                    girl.LocalChatPermissions.CanRead(ChatChannel.Murmurs), host, guests);
                held = Writer(PeerFor(host, girl.LocalPlayerId));
                Assert.That(held.Wait(0), Is.True, "TLS writer must be held before the private page is queued");
                var canary = "DeathCanary" + Guid.NewGuid().ToString("N");
                Assert.That(wolves[0].TrySendChat(ChatChannel.Wolves, canary, out _), Is.True);
                yield return Until(() => Authority(host).GetMurmurs(Rules(host).State, girl.LocalPlayerId, true)
                    .Any(m => m.Text == canary), host, guests);
                foreach (var wolf in wolves) Assert.That(wolf.TryVote(girl.LocalPlayerId, out _), Is.True);
                yield return Until(() => host.LocalGameView.Deadline <= clock.NowSeconds + 10.1,
                    host, guests);
                for (var i = 0; i < 8 && host.LocalGameView.Seats.Single(s => s.PlayerId == girl.LocalPlayerId).Alive; i++)
                { clock.NowSeconds = host.LocalGameView.Deadline + .01; host.Pump(); yield return null; }
                Assert.That(host.LocalGameView.Seats.Single(s => s.PlayerId == girl.LocalPlayerId).Alive, Is.False);
                held.Release(); held = null;
                yield return Until(() => girl.LocalGameView != null && !girl.LocalGameView.Seats
                    .Single(s => s.PlayerId == girl.LocalPlayerId).Alive, host, guests);
                yield return Settle(host, guests);
                Assert.That(HasMurmur(frames, canary), Is.False,
                    "A queued private ChatPage must not cross TLS after the death revocation");
                Assert.That(girl.LocalMurmurs, Is.Empty);
                yield return Reach(host, guests, clock, v => v.Phase == GamePhase.Wolves && v.NightNumber == 2);
                yield return Until(() => wolves.All(w => w.LocalChatPermissions.CanWrite(ChatChannel.Wolves)), host, guests);
                Assert.That(girl.LocalChatPermissions.CanRead(ChatChannel.Murmurs), Is.False);
                var next = "DeadNextNight" + Guid.NewGuid().ToString("N");
                Assert.That(wolves[0].TrySendChat(ChatChannel.Wolves, next, out _), Is.True);
                yield return Until(() => wolves[0].LocalChatEntries.Any(e => e.Text == next), host, guests);
                yield return Settle(host, guests);
                Assert.That(HasMurmur(frames, next), Is.False);
            }
            finally { held?.Release(); foreach (var guest in guests) guest.Dispose(); host.Dispose(); }
        }

        [UnityTest]
        public IEnumerator CaptainDepartureSuspendsMurmursAndDoesNotReplayRetainedPage()
        {
            var host = new LobbySession(); var guests = new List<LobbySession>(); var clock = new Clock();
            host.GameClockFactory = () => clock; host.GameRandomFactory = () => new GirlAtFirstGuest();
            SemaphoreSlim held = null;
            try
            {
                yield return Open(host, guests, 6);
                yield return Start(host, guests, 2);
                var girl = guests[0]; var frames = Watch(girl);
                yield return Reach(host, guests, clock, v => v.Phase == GamePhase.CaptainElection);
                var captain = guests.First(g => g != girl && g.LocalGameView.Role == GameRole.Villager);
                foreach (var actor in new[] { host }.Concat(guests))
                {
                    Assert.That(actor.TryVote(captain.LocalPlayerId, out _), Is.True);
                    yield return Settle(host, guests, 2);
                }
                clock.NowSeconds = host.LocalGameView.Deadline + .01; host.Pump();
                yield return Until(() => host.LocalGameView.CaptainId == captain.LocalPlayerId &&
                    guests.All(g => g.LocalGameView?.Phase == GamePhase.VillageVote), host, guests);
                yield return Reach(host, guests, clock, v => v.Phase == GamePhase.Wolves && v.NightNumber == 2);
                var wolf = new[] { host }.Concat(guests).First(s => s.LocalGameView.Role == GameRole.Wolf);
                yield return Until(() => girl.LocalChatPermissions.CanRead(ChatChannel.Murmurs) &&
                    wolf.LocalChatPermissions.CanWrite(ChatChannel.Wolves), host, guests);
                held = Writer(PeerFor(host, girl.LocalPlayerId));
                Assert.That(held.Wait(0), Is.True);
                var heldCanary = "SuccessionHeld" + Guid.NewGuid().ToString("N");
                Assert.That(wolf.TrySendChat(ChatChannel.Wolves, heldCanary, out _), Is.True);
                yield return Until(() => Authority(host).GetMurmurs(Rules(host).State, girl.LocalPlayerId, true)
                    .Any(m => m.Text == heldCanary), host, guests);
                var departure = captain.LeaveAsync();
                while (!departure.IsCompleted) { host.Pump(); yield return null; }
                yield return Until(() => host.LocalGameView.Phase == GamePhase.CaptainSuccession, host, guests);
                yield return Until(() => !wolf.LocalChatPermissions.CanWrite(ChatChannel.Wolves), host, guests);
                Assert.That(wolf.TrySendChat(ChatChannel.Wolves, "DuringSuccession", out _), Is.False);
                held.Release(); held = null;
                yield return Until(() => girl.LocalGameView.Phase == GamePhase.CaptainSuccession, host, guests);
                yield return Settle(host, guests);
                Assert.That(girl.LocalChatPermissions.CanRead(ChatChannel.Murmurs), Is.False);
                Assert.That(HasMurmur(frames, heldCanary), Is.False);
                Assert.That(HasMurmur(frames, "DuringSuccession"), Is.False);
                clock.NowSeconds = host.LocalGameView.Deadline + .01; host.Pump();
                yield return Until(() => girl.LocalGameView.Phase == host.LocalGameView.Phase, host, guests);
                yield return Reach(host, guests, clock, v => v.Phase == GamePhase.Wolves && v.NightNumber == 3);
                yield return Until(() => girl.LocalChatPermissions.CanRead(ChatChannel.Murmurs), host, guests);
                Assert.That(girl.LocalMurmurs, Is.Empty, "Resubscription cannot replay the interrupted night");
                Assert.That(HasMurmur(frames, heldCanary), Is.False);
            }
            finally { held?.Release(); foreach (var guest in guests) guest.Dispose(); host.Dispose(); }
        }

        [UnityTest]
        public IEnumerator ResultLobbyResetAndNewGameRejectOldMurmurPages()
        {
            var host = new LobbySession(); var guests = new List<LobbySession>(); var clock = new Clock();
            host.GameClockFactory = () => clock; host.GameRandomFactory = () => new GirlAtFirstGuest();
            SemaphoreSlim held = null;
            try
            {
                yield return Open(host, guests, 6);
                yield return Start(host, guests, 2);
                var girl = guests[0]; var frames = Watch(girl);
                yield return Reach(host, guests, clock, v => v.Phase == GamePhase.Wolves);
                var wolves = guests.Where(s => s.LocalGameView.Role == GameRole.Wolf).ToArray();
                Assert.That(wolves.Length, Is.EqualTo(2), "The host must remain on the winning village side");
                yield return Until(() => girl.LocalChatPermissions.CanRead(ChatChannel.Murmurs) &&
                    wolves[0].LocalChatPermissions.CanWrite(ChatChannel.Wolves), host, guests);
                Assert.That(wolves[0].TrySendChat(ChatChannel.Wolves, "PriorAuthorized", out _), Is.True);
                yield return Until(() => girl.LocalMurmurs.Count == 1, host, guests);
                var oldPage = frames.Select(GameChatWire.ReadPage)
                    .First(p => p.Channel == ChatChannel.Murmurs && p.Murmurs.Count > 0);
                held = Writer(PeerFor(host, girl.LocalPlayerId));
                Assert.That(held.Wait(0), Is.True);
                var canary = "ResultHeld" + Guid.NewGuid().ToString("N");
                Assert.That(wolves[0].TrySendChat(ChatChannel.Wolves, canary, out _), Is.True);
                yield return Until(() => Authority(host).GetMurmurs(Rules(host).State, girl.LocalPlayerId, true)
                    .Any(m => m.Text == canary), host, guests);
                foreach (var wolf in wolves)
                {
                    var departure = wolf.LeaveAsync();
                    while (!departure.IsCompleted) { host.Pump(); yield return null; }
                }
                yield return Until(() => host.LocalGameView.Phase == GamePhase.Result, host, guests);
                Assert.That(host.TryReturnToLobby(), Is.True);
                held.Release(); held = null;
                yield return Until(() => girl.LocalGameView == null, host, guests);
                yield return Settle(host, guests);
                Assert.That(HasMurmur(frames, canary), Is.False,
                    "Result and reset must invalidate the queued TLS ChatPage");
                Assert.That(girl.LocalMurmurs, Is.Empty);
                typeof(LobbySession).GetMethod("ApplyChatPage", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(girl, new object[] { oldPage });
                Assert.That(girl.LocalMurmurs, Is.Empty, "An old context must be rejected after lobby reset");
                for (var i = 0; i < 2; i++)
                {
                    var replacement = new LobbySession(); guests.Add(replacement);
                    var joining = replacement.JoinAsync(host.HostInvitation, "Nouveau" + i, CancellationToken.None);
                    var limit = DateTime.UtcNow.AddSeconds(12);
                    while (!joining.IsCompleted && DateTime.UtcNow < limit) { host.Pump(); yield return null; }
                    Assert.That(replacement.State, Is.EqualTo(LobbyState.Joined));
                }
                Assert.That(host.TrySetComposition(new GameComposition(3, 2, 0, 0, 1,
                    CompositionMode.Custom)), Is.True);
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                yield return Until(() => girl.LocalGameView != null, host, guests);
                Assert.That(girl.LocalGameView.GameId, Is.Not.EqualTo(oldPage.GameId));
                typeof(LobbySession).GetMethod("ApplyChatPage", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(girl, new object[] { oldPage });
                Assert.That(girl.LocalMurmurs, Is.Empty, "An old GameId must be rejected in the new game");
                Assert.That(HasMurmur(frames, canary), Is.False);
            }
            finally { held?.Release(); foreach (var guest in guests) guest.Dispose(); host.Dispose(); }
        }

        [UnityTest]
        public IEnumerator TwelveTlsParticipantsSupportElevenDistinctWolfAliases()
        {
            var host = new LobbySession(); var guests = new List<LobbySession>(); var clock = new Clock();
            host.GameClockFactory = () => clock; host.GameRandomFactory = () => new GirlAtFirstGuest();
            try
            {
                yield return Open(host, guests, 12);
                yield return Start(host, guests, 11);
                var girl = guests[0]; var frames = Watch(girl);
                var wolves = new[] { host }.Concat(guests).Where(s => s.LocalGameView.Role == GameRole.Wolf).ToArray();
                Assert.That(wolves.Length, Is.EqualTo(11));
                yield return Reach(host, guests, clock, v => v.Phase == GamePhase.Wolves);
                yield return Until(() => wolves.All(w => w.LocalChatPermissions.CanWrite(ChatChannel.Wolves)) &&
                    girl.LocalChatPermissions.CanRead(ChatChannel.Murmurs), host, guests);
                var quietPeer = PeerFor(host, girl.LocalPlayerId);
                for (var i = 0; i < wolves.Length; i++)
                {
                    Assert.That(wolves[i].TrySendChat(ChatChannel.Wolves, "WolfLine" + i, out _), Is.True);
                    var expected = i + 1;
                    yield return Until(() => girl.LocalMurmurs.Count == expected, host, guests);
                }
                Assert.That(girl.LocalMurmurs.Select(m => m.Alias).Distinct().Count(), Is.EqualTo(11));
                Assert.That(girl.LocalMurmurs.All(m => m.Alias >= 1 && m.Alias <= 11), Is.True);
                Assert.That(frames.Select(GameChatWire.ReadPage).Where(p => p.Channel == ChatChannel.Murmurs)
                    .SelectMany(p => p.Murmurs).Any(m => m.Text == "WolfLine10"), Is.True);
                var beforeVote = SentFrames(quietPeer);
                Assert.That(wolves[0].TryVote(girl.LocalPlayerId, out _), Is.True);
                yield return Settle(host, guests);
                Assert.That(SentFrames(quietPeer), Is.EqualTo(beforeVote),
                    "A private wolf ballot must not emit an activity frame to the Little Girl");
            }
            finally { foreach (var guest in guests) guest.Dispose(); host.Dispose(); }
        }
    }
}
