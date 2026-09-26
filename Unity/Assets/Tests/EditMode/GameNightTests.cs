using System;
using System.Linq;
using NUnit.Framework;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class GameNightTests
    {
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }
        sealed class Random : IGameRandom { public int NextExclusive(int upperBound) => 0; }

        [Test]
        public void FirstNightVoteAndDawnAreAuthoritative()
        {
            var players = Enumerable.Range(0, 6).Select(i => new PlayerPresence(Guid.NewGuid(), "Joueur" + i, i)).ToArray();
            var clock = new Clock(); var session = Guid.NewGuid();
            var rules = new GameRules(session, players[0].PlayerId, clock, new Random());
            Assert.That(rules.TryStart(players[0].PlayerId, players,
                new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start)).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            clock.NowSeconds = 110; rules.Tick();
            Assert.That(rules.Project(players[0].PlayerId).Phase, Is.Not.EqualTo(GamePhase.FirstNight));
            clock.NowSeconds = 113; rules.Tick();
            Assert.That(rules.Project(players[0].PlayerId).Phase, Is.EqualTo(GamePhase.Wolves));
            var wolf = players.First(p => rules.Project(p.PlayerId).Role == GameRole.Wolf);
            var target = players.First(p => rules.Project(p.PlayerId).Role == GameRole.Villager);
            var turn = rules.State.TurnId;
            var vote = new GameCommand(session, rules.State.GameId, turn, Guid.NewGuid(), 2,
                (GameCommandKind)2, target.PlayerId);
            Assert.That(rules.Apply(wolf.PlayerId, vote).Status, Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(rules.Project(target.PlayerId).Seats.First(s => s.PlayerId == target.PlayerId).Alive, Is.True);
            Assert.That(rules.Project(target.PlayerId).Seats.First(s => s.PlayerId == target.PlayerId).RevealedRole, Is.Null);
            clock.NowSeconds = 143; rules.Tick();
            Assert.That(rules.State.Phase, Is.EqualTo(GamePhase.NightEndTransition));
            Assert.That(rules.Project(target.PlayerId).Seats.First(s => s.PlayerId == target.PlayerId).Alive, Is.True);
            clock.NowSeconds = 146; rules.Tick();
            var after = rules.Project(target.PlayerId);
            Assert.That(after.Seats.First(s => s.PlayerId == target.PlayerId).Alive, Is.False);
            Assert.That(after.Seats.First(s => s.PlayerId == target.PlayerId).RevealedRole, Is.EqualTo(GameRole.Villager));
            var revision = after.Revision; rules.Tick();
            Assert.That(rules.Project(target.PlayerId).Revision, Is.EqualTo(revision));
            Assert.That(rules.State.Phase, Is.EqualTo(GamePhase.PreDay));
            clock.NowSeconds = 148; rules.Tick();
            Assert.That(rules.State.Phase, Is.EqualTo(GamePhase.CaptainElection));
            clock.NowSeconds = 328; rules.Tick();
            clock.NowSeconds = 508; rules.Tick();
            Assert.That(rules.State.NightNumber, Is.EqualTo(2));
            Assert.That(rules.State.TurnId, Is.EqualTo(turn + 3));
            Assert.That(rules.State.Deadline, Is.EqualTo(513));
        }

        [Test]
        public void DeadlineIsCheckedBeforeTickAndReplayDoesNotToggle()
        {
            var players = Enumerable.Range(0, 6).Select(i => new PlayerPresence(Guid.NewGuid(), "Joueur" + i, i)).ToArray();
            var clock = new Clock(); var session = Guid.NewGuid();
            var rules = new GameRules(session, players[0].PlayerId, clock, new Random());
            rules.TryStart(players[0].PlayerId, players,
                new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start));
            clock.NowSeconds = 113; rules.Tick();
            var wolf = players.First(p => rules.Project(p.PlayerId).Role == GameRole.Wolf);
            var target = players.Last().PlayerId;
            var command = new GameCommand(session, rules.State.GameId, rules.State.TurnId,
                Guid.NewGuid(), 2, GameCommandKind.ToggleVote, target);
            Assert.That(rules.Apply(wolf.PlayerId, command).Status, Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(rules.Apply(wolf.PlayerId, command).Status, Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(rules.Project(wolf.PlayerId).OwnVote, Is.EqualTo(target));
            Assert.That(rules.Apply(wolf.PlayerId, new GameCommand(session, rules.State.GameId,
                rules.State.TurnId, Guid.NewGuid(), 3, GameCommandKind.ToggleVote, target)).Status,
                Is.EqualTo(GameCommandStatus.Rejected), "A new identical choice is not a toggle");
            clock.NowSeconds = 143;
            Assert.That(rules.Apply(wolf.PlayerId, new GameCommand(session, rules.State.GameId,
                rules.State.TurnId, Guid.NewGuid(), 4, GameCommandKind.ToggleVote)).Status,
                Is.EqualTo(GameCommandStatus.Rejected), "Exact deadline is closed before Tick");
            Assert.That(rules.Project(wolf.PlayerId).OwnVote, Is.EqualTo(target));
        }

        [Test]
        public void AllVotedShortensOnlyAndCancellationNeverExtends()
        {
            var players = Enumerable.Range(0, 6).Select(i => new PlayerPresence(Guid.NewGuid(), "Joueur" + i, i)).ToArray();
            var clock = new Clock(); var session = Guid.NewGuid();
            var rules = new GameRules(session, players[0].PlayerId, clock, new Random());
            rules.TryStart(players[0].PlayerId, players,
                new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start));
            clock.NowSeconds = 113; rules.Tick();
            var wolves = players.Where(p => rules.Project(p.PlayerId).Role == GameRole.Wolf).ToArray();
            foreach (var wolf in wolves)
                Assert.That(rules.Apply(wolf.PlayerId, new GameCommand(session, rules.State.GameId,
                    rules.State.TurnId, Guid.NewGuid(), 2, GameCommandKind.ToggleVote, players[3].PlayerId)).Status,
                    Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(rules.State.Deadline, Is.EqualTo(123));
            clock.NowSeconds = 115;
            Assert.That(rules.Apply(wolves[0].PlayerId, new GameCommand(session, rules.State.GameId,
                rules.State.TurnId, Guid.NewGuid(), 3, GameCommandKind.ToggleVote)).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(rules.State.Deadline, Is.EqualTo(123));
        }

        [Test]
        public void PluralityAllowsAllyButFiltersMixedTieAndNoVotes()
        {
            var wolfA = Guid.NewGuid(); var wolfB = Guid.NewGuid();
            var villagerA = Guid.NewGuid(); var villagerB = Guid.NewGuid();
            var targets = new[] { wolfA, wolfB, villagerA, villagerB };
            var voting = new GameVoting(GameVoteKind.Wolves, new[] { wolfA, wolfB }, targets, 130);
            Assert.That(voting.Resolve(new Random(), id => id == wolfA || id == wolfB), Is.Null);
            Assert.That(voting.ToggleChoice(wolfA, wolfA, true, 100), Is.True);
            Assert.That(voting.Resolve(new Random(), id => id == wolfA || id == wolfB), Is.EqualTo(wolfA),
                "A unique wolf leader remains a valid target");
            Assert.That(voting.ToggleChoice(wolfB, villagerA, true, 100), Is.True);
            Assert.That(voting.Resolve(new Random(), id => id == wolfA || id == wolfB), Is.EqualTo(villagerA),
                "A mixed tie chooses only a non-wolf leader");
            Assert.That(voting.ToggleChoice(wolfB, wolfB, true, 101), Is.True);
            Assert.That(voting.Resolve(new Random(), id => id == wolfA || id == wolfB), Is.Null,
                "A tie solely between wolves attacks nobody");
        }

        [Test]
        public void RemovingParticipantClearsOutgoingAndIncomingBallots()
        {
            var first = Guid.NewGuid(); var second = Guid.NewGuid(); var target = Guid.NewGuid();
            var voting = new GameVoting(GameVoteKind.Wolves, new[] { first, second },
                new[] { first, second, target }, 130);
            voting.ToggleChoice(first, second, true, 100);
            voting.ToggleChoice(second, target, true, 100);
            Assert.That(voting.RemovePlayer(second), Is.True);
            Assert.That(voting.Ballots, Is.Empty);
            Assert.That(voting.EligibleTargets.Contains(second), Is.False);
        }

        [Test]
        public void DepartingWolfMakesRemainingBallotCompleteWithoutExtendingDeadline()
        {
            var players = Enumerable.Range(0, 6).Select(i => new PlayerPresence(Guid.NewGuid(), "Joueur" + i, i)).ToArray();
            var clock = new Clock(); var session = Guid.NewGuid();
            var rules = new GameRules(session, players[0].PlayerId, clock, new Random());
            rules.TryStart(players[0].PlayerId, players,
                new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start));
            clock.NowSeconds = 113; rules.Tick();
            var wolves = players.Where(p => rules.Project(p.PlayerId).Role == GameRole.Wolf).ToArray();
            var target = players.First(p => rules.Project(p.PlayerId).Role == GameRole.Villager);
            clock.NowSeconds = 114;
            Assert.That(rules.Apply(wolves[0].PlayerId, new GameCommand(session, rules.State.GameId,
                rules.State.TurnId, Guid.NewGuid(), 2, GameCommandKind.ToggleVote, target.PlayerId)).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(rules.State.Deadline, Is.EqualTo(143));
            clock.NowSeconds = 115; rules.Disconnect(wolves[1].PlayerId);
            Assert.That(rules.State.Deadline, Is.EqualTo(125));
            Assert.That(rules.Project(wolves[0].PlayerId).Deadline, Is.EqualTo(125));
            clock.NowSeconds = 116;
            Assert.That(rules.Apply(wolves[0].PlayerId, new GameCommand(session, rules.State.GameId,
                rules.State.TurnId, Guid.NewGuid(), 3, GameCommandKind.ToggleVote)).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(rules.State.Deadline, Is.EqualTo(125));
        }

        [Test]
        public void DepartingTargetRemovesBallotWithoutFalseAllVotedShortcut()
        {
            var wolfA = Guid.NewGuid(); var wolfB = Guid.NewGuid(); var target = Guid.NewGuid();
            var voting = new GameVoting(GameVoteKind.Wolves, new[] { wolfA, wolfB },
                new[] { wolfA, wolfB, target }, 143);
            voting.ToggleChoice(wolfA, target, true, 114);
            voting.RemovePlayer(target); voting.ShortenIfAllVoted(115);
            Assert.That(voting.Ballots, Is.Empty);
            Assert.That(voting.Deadline, Is.EqualTo(143));
        }

        [Test]
        public void ParityContinuesButMissingCampStopsAllFutureNightTransitions()
        {
            var players = Enumerable.Range(0, 6).Select(i => new PlayerPresence(Guid.NewGuid(), "Joueur" + i, i)).ToArray();
            var clock = new Clock(); var session = Guid.NewGuid();
            var rules = new GameRules(session, players[0].PlayerId, clock, new Random());
            rules.TryStart(players[0].PlayerId, players,
                new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start));
            var village = players.Where(p => rules.Project(p.PlayerId).Role == GameRole.Villager).ToArray();
            var wolves = players.Where(p => rules.Project(p.PlayerId).Role == GameRole.Wolf).ToArray();
            rules.Disconnect(village[0].PlayerId); rules.Disconnect(village[1].PlayerId);
            Assert.That(rules.State.Phase, Is.EqualTo(GamePhase.FirstNight), "Two against two continues");
            rules.Disconnect(wolves[0].PlayerId); rules.Disconnect(wolves[1].PlayerId);
            Assert.That(rules.State.Phase, Is.EqualTo(GamePhase.Result));
            Assert.That(rules.State.Winner, Is.EqualTo(GameCamp.Village));
            var turn = rules.State.TurnId;
            clock.NowSeconds = 1000; rules.Tick(); rules.BeginNextNight();
            Assert.That(rules.State.TurnId, Is.EqualTo(turn));
            Assert.That(rules.State.Phase, Is.EqualTo(GamePhase.Result));
        }

        [Test]
        public void LargeClockJumpWithNoVotesTraversesDawnOnceAndKillsNobody()
        {
            var players = Enumerable.Range(0, 6).Select(i => new PlayerPresence(Guid.NewGuid(), "Joueur" + i, i)).ToArray();
            var clock = new Clock(); var session = Guid.NewGuid();
            var rules = new GameRules(session, players[0].PlayerId, clock, new Random());
            rules.TryStart(players[0].PlayerId, players,
                new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start));
            clock.NowSeconds = 145; rules.Tick();
            Assert.That(rules.State.Phase, Is.EqualTo(GamePhase.NightEndTransition));
            clock.NowSeconds = 148; rules.Tick();
            Assert.That(rules.State.Phase, Is.EqualTo(GamePhase.CaptainElection));
            Assert.That(rules.State.NightNumber, Is.EqualTo(1));
            Assert.That(rules.Project(players[0].PlayerId).Seats.All(p => p.Alive), Is.True);
            var old = rules.Project(players[0].PlayerId).Revision;
            rules.Tick();
            Assert.That(rules.Project(players[0].PlayerId).Revision, Is.EqualTo(old));
        }
    }
}
