using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class GameSeerTests
    {
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }
        sealed class Random : IGameRandom { public int NextExclusive(int upperBound) => 0; }

        // Internal authority fixture: controls exact phase/deadline without a TLS or Player claim.
        static (GameRules rules, Clock clock, PlayerPresence[] roster, Guid session) Fixture()
        {
            var roster = Enumerable.Range(0, 6)
                .Select(i => new PlayerPresence(Guid.NewGuid(), "Joueur" + i, i)).ToArray();
            var session = Guid.NewGuid(); var clock = new Clock();
            var rules = new GameRules(session, roster[0].PlayerId, clock, new Random());
            Assert.That(rules.TryStart(roster[0].PlayerId, roster,
                new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start)).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            var state = rules.State;
            var people = (IEnumerable)typeof(GameState).GetProperty("Participants",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(state);
            var seer = people.Cast<object>().First(p =>
                (Guid)p.GetType().GetField("Id").GetValue(p) == roster[0].PlayerId);
            seer.GetType().GetField("Role").SetValue(seer, GameRole.Seer);
            typeof(GameState).GetProperty("Phase").SetValue(state, GamePhase.Seer);
            typeof(GameState).GetProperty("Deadline").SetValue(state, 115d);
            typeof(GameState).GetProperty("NightRoleIndex", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(state, 1);
            typeof(GameState).GetProperty("Revision", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(state, 2L);
            return (rules, clock, roster, session);
        }

        static void SetState<T>(GameState state, string property, T value) =>
            typeof(GameState).GetProperty(property, BindingFlags.Instance | BindingFlags.Public |
                BindingFlags.NonPublic).SetValue(state, value);

        static int NightRoleIndex(GameState state) => (int)typeof(GameState)
            .GetProperty("NightRoleIndex", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(state);

        // This internal fixture resumes a succession without pretending that a disconnected
        // former Captain can send a production command over a closed TLS connection.
        static void ResumeSuccessionInternally(GameRules rules, Guid successor) =>
            typeof(GameRules).GetMethod("CompleteSuccession", BindingFlags.Instance |
                BindingFlags.NonPublic).Invoke(rules, new object[] { successor });

        static GameView WithSeerResult(GameView view, SeerResultView result) =>
            new GameView(view.SessionId, view.GameId, view.TurnId, view.Revision,
                view.PermissionEpoch, view.Phase, view.NightNumber, view.Deadline,
                view.ServerNow, view.SelfId, view.Role, view.Camp, view.Seats,
                view.WolfPartners, view.CanSeeGaze, view.CanSendGaze, view.IsAsleep,
                view.CanVote, view.CanObserveVote, view.OwnVote, view.WolfResult,
                view.EligibleTargets, view.Ballots, view.VisiblePlayerIds, view.CaptainId,
                view.ScenePeriod, view.Outcome, view.WinnerIds, view.SurvivorIds,
                view.CanConsult, result, view.UpcomingRole);

        [Test]
        public void ValidConsultationRevealsOnlyToSeerAndClosesTurnImmediately()
        {
            var f = Fixture(); var seerId = f.roster[0].PlayerId; var targetId = f.roster[1].PlayerId;
            var before = f.rules.Project(seerId);
            Assert.That(before.CanConsult, Is.True, "A live Seer gets the independent consultation right");
            Assert.That(before.CanVote || before.CanObserveVote, Is.False);
            Assert.That(before.EligibleTargets, Does.Contain(targetId));
            var command = new GameCommand(f.session, f.rules.State.GameId, f.rules.State.TurnId,
                Guid.NewGuid(), 2, GameCommandKind.ConsultRole, targetId);
            var response = f.rules.Apply(seerId, command);
            Assert.That(response.Status, Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.RoleTransition));
            var personal = GameWire.ReadView(GameWire.WriteView(f.rules.Project(seerId)));
            Assert.That(personal.SeerLastResult, Is.Not.Null);
            Assert.That(personal.SeerLastResult.TargetId, Is.EqualTo(targetId));
            Assert.That(personal.SeerLastResult.NightNumber, Is.EqualTo(1));
            var other = GameWire.ReadView(GameWire.WriteView(f.rules.Project(targetId)));
                Assert.That(other.SeerLastResult, Is.Null);
        }

        static GameCommand Consult((GameRules rules, Clock clock, PlayerPresence[] roster, Guid session) f,
            Guid? target, long sequence = 2, Guid? commandId = null) =>
            new GameCommand(f.session, f.rules.State.GameId, f.rules.State.TurnId,
                commandId ?? Guid.NewGuid(), sequence, GameCommandKind.ConsultRole, target);

        [Test]
        public void ConsultationRejectsSelfUnknownDeadAndWrongActorWithoutRevealingAnything()
        {
            var f = Fixture();
            var seer = f.roster[0].PlayerId;
            var invalid = new[] { seer, Guid.NewGuid(), f.roster[2].PlayerId };
            var participants = (IEnumerable)typeof(GameState).GetProperty("Participants",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(f.rules.State);
            var dead = participants.Cast<object>().First(p =>
                (Guid)p.GetType().GetField("Id").GetValue(p) == invalid[2]);
            dead.GetType().GetField("Alive").SetValue(dead, false);
            for (var i = 0; i < invalid.Length; i++)
            {
                var rejected = f.rules.Apply(seer, Consult(f, invalid[i], 2 + i));
                Assert.That(rejected.Status, Is.EqualTo(GameCommandStatus.Rejected));
                Assert.That(rejected.Error, Is.EqualTo(GameCommandError.InvalidTarget));
            }
            var outsider = f.rules.Apply(f.roster[1].PlayerId, Consult(f, f.roster[2].PlayerId, 2));
            Assert.That(outsider.Status, Is.EqualTo(GameCommandStatus.Rejected));
            Assert.That(outsider.Error, Is.EqualTo(GameCommandError.Forbidden));
            Assert.That(f.rules.Project(seer).SeerLastResult, Is.Null);
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.Seer));
        }

        [Test]
        public void DeadlineRejectsAtExactBoundaryBeforeTickAndRevokesAfterTick()
        {
            var f = Fixture(); var seer = f.roster[0].PlayerId;
            var cached = f.rules.Project(seer);
            Assert.That(cached.CanConsult, Is.True);
            f.clock.NowSeconds = 115;
            Assert.That(f.rules.Project(seer).CanConsult, Is.True,
                "Projection announces state permission until Tick; Apply checks the clock at receipt");
            var rejected = f.rules.Apply(seer, Consult(f, f.roster[1].PlayerId));
            Assert.That(rejected.Status, Is.EqualTo(GameCommandStatus.Rejected));
            Assert.That(rejected.Error, Is.EqualTo(GameCommandError.TurnClosed));
            Assert.That(f.rules.Project(seer).SeerLastResult, Is.Null);
            f.rules.Tick();
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.RoleTransition));
            Assert.That(f.rules.Project(seer).CanConsult, Is.False);
            Assert.That(f.rules.Project(seer).SeerLastResult, Is.Null);
            Assert.That(f.rules.State.Deadline, Is.EqualTo(118).Within(.001));
        }

        [Test]
        public void ConsultationResultPersistsAfterOwnDeathAndKeepsOriginalNightNumber()
        {
            var f = Fixture(); var seer = f.roster[0].PlayerId; var target = f.roster[1].PlayerId;
            Assert.That(f.rules.Apply(seer, Consult(f, target)).Status, Is.EqualTo(GameCommandStatus.Accepted));
            var participants = (IEnumerable)typeof(GameState).GetProperty("Participants",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(f.rules.State);
            var owner = participants.Cast<object>().First(p =>
                (Guid)p.GetType().GetField("Id").GetValue(p) == seer);
            owner.GetType().GetField("Alive").SetValue(owner, false);
            typeof(GameState).GetProperty("NightNumber", BindingFlags.Instance | BindingFlags.Public)
                .SetValue(f.rules.State, 2);
            var personal = GameWire.ReadView(GameWire.WriteView(f.rules.Project(seer)));
            Assert.That(personal.SeerLastResult, Is.Not.Null);
            Assert.That(personal.SeerLastResult.TargetId, Is.EqualTo(target));
            Assert.That(personal.SeerLastResult.NightNumber, Is.EqualTo(1));
            Assert.That(f.rules.Project(target).SeerLastResult, Is.Null);
        }

        [Test]
        public void SuccessionBeforeConsultationPreservesDeadlineAndDoesNotReopenSuccess()
        {
            var f = Fixture(); var seer = f.roster[0].PlayerId;
            var firstCaptain = f.roster[1].PlayerId;
            SetState(f.rules.State, "CaptainId", (Guid?)firstCaptain);
            f.rules.Disconnect(firstCaptain);
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.CaptainSuccession));
            Assert.That(f.rules.Project(seer).CanConsult, Is.False);
            Assert.That(NightRoleIndex(f.rules.State), Is.EqualTo(1));

            f.clock.NowSeconds = 104;
            ResumeSuccessionInternally(f.rules, f.roster[2].PlayerId);
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.Seer));
            Assert.That(f.rules.State.Deadline, Is.EqualTo(115));
            Assert.That(f.rules.Project(seer).CanConsult, Is.True);
            var target = f.roster[3].PlayerId;
            Assert.That(f.rules.Apply(seer, Consult(f, target)).Status, Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.RoleTransition));
            Assert.That(f.rules.State.Deadline, Is.EqualTo(107));
            Assert.That(NightRoleIndex(f.rules.State), Is.EqualTo(2));

            // A second Captain departs during the already closed Seer-to-Wolves transition.
            f.clock.NowSeconds = 105;
            f.rules.Disconnect(f.roster[2].PlayerId);
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.CaptainSuccession));
            f.clock.NowSeconds = 106;
            ResumeSuccessionInternally(f.rules, f.roster[4].PlayerId);
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.RoleTransition));
            Assert.That(f.rules.State.Deadline, Is.EqualTo(107));
            Assert.That(NightRoleIndex(f.rules.State), Is.EqualTo(2));
            Assert.That(f.rules.Project(seer).SeerLastResult.TargetId, Is.EqualTo(target));
            Assert.That(f.rules.Project(seer).CanConsult, Is.False);
            f.clock.NowSeconds = 107; f.rules.Tick();
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.Wolves));
            Assert.That(f.rules.State.Deadline, Is.EqualTo(137));
            Assert.That(NightRoleIndex(f.rules.State), Is.EqualTo(2));
        }

        [Test]
        public void ExpiredSuccessionOrMissingSeerStartsNextTransitionAtResumeTime()
        {
            var expired = Fixture(); var seer = expired.roster[0].PlayerId;
            SetState(expired.rules.State, "CaptainId", (Guid?)expired.roster[1].PlayerId);
            expired.rules.Disconnect(expired.roster[1].PlayerId);
            expired.clock.NowSeconds = 120;
            ResumeSuccessionInternally(expired.rules, expired.roster[2].PlayerId);
            Assert.That(expired.rules.State.Phase, Is.EqualTo(GamePhase.RoleTransition));
            Assert.That(expired.rules.State.Deadline, Is.EqualTo(123), "Expired Seer does not eat the next transition");
            Assert.That(expired.rules.Project(seer).SeerLastResult, Is.Null);
            Assert.That(NightRoleIndex(expired.rules.State), Is.EqualTo(2));
            expired.clock.NowSeconds = 123; expired.rules.Tick();
            Assert.That(expired.rules.State.Phase, Is.EqualTo(GamePhase.Wolves));
            Assert.That(expired.rules.State.Deadline, Is.EqualTo(153));

            var missing = Fixture();
            SetState(missing.rules.State, "CaptainId", (Guid?)missing.roster[1].PlayerId);
            missing.rules.Disconnect(missing.roster[1].PlayerId);
            missing.clock.NowSeconds = 104;
            missing.rules.Disconnect(missing.roster[0].PlayerId);
            Assert.That(missing.rules.State.Phase, Is.EqualTo(GamePhase.CaptainSuccession));
            ResumeSuccessionInternally(missing.rules, missing.roster[2].PlayerId);
            Assert.That(missing.rules.State.Phase, Is.EqualTo(GamePhase.RoleTransition));
            Assert.That(missing.rules.State.Deadline, Is.EqualTo(107));
            Assert.That(NightRoleIndex(missing.rules.State), Is.EqualTo(2));
            Assert.That(missing.rules.Project(missing.roster[0].PlayerId).CanConsult, Is.False);
        }

        [Test]
        public void DuplicateAckIsStableButNewIntentIsClosedAndNextNightCanReuseTarget()
        {
            var f = Fixture(); var seer = f.roster[0].PlayerId; var target = f.roster[1].PlayerId;
            var command = Consult(f, target);
            var accepted = f.rules.Apply(seer, command);
            Assert.That(accepted.Status, Is.EqualTo(GameCommandStatus.Accepted));
            var revision = f.rules.Project(seer).Revision;
            var duplicate = f.rules.Apply(seer, command);
            Assert.That(duplicate.Status, Is.EqualTo(accepted.Status));
            Assert.That(duplicate.Revision, Is.EqualTo(accepted.Revision));
            Assert.That(f.rules.Project(seer).Revision, Is.EqualTo(revision));
            Assert.That(f.rules.Apply(seer, Consult(f, target, 3)).Error,
                Is.EqualTo(GameCommandError.TurnClosed));
            Assert.That(f.rules.Project(seer).SeerLastResult.NightNumber, Is.EqualTo(1));

            // Ordinary delayed Tick traverses the rest of night/day from authoritative deadlines.
            f.clock.NowSeconds = 506; f.rules.Tick();
            Assert.That(f.rules.State.NightNumber, Is.EqualTo(2));
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.Seer));
            Assert.That(f.rules.Project(seer).CanConsult, Is.True);
            Assert.That(f.rules.Project(seer).SeerLastResult.NightNumber, Is.EqualTo(1));
            Assert.That(f.rules.Apply(seer, Consult(f, target, 4)).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(f.rules.Project(seer).SeerLastResult.TargetId, Is.EqualTo(target));
            Assert.That(f.rules.Project(seer).SeerLastResult.NightNumber, Is.EqualTo(2));
        }

        [Test]
        public void ResultIsPurgedWhenAuthorityReturnsToLobbyAndStartsAnotherGame()
        {
            var f = Fixture(); var seer = f.roster[0].PlayerId;
            Assert.That(f.rules.Apply(seer, Consult(f, f.roster[1].PlayerId)).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            foreach (var player in f.roster.Where(p => f.rules.Project(p.PlayerId).Role == GameRole.Wolf))
                f.rules.Disconnect(player.PlayerId);
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.Result));
            Assert.That(f.rules.Project(seer).SeerLastResult, Is.Not.Null);
            var returned = f.rules.ReturnToLobby(seer,
                new GameCommand(f.session, f.rules.State.GameId, f.rules.State.TurnId,
                    Guid.NewGuid(), 3, GameCommandKind.ReturnToLobby));
            Assert.That(returned, Is.True);
            Assert.That(f.rules.Project(seer), Is.Null);
            Assert.That(f.rules.TryStart(seer, f.roster,
                new GameCommand(f.session, Guid.Empty, 0, Guid.NewGuid(), 4,
                    GameCommandKind.Start)).Status, Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(f.rules.Project(seer).SeerLastResult, Is.Null);
        }

        [Test]
        public void SeerWireRejectsForeignResultTargetAndCurrentNightResultWithOpenConsultation()
        {
            var f = Fixture(); var seer = f.roster[0].PlayerId;
            var target = f.roster[1].PlayerId;
            var before = f.rules.Project(seer);
            var current = new SeerResultView(target, f.rules.Project(target).Role, before.NightNumber);
            Assert.That(() => GameWire.WriteView(WithSeerResult(before, current)),
                Throws.TypeOf<System.IO.InvalidDataException>());
            var openWire = GameWire.WriteView(before);
            // Seer-only tail: consultation flag, result flag, upcoming role, absent Witch flag.
            Assert.That(openWire[openWire.Length - 4], Is.EqualTo(1), "Open consultation flag");
            Assert.That(openWire[openWire.Length - 3], Is.EqualTo(0), "No result flag");
            var forgedCurrent = openWire.Take(openWire.Length - 3)
                .Concat(new byte[] { 1 }).Concat(target.ToByteArray())
                .Concat(new[] { (byte)current.Role, (byte)current.NightNumber, (byte)0, (byte)0 }).ToArray();
            Assert.That(() => GameWire.ReadView(forgedCurrent),
                Throws.TypeOf<System.IO.InvalidDataException>().With.Message.EqualTo("Invalid consultation"));

            Assert.That(f.rules.Apply(seer, Consult(f, target)).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            var personal = f.rules.Project(seer);
            var foreign = new SeerResultView(Guid.NewGuid(), personal.SeerLastResult.Role,
                personal.SeerLastResult.NightNumber);
            Assert.That(() => GameWire.WriteView(WithSeerResult(personal, foreign)),
                Throws.TypeOf<System.IO.InvalidDataException>());
            var wire = GameWire.WriteView(personal);
            var targetOffset = wire.Length - 20; // Guid, role, night, upcoming role, absent Witch flag.
            Assert.That(wire.Skip(targetOffset).Take(16).SequenceEqual(target.ToByteArray()), Is.True,
                "The malformed packet must alter only the result target field");
            Array.Copy(foreign.TargetId.ToByteArray(), 0, wire, targetOffset, 16);
            Assert.That(() => GameWire.ReadView(wire), Throws.TypeOf<System.IO.InvalidDataException>());
        }
    }
}
