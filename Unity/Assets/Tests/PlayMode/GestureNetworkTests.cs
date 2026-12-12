using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Werewolf.Game;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class GestureNetworkTests
    {
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }
        static IEnumerator Join(LobbySession host, LobbySession guest, string name)
        {
            var joining = guest.JoinAsync(host.HostInvitation, name, CancellationToken.None);
            var until = Time.realtimeSinceStartup + 10f;
            while (!joining.IsCompleted && Time.realtimeSinceStartup < until)
            { host.Pump(); yield return null; }
            Assert.That(joining.IsCompleted, Is.True);
            if (joining.IsFaulted) throw joining.Exception;
            Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
        }

        [UnityTest]
        public IEnumerator TlsRelayAndServerRejectReplayAndCooldown()
        {
            using (var host = new LobbySession())
            using (var sender = new LobbySession())
            using (var observer = new LobbySession())
            {
                var opening = host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                while (!opening.IsCompleted) yield return null;
                if (opening.IsFaulted) throw opening.Exception;
                yield return Join(host, sender, "Sender");
                yield return Join(host, observer, "Observer");
                var hostCount = 0; var observed = 0; var local = 0;
                host.GestureReceived += sample => { if (sample.PlayerId == sender.LocalPlayerId) hostCount++; };
                observer.GestureReceived += sample =>
                { if (sample.PlayerId == sender.LocalPlayerId) observed++; };
                sender.GestureReceived += sample =>
                { if (sample.PlayerId == sender.LocalPlayerId) local++; };
                Assert.That(sender.TrySendGesture(GestureKind.Point, 30f, 10f), Is.True);
                Assert.That(local, Is.EqualTo(1), "client may animate an admitted gesture optimistically");
                var deadline = Time.realtimeSinceStartup + 5f;
                while ((hostCount == 0 || observed == 0) && Time.realtimeSinceStartup < deadline)
                { host.Pump(); sender.Pump(); observer.Pump(); yield return null; }
                Assert.That(hostCount, Is.EqualTo(1));
                Assert.That(observed, Is.EqualTo(1));
                Assert.That(sender.TrySendGesture(GestureKind.Nod, 0, 0), Is.False,
                    "local admission enforces the cooldown");
                var peer = (TlsPeer)typeof(LobbySession).GetField("upstream",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(sender);
                var replay = peer.SendAsync(FrameType.GestureIntent,
                    GestureWire.WriteIntent(GestureKind.Shake, 1, 0, 0, 0), CancellationToken.None);
                while (!replay.IsCompleted) yield return null;
                if (replay.IsFaulted) throw replay.Exception;
                var tooSoon = peer.SendAsync(FrameType.GestureIntent,
                    GestureWire.WriteIntent(GestureKind.Shake, 2, 0, 0, 0), CancellationToken.None);
                while (!tooSoon.IsCompleted) yield return null;
                if (tooSoon.IsFaulted) throw tooSoon.Exception;
                for (var i = 0; i < 12; i++) { host.Pump(); observer.Pump(); yield return null; }
                Assert.That(hostCount, Is.EqualTo(1));
                Assert.That(observed, Is.EqualTo(1));
                yield return new WaitForSecondsRealtime(1.55f);
                var allowed = peer.SendAsync(FrameType.GestureIntent,
                    GestureWire.WriteIntent(GestureKind.Nod, 3, 0, 0, 0), CancellationToken.None);
                while (!allowed.IsCompleted) yield return null;
                if (allowed.IsFaulted) throw allowed.Exception;
                deadline = Time.realtimeSinceStartup + 5f;
                while ((hostCount < 2 || observed < 2) && Time.realtimeSinceStartup < deadline)
                { host.Pump(); observer.Pump(); yield return null; }
                Assert.That(hostCount, Is.EqualTo(2));
                Assert.That(observed, Is.EqualTo(2));
            }
        }

        [UnityTest]
        public IEnumerator SleepingPlayerCannotSendOrSeeGesture()
        {
            using (var host = new LobbySession())
            {
                var guests = new List<LobbySession>();
                try
                {
                    var opening = host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                        AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                    while (!opening.IsCompleted) yield return null;
                    if (opening.IsFaulted) throw opening.Exception;
                    for (var i = 0; i < 5; i++)
                    { var guest = new LobbySession(); guests.Add(guest);
                      yield return Join(host, guest, "Guest" + i); }
                    var clock = new Clock();
                    var rules = (GameRules)typeof(LobbySession).GetField("gameRules",
                        BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host);
                    typeof(GameRules).GetField("clock", BindingFlags.Instance | BindingFlags.NonPublic)
                        .SetValue(rules, clock);
                    Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                    var deadline = Time.realtimeSinceStartup + 5f;
                    while (guests.Any(g => g.LocalGameView == null) && Time.realtimeSinceStartup < deadline)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(guests.All(g => g.LocalGameView != null), Is.True);
                    clock.NowSeconds = 113;
                    deadline = Time.realtimeSinceStartup + 5f;
                    while ((host.LocalGameView?.Phase != GamePhase.Wolves ||
                            guests.Any(g => g.LocalGameView?.Phase != GamePhase.Wolves)) &&
                           Time.realtimeSinceStartup < deadline)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(host.LocalGameView.Phase, Is.EqualTo(GamePhase.Wolves));
                    var sleeper = guests.First(g => g.LocalGameView.IsAsleep);
                    Assert.That(sleeper.LocalGameView.VisiblePlayerIds, Is.Empty);
                    Assert.That(sleeper.TrySendGesture(GestureKind.Point, 0, 0), Is.False);
                    var actor = new[] { host }.Concat(guests)
                        .First(g => g.LocalGameView.CanSendGaze);
                    Assert.That(actor, Is.Not.Null);
                    var seen = 0; var forged = 0;
                    sleeper.GestureReceived += _ => seen++;
                    actor.GestureReceived += sample =>
                    { if (sample.PlayerId == sleeper.LocalPlayerId) forged++; };
                    var ballotsBefore = actor.LocalGameView.Ballots.Count;
                    Assert.That(actor.TrySendGesture(GestureKind.Nod, 0, 0), Is.True);
                    for (var i = 0; i < 20; i++)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(seen, Is.Zero, "masked sleeper must receive no actor cue");
                    Assert.That(actor.LocalGameView.Ballots.Count, Is.EqualTo(ballotsBefore),
                        "gesture transport cannot cast a wolf vote");
                    var peer = (TlsPeer)typeof(LobbySession).GetField("upstream",
                        BindingFlags.Instance | BindingFlags.NonPublic).GetValue(sleeper);
                    var blocked = peer.SendAsync(FrameType.GestureIntent,
                        GestureWire.WriteIntent(GestureKind.Point, 1, 0, 0,
                            sleeper.LocalGameView.PermissionEpoch), CancellationToken.None);
                    while (!blocked.IsCompleted) yield return null;
                    if (blocked.IsFaulted) throw blocked.Exception;
                    var staleEpoch = sleeper.LocalGameView.PermissionEpoch - 1;
                    if (staleEpoch >= 0)
                    {
                        var stale = peer.SendAsync(FrameType.GestureIntent,
                            GestureWire.WriteIntent(GestureKind.Shake, 2, 0, 0, staleEpoch),
                            CancellationToken.None);
                        while (!stale.IsCompleted) yield return null;
                        if (stale.IsFaulted) throw stale.Exception;
                    }
                    for (var i = 0; i < 20; i++)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(forged, Is.Zero, "raw sleeper and stale-epoch packets stay private");
                }
                finally { foreach (var guest in guests) guest.Dispose(); }
            }
        }
    }
}
