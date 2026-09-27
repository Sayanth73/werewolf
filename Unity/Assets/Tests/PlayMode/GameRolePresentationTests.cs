using System;
using System.Collections;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Werewolf.Game;
using Werewolf.Multiplayer;
using Werewolf.Phase01;

namespace Werewolf.Game.Tests
{
    public sealed class GameRolePresentationTests
    {
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }
        sealed class Random : IGameRandom
        { int next; public int NextExclusive(int upperBound) => next++ % upperBound; }
        sealed class NoShuffle : IGameRandom
        { public int NextExclusive(int upperBound) => upperBound - 1; }
        sealed class WolfAtHost : IGameRandom
        { public int NextExclusive(int upperBound) => upperBound == 3 ? 0 : upperBound - 1; }
        sealed class AlwaysZero : IGameRandom
        { public int NextExclusive(int upperBound) => 0; }

        static (GameRules rules, Clock clock, PlayerPresence[] roster) Start()
        {
            var roster = Enumerable.Range(0, 6)
                .Select(i => new PlayerPresence(Guid.NewGuid(), "Joueur" + i, i)).ToArray();
            var clock = new Clock(); var session = Guid.NewGuid();
            var rules = new GameRules(session, roster[0].PlayerId, clock, new Random());
            var composition = new GameComposition(1, 2, 1, 1, 1, CompositionMode.Custom);
            var result = rules.TryStart(roster[0].PlayerId, roster, composition,
                new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start));
            Assert.That(result.Status, Is.EqualTo(GameCommandStatus.Accepted));
            return (rules, clock, roster);
        }

        static GameView[] Views(GameRules rules, PlayerPresence[] roster) =>
            roster.Select(p => rules.Project(p.PlayerId)).ToArray();

        static (GameRules rules, Clock clock, PlayerPresence[] roster, Guid session) StartSimple()
        {
            var roster = Enumerable.Range(0, 6)
                .Select(i => new PlayerPresence(Guid.NewGuid(), "Joueur" + i, i)).ToArray();
            var clock = new Clock(); var session = Guid.NewGuid();
            var rules = new GameRules(session, roster[0].PlayerId, clock, new AlwaysZero());
            Assert.That(rules.TryStart(roster[0].PlayerId, roster,
                new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start))
                .Status, Is.EqualTo(GameCommandStatus.Accepted));
            return (rules, clock, roster, session);
        }

        static void AssertNightPermissions(GameView[] views, GameRole? awake)
        {
            foreach (var view in views)
            {
                var canSee = awake.HasValue && view.Role == awake.Value;
                Assert.That(view.VisiblePlayerIds.Count, Is.EqualTo(canSee ? 5 : 0), view.Role.ToString());
                Assert.That(view.IsAsleep, Is.EqualTo(!canSee), view.Role.ToString());
                Assert.That(view.CanSeeGaze, Is.EqualTo(canSee), view.Role.ToString());
                if (!canSee) Assert.That(view.EligibleTargets, Is.Empty, view.Role.ToString());
            }
        }

        [Test]
        public void RoleTransitionsWakeOnlyTheAuthorizedRecipient()
        {
            var (rules, clock, roster) = Start();
            AssertNightPermissions(Views(rules, roster), null);
            clock.NowSeconds = 110; rules.Tick();
            Assert.That(rules.State.Phase, Is.EqualTo(GamePhase.RoleTransition));
            AssertNightPermissions(Views(rules, roster), null);
            clock.NowSeconds = 113; rules.Tick();
            Assert.That(rules.State.Phase, Is.EqualTo(GamePhase.Seer));
            AssertNightPermissions(Views(rules, roster), GameRole.Seer);
            clock.NowSeconds = 131; rules.Tick();
            Assert.That(rules.State.Phase, Is.EqualTo(GamePhase.Wolves));
            AssertNightPermissions(Views(rules, roster), GameRole.Wolf);
            clock.NowSeconds = 164; rules.Tick();
            Assert.That(rules.State.Phase, Is.EqualTo(GamePhase.Witch));
            AssertNightPermissions(Views(rules, roster), GameRole.Witch);
            clock.NowSeconds = 197; rules.Tick();
            Assert.That(rules.State.Phase, Is.EqualTo(GamePhase.PreDay));
            foreach (var view in Views(rules, roster))
            {
                Assert.That(view.ScenePeriod, Is.EqualTo(ScenePeriod.Day));
                Assert.That(view.VisiblePlayerIds.Count, Is.EqualTo(5));
            }
        }

        [Test]
        public void DeadCaptainDaySuccessionShowsOnlyLivingBodiesWithoutRestoringGaze()
        {
            var (rules, clock, roster, session) = StartSimple();
            var captain = roster[0].PlayerId;
            clock.NowSeconds = 148; rules.Tick();
            Assert.That(rules.Apply(captain, new GameCommand(session, rules.State.GameId,
                rules.State.TurnId, Guid.NewGuid(), 2, GameCommandKind.ChooseTarget, captain))
                .Status, Is.EqualTo(GameCommandStatus.Accepted));
            clock.NowSeconds = 328; rules.Tick();
            Assert.That(rules.Apply(roster[1].PlayerId, new GameCommand(session, rules.State.GameId,
                rules.State.TurnId, Guid.NewGuid(), 2, GameCommandKind.ChooseTarget, captain))
                .Status, Is.EqualTo(GameCommandStatus.Accepted));
            clock.NowSeconds = 508; rules.Tick();
            var dead = rules.Project(captain);
            Assert.That(dead.Phase, Is.EqualTo(GamePhase.CaptainSuccession));
            Assert.That(dead.ScenePeriod, Is.EqualTo(ScenePeriod.Day));
            Assert.That(dead.Seats.Single(s => s.PlayerId == captain).Alive, Is.False);
            Assert.That(dead.VisiblePlayerIds.Count, Is.EqualTo(5));
            Assert.That(dead.CanSeeGaze, Is.True);
            Assert.That(dead.CanSendGaze, Is.False);
            Assert.That(dead.IsAsleep, Is.False);
            foreach (var living in Views(rules, roster).Where(v => v.SelfId != captain))
            {
                Assert.That(living.VisiblePlayerIds.Contains(captain), Is.False);
                Assert.That(living.VisiblePlayerIds.Count, Is.EqualTo(4));
            }
        }

        [Test]
        public void NightSuccessionSleepsWolvesAndDeadCaptainWithoutNewTargets()
        {
            var (rules, clock, roster, session) = StartSimple();
            var captain = roster[0].PlayerId;
            clock.NowSeconds = 148; rules.Tick();
            Assert.That(rules.Apply(captain, new GameCommand(session, rules.State.GameId,
                rules.State.TurnId, Guid.NewGuid(), 2, GameCommandKind.ChooseTarget, captain))
                .Status, Is.EqualTo(GameCommandStatus.Accepted));
            clock.NowSeconds = 328; rules.Tick();
            clock.NowSeconds = 516; rules.Tick();
            Assert.That(rules.State.Phase, Is.EqualTo(GamePhase.Wolves));
            Assert.That(Views(rules, roster).Any(v => v.Role == GameRole.Wolf &&
                v.VisiblePlayerIds.Count == 5), Is.True);
            clock.NowSeconds = 520; rules.Disconnect(captain);
            Assert.That(rules.State.Phase, Is.EqualTo(GamePhase.CaptainSuccession));
            foreach (var view in Views(rules, roster))
            {
                Assert.That(view.ScenePeriod, Is.EqualTo(ScenePeriod.Night));
                Assert.That(view.IsAsleep, Is.True);
                Assert.That(view.VisiblePlayerIds, Is.Empty);
                Assert.That(view.CanSeeGaze || view.CanSendGaze, Is.False);
                if (view.SelfId != captain) Assert.That(view.EligibleTargets, Is.Empty);
            }
        }

        [UnityTest]
        public IEnumerator NightVeilTakesThreeSecondsAndRetargetsFromDisplayedOpacity()
        {
            var (rules, clock, roster) = Start();
            var world = UnityEngine.Object.FindFirstObjectByType<LightingPreview>();
            if (world != null) world.gameObject.SetActive(false); // Legacy fallback only.
            var owner = new GameObject("Presentation test");
            var prefs = new LobbyUiPreferences(true);
            prefs.SetReduceMotion(false);
            var presenter = owner.AddComponent<GamePresenter>();
            try
            {
                presenter.Initialize(null, prefs);
                var veil = owner.GetComponentsInChildren<Image>(true)
                    .Single(image => image.gameObject.name == "Voile de nuit");
                presenter.SendMessage("OnView", rules.Project(roster[0].PlayerId));
                yield return new WaitForSecondsRealtime(.4f);
                Assert.That(veil.color.a, Is.InRange(.04f, .24f),
                    "A three-second veil must still be early in its entrance after 0.4 s");
                var shown = veil.color.a;
                clock.NowSeconds = 197; rules.Tick();
                Assert.That(rules.State.Phase, Is.EqualTo(GamePhase.PreDay));
                presenter.SendMessage("OnView", rules.Project(roster[0].PlayerId));
                Assert.That(veil.color.a, Is.EqualTo(shown).Within(.001f),
                    "Retargeting begins at the displayed opacity, without a jump");
                yield return new WaitForSecondsRealtime(.1f);
                Assert.That(veil.color.a, Is.LessThan(shown));
                prefs.SetReduceMotion(true);
                yield return null;
                Assert.That(veil.color.a, Is.EqualTo(0).Within(.001f));
                prefs.SetReduceMotion(false);
                yield return null;
                Assert.That(veil.color.a, Is.EqualTo(0).Within(.001f),
                    "Re-enabling motion must not replay an obsolete segment");
            }
            finally
            {
                UnityEngine.Object.Destroy(owner); prefs.SetReduceMotion(false);
                if (world != null) world.gameObject.SetActive(true);
            }
        }

        [UnityTest]
        public IEnumerator PublicLightFollowsPeriodWithoutRestartingOrChangingPrivateVisibility()
        {
            yield return SceneManager.LoadSceneAsync("Campfire"); yield return null;
            var world = UnityEngine.Object.FindFirstObjectByType<LightingPreview>();
            Assert.That(world, Is.Not.Null);
            world.enabled = false;
            world.TransitionTo(LightMoment.Day, 0);
            var (rules, clock, roster) = Start();
            var owner = new GameObject("Public light binding test");
            var prefs = new LobbyUiPreferences(true);
            prefs.SetReduceMotion(false);
            var presenter = owner.AddComponent<GamePresenter>();
            try
            {
                presenter.Initialize(null, prefs);
                var projected = rules.Project(roster[0].PlayerId);
                var permitted = projected.VisiblePlayerIds.ToArray();
                presenter.SendMessage("OnView", projected);
                Assert.That(world.TargetMoment, Is.EqualTo(LightMoment.Night));
                world.Tick(2f);
                var progress = world.TransitionProgress;
                presenter.SendMessage("OnView", projected);
                Assert.That(world.TransitionProgress, Is.EqualTo(progress));
                var veil = owner.GetComponentsInChildren<Image>(true).Single(x => x.name == "Voile de nuit");
                Assert.That(veil.color.a, Is.Zero, "No second dark overlay on the real night lighting");
                CollectionAssert.AreEqual(permitted, rules.Project(roster[0].PlayerId).VisiblePlayerIds);
                prefs.SetReduceMotion(true);
                Assert.That(world.IsTransitioning, Is.False);
                clock.NowSeconds = 197; rules.Tick();
                presenter.SendMessage("OnView", rules.Project(roster[0].PlayerId));
                Assert.That(world.TargetMoment, Is.EqualTo(LightMoment.Day));
                Assert.That(world.IsTransitioning, Is.False);
            }
            finally
            {
                UnityEngine.Object.Destroy(owner); prefs.SetReduceMotion(false);
                world.enabled = true;
            }
        }

        [UnityTest]
        public IEnumerator ReceivedVerdictRemainsReadableAfterHostClosesFromDiscussion()
        {
            yield return SceneManager.LoadSceneAsync("Campfire"); yield return null;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<MultiplayerBootstrap>();
            bootstrap.StartMultiplayer(); yield return null;
            using (var host = new LobbySession())
            {
                host.GameRandomFactory = () => new NoShuffle();
                var opening = host.HostAsync(new HostOptions { Nickname = "Hôte", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                while (!opening.IsCompleted) yield return null;
                if (opening.IsFaulted) throw opening.Exception;
                var guests = new List<LobbySession>();
                try
                {
                    guests.Add(bootstrap.Session);
                    for (var i = 0; i < 5; i++)
                    {
                        var guest = i == 0 ? bootstrap.Session : new LobbySession();
                        if (i != 0) guests.Add(guest);
                        var joining = guest.JoinAsync(host.HostInvitation, "Invité" + i, CancellationToken.None);
                        var until = DateTime.UtcNow.AddSeconds(10);
                        while (!joining.IsCompleted && DateTime.UtcNow < until)
                        { host.Pump(); yield return null; }
                        Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                    }
                    Assert.That(host.TrySetComposition(new GameComposition(5, 1, 0, 0, 0,
                        CompositionMode.Custom)), Is.True);
                    Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                    var observer = bootstrap.Session;
                    var untilView = DateTime.UtcNow.AddSeconds(10);
                    while (guests.Any(g => g.LocalGameView == null) && DateTime.UtcNow < untilView)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(guests.All(g => g.LocalGameView != null), Is.True);
                    Assert.That(observer.LocalGameView.Role, Is.EqualTo(GameRole.Villager));
                    var wolf = guests.Single(g => g.LocalGameView.Role == GameRole.Wolf);
                    var leaving = wolf.LeaveAsync();
                    while (!leaving.IsCompleted) { host.Pump(); yield return null; }
                    untilView = DateTime.UtcNow.AddSeconds(10);
                    while (observer.LocalGameView?.Phase != GamePhase.Result && DateTime.UtcNow < untilView)
                    { host.Pump(); yield return null; }
                    Assert.That(observer.LocalGameView.Phase, Is.EqualTo(GamePhase.Result));
                    Assert.That(observer.LocalGameView.Outcome, Is.EqualTo(GameOutcome.Village));
                    var menu = bootstrap.Menu;
                    Assert.That(menu.ScreenName, Is.EqualTo("Partie"));
                    host.Dispose();
                    untilView = DateTime.UtcNow.AddSeconds(10);
                    while (observer.State != LobbyState.Failed && DateTime.UtcNow < untilView)
                        yield return null;
                    Assert.That(observer.Error, Is.EqualTo(LobbyError.HostClosed));
                    Assert.That(observer.LocalGameView?.Outcome, Is.EqualTo(GameOutcome.Village));
                    menu.TryOpenDiscussion(); yield return null;
                    Assert.That(menu.ScreenName, Is.EqualTo("Discussion"),
                        "Already received result must not be replaced by connection-loss screen");
                    Assert.That(observer.LocalGameView?.Outcome, Is.EqualTo(GameOutcome.Village));
                }
                finally
                {
                    foreach (var guest in guests.Where(g => g != bootstrap.Session)) guest.Dispose();
                }
            }
        }

        [UnityTest]
        public IEnumerator RevokedWolfViewHidesBodiesLabelsAndTargetsInSamePump()
        {
            yield return SceneManager.LoadSceneAsync("Campfire"); yield return null;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<MultiplayerBootstrap>();
            bootstrap.StartMultiplayer(); yield return null;
            var host = bootstrap.Session;
            var clock = new Clock();
            host.GameClockFactory = () => clock;
            host.GameRandomFactory = () => new WolfAtHost();
            var opening = host.HostAsync(new HostOptions { Nickname = "Hôte", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            var guests = new List<LobbySession>();
            try
            {
                for (var i = 0; i < 5; i++)
                {
                    var guest = new LobbySession(); guests.Add(guest);
                    var joining = guest.JoinAsync(host.HostInvitation, "Invité" + i, CancellationToken.None);
                    var until = DateTime.UtcNow.AddSeconds(10);
                    while (!joining.IsCompleted && DateTime.UtcNow < until)
                    { host.Pump(); yield return null; }
                    Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                }
                Assert.That(host.TrySetComposition(new GameComposition(1, 2, 1, 1, 1,
                    CompositionMode.Custom)), Is.True);
                var ring = UnityEngine.Object.FindFirstObjectByType<SeatRing>();
                var seated = UnityEngine.Object.FindFirstObjectByType<SeatedView>();
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                Assert.That(host.LocalGameView.Role, Is.EqualTo(GameRole.Wolf));
                var eye = Camera.main.transform.position;
                Assert.That(ring.Seats.Where(s => s.PlayerId != host.LocalPlayerId.ToString("N"))
                    .All(s => !s.Avatar.activeSelf), Is.True,
                    "First-night projection revokes bodies before the veil advances");
                Assert.That(Vector3.Distance(eye, Camera.main.transform.position), Is.LessThan(.001f));
                clock.NowSeconds = 131; host.Pump();
                Assert.That(host.LocalGameView.Phase, Is.EqualTo(GamePhase.Wolves));
                var menu = bootstrap.Menu;
                if (menu.ScreenName == "Carte") menu.SendMessage("Escape");
                Assert.That(menu.ScreenName, Is.EqualTo("Vue"));
                yield return null;
                Assert.That(ring.Seats.Where(s => s.PlayerId != host.LocalPlayerId.ToString("N"))
                    .All(s => s.Avatar.activeSelf), Is.True);
                var victim = host.LocalGameView.Seats.First(s => s.PlayerId != host.LocalPlayerId &&
                    s.RevealedRole == null).PlayerId;
                Assert.That(host.TryVote(victim, out _), Is.True);
                yield return null;
                Assert.That(bootstrap.SceneVote.Labels.Values.Any(label => label != null &&
                    label.gameObject.activeSelf), Is.True, "Wolf vote has a visible projected count");
                clock.NowSeconds = 164; host.Pump();
                Assert.That(host.LocalGameView.Phase, Is.EqualTo(GamePhase.Witch));
                Assert.That(host.LocalGameView.IsAsleep, Is.True);
                Assert.That(ring.Seats.Where(s => s.PlayerId != host.LocalPlayerId.ToString("N"))
                    .All(s => !s.Avatar.activeSelf), Is.True,
                    "Bodies must disappear in the same authoritative Pump");
                Assert.That(bootstrap.SceneVote.Labels.Values.All(label => label == null ||
                    !label.gameObject.activeSelf), Is.True,
                    "Vote labels must disappear with permission, before another frame");
                Assert.That(bootstrap.SceneVote.FocusedTargetId, Is.Null);
                Assert.That(bootstrap.SceneVote.ActivateFocusedTarget(), Is.False,
                    "The formerly visible seat cannot be clicked while asleep");
                Assert.That(Vector3.Distance(eye, Camera.main.transform.position), Is.LessThan(.001f),
                    "A power transition cannot move the seated camera");
                Assert.That(float.IsNaN(seated.Yaw), Is.False);
            }
            finally { foreach (var guest in guests) guest.Dispose(); host.Dispose(); }
        }

        [UnityTest]
        public IEnumerator HostLossBeforeVerdictClearsSceneAndCannotActivateAnOldTarget()
        {
            yield return SceneManager.LoadSceneAsync("Campfire"); yield return null;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<MultiplayerBootstrap>();
            bootstrap.StartMultiplayer(); yield return null;
            using (var host = new LobbySession())
            {
                var opening = host.HostAsync(new HostOptions { Nickname = "Hôte", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                while (!opening.IsCompleted) yield return null;
                if (opening.IsFaulted) throw opening.Exception;
                var guests = new List<LobbySession>();
                try
                {
                    guests.Add(bootstrap.Session);
                    for (var i = 0; i < 5; i++)
                    {
                        var guest = i == 0 ? bootstrap.Session : new LobbySession();
                        if (i != 0) guests.Add(guest);
                        var joining = guest.JoinAsync(host.HostInvitation, "Invité" + i, CancellationToken.None);
                        var until = DateTime.UtcNow.AddSeconds(10);
                        while (!joining.IsCompleted && DateTime.UtcNow < until)
                        { host.Pump(); yield return null; }
                        Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                    }
                    Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                    var observer = bootstrap.Session;
                    var untilView = DateTime.UtcNow.AddSeconds(10);
                    while (observer.LocalGameView == null && DateTime.UtcNow < untilView)
                    { host.Pump(); observer.Pump(); yield return null; }
                    Assert.That(observer.LocalGameView, Is.Not.Null);
                    var ring = UnityEngine.Object.FindFirstObjectByType<SeatRing>();
                    Assert.That(ring.Seats.Count, Is.EqualTo(6));
                    host.Dispose();
                    untilView = DateTime.UtcNow.AddSeconds(10);
                    while (observer.State != LobbyState.Failed && DateTime.UtcNow < untilView)
                    { observer.Pump(); yield return null; }
                    Assert.That(observer.Error, Is.EqualTo(LobbyError.HostClosed));
                    Assert.That(observer.WasGameInterrupted, Is.True);
                    Assert.That(observer.LocalGameView, Is.Null);
                    Assert.That(ring.Seats, Is.Empty,
                        "GameViewChanged(null) must clear old bodies without another render frame");
                    Assert.That(bootstrap.SceneVote.ActivateFocusedTarget(), Is.False);
                    Assert.That(bootstrap.Menu.SceneInputAllowed, Is.False);
                }
                finally
                { foreach (var guest in guests.Where(g => g != bootstrap.Session)) guest.Dispose(); }
            }
        }
    }
}
