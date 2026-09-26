using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Werewolf.Multiplayer;
using Werewolf.Phase01;

namespace Werewolf.Game.Tests
{
    public sealed class GameSeerNetworkTests
    {
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }
        // Assign the final role card to the host without mutating a running GameState.
        sealed class Random : IGameRandom
        { public int NextExclusive(int upperBound) => upperBound == 6 ? 0 : upperBound - 1; }
        sealed class GuestSeerRandom : IGameRandom
        { public int NextExclusive(int upperBound) => upperBound == 6 ? 1 : upperBound - 1; }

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
        static int PendingWrites(TlsPeer peer) => (int)typeof(TlsPeer)
            .GetField("pendingWrites", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(peer);

        [UnityTest]
        public IEnumerator HostSeerAimsAndClicksThroughInputSystemToPrivateTlsResult()
        {
            yield return SceneManager.LoadSceneAsync("Campfire"); yield return null;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<MultiplayerBootstrap>();
            bootstrap.StartMultiplayer(); yield return null;
            var host = bootstrap.Session;
            var opening = host.HostAsync(new HostOptions { Nickname = "Voyante QA", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            var guests = new List<LobbySession>();
            Mouse mouse = null, nativeMouse = null;
            var originalUpdateMode = InputSystem.settings.updateMode;
            try
            {
                InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
                for (var i = 0; i < 5; i++)
                {
                    var guest = new LobbySession(); guests.Add(guest);
                    var joining = guest.JoinAsync(host.HostInvitation, "Invite" + i, CancellationToken.None);
                    var until = DateTime.UtcNow.AddSeconds(10);
                    while (!joining.IsCompleted && DateTime.UtcNow < until)
                    { host.Pump(); yield return null; }
                    Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                }
                Assert.That(host.TrySetComposition(new GameComposition(3, 2, 1, 0, 0,
                    CompositionMode.Custom)), Is.True);
                var rules = (GameRules)typeof(LobbySession).GetField("gameRules",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host);
                var clock = new Clock();
                typeof(GameRules).GetField("clock", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(rules, clock);
                typeof(GameRules).GetField("random", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(rules, new Random());
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True, "Production composition must admit Seer only after full route is wired");
                Assert.That(host.LocalGameView.Role, Is.EqualTo(GameRole.Seer));
                clock.NowSeconds = 113; host.Pump(); yield return null;
                Assert.That(host.LocalGameView.Phase, Is.EqualTo(GamePhase.Seer));
                Assert.That(host.LocalGameView.CanConsult, Is.True);
                Assert.That(host.LocalGameView.CanVote || host.LocalGameView.CanObserveVote, Is.False);
                var targetId = guests[0].LocalPlayerId;
                var menu = bootstrap.Menu;
                if (menu.ScreenName == "Carte") menu.SendMessage("Escape");
                if (menu.ScreenName == "Partie") menu.SendMessage("Escape");
                Assert.That(menu.ScreenName, Is.EqualTo("Vue"));
                var ring = UnityEngine.Object.FindFirstObjectByType<SeatRing>();
                var avatar = ring.Seats.First(s => s.PlayerId == targetId.ToString("N")).Avatar;
                var bounds = avatar.GetComponentsInChildren<Renderer>()
                    .Where(r => r.enabled).Select(r => r.bounds).ToArray();
                Assert.That(bounds.Length, Is.GreaterThan(0));
                var camera = Camera.main.transform;
                var direction = bounds[0].center - camera.position;
                var horizontal = Vector3.ProjectOnPlane(direction, Vector3.up);
                var seated = UnityEngine.Object.FindFirstObjectByType<SeatedView>();
                seated.SetOrientation(Vector3.SignedAngle(seated.SeatAnchor.forward, horizontal, Vector3.up),
                    -Mathf.Atan2(direction.y, horizontal.magnitude) * Mathf.Rad2Deg);
                yield return null;
                bootstrap.SceneVote.RefreshTarget();
                Assert.That(bootstrap.SceneVote.FocusedTargetId, Is.EqualTo(targetId));
                Assert.That(menu.SceneInputAllowed, Is.True);
                nativeMouse = Mouse.current;
                if (nativeMouse != null) InputSystem.DisableDevice(nativeMouse);
                mouse = InputSystem.AddDevice<Mouse>();
                // Editor Test Runner uses manual input updates. The Mac Player probe separately
                // proves normal engine frames; this characterization still routes through LobbyMenu.
                InputSystem.QueueStateEvent(mouse, new MouseState()); InputSystem.Update();
                menu.SendMessage("Update");
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                InputSystem.Update(); menu.SendMessage("Update");
                Assert.That(mouse.leftButton.isPressed, Is.True);
                Assert.That(host.LocalGameView.SeerLastResult != null || bootstrap.SceneVote.HasPendingIntent,
                    Is.True, "Press reached InputSystem but not consultation; current=" +
                    (Mouse.current == mouse) + " allowed=" + menu.SceneInputAllowed +
                    " feedback=" + bootstrap.SceneVote.Feedback);
                InputSystem.QueueStateEvent(mouse, new MouseState()); InputSystem.Update();
                menu.SendMessage("Update"); yield return null;
                var untilResult = DateTime.UtcNow.AddSeconds(10);
                while (host.LocalGameView?.SeerLastResult == null && DateTime.UtcNow < untilResult)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                Assert.That(host.LocalGameView.SeerLastResult, Is.Not.Null,
                    "Input System and LobbyMenu must route the aimed click through TLS and projection; " +
                    "screen=" + menu.ScreenName + " allowed=" + menu.SceneInputAllowed +
                    " focus=" + bootstrap.SceneVote.FocusedTargetId +
                    " pending=" + bootstrap.SceneVote.HasPendingIntent +
                    " feedback=" + bootstrap.SceneVote.Feedback +
                    " ack=" + host.LastGameResult?.Status + "/" + host.LastGameResult?.Error +
                    " phase=" + host.LocalGameView.Phase);
                Assert.That(host.LocalGameView.SeerLastResult.TargetId, Is.EqualTo(targetId));
                Assert.That(host.LocalGameView.SeerLastResult.NightNumber, Is.EqualTo(1));
                Assert.That(host.LocalGameView.Phase, Is.EqualTo(GamePhase.RoleTransition));
                foreach (var guest in guests)
                    Assert.That(guest.LocalGameView?.SeerLastResult, Is.Null);
            }
            finally
            {
                if (mouse != null) InputSystem.RemoveDevice(mouse);
                if (nativeMouse != null) InputSystem.EnableDevice(nativeMouse);
                InputSystem.settings.updateMode = originalUpdateMode;
                foreach (var guest in guests) guest.Dispose(); host.Dispose();
            }
        }

        [UnityTest]
        public IEnumerator HeldGuestSeerGazeIsAbandonedAfterHostRevokesNightPermission()
        {
            var host = new LobbySession();
            var opening = host.HostAsync(new HostOptions { Nickname = "Hote", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            var guests = new List<LobbySession>();
            SemaphoreSlim writer = null;
            try
            {
                for (var i = 0; i < 5; i++)
                {
                    var guest = new LobbySession(); guests.Add(guest);
                    var joining = guest.JoinAsync(host.HostInvitation, "Invite" + i, CancellationToken.None);
                    var untilJoin = DateTime.UtcNow.AddSeconds(10);
                    while (!joining.IsCompleted && DateTime.UtcNow < untilJoin)
                    { host.Pump(); yield return null; }
                    Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                }
                Assert.That(host.TrySetComposition(new GameComposition(3, 2, 1, 0, 0,
                    CompositionMode.Custom)), Is.True);
                var rules = (GameRules)typeof(LobbySession).GetField("gameRules",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host);
                var clock = new Clock();
                typeof(GameRules).GetField("clock", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(rules, clock);
                typeof(GameRules).GetField("random", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(rules, new GuestSeerRandom());
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                clock.NowSeconds = 113; host.Pump();
                var untilSeer = DateTime.UtcNow.AddSeconds(10);
                while (guests.Any(g => g.LocalGameView?.Phase != GamePhase.Seer) && DateTime.UtcNow < untilSeer)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                Assert.That(guests.All(g => g.LocalGameView?.Phase == GamePhase.Seer), Is.True);
                var seer = guests.Single(g => g.LocalGameView.Role == GameRole.Seer);
                Assert.That(seer.LocalGameView.CanSendGaze, Is.True);
                var allowedEpoch = seer.LocalGameView.PermissionEpoch;
                var hostPeer = PeerFor(host, seer.LocalPlayerId);
                Assert.That(hostPeer, Is.Not.Null);
                var upstream = (TlsPeer)typeof(LobbySession).GetField("upstream",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(seer);
                Assert.That(upstream, Is.Not.Null);
                var gazeFramesAtHost = 0;
                var pingFramesAtHost = 0;
                hostPeer.ReceivedPayload = (type, _) =>
                {
                    if (type == FrameType.GazeIntent) Interlocked.Increment(ref gazeFramesAtHost);
                    if (type == FrameType.Ping) Interlocked.Increment(ref pingFramesAtHost);
                };
                writer = Writer(upstream);
                writer.Wait();
                Assert.That(seer.TrySendGaze(35, 0), Is.True);
                var untilQueued = DateTime.UtcNow.AddSeconds(5);
                while (PendingWrites(upstream) == 0 && DateTime.UtcNow < untilQueued)
                { host.Pump(); seer.Pump(); yield return null; }
                Assert.That(PendingWrites(upstream), Is.GreaterThan(0),
                    "The Seer's GazeIntent must actually wait behind the held TLS writer");
                Assert.That(gazeFramesAtHost, Is.Zero);
                clock.NowSeconds = 128; host.Pump();
                Assert.That(host.LocalGameView.Phase, Is.EqualTo(GamePhase.RoleTransition));
                var untilRevoked = DateTime.UtcNow.AddSeconds(10);
                while (seer.LocalGameView?.Phase != GamePhase.RoleTransition && DateTime.UtcNow < untilRevoked)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                Assert.That(seer.LocalGameView.Phase, Is.EqualTo(GamePhase.RoleTransition));
                Assert.That(seer.LocalGameView.CanSendGaze, Is.False);
                Assert.That(seer.LocalGameView.PermissionEpoch, Is.GreaterThan(allowedEpoch));
                Assert.That(PendingWrites(upstream), Is.GreaterThan(0),
                    "The forbidden frame is still waiting when the client applies revocation");
                writer.Release(); writer = null;
                var untilDrained = DateTime.UtcNow.AddSeconds(5);
                while (PendingWrites(upstream) != 0 && DateTime.UtcNow < untilDrained)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                Assert.That(PendingWrites(upstream), Is.Zero);
                Assert.That(gazeFramesAtHost, Is.Zero,
                    "The revoked Seer gaze must consume no TLS frame after the writer opens");
                var control = upstream.SendAsync(FrameType.Ping, Array.Empty<byte>(), CancellationToken.None);
                var untilControl = DateTime.UtcNow.AddSeconds(5);
                while ((!control.IsCompleted || pingFramesAtHost == 0) && DateTime.UtcNow < untilControl)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                Assert.That(control.IsCompletedSuccessfully, Is.True,
                    "A permitted control frame must pass through the released TLS writer");
                Assert.That(pingFramesAtHost, Is.GreaterThan(0));
                Assert.That(seer.State, Is.EqualTo(LobbyState.Joined));
            }
            finally
            {
                writer?.Release();
                foreach (var guest in guests) guest.Dispose();
                host.Dispose();
            }
        }

        [Test]
        public void AlternatePrivateSeerResultsKeepThirdPartyDtoAndWireBytesIdentical()
        {
            // Internal authority fixture: compare two possible private answers at the same
            // public phase, deadline, epoch and sequence. This is not a TLS admission test.
            var roster = Enumerable.Range(0, 6)
                .Select(i => new PlayerPresence(Guid.NewGuid(), "Joueur" + i, i)).ToArray();
            var clock = new Clock();
            var session = Guid.NewGuid();
            var rules = new GameRules(session, roster[0].PlayerId, clock, new Random());
            var start = new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start);
            Assert.That(rules.TryStart(roster[0].PlayerId, roster,
                new GameComposition(3, 2, 1, 0, 0, CompositionMode.Custom), start).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(rules.Project(roster[0].PlayerId).Role, Is.EqualTo(GameRole.Seer));
            clock.NowSeconds = 113; rules.Tick();
            Assert.That(rules.State.Phase, Is.EqualTo(GamePhase.Seer));
            var targetId = roster[1].PlayerId;
            var consult = new GameCommand(session, rules.State.GameId, rules.State.TurnId,
                Guid.NewGuid(), 2, GameCommandKind.ConsultRole, targetId);
            Assert.That(rules.Apply(roster[0].PlayerId, consult).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            var state = rules.State;
            var resultProperty = typeof(GameState).GetProperty("SeerLastResult",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var stateRevisionProperty = typeof(GameState).GetProperty("Revision",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var first = (SeerResultView)resultProperty.GetValue(state);
            var firstStateRevision = (long)stateRevisionProperty.GetValue(state);
            var observerId = roster[2].PlayerId;
            var observerA = rules.Project(observerId);
            var ownerA = rules.Project(roster[0].PlayerId);
            try
            {
                resultProperty.SetValue(state, new SeerResultView(targetId,
                    first.Role == GameRole.Wolf ? GameRole.Villager : GameRole.Wolf,
                    first.NightNumber));
                stateRevisionProperty.SetValue(state, firstStateRevision + 1);
                var observerB = rules.Project(observerId);
                var ownerB = rules.Project(roster[0].PlayerId);
                Assert.That(observerA.SeerLastResult, Is.Null);
                Assert.That(observerB.SeerLastResult, Is.Null);
                Assert.That(observerB.Phase, Is.EqualTo(observerA.Phase));
                Assert.That(observerB.Deadline, Is.EqualTo(observerA.Deadline));
                Assert.That(observerB.PermissionEpoch, Is.EqualTo(observerA.PermissionEpoch));
                Assert.That(observerB.Revision, Is.EqualTo(observerA.Revision));
                Assert.That(observerB.ServerNow, Is.EqualTo(observerA.ServerNow));
                Assert.That(GameProjection.SemanticallyEqual(observerA, observerB), Is.True);
                Assert.That(GameWire.WriteView(observerB).SequenceEqual(GameWire.WriteView(observerA)), Is.True,
                    "An alternative Seer answer must leave another player's full wire DTO unchanged");
                Assert.That(ownerB.SeerLastResult.Role, Is.Not.EqualTo(ownerA.SeerLastResult.Role));
                Assert.That(ownerB.Revision, Is.GreaterThan(ownerA.Revision));
                Assert.That(GameWire.WriteView(ownerB).SequenceEqual(GameWire.WriteView(ownerA)), Is.False,
                    "The fixture must actually vary the private owner's answer");
            }
            finally
            {
                resultProperty.SetValue(state, first);
                stateRevisionProperty.SetValue(state, firstStateRevision);
            }
        }
    }
}
