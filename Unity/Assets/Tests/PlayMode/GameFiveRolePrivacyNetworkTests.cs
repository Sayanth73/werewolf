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
    // Plugin: reference-plugin/04-visibilite-chats-et-interactions.md §§2–6;
    // 02-roles-village-et-liens.md §§Voyante, Sorcière, Petite Fille.
    // Unity decision: 04-PERMISSION-MATRIX D-02–D-04 and 04-CONTEXT D-06.
    public sealed class GameFiveRolePrivacyNetworkTests
    {
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }
        sealed class KeepOrder : IGameRandom { public int NextExclusive(int count) => count - 1; }
        sealed class Frames
        {
            public readonly ConcurrentQueue<byte[]> Views = new ConcurrentQueue<byte[]>();
            public readonly ConcurrentQueue<byte[]> Pages = new ConcurrentQueue<byte[]>();
            public readonly ConcurrentQueue<byte[]> Acks = new ConcurrentQueue<byte[]>();
            public readonly ConcurrentQueue<byte[]> Gazes = new ConcurrentQueue<byte[]>();
            public int Count => Views.Count + Pages.Count + Acks.Count + Gazes.Count;
        }
        static void Pump(LobbySession host, IEnumerable<LobbySession> guests)
        { host.Pump(); foreach (var guest in guests) guest.Pump(); }
        static IEnumerator Until(Func<bool> ready, LobbySession host, List<LobbySession> guests)
        {
            var deadline = DateTime.UtcNow.AddSeconds(12);
            while (!ready() && DateTime.UtcNow < deadline) { Pump(host, guests); yield return null; }
            Assert.That(ready(), Is.True, "TLS recipients did not converge");
        }
        static IEnumerator Settle(LobbySession host, List<LobbySession> guests, int frames = 8)
        { for (var i = 0; i < frames; i++) { Pump(host, guests); yield return null; } }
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
                var deadline = DateTime.UtcNow.AddSeconds(12);
                while (!joining.IsCompleted && DateTime.UtcNow < deadline) { host.Pump(); yield return null; }
                Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
            }
        }
        static Frames Watch(LobbySession guest)
        {
            var captured = new Frames();
            var peer = (TlsPeer)typeof(LobbySession).GetField("upstream",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(guest);
            peer.ReceivedPayload = (type, payload) =>
            {
                var copy = (byte[])payload.Clone();
                if (type == FrameType.GameView) captured.Views.Enqueue(copy);
                else if (type == FrameType.ChatPage) captured.Pages.Enqueue(copy);
                else if (type == FrameType.GameResult) captured.Acks.Enqueue(copy);
                else if (type == FrameType.GazeView) captured.Gazes.Enqueue(copy);
            };
            return captured;
        }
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
        static int Sent(TlsPeer peer) => (int)typeof(TlsPeer)
            .GetField("sendSequence", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(peer);
        static int Pending(TlsPeer peer) => (int)typeof(TlsPeer)
            .GetField("pendingWrites", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(peer);
        static GameView LastView(Frames frames) => GameWire.ReadView(frames.Views.Last());
        static void PrivateFieldsAbsent(GameView view)
        {
            Assert.That(view.SeerLastResult, Is.Null);
            Assert.That(view.Witch, Is.Null);
            Assert.That(view.WolfResult, Is.Null);
            Assert.That(view.WolfPartners, Is.Empty);
            Assert.That(view.Ballots, Is.Empty);
            Assert.That(view.OwnVote, Is.Null);
        }
        static IEnumerator Reach(LobbySession host, List<LobbySession> guests, Clock clock,
            Func<GameView, bool> ready)
        {
            for (var i = 0; i < 16 && !ready(host.LocalGameView); i++)
            {
                Assert.That(host.LocalGameView.Phase, Is.Not.EqualTo(GamePhase.Result));
                clock.NowSeconds = Math.Max(clock.NowSeconds + .01, host.LocalGameView.Deadline + .01);
                host.Pump();
                yield return Until(() => guests.All(g => g.LocalGameView?.TurnId == host.LocalGameView.TurnId &&
                    g.LocalGameView?.Phase == host.LocalGameView.Phase), host, guests);
            }
            Assert.That(ready(host.LocalGameView), Is.True);
        }

        [UnityTest]
        public IEnumerator SevenTlsRecipientsKeepFiveRoleSecretsAndPrivateWritesOffExcludedWires()
        {
            var host = new LobbySession(); var guests = new List<LobbySession>(); var clock = new Clock();
            host.GameClockFactory = () => clock; host.GameRandomFactory = () => new KeepOrder();
            try
            {
                yield return Open(host, guests, 7);
                var captures = guests.ToDictionary(g => g, Watch);
                Assert.That(host.TrySetComposition(new GameComposition(2, 2, 1, 1, 1,
                    CompositionMode.Custom)), Is.True);
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                yield return Until(() => guests.All(g => g.LocalGameView != null), host, guests);
                var all = new[] { host }.Concat(guests).ToArray();
                Assert.That(all.Count(s => s.LocalGameView.Role == GameRole.Wolf), Is.EqualTo(2));
                var wolf = guests.First(g => g.LocalGameView.Role == GameRole.Wolf);
                var otherWolf = guests.Last(g => g.LocalGameView.Role == GameRole.Wolf);
                var seer = guests.Single(g => g.LocalGameView.Role == GameRole.Seer);
                var witch = guests.Single(g => g.LocalGameView.Role == GameRole.Witch);
                var girl = guests.Single(g => g.LocalGameView.Role == GameRole.LittleGirl);
                var doomed = guests.Single(g => g.LocalGameView.Role == GameRole.Villager);
                Assert.That(host.LocalGameView.Role, Is.EqualTo(GameRole.Villager));
                foreach (var session in all)
                {
                    var view = session.LocalGameView;
                    Assert.That(view.Role, Is.EqualTo(session == host ? GameRole.Villager :
                        LastView(captures[session]).Role));
                    Assert.That(view.Seats.All(s => !s.RevealedRole.HasValue), Is.True);
                    if (view.Role != GameRole.Wolf) Assert.That(view.WolfPartners, Is.Empty);
                    if (session != host)
                        Assert.That(GameWire.WriteView(LastView(captures[session]))
                            .SequenceEqual(GameWire.WriteView(view)), Is.True);
                }
                yield return Reach(host, guests, clock, v => v.Phase == GamePhase.Seer);
                Assert.That(seer.LocalGameView.CanConsult, Is.True);
                Assert.That(seer.LocalGameView.VisiblePlayerIds, Does.Contain(wolf.LocalPlayerId));
                Assert.That(all.Where(s => s != seer).All(s => s.LocalGameView.IsAsleep &&
                    s.LocalGameView.VisiblePlayerIds.Count == 0), Is.True);
                Assert.That(seer.TryConsultRole(wolf.LocalPlayerId, out _), Is.True);
                yield return Until(() => seer.LocalGameView.SeerLastResult != null, host, guests);
                Assert.That(seer.LocalGameView.SeerLastResult.Role, Is.EqualTo(GameRole.Wolf));
                Assert.That(seer.LocalGameView.SeerLastResult.NightNumber, Is.EqualTo(1));
                yield return Until(() => guests.All(g => g.LocalGameView.Phase == host.LocalGameView.Phase), host, guests);
                foreach (var observer in all.Where(s => s != seer))
                    Assert.That(observer.LocalGameView.SeerLastResult, Is.Null);
                foreach (var observer in guests.Where(s => s != seer))
                    Assert.That(captures[observer].Views.Select(GameWire.ReadView)
                        .All(v => v.SeerLastResult == null), Is.True);
                yield return Reach(host, guests, clock, v => v.Phase == GamePhase.Wolves);
                yield return Until(() => girl.LocalChatPermissions.CanRead(ChatChannel.Murmurs) &&
                    wolf.LocalChatPermissions.CanWrite(ChatChannel.Wolves), host, guests);
                Assert.That(girl.LocalGameView.IsAsleep, Is.True);
                Assert.That(girl.LocalGameView.VisiblePlayerIds, Is.Empty);
                Assert.That(girl.LocalGameView.CanVote, Is.False);
                Assert.That(girl.LocalGameView.Ballots, Is.Empty);
                Assert.That(wolf.LocalGameView.WolfPartners.Select(p => p.PlayerId),
                    Does.Contain(otherWolf.LocalPlayerId));
                var message = "FiveRole" + Guid.NewGuid().ToString("N");
                Assert.That(wolf.TrySendChat(ChatChannel.Wolves, message, out _), Is.True);
                yield return Until(() => girl.LocalMurmurs.Any(m => m.Text == message), host, guests);
                Assert.That(captures[girl].Pages.Select(GameChatWire.ReadPage)
                    .Where(p => p.Channel == ChatChannel.Murmurs).SelectMany(p => p.Murmurs)
                    .Any(m => m.Text == message && m.Alias >= 1), Is.True);
                Assert.That(host.LocalMurmurs, Is.Empty);
                Assert.That(doomed.LocalMurmurs, Is.Empty);
                var quietPeers = new[] { girl, seer, witch, doomed };
                yield return Settle(host, guests);
                var counts = quietPeers.ToDictionary(s => s, s => Sent(PeerFor(host, s.LocalPlayerId)));
                var bytes = quietPeers.ToDictionary(s => s, s => GameWire.WriteView(s.LocalGameView));
                Assert.That(wolf.TryVote(doomed.LocalPlayerId, out _), Is.True);
                yield return Until(() => wolf.LocalGameView.OwnVote == doomed.LocalPlayerId, host, guests);
                yield return Settle(host, guests);
                foreach (var observer in quietPeers)
                {
                    Assert.That(Sent(PeerFor(host, observer.LocalPlayerId)), Is.EqualTo(counts[observer]));
                    Assert.That(GameWire.WriteView(observer.LocalGameView)
                        .SequenceEqual(bytes[observer]), Is.True);
                    Assert.That(observer.LocalGameView.Ballots, Is.Empty);
                    Assert.That(observer.LocalGameView.OwnVote, Is.Null);
                }
                Assert.That(otherWolf.TryVote(doomed.LocalPlayerId, out _), Is.True);
                yield return Reach(host, guests, clock, v => v.Phase == GamePhase.Witch);
                yield return Until(() => witch.LocalGameView.Witch?.CanAct == true, host, guests);
                Assert.That(witch.LocalGameView.Witch.WolfVictimId, Is.EqualTo(doomed.LocalPlayerId));
                Assert.That(witch.LocalGameView.Witch.LifeAvailable, Is.True);
                Assert.That(witch.LocalGameView.Witch.DeathAvailable, Is.True);
                foreach (var observer in all.Where(s => s != witch))
                    Assert.That(observer.LocalGameView.Witch, Is.Null);
                Assert.That(witch.TryUseWitch(GameCommandKind.PassWitch, null, out _), Is.True);
                yield return Reach(host, guests, clock, v => v.Phase == GamePhase.PreDay);
                Assert.That(all.All(s => s.LocalGameView.Seats.Single(p => p.PlayerId == doomed.LocalPlayerId)
                    .RevealedRole == GameRole.Villager), Is.True);
                Assert.That(doomed.LocalGameView.SeerLastResult, Is.Null);
                Assert.That(doomed.LocalGameView.Witch, Is.Null);
                Assert.That(doomed.LocalGameView.CanVote, Is.False);
                Assert.That(seer.LocalGameView.SeerLastResult.Role, Is.EqualTo(GameRole.Wolf),
                    "Previously delivered personal knowledge persists after the night");
                Assert.That(host.LocalGameView.SeerLastResult, Is.Null,
                    "The local host must consume its own projection");
            }
            finally { foreach (var guest in guests) guest.Dispose(); host.Dispose(); }
        }

        [UnityTest]
        public IEnumerator HeldRejectedAckCannotCrossResultLobbyResetOrNewGame()
        {
            var host = new LobbySession(); var guests = new List<LobbySession>(); var clock = new Clock();
            host.GameClockFactory = () => clock; host.GameRandomFactory = () => new KeepOrder();
            SemaphoreSlim held = null;
            try
            {
                yield return Open(host, guests, 6);
                Assert.That(host.TrySetComposition(new GameComposition(4, 2, 0, 0, 0,
                    CompositionMode.Custom)), Is.True);
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                yield return Until(() => guests.All(g => g.LocalGameView != null), host, guests);
                var survivor = guests.First(g => g.LocalGameView.Role == GameRole.Villager);
                var captured = Watch(survivor);
                var oldGame = survivor.LocalGameView.GameId;
                var survivorPeer = PeerFor(host, survivor.LocalPlayerId);
                held = Writer(survivorPeer);
                Assert.That(held.Wait(0), Is.True);
                var forgedId = Guid.NewGuid();
                Assert.That(survivor.TryGameCommand(new GameCommand(host.SessionId, oldGame,
                    survivor.LocalGameView.TurnId, forgedId, 500, GameCommandKind.ConsultRole,
                    host.LocalPlayerId)), Is.True);
                yield return Until(() => Pending(survivorPeer) > 0, host, guests);
                foreach (var wolf in guests.Where(g => g.LocalGameView.Role == GameRole.Wolf))
                {
                    var leaving = wolf.LeaveAsync();
                    while (!leaving.IsCompleted) { host.Pump(); yield return null; }
                }
                yield return Until(() => host.LocalGameView.Phase == GamePhase.Result, host, guests);
                Assert.That(host.TryReturnToLobby(), Is.True);
                held.Release(); held = null;
                yield return Until(() => survivor.LocalGameView == null, host, guests);
                yield return Settle(host, guests);
                Assert.That(captured.Acks.Select(GameWire.ReadResult)
                    .All(r => r.CommandId != forgedId), Is.True,
                    "A queued old-game ACK must be discarded before allocating TLS bytes");
                Assert.That(survivor.LastGameResult, Is.Null);
                for (var i = 0; i < 2; i++)
                {
                    var replacement = new LobbySession(); guests.Add(replacement);
                    var joining = replacement.JoinAsync(host.HostInvitation, "Replacement" + i,
                        CancellationToken.None);
                    while (!joining.IsCompleted) { host.Pump(); yield return null; }
                    Assert.That(replacement.State, Is.EqualTo(LobbyState.Joined));
                }
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                yield return Until(() => survivor.LocalGameView != null, host, guests);
                Assert.That(survivor.LocalGameView.GameId, Is.Not.EqualTo(oldGame));
                Assert.That(survivor.LastGameResult?.CommandId, Is.Not.EqualTo(forgedId));
                var late = survivorPeer.SendAsync(FrameType.GameResult,
                    GameWire.WriteResult(new CommandResult(forgedId, GameCommandStatus.Rejected, 0)),
                    CancellationToken.None);
                while (!late.IsCompleted) yield return null;
                if (late.IsFaulted) throw late.Exception;
                yield return Settle(host, guests);
                Assert.That(survivor.LastGameResult?.CommandId, Is.Not.EqualTo(forgedId),
                    "A late ACK with an old CommandId cannot enter the rematch view");
                host.Dispose();
                var lostHost = DateTime.UtcNow.AddSeconds(12);
                while (survivor.State != LobbyState.Failed && DateTime.UtcNow < lostHost)
                { survivor.Pump(); yield return null; }
                Assert.That(survivor.State, Is.EqualTo(LobbyState.Failed));
                Assert.That(survivor.TryGameCommand(new GameCommand(survivor.SessionId,
                    survivor.LocalGameView?.GameId ?? Guid.Empty, 0, Guid.NewGuid(), 501,
                    GameCommandKind.ToggleVote, host.LocalPlayerId)), Is.False);
                Assert.That(survivor.TrySendChat(ChatChannel.Common, "Closed", out _), Is.False);
            }
            finally { held?.Release(); foreach (var guest in guests) guest.Dispose(); host.Dispose(); }
        }


    }
}
