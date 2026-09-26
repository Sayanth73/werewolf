using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    // Internal authority fixtures only. None of these tests admits Witch through production TLS.
    public sealed class GameWitchEdgeTests
    {
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }
        sealed class Random : IGameRandom { public int NextExclusive(int upperBound) => 0; }

        static PropertyInfo Property(string name) => typeof(GameState).GetProperty(name,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        static T Get<T>(GameState state, string name) => (T)Property(name).GetValue(state);
        static void Set<T>(GameState state, string name, T value) => Property(name).SetValue(state, value);
        static IList Pending(GameState state) => Get<IList>(state, "PendingDeaths");
        static object Person(GameState state, Guid id) => Get<IEnumerable>(state, "Participants")
            .Cast<object>().Single(p => (Guid)p.GetType().GetField("Id").GetValue(p) == id);
        static void Field(object subject, string name, object value) => subject.GetType().GetField(name).SetValue(subject, value);
        static T Field<T>(object subject, string name) => (T)subject.GetType().GetField(name).GetValue(subject);
        static void Death(GameState state, Guid target, string reason)
        {
            var type = typeof(GameState).Assembly.GetType("Werewolf.Game.GamePendingDeath");
            var death = Activator.CreateInstance(type);
            Field(death, "TargetId", target);
            Field(death, "NightNumber", state.NightNumber);
            Field(death, "Reason", reason);
            Pending(state).Add(death);
        }
        static int Deaths(GameState state, Guid target) => Pending(state).Cast<object>()
            .Count(d => Field<Guid>(d, "TargetId") == target);
        static GameCommand Action((GameRules rules, Clock clock, PlayerPresence[] roster, Guid session) f,
            GameCommandKind kind, Guid? target, long sequence = 2, Guid? commandId = null) =>
            new GameCommand(f.session, f.rules.State.GameId, f.rules.State.TurnId,
                commandId ?? Guid.NewGuid(), sequence, kind, target);
        static void Resume(GameRules rules, Guid successor) => typeof(GameRules)
            .GetMethod("CompleteSuccession", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(rules, new object[] { (Guid?)successor });

        static (GameRules rules, Clock clock, PlayerPresence[] roster, Guid session) Fixture(
            Guid? victim = null, bool withWolfAttack = true)
        {
            var roster = Enumerable.Range(0, 6)
                .Select(i => new PlayerPresence(Guid.NewGuid(), "Joueur" + i, i)).ToArray();
            var session = Guid.NewGuid(); var clock = new Clock();
            var rules = new GameRules(session, roster[0].PlayerId, clock, new Random());
            Assert.That(rules.TryStart(roster[0].PlayerId, roster,
                new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start)).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            var state = rules.State;
            for (var i = 0; i < roster.Length; i++)
            {
                var p = Person(state, roster[i].PlayerId);
                Field(p, "Role", i == 0 ? GameRole.Witch : i == 1 ? GameRole.Wolf : GameRole.Villager);
                Field(p, "Camp", i == 1 ? GameCamp.Wolves : GameCamp.Village);
            }
            Set(state, "Phase", GamePhase.Witch);
            Set(state, "Deadline", 130d);
            Set(state, "NightRoleIndex", 3);
            Set(state, "Revision", 2L);
            if (withWolfAttack)
            {
                var attacked = victim ?? roster[0].PlayerId;
                Set(state, "WolfResult", (Guid?)attacked);
                Death(state, attacked, "Wolves");
            }
            return (rules, clock, roster, session);
        }

        [Test]
        public void ExactDeadlineRejectsBeforeTickAndDoesNotConsumeLife()
        {
            var f = Fixture(); var witch = f.roster[0].PlayerId;
            f.clock.NowSeconds = 130;
            var rejected = f.rules.Apply(witch, Action(f, GameCommandKind.HealWolfVictim, witch));
            Assert.That(rejected.Status, Is.EqualTo(GameCommandStatus.Rejected));
            Assert.That(rejected.Error, Is.EqualTo(GameCommandError.TurnClosed));
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.Witch));
            Assert.That(Get<bool>(f.rules.State, "WitchLifeUsed"), Is.False);
            Assert.That(Deaths(f.rules.State, witch), Is.EqualTo(1));
            f.rules.Tick();
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.NightEndTransition));
            Assert.That(f.rules.State.Deadline, Is.EqualTo(133).Within(.001));
        }

        [Test]
        public void InvalidTargetsAndAbsentAttackLeaveTurnOpenForAnotherChoice()
        {
            var f = Fixture(); var witch = f.roster[0].PlayerId;
            var unknown = Guid.NewGuid();
            var wrongLife = f.rules.Apply(witch, Action(f, GameCommandKind.HealWolfVictim,
                f.roster[2].PlayerId, 2));
            var unknownPoison = f.rules.Apply(witch, Action(f, GameCommandKind.PoisonTarget, unknown, 3));
            Assert.That(wrongLife.Error, Is.EqualTo(GameCommandError.InvalidTarget));
            Assert.That(unknownPoison.Error, Is.EqualTo(GameCommandError.InvalidTarget));
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.Witch));
            Assert.That(Get<bool>(f.rules.State, "WitchLifeUsed"), Is.False);
            Assert.That(Get<bool>(f.rules.State, "WitchDeathUsed"), Is.False);
            Assert.That(f.rules.Apply(witch, Action(f, GameCommandKind.PoisonTarget,
                f.roster[3].PlayerId, 4)).Status, Is.EqualTo(GameCommandStatus.Accepted));

            var absent = Fixture(withWolfAttack: false);
            var noVictim = absent.rules.Apply(absent.roster[0].PlayerId,
                Action(absent, GameCommandKind.HealWolfVictim, absent.roster[0].PlayerId));
            Assert.That(noVictim.Error, Is.EqualTo(GameCommandError.InvalidTarget));
            Assert.That(Get<bool>(absent.rules.State, "WitchLifeUsed"), Is.False);
            Assert.That(absent.rules.State.Phase, Is.EqualTo(GamePhase.Witch));
            Assert.That(absent.rules.Apply(absent.roster[0].PlayerId,
                Action(absent, GameCommandKind.PassWitch, null, 3)).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
        }

        [Test]
        public void DeadDisconnectedAndAlreadyCondemnedTargetsRejectWithoutPoisonCost()
        {
            var f = Fixture(); var witch = f.roster[0].PlayerId;
            Field(Person(f.rules.State, f.roster[2].PlayerId), "Alive", false);
            Field(Person(f.rules.State, f.roster[3].PlayerId), "Connected", false);
            Assert.That(f.rules.Apply(witch, Action(f, GameCommandKind.PoisonTarget,
                f.roster[2].PlayerId, 2)).Error, Is.EqualTo(GameCommandError.InvalidTarget));
            Assert.That(f.rules.Apply(witch, Action(f, GameCommandKind.PoisonTarget,
                f.roster[3].PlayerId, 3)).Error, Is.EqualTo(GameCommandError.InvalidTarget));
            Assert.That(f.rules.Apply(witch, Action(f, GameCommandKind.PoisonTarget,
                witch, 4)).Error, Is.EqualTo(GameCommandError.AlreadyCondemned));
            Assert.That(Get<bool>(f.rules.State, "WitchDeathUsed"), Is.False);
            Assert.That(Get<int>(f.rules.State, "WitchUsedNight"), Is.Not.EqualTo(1));
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.Witch));
            Assert.That(f.rules.Apply(f.roster[4].PlayerId, Action(f,
                GameCommandKind.PoisonTarget, f.roster[5].PlayerId, 2)).Error,
                Is.EqualTo(GameCommandError.Forbidden));
            Assert.That(f.rules.Apply(witch, Action(f, GameCommandKind.PoisonTarget,
                f.roster[4].PlayerId, 5)).Status, Is.EqualTo(GameCommandStatus.Accepted));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void DeadOrDisconnectedWitchCannotSpendPotionOrCloseTurn(bool dead)
        {
            var f = Fixture(); var witch = f.roster[0].PlayerId;
            Field(Person(f.rules.State, witch), dead ? "Alive" : "Connected", false);
            var rejected = f.rules.Apply(witch, Action(f, GameCommandKind.HealWolfVictim, witch));
            Assert.That(rejected.Status, Is.EqualTo(GameCommandStatus.Rejected));
            Assert.That(rejected.Error, Is.EqualTo(GameCommandError.Forbidden));
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.Witch));
            Assert.That(Deaths(f.rules.State, witch), Is.EqualTo(1));
            Assert.That(Get<bool>(f.rules.State, "WitchLifeUsed"), Is.False);
            Assert.That(Get<bool>(f.rules.State, "WitchDeathUsed"), Is.False);
            Assert.That(Get<int>(f.rules.State, "WitchUsedNight"), Is.Not.EqualTo(1));
        }

        [TestCase("session")]
        [TestCase("game")]
        [TestCase("turn")]
        public void StaleIdentityCannotSpendPotionOrCloseTurn(string staleField)
        {
            var f = Fixture(); var witch = f.roster[0].PlayerId;
            var state = f.rules.State;
            var command = new GameCommand(staleField == "session" ? Guid.NewGuid() : f.session,
                staleField == "game" ? Guid.NewGuid() : state.GameId,
                staleField == "turn" ? state.TurnId - 1 : state.TurnId,
                Guid.NewGuid(), 2, GameCommandKind.HealWolfVictim, witch);
            var rejected = f.rules.Apply(witch, command);
            Assert.That(rejected.Status, Is.EqualTo(GameCommandStatus.Rejected));
            Assert.That(rejected.Error, Is.EqualTo(GameCommandError.TurnClosed));
            Assert.That(state.Phase, Is.EqualTo(GamePhase.Witch));
            Assert.That(Deaths(state, witch), Is.EqualTo(1));
            Assert.That(Get<bool>(state, "WitchLifeUsed"), Is.False);
            Assert.That(Get<bool>(state, "WitchDeathUsed"), Is.False);
            Assert.That(Get<int>(state, "WitchUsedNight"), Is.Not.EqualTo(1));
        }

        [Test]
        public void SelfPoisonIsLegalAndDuplicateAckCannotSpendSecondPotion()
        {
            var f = Fixture(withWolfAttack: false); var witch = f.roster[0].PlayerId;
            var command = Action(f, GameCommandKind.PoisonTarget, witch);
            var accepted = f.rules.Apply(witch, command);
            Assert.That(accepted.Status, Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(Get<bool>(f.rules.State, "WitchDeathUsed"), Is.True);
            Assert.That(Deaths(f.rules.State, witch), Is.EqualTo(1));
            var duplicate = f.rules.Apply(witch, command);
            Assert.That(duplicate.Status, Is.EqualTo(accepted.Status));
            Assert.That(duplicate.Revision, Is.EqualTo(accepted.Revision));
            Assert.That(Deaths(f.rules.State, witch), Is.EqualTo(1));
            Assert.That(f.rules.Apply(witch, Action(f, GameCommandKind.HealWolfVictim,
                witch, 3)).Error, Is.EqualTo(GameCommandError.TurnClosed));
            Assert.That(Get<bool>(f.rules.State, "WitchLifeUsed"), Is.False);

            var healing = Fixture(); var healer = healing.roster[0].PlayerId;
            Assert.That(healing.rules.Apply(healer, Action(healing,
                GameCommandKind.HealWolfVictim, healer)).Status, Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(healing.rules.Apply(healer, Action(healing,
                GameCommandKind.PoisonTarget, healing.roster[1].PlayerId, 3)).Error,
                Is.EqualTo(GameCommandError.TurnClosed));
            Assert.That(Get<bool>(healing.rules.State, "WitchDeathUsed"), Is.False);
        }

        [Test]
        public void LaterNightKeepsSpentLifeButStillOffersTurnAndVictimKnowledge()
        {
            var f = Fixture(); var witch = f.roster[0].PlayerId;
            Assert.That(f.rules.Apply(witch, Action(f, GameCommandKind.HealWolfVictim,
                witch)).Status, Is.EqualTo(GameCommandStatus.Accepted));
            f.clock.NowSeconds = 506; f.rules.Tick();
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.Witch));
            Assert.That(f.rules.State.NightNumber, Is.EqualTo(2));
            Assert.That(Get<bool>(f.rules.State, "WitchLifeUsed"), Is.True);
            Assert.That(f.rules.Project(witch).Witch.CanAct, Is.True);
            Assert.That(f.rules.Project(witch).Witch.LifeAvailable, Is.False);
            Assert.That(f.rules.Project(witch).Witch.DeathAvailable, Is.True);
            Death(f.rules.State, witch, "Wolves");
            Set(f.rules.State, "Revision", Get<long>(f.rules.State, "Revision") + 1);
            Assert.That(f.rules.Project(witch).Witch.WolfVictimId, Is.EqualTo(witch));
            Assert.That(f.rules.Apply(witch, Action(f, GameCommandKind.HealWolfVictim,
                witch, 3)).Error, Is.EqualTo(GameCommandError.ResourceUnavailable));
            Set(f.rules.State, "WitchDeathUsed", true);
            Set(f.rules.State, "Revision", Get<long>(f.rules.State, "Revision") + 1);
            Assert.That(f.rules.Project(witch).Witch.CanAct, Is.True,
                "A living Witch keeps her turn with both potions spent");
            Assert.That(f.rules.Project(witch).Witch.WolfVictimId, Is.EqualTo(witch));
            Assert.That(f.rules.Apply(witch, Action(f, GameCommandKind.PassWitch,
                null, 4)).Status, Is.EqualTo(GameCommandStatus.Accepted));
        }

        [Test]
        public void DeadWitchGetsNoNewWolfVictimAndLivingWitchLearnsOnlyOnHerTurn()
        {
            var f = Fixture(withWolfAttack: false); var witch = f.roster[0].PlayerId;
            var victim = f.roster[2].PlayerId;
            Set(f.rules.State, "NightNumber", 2);
            Set(f.rules.State, "Phase", GamePhase.RoleTransition);
            Set(f.rules.State, "PendingRole", GamePhase.Witch);
            Death(f.rules.State, victim, "Wolves");
            var beforeTurn = GameProjection.ForRecipient(f.rules.State, witch, 7, f.clock);
            Assert.That(beforeTurn.Witch.WolfVictimId.HasValue, Is.False,
                "The attack must not reach the Witch before her individual turn");
            Set(f.rules.State, "Phase", GamePhase.Witch);
            var awake = GameProjection.ForRecipient(f.rules.State, witch, 7, f.clock);
            Assert.That(awake.Witch.WolfVictimId == victim, Is.True);
            Field(Person(f.rules.State, witch), "Alive", false);
            Pending(f.rules.State).Clear();
            var deadWithoutAttack = GameProjection.ForRecipient(f.rules.State, witch, 7, f.clock);
            Death(f.rules.State, victim, "Wolves");
            var deadWithAttack = GameProjection.ForRecipient(f.rules.State, witch, 7, f.clock);
            Assert.That(deadWithAttack.Witch.WolfVictimId.HasValue, Is.False);
            Assert.That(deadWithAttack.Witch.CanAct, Is.False);
            Assert.That(GameProjection.SemanticallyEqual(deadWithoutAttack, deadWithAttack), Is.True);
            Assert.That(GameWire.WriteView(deadWithoutAttack)
                .SequenceEqual(GameWire.WriteView(deadWithAttack)), Is.True,
                "A dead Witch's DTO and bytes must not change solely for a new private attack");
        }

        [Test]
        public void CaptainSuccessionPreservesWitchDeadlineAndNeverReopensAcceptedAction()
        {
            var f = Fixture(); var witch = f.roster[0].PlayerId;
            Set(f.rules.State, "CaptainId", (Guid?)f.roster[2].PlayerId);
            f.rules.Disconnect(f.roster[2].PlayerId);
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.CaptainSuccession));
            Assert.That(f.rules.Project(witch).Witch.CanAct, Is.False);
            f.clock.NowSeconds = 104;
            Resume(f.rules, f.roster[3].PlayerId);
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.Witch));
            Assert.That(f.rules.State.Deadline, Is.EqualTo(130).Within(.001));
            Assert.That(f.rules.Apply(witch, Action(f, GameCommandKind.HealWolfVictim,
                witch)).Status, Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.NightEndTransition));
            Assert.That(f.rules.State.Deadline, Is.EqualTo(107).Within(.001));
            f.clock.NowSeconds = 105;
            f.rules.Disconnect(f.roster[3].PlayerId);
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.CaptainSuccession));
            f.clock.NowSeconds = 106;
            Resume(f.rules, f.roster[4].PlayerId);
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.NightEndTransition));
            Assert.That(f.rules.State.Deadline, Is.EqualTo(107).Within(.001));
            Assert.That(Get<bool>(f.rules.State, "WitchLifeUsed"), Is.True);
            Assert.That(Get<int>(f.rules.State, "WitchUsedNight"), Is.EqualTo(1));
            Assert.That(f.rules.Project(witch).Witch.CanAct, Is.False);
        }

        [Test]
        public void ExpiredSuccessionOrMissingWitchAdvancesOnceWithoutFreeTime()
        {
            var expired = Fixture(); var witch = expired.roster[0].PlayerId;
            Set(expired.rules.State, "CaptainId", (Guid?)expired.roster[2].PlayerId);
            expired.rules.Disconnect(expired.roster[2].PlayerId);
            expired.clock.NowSeconds = 135;
            Resume(expired.rules, expired.roster[3].PlayerId);
            Assert.That(expired.rules.State.Phase, Is.EqualTo(GamePhase.NightEndTransition));
            Assert.That(expired.rules.State.Deadline, Is.EqualTo(138).Within(.001));
            Assert.That(Get<bool>(expired.rules.State, "WitchLifeUsed"), Is.False);
            Assert.That(expired.rules.Project(witch).Witch.CanAct, Is.False);

            var missing = Fixture();
            Set(missing.rules.State, "CaptainId", (Guid?)missing.roster[2].PlayerId);
            missing.rules.Disconnect(missing.roster[2].PlayerId);
            missing.clock.NowSeconds = 104;
            missing.rules.Disconnect(missing.roster[0].PlayerId);
            Resume(missing.rules, missing.roster[3].PlayerId);
            Assert.That(missing.rules.State.Phase, Is.EqualTo(GamePhase.NightEndTransition));
            Assert.That(missing.rules.State.Deadline, Is.EqualTo(107).Within(.001));
            Assert.That(missing.rules.Project(missing.roster[0].PlayerId).Witch.CanAct, Is.False);
            Assert.That(Get<bool>(missing.rules.State, "WitchLifeUsed"), Is.False);
        }

        [Test]
        public void LastWitchAndLastWolfDieAtSameDawnForDraw()
        {
            var f = Fixture(); var witch = f.roster[0].PlayerId; var wolf = f.roster[1].PlayerId;
            for (var i = 2; i < 6; i++) Field(Person(f.rules.State, f.roster[i].PlayerId), "Alive", false);
            Assert.That(f.rules.Apply(witch, Action(f, GameCommandKind.PoisonTarget,
                wolf)).Status, Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.NightEndTransition));
            f.clock.NowSeconds = 103; f.rules.Tick();
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.Result));
            Assert.That(f.rules.State.Outcome, Is.EqualTo(GameOutcome.Draw));
            Assert.That(f.rules.Project(witch).Seats.Single(s => s.PlayerId == witch).Alive, Is.False);
            Assert.That(f.rules.Project(wolf).Seats.Single(s => s.PlayerId == wolf).Alive, Is.False);
        }

        [Test]
        public void ReturnToLobbyAndNewGameResetBothPotionsAndOldIntent()
        {
            var f = Fixture(); var witch = f.roster[0].PlayerId;
            var old = Action(f, GameCommandKind.HealWolfVictim, witch);
            Assert.That(f.rules.Apply(witch, old).Status, Is.EqualTo(GameCommandStatus.Accepted));
            var oldGameId = f.rules.State.GameId;
            Set(f.rules.State, "Phase", GamePhase.Result);
            Assert.That(f.rules.ReturnToLobby(witch,
                new GameCommand(f.session, oldGameId, f.rules.State.TurnId,
                    Guid.NewGuid(), 3, GameCommandKind.ReturnToLobby)), Is.True);
            Assert.That(f.rules.TryStart(witch, f.roster,
                new GameCommand(f.session, Guid.Empty, 0, Guid.NewGuid(), 4,
                    GameCommandKind.Start)).Status, Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(f.rules.State.GameId, Is.Not.EqualTo(oldGameId));
            Assert.That(Get<bool>(f.rules.State, "WitchLifeUsed"), Is.False);
            Assert.That(Get<bool>(f.rules.State, "WitchDeathUsed"), Is.False);
            Assert.That(Get<int>(f.rules.State, "WitchUsedNight"), Is.Not.EqualTo(f.rules.State.NightNumber));
            var stale = new GameCommand(f.session, oldGameId, old.TurnId,
                Guid.NewGuid(), 5, GameCommandKind.HealWolfVictim, witch);
            Assert.That(f.rules.Apply(witch, stale).Status, Is.EqualTo(GameCommandStatus.Rejected));
            Assert.That(Get<bool>(f.rules.State, "WitchLifeUsed"), Is.False);
        }

        [Test]
        public void InternalWolvesAndWitchDeathReasonsProduceSameThirdPartyDtoAndBytes()
        {
            var f = Fixture(withWolfAttack: false);
            var state = f.rules.State; var dead = f.roster[2].PlayerId; var observer = f.roster[3].PlayerId;
            var person = Person(state, dead);
            Field(person, "Alive", false);
            Set(state, "Phase", GamePhase.PreDay);
            Set(state, "Deadline", 135d);
            Field(person, "DeathReason", "Wolves");
            var wolves = GameProjection.ForRecipient(state, observer, 7, f.clock);
            Field(person, "DeathReason", "Witch");
            var witch = GameProjection.ForRecipient(state, observer, 7, f.clock);
            Assert.That(wolves.Seats.Single(s => s.PlayerId == dead).DeathReason, Is.EqualTo("Night"));
            Assert.That(witch.Seats.Single(s => s.PlayerId == dead).DeathReason, Is.EqualTo("Night"));
            Assert.That(GameProjection.SemanticallyEqual(wolves, witch), Is.True);
            Assert.That(GameWire.WriteView(wolves).SequenceEqual(GameWire.WriteView(witch)), Is.True,
                "A third party must not distinguish the two internal nocturnal causes on the wire");
        }
    }
}
