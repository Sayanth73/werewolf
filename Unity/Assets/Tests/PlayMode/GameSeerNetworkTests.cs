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
    }
}
