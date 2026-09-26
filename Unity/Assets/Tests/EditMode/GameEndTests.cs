using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class GameEndTests
    {
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }
        sealed class Random : IGameRandom { public int NextExclusive(int count) => 0; }

        static (GameRules rules, PlayerPresence[] players, Clock clock, Guid session) Start()
        {
            var players = Enumerable.Range(0, 6)
                .Select(i => new PlayerPresence(Guid.NewGuid(), "Joueur" + i, i)).ToArray();
            var clock = new Clock(); var session = Guid.NewGuid();
            var rules = new GameRules(session, players[0].PlayerId, clock, new Random());
            Assert.That(rules.TryStart(players[0].PlayerId, players,
                new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start)).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            return (rules, players, clock, session);
        }

        [Test]
        public void ParityContinuesButLastAdversaryEndsWithDeadWinnersIncluded()
        {
            var f = Start();
            var wolves = f.players.Where(p => f.rules.Project(p.PlayerId).Camp == GameCamp.Wolves).ToArray();
            var village = f.players.Where(p => f.rules.Project(p.PlayerId).Camp == GameCamp.Village).ToArray();
            f.rules.Disconnect(village[0].PlayerId);
            f.rules.Disconnect(village[1].PlayerId);
            Assert.That(f.rules.State.Phase, Is.Not.EqualTo(GamePhase.Result), "Two versus two must continue");
            f.rules.Disconnect(wolves[0].PlayerId);
            f.rules.Disconnect(wolves[0].PlayerId);
            Assert.That(f.rules.State.Phase, Is.Not.EqualTo(GamePhase.Result));
            f.rules.Disconnect(wolves[1].PlayerId);
            var view = f.rules.Project(village[2].PlayerId);
            Assert.DoesNotThrow(() => GameWire.ReadView(GameWire.WriteView(view)));
            Assert.That(view.Phase, Is.EqualTo(GamePhase.Result));
            Assert.That(view.CanSeeGaze, Is.False);
            Assert.That(view.CanSendGaze, Is.False);
            Assert.That(view.Seats.Count(s => s.Alive), Is.EqualTo(2));
            Assert.That(view.GetType().GetProperty("WinnerIds"), Is.Not.Null, "Result needs all camp members, including dead ones");
            Assert.That((System.Collections.Generic.IReadOnlyList<Guid>)view.GetType().GetProperty("WinnerIds").GetValue(view),
                Is.EquivalentTo(village.Select(p => p.PlayerId)));
            var frozenTurn = view.TurnId;
            f.clock.NowSeconds = 10000; f.rules.Tick(); f.rules.Tick();
            Assert.That(f.rules.State.TurnId, Is.EqualTo(frozenTurn));
            f.rules.Disconnect(village[2].PlayerId);
            var afterDeparture = f.rules.Project(village[3].PlayerId);
            Assert.That(afterDeparture.SurvivorIds, Is.EquivalentTo(view.SurvivorIds));
            Assert.That(afterDeparture.Seats.Single(s => s.PlayerId == village[2].PlayerId).Alive, Is.True);
            Assert.That(afterDeparture.Seats.Single(s => s.PlayerId == village[2].PlayerId).Connected, Is.False);
            Assert.DoesNotThrow(() => GameWire.ReadView(GameWire.WriteView(afterDeparture)));
        }

        [Test]
        public void CaptainDisconnectedDuringOpenVotePreservesDeadlineAndRequiresSuccession()
        {
            var f = Start(); f.clock.NowSeconds = 148; f.rules.Tick();
            var captain = f.players[0].PlayerId;
            Assert.That(f.rules.Apply(captain, new GameCommand(f.session, f.rules.State.GameId,
                f.rules.State.TurnId, Guid.NewGuid(), 2, GameCommandKind.ChooseTarget, captain)).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            f.clock.NowSeconds = 328; f.rules.Tick();
            var originalDeadline = f.rules.State.Deadline;
            var oldTurn = f.rules.State.TurnId;
            f.rules.Disconnect(captain);
            Assert.That(f.rules.State.Phase.ToString(), Is.EqualTo("CaptainSuccession"));
            Assert.That(f.rules.State.Deadline, Is.EqualTo(358));
            f.clock.NowSeconds = 358; f.rules.Tick();
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.VillageVote));
            Assert.That(f.rules.State.Deadline, Is.EqualTo(originalDeadline));
            Assert.That(f.rules.State.TurnId, Is.GreaterThan(oldTurn));
        }

        [Test]
        public void ExpiredInterruptedBallotResolvesOnceAndNewNightGetsFullDuration()
        {
            var f = Start(); f.clock.NowSeconds = 148; f.rules.Tick();
            var captain = f.players[0].PlayerId;
            Choose(f, captain, captain, 2);
            f.clock.NowSeconds = 328; f.rules.Tick();
            Assert.That(f.rules.State.Deadline, Is.EqualTo(508));
            f.clock.NowSeconds = 500; f.rules.Disconnect(captain);
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.CaptainSuccession));
            f.clock.NowSeconds = 530; f.rules.Tick();
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.NightAnnouncement));
            Assert.That(f.rules.State.Deadline, Is.EqualTo(535));
            var turn = f.rules.State.TurnId;
            f.rules.Tick();
            Assert.That(f.rules.State.TurnId, Is.EqualTo(turn));
        }

        [Test]
        public void NightSuccessionSuspendsWolvesAndResumesAtOriginalDeadline()
        {
            var f = Start(); f.clock.NowSeconds = 148; f.rules.Tick();
            var captain = f.players[0].PlayerId;
            Choose(f, captain, captain, 2);
            f.clock.NowSeconds = 328; f.rules.Tick();
            f.clock.NowSeconds = 516; f.rules.Tick();
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.Wolves));
            var originalDeadline = f.rules.State.Deadline;
            f.clock.NowSeconds = 520; f.rules.Disconnect(captain);
            var observer = f.players[1].PlayerId;
            var paused = f.rules.Project(observer);
            Assert.That(paused.Phase, Is.EqualTo(GamePhase.CaptainSuccession));
            Assert.That(paused.ScenePeriod, Is.EqualTo(ScenePeriod.Night));
            Assert.That(paused.IsAsleep, Is.True);
            Assert.That(paused.CanSeeGaze, Is.False);
            Assert.That(paused.EligibleTargets, Is.Empty);
            f.clock.NowSeconds = 550; f.rules.Tick();
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.NightEndTransition));
            Assert.That(f.rules.State.Deadline, Is.EqualTo(553));
            Assert.That(originalDeadline, Is.EqualTo(546));
        }

        [Test]
        public void CaptainDepartureDoesNotShortenInterruptedPublicBallot()
        {
            var f = Start(); f.clock.NowSeconds = 148; f.rules.Tick();
            var captain = f.players[0].PlayerId;
            Choose(f, captain, captain, 2);
            f.clock.NowSeconds = 328; f.rules.Tick();
            var target = f.players[1].PlayerId;
            foreach (var voter in f.players.Skip(1))
                Assert.That(Choose(f, voter.PlayerId, target, 2).Status,
                    Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(f.rules.State.Deadline, Is.EqualTo(508));
            f.clock.NowSeconds = 400; f.rules.Disconnect(captain);
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.CaptainSuccession));
            f.clock.NowSeconds = 430; f.rules.Tick();
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.VillageVote));
            Assert.That(f.rules.State.Deadline, Is.EqualTo(508));
            Assert.That(f.rules.Project(target).Ballots.Count, Is.EqualTo(5));
        }

        [Test]
        public void LastCaptainAndLastWolfDieInSameTieResolutionSoOutcomeIsDraw()
        {
            var f = Start(); f.clock.NowSeconds = 148; f.rules.Tick();
            var wolves = f.players.Where(p => f.rules.Project(p.PlayerId).Role == GameRole.Wolf).ToArray();
            var village = f.players.Where(p => f.rules.Project(p.PlayerId).Role == GameRole.Villager).ToArray();
            var captain = village[0].PlayerId;
            Choose(f, f.players[0].PlayerId, captain, 2);
            f.clock.NowSeconds = 328; f.rules.Tick();
            Choose(f, village[1].PlayerId, wolves[0].PlayerId, 2);
            Choose(f, village[2].PlayerId, village[3].PlayerId, 2);
            f.clock.NowSeconds = 508; f.rules.Tick();
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.CaptainTieBreak));
            var participants = (System.Collections.IEnumerable)typeof(GameState).GetProperty("Participants",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(f.rules.State);
            foreach (var person in participants)
            {
                var id = (Guid)person.GetType().GetField("Id").GetValue(person);
                if (id != captain && id != wolves[0].PlayerId)
                    person.GetType().GetField("Alive").SetValue(person, false);
            }
            f.rules.Disconnect(captain);
            var view = f.rules.Project(wolves[0].PlayerId);
            Assert.That(view.Phase, Is.EqualTo(GamePhase.Result));
            Assert.That(view.Outcome, Is.EqualTo(GameOutcome.Draw));
            Assert.That(view.SurvivorIds, Is.Empty);
        }

        [Test]
        public void DeadConnectedCaptainCanChooseOnlySuccessorAndNeverRegainsGaze()
        {
            var f = Start(); f.clock.NowSeconds = 148; f.rules.Tick();
            var captain = f.players[0].PlayerId;
            Assert.That(Choose(f, captain, captain, 2).Status, Is.EqualTo(GameCommandStatus.Accepted));
            f.clock.NowSeconds = 328; f.rules.Tick();
            var successor = f.players[1].PlayerId;
            Assert.That(Choose(f, successor, captain, 2).Status, Is.EqualTo(GameCommandStatus.Accepted));
            f.clock.NowSeconds = 508; f.rules.Tick();
            var view = f.rules.Project(captain);
            Assert.That(view.Phase, Is.EqualTo(GamePhase.CaptainSuccession));
            Assert.That(view.CanVote, Is.True);
            Assert.That(view.CanSendGaze, Is.False);
            Assert.That(view.EligibleTargets.Contains(captain), Is.False);
            var turn = view.TurnId;
            Assert.That(f.rules.Apply(successor, new GameCommand(f.session, f.rules.State.GameId, turn,
                Guid.NewGuid(), 3, GameCommandKind.ChooseSuccessor, successor)).Status,
                Is.EqualTo(GameCommandStatus.Rejected));
            Assert.That(f.rules.Apply(captain, new GameCommand(f.session, f.rules.State.GameId, turn,
                Guid.NewGuid(), 3, GameCommandKind.ChooseSuccessor, successor)).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(f.rules.State.CaptainId, Is.EqualTo(successor));
            Assert.That(f.rules.Project(captain).CanVote, Is.False);
            Assert.That(f.rules.Apply(captain, new GameCommand(f.session, f.rules.State.GameId, turn,
                Guid.NewGuid(), 4, GameCommandKind.ChooseSuccessor, successor)).Status,
                Is.EqualTo(GameCommandStatus.Rejected));
        }

        [Test]
        public void CaptainDepartureDuringTieResolvesRemainingWolfBeforeSuccession()
        {
            var f = Start(); f.clock.NowSeconds = 148; f.rules.Tick();
            var wolves = f.players.Where(p => f.rules.Project(p.PlayerId).Role == GameRole.Wolf).ToArray();
            var village = f.players.Where(p => f.rules.Project(p.PlayerId).Role == GameRole.Villager).ToArray();
            var captain = wolves[0].PlayerId;
            Assert.That(Choose(f, captain, captain, 2).Status, Is.EqualTo(GameCommandStatus.Accepted));
            f.clock.NowSeconds = 328; f.rules.Tick();
            Assert.That(Choose(f, village[0].PlayerId, wolves[1].PlayerId, 2).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(Choose(f, village[1].PlayerId, village[2].PlayerId, 2).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            f.clock.NowSeconds = 508; f.rules.Tick();
            Assert.That(f.rules.State.Phase, Is.EqualTo(GamePhase.CaptainTieBreak));
            f.rules.Disconnect(village[2].PlayerId);
            f.rules.Disconnect(captain);
            var result = f.rules.Project(village[0].PlayerId);
            Assert.That(result.Phase, Is.EqualTo(GamePhase.Result));
            Assert.That(result.Outcome, Is.EqualTo(GameOutcome.Village));
            Assert.That(result.Seats.Single(s => s.PlayerId == wolves[1].PlayerId).Alive, Is.False);
            var turn = f.rules.State.TurnId;
            f.clock.NowSeconds = 10000; f.rules.Tick();
            Assert.That(f.rules.State.TurnId, Is.EqualTo(turn));
        }

        [Test]
        public void SimultaneousEmptyCampsProduceDrawWithNoWinners()
        {
            var f = Start();
            var participants = (System.Collections.IEnumerable)typeof(GameState).GetProperty("Participants",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(f.rules.State);
            foreach (var person in participants)
                person.GetType().GetField("Alive").SetValue(person, false);
            typeof(GameRules).GetMethod("CheckTerminal", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(f.rules, null);
            var result = f.rules.Project(f.players[0].PlayerId);
            Assert.That(result.Outcome, Is.EqualTo(GameOutcome.Draw));
            Assert.That(result.WinnerIds, Is.Empty);
            Assert.That(result.SurvivorIds, Is.Empty);
        }

        static CommandResult Choose((GameRules rules, PlayerPresence[] players, Clock clock, Guid session) f,
            Guid actor, Guid target, long sequence)
            => f.rules.Apply(actor, new GameCommand(f.session, f.rules.State.GameId, f.rules.State.TurnId,
                Guid.NewGuid(), sequence, GameCommandKind.ChooseTarget, target));
    }
}
