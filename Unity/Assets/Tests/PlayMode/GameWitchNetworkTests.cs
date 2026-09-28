using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Werewolf.Multiplayer;
using Werewolf.Phase01;

namespace Werewolf.Game.Tests
{
    public sealed class GameWitchNetworkTests
    {
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }
        sealed class Random : IGameRandom
        {
            readonly int owner;
            public Random(bool guest) { owner = guest ? 1 : 0; }
            public int NextExclusive(int upperBound) => upperBound == 6 ? owner : upperBound - 1;
        }

        [UnityTest]
        public IEnumerator HostWitchMenuArmsLifeThenFirstSelfClickActsWithoutConfirmation() => Run(false);

        [UnityTest]
        public IEnumerator GuestConcurrentPotionsUseTlsAndOnlyFirstAffectsThePublicDawn() => Run(true);

        static void Pump(LobbySession host, IEnumerable<LobbySession> guests)
        { host.Pump(); foreach (var guest in guests) guest.Pump(); }

        static IEnumerator Until(Func<bool> ready, LobbySession host, List<LobbySession> guests)
        {
            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (!ready() && DateTime.UtcNow < deadline)
            { Pump(host, guests); yield return null; }
            Assert.That(ready(), Is.True, "The production TLS phase did not converge");
        }

        static IEnumerator Run(bool guestActs)
        {
            yield return SceneManager.LoadSceneAsync("Campfire"); yield return null;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<MultiplayerBootstrap>();
            bootstrap.StartMultiplayer(); yield return null;
            var host = bootstrap.Session;
            var opening = host.HostAsync(new HostOptions { Nickname = "Hote QA", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            var guests = new List<LobbySession>();
            Mouse mouse = null, nativeMouse = null;
            Keyboard keyboard = null, nativeKeyboard = null;
            var originalUpdateMode = InputSystem.settings.updateMode;
#if UNITY_EDITOR
            var originalEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
#endif
            try
            {
                for (var i = 0; i < 5; i++)
                {
                    var guest = new LobbySession(); guests.Add(guest);
                    var joining = guest.JoinAsync(host.HostInvitation, "Invite" + i, CancellationToken.None);
                    var limit = DateTime.UtcNow.AddSeconds(10);
                    while (!joining.IsCompleted && DateTime.UtcNow < limit)
                    { host.Pump(); yield return null; }
                    Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                }
                Assert.That(host.TrySetComposition(new GameComposition(3, 2, 0, 1, 0,
                    CompositionMode.Custom)), Is.True);
                var rules = (GameRules)typeof(LobbySession).GetField("gameRules",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host);
                var clock = new Clock();
                typeof(GameRules).GetField("clock", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(rules, clock);
                typeof(GameRules).GetField("random", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(rules, new Random(guestActs));
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True,
                    "Witch must be admitted by the production composition after its complete UI route exists");
                yield return Until(() => guests.All(g => g.LocalGameView != null), host, guests);
                var actor = guestActs ? guests[0] : host;
                Assert.That(actor.LocalGameView.Role == GameRole.Witch, Is.True);
                clock.NowSeconds = 113;
                yield return Until(() => guests.All(g => g.LocalGameView.Phase == GamePhase.Wolves), host, guests);
                var wolves = guests.Where(g => g.LocalGameView.Role == GameRole.Wolf).ToArray();
                Assert.That(wolves.Length, Is.EqualTo(2));
                foreach (var wolf in wolves)
                    Assert.That(wolf.TryVote(host.LocalPlayerId, out _), Is.True);
                // The plugin keeps a final ten-second wolf window after every wolf votes.
                yield return Until(() => host.LocalGameView.Deadline <= 123, host, guests);
                clock.NowSeconds = 126;
                yield return Until(() => actor.LocalGameView.Witch?.CanAct == true &&
                    guests.All(g => g.LocalGameView.Phase == GamePhase.Witch), host, guests);
                Assert.That(actor.LocalGameView.Witch.WolfVictimId == host.LocalPlayerId, Is.True);
                var target = guestActs ? guests[1].LocalPlayerId : host.LocalPlayerId;

                if (!guestActs)
                {
                    var menu = bootstrap.Menu;
                    Assert.That(menu.ScreenName, Is.EqualTo("Vue"), "Potion controls remain in the scene");
                    var before = host.LastGameResult?.CommandId;
                    InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
#if UNITY_EDITOR
                    // Batch Test Runner has no focused Game View. Route this test's virtual
                    // keyboard to the game; restore the Editor preference in finally.
                    InputSystem.settings.editorInputBehaviorInPlayMode =
                        InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
                    nativeMouse = Mouse.current; nativeKeyboard = Keyboard.current;
                    if (nativeMouse != null) InputSystem.DisableDevice(nativeMouse);
                    if (nativeKeyboard != null) InputSystem.DisableDevice(nativeKeyboard);
                    mouse = InputSystem.AddDevice<Mouse>(); keyboard = InputSystem.AddDevice<Keyboard>();
                    InputSystem.QueueStateEvent(mouse, new MouseState());
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    InputSystem.Update(); menu.SendMessage("Update"); yield return null;
                    menu.SendMessage("Update");
                    var life = bootstrap.GetComponent<CompactRoleHud>().GetComponentsInChildren<Button>().Single(b =>
                        b.gameObject.name == "Potion de vie");
                    Assert.That(life.IsInteractable(), Is.True, "The potion choice is ready after release");
                    EventSystem.current.SetSelectedGameObject(life.gameObject);
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                    InputSystem.Update(); menu.SendMessage("Update");
                    Assert.That(keyboard.spaceKey.isPressed, Is.True);
                    // Editor characterization of the real button callback and held-input guard.
                    // The graphical Player probes separately exercise natural UGUI submit frames.
                    life.onClick.Invoke();
                    Assert.That(menu.ScreenName, Is.EqualTo("Vue"));
                    Assert.That(bootstrap.SceneVote.SelectedPotion == GameCommandKind.HealWolfVictim, Is.True);
                    yield return null;
                    menu.SendMessage("Update"); // Held choice gesture must never become a scene action.
                    Assert.That(host.LastGameResult?.CommandId == before, Is.True);
                    Assert.That(host.LocalGameView.Witch.LifeAvailable, Is.True);
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    InputSystem.Update(); menu.SendMessage("Update"); yield return null;
                    var seated = UnityEngine.Object.FindFirstObjectByType<SeatedView>();
                    seated.SetOrientation(0, 75);
                    bootstrap.SceneVote.RefreshTarget();
                    Assert.That(bootstrap.SceneVote.FocusedTargetId == target, Is.True);
                    Assert.That(menu.SceneInputAllowed, Is.True);
                    InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                    InputSystem.Update(); menu.SendMessage("Update");
                    Assert.That(host.LocalGameView.Witch.LifeAvailable, Is.False,
                        "The first distinct eligible click sends immediately");
                    Assert.That(menu.ScreenName.Contains("Confirmation"), Is.False);
                    var acceptedId = host.LastGameResult.CommandId;
                    menu.SendMessage("Update");
                    Assert.That(host.LastGameResult.CommandId == acceptedId, Is.True);
                    InputSystem.QueueStateEvent(mouse, new MouseState());
                    InputSystem.Update(); menu.SendMessage("Update");
                    // Editor characterization explicitly advances InputSystem/LobbyMenu.
                    // The separate graphical Player probes prove natural engine frames.
                }
                else
                {
                    var results = new List<CommandResult>();
                    actor.GameResultChanged += results.Add;
                    var automaticPump = bootstrap.enabled;
                    bootstrap.enabled = false;
                    try
                    {
                        var queue = (ICollection)typeof(LobbySession).GetField("events",
                            BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host);
                        var initialPending = queue.Count;
                        Assert.That(actor.TryUseWitch(GameCommandKind.PoisonTarget, target, out var poison), Is.True);
                        Assert.That(actor.TryUseWitch(GameCommandKind.HealWolfVictim, host.LocalPlayerId,
                            out var healing), Is.True);
                        var untilQueued = DateTime.UtcNow.AddSeconds(10);
                        while (queue.Count < initialPending + 2 && DateTime.UtcNow < untilQueued)
                            yield return null;
                        Assert.That(queue.Count >= initialPending + 2, Is.True,
                            "Both TLS intentions must be queued before the authority Pump");
                        Assert.That(host.LocalGameView.Phase, Is.EqualTo(GamePhase.Witch));
                        host.Pump(); // Both queued commands cross the same authority serialization point.
                        yield return Until(() => results.Any(r => r.CommandId == poison) &&
                            results.Any(r => r.CommandId == healing) &&
                            actor.LocalGameView.Witch?.DeathAvailable == false, host, guests);
                        Assert.That(results.Single(r => r.CommandId == poison).Status,
                            Is.EqualTo(GameCommandStatus.Accepted));
                        Assert.That(results.Single(r => r.CommandId == healing).Status,
                            Is.EqualTo(GameCommandStatus.Rejected));
                        Assert.That(actor.LocalGameView.Witch.LifeAvailable, Is.True,
                            "The second concurrent potion must not be consumed");
                    }
                    finally
                    { bootstrap.enabled = automaticPump; actor.GameResultChanged -= results.Add; }
                }

                yield return Until(() => guests.All(g => g.LocalGameView.Phase == GamePhase.NightEndTransition),
                    host, guests);
                Assert.That(actor.LocalGameView.Witch.CanAct, Is.False);
                foreach (var peer in guests.Append(host).Where(p => p != actor))
                    Assert.That(peer.LocalGameView.Witch == null, Is.True, "Only the Witch receives her private view");
                foreach (var wolf in wolves)
                    Assert.That(wolf.LocalGameView.WolfResult == host.LocalPlayerId, Is.True,
                        "The collective announcement must not reveal a rescue");
                clock.NowSeconds = 129;
                yield return Until(() => guests.All(g => g.LocalGameView.Phase == GamePhase.PreDay), host, guests);
                foreach (var peer in guests.Append(host))
                {
                    var seats = peer.LocalGameView.Seats;
                    Assert.That(seats.Single(s => s.PlayerId == host.LocalPlayerId).Alive, Is.EqualTo(!guestActs));
                    if (guestActs)
                    {
                        Assert.That(seats.Single(s => s.PlayerId == target).Alive, Is.False);
                        Assert.That(seats.Where(s => !s.Alive).All(s => s.DeathReason == "Night"), Is.True);
                    }
                }
            }
            finally
            {
                if (mouse != null) InputSystem.RemoveDevice(mouse);
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                if (nativeMouse != null) InputSystem.EnableDevice(nativeMouse);
                if (nativeKeyboard != null) InputSystem.EnableDevice(nativeKeyboard);
                InputSystem.settings.updateMode = originalUpdateMode;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = originalEditorInput;
#endif
                foreach (var guest in guests) guest.Dispose(); host.Dispose();
            }
        }
    }
}
