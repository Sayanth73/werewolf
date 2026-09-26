using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using NUnit.Framework;
using UnityEngine.TestTools;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class GameFullNetworkTests
    {
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }
        sealed class FixedRandom : IGameRandom { public int NextExclusive(int upperBound) => upperBound - 1; }

        [UnityTest] public IEnumerator SixPeersFinishThroughTlsAndKeepPrivateChatPrivate() => Complete(6);
        [UnityTest] public IEnumerator TwelvePeersFinishThroughTlsAndKeepPrivateChatPrivate() => Complete(12);

        [UnityTest]
        public IEnumerator ProductionClockAndCsprngStartOnSixTlsPeers()
        {
            using (var host = new LobbySession())
            {
                var liveClock = host.GameClockFactory();
                Assert.That(liveClock, Is.TypeOf<MonotonicGameClock>());
                var before = liveClock.NowSeconds;
                yield return new UnityEngine.WaitForSecondsRealtime(.05f);
                Assert.That(liveClock.NowSeconds, Is.GreaterThan(before));
                using (var liveRandom = host.GameRandomFactory() as IDisposable)
                {
                    Assert.That(liveRandom, Is.TypeOf<CryptoGameRandom>());
                    for (var i = 0; i < 16; i++)
                        Assert.That(((IGameRandom)liveRandom).NextExclusive(6), Is.InRange(0, 5));
                }
                var opening = host.HostAsync(new HostOptions { Nickname = "Hote", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                var until = DateTime.UtcNow.AddSeconds(10);
                while (!opening.IsCompleted && DateTime.UtcNow < until) yield return null;
                Assert.That(host.State, Is.EqualTo(LobbyState.Joined));
                var guests = new List<LobbySession>();
                try
                {
                    for (var i = 0; i < 5; i++)
                    {
                        var guest = new LobbySession(); guests.Add(guest);
                        var joining = guest.JoinAsync(host.HostInvitation, "Joueur" + i, CancellationToken.None);
                        until = DateTime.UtcNow.AddSeconds(10);
                        while (!joining.IsCompleted && DateTime.UtcNow < until) { host.Pump(); yield return null; }
                        Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                    }
                    Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                    until = DateTime.UtcNow.AddSeconds(10);
                    while (guests.Any(g => g.LocalGameView == null) && DateTime.UtcNow < until)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(guests.Count(g => g.LocalGameView.Role == GameRole.Wolf) +
                        (host.LocalGameView.Role == GameRole.Wolf ? 1 : 0), Is.EqualTo(2));
                }
                finally { foreach (var guest in guests) guest.Dispose(); }
            }
        }

        [UnityTest]
        public IEnumerator SixTlsPeersReachWolvesVerdictAfterRepeatedTotalVillageAbstention()
        {
            var clock = new Clock();
            var host = new LobbySession { GameClockFactory = () => clock,
                GameRandomFactory = () => new FixedRandom() };
            var guests = new List<LobbySession>();
            try
            {
                var opening = host.HostAsync(new HostOptions { Nickname = "Hote", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                var until = DateTime.UtcNow.AddSeconds(10);
                while (!opening.IsCompleted && DateTime.UtcNow < until) yield return null;
                Assert.That(host.State, Is.EqualTo(LobbyState.Joined));
                for (var i = 1; i < 6; i++)
                {
                    var peer = new LobbySession(); guests.Add(peer);
                    var joining = peer.JoinAsync(host.HostInvitation, "Joueur" + i, CancellationToken.None);
                    until = DateTime.UtcNow.AddSeconds(10);
                    while (!joining.IsCompleted && DateTime.UtcNow < until) { host.Pump(); yield return null; }
                    Assert.That(peer.State, Is.EqualTo(LobbyState.Joined));
                }
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                var all = new[] { host }.Concat(guests).ToArray();
                until = DateTime.UtcNow.AddSeconds(10);
                while (all.Any(s => s.LocalGameView == null) && DateTime.UtcNow < until)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                Assert.That(all.All(s => s.LocalGameView != null), Is.True);
                var publicAbstentions = 0;
                var parityObserved = false;
                for (var step = 0; step < 100 && host.LocalGameView.Phase != GamePhase.Result; step++)
                {
                    var current = host.LocalGameView;
                    if (current.Phase == GamePhase.Wolves)
                    {
                        var target = all.First(s => s.LocalGameView.Role == GameRole.Villager &&
                            current.Seats.Any(p => p.PlayerId == s.LocalPlayerId && p.Alive)).LocalPlayerId;
                        foreach (var wolf in all.Where(s => s.LocalGameView.Role == GameRole.Wolf &&
                            s.LocalGameView.CanVote))
                        {
                            Assert.That(wolf.TryVote(target, out _), Is.True);
                            for (var settle = 0; settle < 3; settle++)
                            { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                        }
                    }
                    if (current.Phase == GamePhase.VillageVote)
                    {
                        Assert.That(current.Ballots, Is.Empty, "every living player abstained publicly");
                        publicAbstentions++;
                        var aliveWolves = all.Count(s => s.LocalGameView.Role == GameRole.Wolf &&
                            current.Seats.Any(p => p.PlayerId == s.LocalPlayerId && p.Alive));
                        var aliveVillagers = current.Seats.Count(p => p.Alive) - aliveWolves;
                        if (aliveWolves == aliveVillagers)
                        { parityObserved = true; Assert.That(current.Outcome, Is.EqualTo(GameOutcome.None)); }
                    }
                    clock.NowSeconds = host.LocalGameView.Deadline + .01;
                    host.Pump();
                    until = DateTime.UtcNow.AddSeconds(10);
                    while (all.Any(s => s.LocalGameView?.TurnId != host.LocalGameView.TurnId ||
                        s.LocalGameView?.Phase != host.LocalGameView.Phase) && DateTime.UtcNow < until)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(all.All(s => s.LocalGameView?.TurnId == host.LocalGameView.TurnId &&
                        s.LocalGameView?.Phase == host.LocalGameView.Phase), Is.True);
                }
                Assert.That(parityObserved, Is.True, "equal living camps continued normally");
                Assert.That(publicAbstentions, Is.GreaterThanOrEqualTo(3));
                Assert.That(all.All(s => s.LocalGameView.Phase == GamePhase.Result &&
                    s.LocalGameView.Outcome == GameOutcome.Wolves), Is.True);
            }
            finally { foreach (var guest in guests) guest.Dispose(); host.Dispose(); }
        }

        static IEnumerator Complete(int count)
        {
            var clock = new Clock();
            var host = new LobbySession { GameClockFactory = () => clock,
                GameRandomFactory = () => new FixedRandom() };
            var guests = new List<LobbySession>();
            var received = new Dictionary<Guid, List<(FrameType type, byte[] payload)>>();
            try
            {
                var opening = host.HostAsync(new HostOptions { Nickname = "Hote",
                    BindPort = 0, AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                var until = DateTime.UtcNow.AddSeconds(10);
                while (!opening.IsCompleted && DateTime.UtcNow < until) yield return null;
                Assert.That(opening.IsCompletedSuccessfully, Is.True, "TLS host opened");
                for (var i = 1; i < count; i++)
                {
                    var guest = new LobbySession(); guests.Add(guest);
                    var joining = guest.JoinAsync(host.HostInvitation, "Joueur" + i, CancellationToken.None);
                    until = DateTime.UtcNow.AddSeconds(10);
                    while (!joining.IsCompleted && DateTime.UtcNow < until)
                    { host.Pump(); yield return null; }
                    Assert.That(guest.State, Is.EqualTo(LobbyState.Joined), "TLS admission " + i);
                    var frames = new List<(FrameType, byte[])>();
                    received[guest.LocalPlayerId] = frames;
                    var upstream = (TlsPeer)typeof(LobbySession).GetField("upstream",
                        BindingFlags.Instance | BindingFlags.NonPublic).GetValue(guest);
                    upstream.ReceivedPayload = (type, payload) =>
                    { lock (frames) frames.Add((type, payload)); };
                }
                var all = new[] { host }.Concat(guests).ToArray();
                Assert.That(host.PublicSnapshot.Players.Count, Is.EqualTo(count));
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                until = DateTime.UtcNow.AddSeconds(10);
                while (all.Any(s => s.LocalGameView == null) && DateTime.UtcNow < until)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                Assert.That(all.All(s => s.LocalGameView != null), Is.True);
                var gameId = host.LocalGameView.GameId;
                Assert.That(all.Select(s => s.LocalGameView.GameId).Distinct().Single(), Is.EqualTo(gameId));
                Assert.That(all.Count(s => s.LocalGameView.Role == GameRole.Wolf), Is.EqualTo(count <= 8 ? 2 : 3));

                var sender = all.First(s => s.LocalGameView.Role == GameRole.Wolf);
                var otherWolf = guests.First(s => s != sender && s.LocalGameView.Role == GameRole.Wolf);
                var villager = guests.First(s => s.LocalGameView.Role == GameRole.Villager);
                var canary = "MeutePrivee" + Guid.NewGuid().ToString("N");
                var laterCanary = "MeuteApresMort" + Guid.NewGuid().ToString("N");
                var deadWolf = false;
                for (var cycle = 0; cycle < 80; cycle++)
                {
                    var view = host.LocalGameView;
                    Assert.That(view.GameId, Is.EqualTo(gameId));
                    if (view.Phase == GamePhase.Result) break;
                    if (view.Phase == GamePhase.Wolves && !deadWolf)
                    {
                        until = DateTime.UtcNow.AddSeconds(10);
                        while (!sender.LocalChatPermissions.CanWrite(ChatChannel.Wolves) && DateTime.UtcNow < until)
                        { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                        Assert.That(sender.LocalChatPermissions.CanWrite(ChatChannel.Wolves), Is.True,
                            "The projected chat grant must arrive before a wolf sends");
                        Assert.That(sender.TrySendChat(ChatChannel.Wolves, canary, out _), Is.True);
                        until = DateTime.UtcNow.AddSeconds(10);
                        while (!otherWolf.LocalChatEntries.Any(e => e.Text == canary) && DateTime.UtcNow < until)
                        { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                        Assert.That(otherWolf.LocalChatEntries.Any(e => e.Text == canary), Is.True);
                        Assert.That(villager.LocalChatEntries.Any(e => e.Text == canary), Is.False);
                    }
                    if (view.Phase == GamePhase.Wolves && deadWolf && sender.LocalGameView.Role == GameRole.Wolf)
                    {
                        Assert.That(otherWolf.LocalGameView.CanSeeGaze, Is.False);
                        until = DateTime.UtcNow.AddSeconds(10);
                        while (!sender.LocalChatPermissions.CanWrite(ChatChannel.Wolves) && DateTime.UtcNow < until)
                        { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                        Assert.That(sender.LocalChatPermissions.CanWrite(ChatChannel.Wolves), Is.True);
                        Assert.That(sender.TrySendChat(ChatChannel.Wolves, laterCanary, out _), Is.True);
                        for (var settle = 0; settle < 5; settle++)
                        { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                        Assert.That(otherWolf.LocalChatEntries.Any(e => e.Text == laterCanary), Is.False);
                    }
                    if (view.Phase == GamePhase.CaptainElection || view.Phase == GamePhase.VillageVote)
                    {
                        var target = view.Phase == GamePhase.CaptainElection
                            ? all.First(s => s.LocalGameView.Role == GameRole.Villager &&
                                s.LocalGameView.Seats.Any(p => p.PlayerId == s.LocalPlayerId && p.Alive)).LocalPlayerId
                            : !deadWolf ? otherWolf.LocalPlayerId :
                                all.First(s => s.LocalGameView.Role == GameRole.Wolf &&
                                    s.LocalGameView.Seats.Any(p => p.PlayerId == s.LocalPlayerId && p.Alive)).LocalPlayerId;
                        foreach (var actor in all.Where(s => s.LocalGameView.Seats.Any(p =>
                            p.PlayerId == s.LocalPlayerId && p.Alive)))
                        {
                            until = DateTime.UtcNow.AddSeconds(10);
                            while (actor.LocalGameView.Phase != view.Phase && DateTime.UtcNow < until)
                            { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                            Assert.That(actor.TryVote(target, out _), Is.True, "ballot via session");
                            for (var settle = 0; settle < 3; settle++)
                            { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                        }
                    }
                    clock.NowSeconds = view.Deadline + 0.01;
                    host.Pump();
                    until = DateTime.UtcNow.AddSeconds(10);
                    while (all.Any(s => s.LocalGameView?.Phase != host.LocalGameView.Phase ||
                        s.LocalGameView?.TurnId != host.LocalGameView.TurnId) && DateTime.UtcNow < until)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(all.All(s => s.LocalGameView?.Phase == host.LocalGameView.Phase &&
                        s.LocalGameView?.TurnId == host.LocalGameView.TurnId), Is.True,
                        "one public turn over every TLS peer");
                    Assert.That(all.Select(s => s.LocalGameView.TurnId).Distinct().Count(), Is.EqualTo(1));
                    if (!deadWolf && !otherWolf.LocalGameView.Seats.Single(p => p.PlayerId == otherWolf.LocalPlayerId).Alive)
                        deadWolf = true;
                }
                Assert.That(host.LocalGameView.Phase, Is.EqualTo(GamePhase.Result), "bounded full cycle");
                Assert.That(host.LocalGameView.Outcome, Is.EqualTo(GameOutcome.Village));
                Assert.That(all.All(s => s.LocalGameView.Outcome == GameOutcome.Village), Is.True);
                Assert.That(all.All(s => s.LocalGameView.WinnerIds.SequenceEqual(host.LocalGameView.WinnerIds)), Is.True);
                var secret = Encoding.UTF8.GetBytes(canary);
                Assert.That(ContainsFrame(received[otherWolf.LocalPlayerId], FrameType.ChatPage, secret), Is.True,
                    "authorized wolf received private bytes");
                Assert.That(ContainsFrame(received[villager.LocalPlayerId], FrameType.ChatPage, secret), Is.False,
                    "villager received no private bytes");
                Assert.That(deadWolf, Is.True, "a TLS client became the dead audience by normal village vote");
                Assert.That(ContainsFrame(received[otherWolf.LocalPlayerId], FrameType.ChatPage,
                    Encoding.UTF8.GetBytes(laterCanary)), Is.False, "dead audience received no later wolf chat bytes");
                Assert.That(host.TryReturnToLobby(), Is.True);
                until = DateTime.UtcNow.AddSeconds(10);
                while (guests.Any(s => s.LocalGameView != null) && DateTime.UtcNow < until)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                Assert.That(guests.All(s => s.LocalGameView == null), Is.True);
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                Assert.That(host.LocalGameView.GameId, Is.Not.EqualTo(gameId));
            }
            finally { foreach (var guest in guests) guest.Dispose(); host.Dispose(); }
        }

        static bool ContainsFrame(List<(FrameType type, byte[] payload)> frames, FrameType type, byte[] needle)
        {
            lock (frames) return frames.Any(frame => frame.type == type && frame.payload.Length >= needle.Length &&
                Enumerable.Range(0, frame.payload.Length - needle.Length + 1).Any(offset =>
                    frame.payload.Skip(offset).Take(needle.Length).SequenceEqual(needle)));
        }
    }
}
