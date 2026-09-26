using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Werewolf.Phase01;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class SceneVoteInteractionTests
    {
        [Test]
        public void EmergencyBadgeFitsNarrowCanvasWithoutCoveringExistingVotes()
        {
            var canvas = new Rect(-280, -180, 560, 360);
            var occupied = new[] { new Rect(-280, 65, 210, 115),
                new Rect(-65, 65, 200, 115), new Rect(135, 65, 145, 115) };
            Assert.That(SceneVoteInteraction.TryFindEmergencyBadgeSlot(canvas, occupied,
                new Vector2(96, 45), out var position, out var size), Is.True);
            var badge = new Rect(position - size / 2, size);
            Assert.That(badge.xMin, Is.GreaterThanOrEqualTo(canvas.xMin + 8));
            Assert.That(badge.xMax, Is.LessThanOrEqualTo(canvas.xMax - 8));
            Assert.That(badge.yMin, Is.GreaterThanOrEqualTo(canvas.yMin + 8));
            Assert.That(badge.yMax, Is.LessThanOrEqualTo(canvas.yMax - 8));
            Assert.That(occupied.Any(other => badge.Overlaps(other)), Is.False);
        }

        static double clickClock = 1000;
        static void PhysicalClick(Mouse mouse, LobbyMenu menu)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState());
            InputSystem.Update(); menu.SendMessage("Update");
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
            InputSystem.Update(); menu.SendMessage("Update");
            InputSystem.QueueStateEvent(mouse, new MouseState());
            InputSystem.Update(); menu.SendMessage("Update");
        }
        public static IEnumerator ClickAt(MultiplayerBootstrap bootstrap, Guid targetId)
        {
            var menu = bootstrap.Menu;
            if (menu.ScreenName == "Carte" || menu.ScreenName == "Partie") menu.SendMessage("Escape");
            Assert.That(menu.ScreenName, Is.EqualTo("Vue"));
            var seated = UnityEngine.Object.FindFirstObjectByType<SeatedView>();
            var camera = Camera.main.transform;
            if (targetId == bootstrap.Session.LocalPlayerId) seated.SetOrientation(seated.Yaw, 70f);
            else
            {
                var ring = UnityEngine.Object.FindFirstObjectByType<SeatRing>();
                var target = ring.Seats.First(s => s.PlayerId == targetId.ToString("N"));
                var bounds = target.Avatar.GetComponentsInChildren<Renderer>()
                    .Where(r => r.enabled).Select(r => r.bounds).ToArray();
                Assert.That(bounds.Length, Is.GreaterThan(0));
                var direction = bounds[0].center - camera.position;
                var horizontal = Vector3.ProjectOnPlane(direction, Vector3.up);
                seated.SetOrientation(Vector3.SignedAngle(seated.SeatAnchor.forward, horizontal, Vector3.up),
                    -Mathf.Atan2(direction.y, horizontal.magnitude) * Mathf.Rad2Deg);
            }
            yield return null;
            clickClock += .25;
            bootstrap.SceneVote.SetClockForTests(() => clickClock);
            bootstrap.SceneVote.RefreshTarget();
            Assert.That(bootstrap.SceneVote.FocusedTargetId, Is.EqualTo(targetId));
            Assert.That(menu.SceneInputAllowed, Is.True);
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                InputSystem.QueueStateEvent(mouse, new MouseState()); InputSystem.Update();
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                InputSystem.Update(); menu.SendMessage("Update");
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState());
                InputSystem.Update(); menu.SendMessage("Update");
                yield return null;
            }
            finally { InputSystem.RemoveDevice(mouse); }
        }

        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }
        sealed class Random : IGameRandom { public int NextExclusive(int count) => 0; }

        [UnityTest]
        public IEnumerator CameraMousePressCreatesAuthoritativeElectionBallot()
        {
            yield return SceneManager.LoadSceneAsync("Campfire"); yield return null;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<MultiplayerBootstrap>();
            bootstrap.StartMultiplayer(); yield return null;
            var host = bootstrap.Session;
            var opening = host.HostAsync(new HostOptions { Nickname = "Hote", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            var guests = new List<LobbySession>();
            Mouse mouse = null;
            Mouse nativeMouse = null;
            try
            {
                for (var i = 0; i < 5; i++)
                {
                    var guest = new LobbySession(); guests.Add(guest);
                    var joining = guest.JoinAsync(host.HostInvitation, "Invite" + i, CancellationToken.None);
                    var deadline = DateTime.UtcNow.AddSeconds(10);
                    while (!joining.IsCompleted && DateTime.UtcNow < deadline)
                    { host.Pump(); yield return null; }
                    Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                }
                var rules = (GameRules)typeof(LobbySession).GetField("gameRules",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host);
                var clock = new Clock();
                typeof(GameRules).GetField("clock", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(rules, clock);
                typeof(GameRules).GetField("random", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(rules, new Random());
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                clock.NowSeconds = 148; host.Pump(); yield return null;
                Assert.That(host.LocalGameView.Phase, Is.EqualTo(GamePhase.CaptainElection));
                var menu = bootstrap.Menu;
                if (menu.ScreenName == "Carte") menu.SendMessage("Escape");
                if (menu.ScreenName == "Partie") menu.SendMessage("Escape");
                Assert.That(menu.ScreenName, Is.EqualTo("Vue"));
                var ring = UnityEngine.Object.FindFirstObjectByType<SeatRing>();
                var targetId = guests[0].LocalPlayerId;
                var target = ring.Seats.First(s => s.PlayerId == targetId.ToString("N"));
                var camera = Camera.main.transform;
                var bounds = target.Avatar.GetComponentsInChildren<Renderer>()
                    .Where(r => r.enabled).Select(r => r.bounds).ToArray();
                Assert.That(bounds.Length, Is.GreaterThan(0));
                var point = bounds[0].center;
                var direction = point - camera.position;
                var horizontal = Vector3.ProjectOnPlane(direction, Vector3.up);
                var seated = UnityEngine.Object.FindFirstObjectByType<SeatedView>();
                seated.SetOrientation(Vector3.SignedAngle(seated.SeatAnchor.forward, horizontal, Vector3.up),
                    -Mathf.Atan2(direction.y, horizontal.magnitude) * Mathf.Rad2Deg);
                yield return null;
                bootstrap.SceneVote.RefreshTarget();
                Assert.That(bootstrap.SceneVote.FocusedTargetId, Is.EqualTo(targetId),
                    "Camera must resolve the intended visible avatar before input");
                Assert.That(menu.SceneInputAllowed, Is.True);
                nativeMouse = Mouse.current;
                if (nativeMouse != null) InputSystem.DisableDevice(nativeMouse);
                mouse = InputSystem.AddDevice<Mouse>();
                InputSystem.QueueStateEvent(mouse, new MouseState());
                InputSystem.Update();
                Assert.That(mouse.leftButton.isPressed, Is.False);
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                InputSystem.Update(); menu.SendMessage("Update");
                yield return null;
                Assert.That(bootstrap.SceneVote.HasPendingIntent || host.LocalGameView.OwnVote == targetId,
                    Is.True, "Menu failed to route click: focus=" + bootstrap.SceneVote.FocusedTargetId +
                    " allowed=" + menu.SceneInputAllowed + " feedback=" + bootstrap.SceneVote.Feedback);
                InputSystem.QueueStateEvent(mouse, new MouseState());
                InputSystem.Update(); menu.SendMessage("Update");
                yield return null;
                Assert.That(host.LocalGameView.OwnVote, Is.EqualTo(targetId),
                    "A real camera aim and InputSystem mouse press must create the ballot");
                menu.SendMessage("Escape");
                Assert.That(menu.ScreenName, Is.EqualTo("Partie"));
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                InputSystem.Update(); menu.SendMessage("Update");
                Assert.That(host.LocalGameView.OwnVote, Is.EqualTo(targetId),
                    "A press behind the open menu must not cancel the ballot");
                InputSystem.QueueStateEvent(mouse, new MouseState());
                InputSystem.Update(); menu.SendMessage("Update");
                menu.SendMessage("Escape");
                yield return null;
                seated.SetOrientation(seated.Yaw + 180f, -50f);
                yield return null;
                bootstrap.SceneVote.SetClockForTests(() => 1000);
                bootstrap.SceneVote.RefreshTarget();
                Assert.That(bootstrap.SceneVote.FocusedTargetId, Is.Null);
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                InputSystem.Update(); menu.SendMessage("Update");
                Assert.That(host.LocalGameView.OwnVote, Is.EqualTo(targetId),
                    "A sky miss must leave the confirmed ballot unchanged");
                InputSystem.QueueStateEvent(mouse, new MouseState());
                InputSystem.Update(); menu.SendMessage("Update");
                var blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                try
                {
                    blocker.transform.position = Vector3.Lerp(camera.position, point, .5f);
                    blocker.transform.localScale = Vector3.one * .10f;
                    var shoulder = point + camera.right * bounds[0].extents.x * .8f;
                    direction = shoulder - camera.position;
                    horizontal = Vector3.ProjectOnPlane(direction, Vector3.up);
                    seated.SetOrientation(Vector3.SignedAngle(seated.SeatAnchor.forward, horizontal, Vector3.up),
                        -Mathf.Atan2(direction.y, horizontal.magnitude) * Mathf.Rad2Deg);
                    yield return null;
                    bootstrap.SceneVote.RefreshTarget();
                    Assert.That(bootstrap.SceneVote.FocusedTargetId, Is.EqualTo(targetId),
                        "The visible shoulder must remain focusable beside an opaque centre obstacle");
                    bootstrap.SceneVote.SetClockForTests(() => 1000.25);
                    InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                    InputSystem.Update(); menu.SendMessage("Update");
                    Assert.That(host.LocalGameView.OwnVote, Is.Null,
                        "The focused shoulder click must cancel the confirmed choice");
                }
                finally { UnityEngine.Object.Destroy(blocker); }
                yield return null;
                seated.SetOrientation(Vector3.SignedAngle(seated.SeatAnchor.forward,
                    Vector3.ProjectOnPlane(point - camera.position, Vector3.up), Vector3.up),
                    -Mathf.Atan2((point - camera.position).y,
                        Vector3.ProjectOnPlane(point - camera.position, Vector3.up).magnitude) * Mathf.Rad2Deg);
                yield return null;
                bootstrap.SceneVote.RefreshTarget();
                Assert.That(bootstrap.SceneVote.FocusedTargetId, Is.EqualTo(targetId));
                bootstrap.SceneVote.SetClockForTests(() => 1000.449);
                PhysicalClick(mouse, menu);
                Assert.That(host.LocalGameView.OwnVote, Is.Null, "199 ms is inside cooldown");
                bootstrap.SceneVote.SetClockForTests(() => 1000.649);
                PhysicalClick(mouse, menu);
                Assert.That(host.LocalGameView.OwnVote, Is.Null, "200 ms is still inside strict cooldown");
                bootstrap.SceneVote.SetClockForTests(() => 1000.850);
                PhysicalClick(mouse, menu);
                Assert.That(host.LocalGameView.OwnVote, Is.EqualTo(targetId),
                    "201 ms after the previous attempt is accepted");
            }
            finally
            {
                if (mouse != null) InputSystem.RemoveDevice(mouse);
                if (nativeMouse != null) InputSystem.EnableDevice(nativeMouse);
                foreach (var guest in guests) guest.Dispose(); host.Dispose();
            }
        }

        [UnityTest]
        public IEnumerator TwelveSeatRingUsesSameCameraInputAndPublicDenominator()
        {
            yield return SceneManager.LoadSceneAsync("Campfire"); yield return null;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<MultiplayerBootstrap>();
            bootstrap.StartMultiplayer(); yield return null;
            var host = bootstrap.Session;
            var opening = host.HostAsync(new HostOptions { Nickname = "Hote", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            var guests = new List<LobbySession>();
            try
            {
                for (var i = 0; i < 11; i++)
                {
                    var guest = new LobbySession(); guests.Add(guest);
                    var joining = guest.JoinAsync(host.HostInvitation, "Invite" + i, CancellationToken.None);
                    var deadline = DateTime.UtcNow.AddSeconds(10);
                    while (!joining.IsCompleted && DateTime.UtcNow < deadline)
                    { host.Pump(); yield return null; }
                    Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                }
                var rules = (GameRules)typeof(LobbySession).GetField("gameRules",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host);
                var clock = new Clock();
                typeof(GameRules).GetField("clock", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(rules, clock);
                typeof(GameRules).GetField("random", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(rules, new Random());
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                clock.NowSeconds = 148; host.Pump(); yield return null;
                Assert.That(host.LocalGameView.Phase, Is.EqualTo(GamePhase.CaptainElection));
                var ring = UnityEngine.Object.FindFirstObjectByType<SeatRing>();
                Assert.That(ring.Count, Is.EqualTo(12));
                var target = guests[10].LocalPlayerId;
                yield return ClickAt(bootstrap, target);
                Assert.That(host.LocalGameView.OwnVote, Is.EqualTo(target));
                Assert.That(bootstrap.SceneVote.Labels[target].text, Does.Contain("1/12"));
                var untilElection = DateTime.UtcNow.AddSeconds(10);
                while (guests.Any(g => g.LocalGameView?.Phase != GamePhase.CaptainElection) &&
                    DateTime.UtcNow < untilElection)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                Assert.That(guests.All(g => g.LocalGameView?.CanVote == true), Is.True);
                foreach (var guest in guests)
                    Assert.That(guest.TryVote(guest.LocalPlayerId, out _), Is.True,
                        "TLS auxiliaries only prepare the crowded counter layout");
                var untilBallots = DateTime.UtcNow.AddSeconds(10);
                while (host.LocalGameView.Ballots.Count != 12 && DateTime.UtcNow < untilBallots)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                Assert.That(host.LocalGameView.Ballots.Count, Is.EqualTo(12));
                bootstrap.Menu.Preferences.SetTextScale(1.5f);
                yield return null;
                Canvas.ForceUpdateCanvases();
                var shown = bootstrap.SceneVote.Labels.Values.Where(label => label.gameObject.activeInHierarchy).ToArray();
                var root = bootstrap.SceneVote.GetComponentInChildren<Canvas>().GetComponent<RectTransform>();
                var sceneCamera = Camera.main;
                var expected = new List<Guid>();
                foreach (var ballotTarget in host.LocalGameView.Ballots.Select(b => b.TargetId).Distinct())
                {
                    var instance = ring.Seats.First(s => s.PlayerId == ballotTarget.ToString("N"));
                    if (!instance.Avatar.activeInHierarchy) continue;
                    var renderers = instance.Avatar.GetComponentsInChildren<Renderer>();
                    if (renderers.Length == 0) continue;
                    var head = instance.Avatar.GetComponentsInChildren<Transform>()
                        .FirstOrDefault(t => t.name == "Head");
                    var anchor = head != null ? head.position + Vector3.up * .28f :
                        renderers[0].bounds.max + Vector3.up * .18f;
                    var viewport = sceneCamera.WorldToViewportPoint(anchor);
                    if (viewport.z <= 0 || viewport.x < .03f || viewport.x > .97f ||
                        viewport.y < .03f || viewport.y > .97f) continue;
                    var direction = anchor - sceneCamera.transform.position;
                    var blocked = Physics.RaycastAll(sceneCamera.transform.position,
                        direction.normalized, direction.magnitude).Any(hit =>
                        !hit.collider.isTrigger && !hit.collider.transform.IsChildOf(instance.transform) &&
                        !hit.collider.transform.IsChildOf(ring.LocalSeat.transform) &&
                        hit.collider.gameObject.layer != 2);
                    if (!blocked) expected.Add(ballotTarget);
                }
                Assert.That(expected.Count, Is.GreaterThanOrEqualTo(2));
                foreach (var id in expected)
                    Assert.That(bootstrap.SceneVote.Labels.ContainsKey(id) &&
                        bootstrap.SceneVote.Labels[id].gameObject.activeInHierarchy, Is.True,
                        "Every visible voted avatar needs a live badge");
                for (var i = 0; i < shown.Length; i++)
                for (var j = i + 1; j < shown.Length; j++)
                {
                    var a = RectTransformUtility.CalculateRelativeRectTransformBounds(root, shown[i].rectTransform);
                    var b = RectTransformUtility.CalculateRelativeRectTransformBounds(root, shown[j].rectTransform);
                    var ar = new Rect(a.min.x, a.min.y, a.size.x, a.size.y);
                    var br = new Rect(b.min.x, b.min.y, b.size.x, b.size.y);
                    Assert.That(ar.Overlaps(br), Is.False,
                        "Crowded 150% labels must not overlap: " + shown[i].name + " " + ar +
                        " at " + shown[i].rectTransform.anchoredPosition + " / " + shown[j].name + " " + br +
                        " at " + shown[j].rectTransform.anchoredPosition);
                }
                foreach (var label in shown)
                {
                    var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(root, label.rectTransform);
                    Assert.That(bounds.min.x, Is.GreaterThanOrEqualTo(root.rect.xMin - .01f));
                    Assert.That(bounds.max.x, Is.LessThanOrEqualTo(root.rect.xMax + .01f));
                    Assert.That(bounds.min.y, Is.GreaterThanOrEqualTo(root.rect.yMin - .01f));
                    Assert.That(bounds.max.y, Is.LessThanOrEqualTo(root.rect.yMax + .01f));
                }
            }
            finally { foreach (var guest in guests) guest.Dispose(); host.Dispose(); }
        }
    }

    public sealed class GameDayNetworkTests
    {
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }
        sealed class Random : IGameRandom { public int NextExclusive(int count) => 0; }

        [UnityTest]
        public IEnumerator RealMenuElectsCaptainAndResolvesVillageTie()
        {
            yield return SceneManager.LoadSceneAsync("Campfire"); yield return null;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<MultiplayerBootstrap>();
            bootstrap.StartMultiplayer(); yield return null;
            var host = bootstrap.Session;
            var opening = host.HostAsync(new HostOptions { Nickname = "Hote", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            var guests = new List<LobbySession>();
            try
            {
                for (var i = 0; i < 5; i++)
                {
                    var guest = new LobbySession(); guests.Add(guest);
                    var joining = guest.JoinAsync(host.HostInvitation, "Invite" + i, CancellationToken.None);
                    var until = DateTime.UtcNow.AddSeconds(10);
                    while (!joining.IsCompleted && DateTime.UtcNow < until) { host.Pump(); yield return null; }
                    Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                }
                var rules = (GameRules)typeof(LobbySession).GetField("gameRules",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host);
                var clock = new Clock();
                typeof(GameRules).GetField("clock", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(rules, clock);
                typeof(GameRules).GetField("random", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(rules, new Random());
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                var menu = bootstrap.Menu;
                menu.SendMessage("Escape");
                clock.NowSeconds = 143; host.Pump(); yield return null;
                Assert.That(host.LocalGameView.Phase, Is.EqualTo(GamePhase.NightEndTransition));
                var presenter = UnityEngine.Object.FindFirstObjectByType<GamePresenter>();
                Assert.That(presenter.GetComponentsInChildren<Text>().Any(t =>
                    t.text.Contains("La nuit se termine")), Is.True);
                clock.NowSeconds = 148; host.Pump(); yield return null;
                Assert.That(menu.ScreenName, Is.EqualTo("Vue"));
                var self = host.LocalPlayerId;
                yield return SceneVoteInteractionTests.ClickAt(bootstrap, self);
                Assert.That(host.LocalGameView.OwnVote, Is.EqualTo(self));
                Assert.That(bootstrap.SceneVote.Labels[self].text, Does.Contain("1/6"));
                menu.SendMessage("Escape");
                Assert.That(menu.GetComponentsInChildren<Button>().Any(b =>
                    b.gameObject.name.StartsWith("Choisir ") || b.gameObject.name.StartsWith("Annuler mon choix")),
                    Is.False, "The vote panel must not retain a selectable name list");
                menu.SendMessage("Escape");
                yield return SceneVoteInteractionTests.ClickAt(bootstrap, self);
                Assert.That(host.LocalGameView.OwnVote, Is.Null);
                yield return SceneVoteInteractionTests.ClickAt(bootstrap, self);
                clock.NowSeconds = 328; host.Pump(); yield return null;
                Assert.That(host.LocalGameView.CaptainId, Is.EqualTo(self));
                menu.SendMessage("Escape");
                Assert.That(menu.GetComponentsInChildren<Text>().Any(t => t.text == "Vote du village"), Is.True);
                Assert.That(menu.GetComponentsInChildren<Text>().Any(t => t.text == "Capitaine : Hote"), Is.True);
                var first = guests[0].LocalPlayerId;
                var second = guests[1].LocalPlayerId;
                yield return SceneVoteInteractionTests.ClickAt(bootstrap, first);
                var untilVote = DateTime.UtcNow.AddSeconds(10);
                while (guests[2].LocalGameView?.Phase != GamePhase.VillageVote && DateTime.UtcNow < untilVote)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                Assert.That(guests[2].TryVote(second, out _), Is.True);
                untilVote = DateTime.UtcNow.AddSeconds(10);
                while (host.LocalGameView.Ballots.Count != 2 && DateTime.UtcNow < untilVote)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                Assert.That(host.LocalGameView.Ballots.Count, Is.EqualTo(2));
                clock.NowSeconds = 508; host.Pump(); yield return null;
                Assert.That(host.LocalGameView.Phase, Is.EqualTo(GamePhase.CaptainTieBreak));
                Assert.That(host.LocalGameView.EligibleTargets, Is.EquivalentTo(new[] { first, second }));
                Assert.That(host.LocalGameView.Ballots.Count, Is.EqualTo(2));
                Assert.That(bootstrap.SceneVote.Labels[first].text, Does.Contain("/6"),
                    "Tie resolution retains the public ballot denominator");
                Assert.That(host.LocalGameView.EligibleTargets.Count, Is.EqualTo(2));
                yield return SceneVoteInteractionTests.ClickAt(bootstrap, second);
                Assert.That(host.LocalGameView.Phase, Is.EqualTo(GamePhase.NightAnnouncement));
                Assert.That(host.LocalGameView.Seats.First(s => s.PlayerId == second).Alive, Is.False);
                Assert.That(bootstrap.SceneVote.Labels.Count, Is.Zero,
                    "A permission change purges projected vote labels immediately");
            }
            finally { foreach (var guest in guests) guest.Dispose(); host.Dispose(); }
        }

        [UnityTest]
        public IEnumerator TlsGuestsSeeSamePublicElectionAndVillageBallots()
        {
            using (var host = new LobbySession())
            {
                var opening = host.HostAsync(new HostOptions { Nickname = "Hote", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                while (!opening.IsCompleted) yield return null;
                if (opening.IsFaulted) throw opening.Exception;
                var guests = new List<LobbySession>();
                try
                {
                    for (var i = 0; i < 5; i++)
                    {
                        var guest = new LobbySession(); guests.Add(guest);
                        var joining = guest.JoinAsync(host.HostInvitation, "Invite" + i, CancellationToken.None);
                        var until = DateTime.UtcNow.AddSeconds(10);
                        while (!joining.IsCompleted && DateTime.UtcNow < until) { host.Pump(); yield return null; }
                        Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                    }
                    var rules = (GameRules)typeof(LobbySession).GetField("gameRules",
                        BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host);
                    var clock = new Clock();
                    typeof(GameRules).GetField("clock", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(rules, clock);
                    typeof(GameRules).GetField("random", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(rules, new Random());
                    Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                    var all = new[] { host }.Concat(guests).ToArray();
                    var deadline = DateTime.UtcNow.AddSeconds(10);
                    while (all.Any(s => s.LocalGameView == null) && DateTime.UtcNow < deadline)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(all.All(s => s.LocalGameView != null), Is.True);
                    clock.NowSeconds = 113; host.Pump();
                    deadline = DateTime.UtcNow.AddSeconds(10);
                    while (all.Any(s => s.LocalGameView?.Phase != GamePhase.Wolves) && DateTime.UtcNow < deadline)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    var wolf = all.First(s => s.LocalGameView.Role == GameRole.Wolf);
                    var victim = all.First(s => s.LocalGameView.Role == GameRole.Villager);
                    Assert.That(wolf.TryVote(victim.LocalPlayerId, out _), Is.True);
                    deadline = DateTime.UtcNow.AddSeconds(10);
                    while (wolf.LocalGameView.OwnVote != victim.LocalPlayerId && DateTime.UtcNow < deadline)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    clock.NowSeconds = 143; host.Pump();
                    Assert.That(host.LocalGameView.Phase, Is.EqualTo(GamePhase.NightEndTransition));
                    Assert.That(host.LocalGameView.Seats.First(s => s.PlayerId == victim.LocalPlayerId).Alive, Is.True);
                    clock.NowSeconds = 148; host.Pump();
                    deadline = DateTime.UtcNow.AddSeconds(10);
                    while (all.Any(s => s.LocalGameView?.Phase != (GamePhase)9) && DateTime.UtcNow < deadline)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(all.All(s => s.LocalGameView?.Phase == (GamePhase)9), Is.True);
                    Assert.That(victim.LocalGameView.Seats.First(s => s.PlayerId == victim.LocalPlayerId).Alive, Is.False);
                    Assert.That(victim.LocalGameView.CanVote, Is.False);
                    Assert.That(victim.LocalGameView.CanObserveVote, Is.True);
                    Assert.That(victim.TryVote(host.LocalPlayerId, out _), Is.False);
                    var elector = all.First(s => s != victim && s.LocalGameView.CanVote);
                    var choice = all.First(s => s != victim && s != elector);
                    Assert.That(elector.TryVote(choice.LocalPlayerId, out _), Is.True);
                    deadline = DateTime.UtcNow.AddSeconds(10);
                    while (all.Any(s => s.LocalGameView?.Ballots.Count != 1) && DateTime.UtcNow < deadline)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(all.All(s => s.LocalGameView.Ballots.Count == 1), Is.True);
                    Assert.That(all.Select(s => s.LocalGameView.Ballots[0].TargetId).Distinct().Single(),
                        Is.EqualTo(choice.LocalPlayerId));
                    var bytes = GameWire.WriteView(victim.LocalGameView);
                    Assert.That(GameWire.ReadView(bytes).Ballots.Count, Is.EqualTo(1));
                }
                finally { foreach (var guest in guests) guest.Dispose(); }
            }
        }
    }
}
