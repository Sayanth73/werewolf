using System;
using System.Linq;
using NUnit.Framework;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class GameDayVoteTests
    {
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }
        sealed class Random : IGameRandom { public int NextExclusive(int count) => 0; }
        sealed class Fixture
        {
            public readonly PlayerPresence[] Players = Enumerable.Range(0, 6)
                .Select(i => new PlayerPresence(Guid.NewGuid(), "Joueur" + i, i)).ToArray();
            public readonly Clock Clock = new Clock();
            public readonly Guid Session = Guid.NewGuid();
            public readonly GameRules Rules;
            readonly long[] sequence = new long[6];
            public Fixture()
            {
                Rules = new GameRules(Session, Players[0].PlayerId, Clock, new Random());
                Rules.TryStart(Players[0].PlayerId, Players,
                    new GameCommand(Session, Guid.Empty, 0, Guid.NewGuid(), ++sequence[0], GameCommandKind.Start));
                Clock.NowSeconds = 148; Rules.Tick();
            }
            public GameCommand Command(int actor, GameCommandKind kind, Guid? target = null)
                => new GameCommand(Session, Rules.State.GameId, Rules.State.TurnId, Guid.NewGuid(),
                    ++sequence[actor], kind, target);
            public CommandResult Apply(int actor, GameCommandKind kind, Guid? target = null)
                => Rules.Apply(Players[actor].PlayerId, Command(actor, kind, target));
        }

        [Test]
        public void ElectionIsPublicAndItsDeadlineOnlyShrinks()
        {
            var f = new Fixture();
            Assert.That(f.Rules.State.Phase, Is.EqualTo((GamePhase)9));
            Assert.That(f.Rules.State.Deadline, Is.EqualTo(328));
            var electionTurn = f.Rules.State.TurnId;
            foreach (var p in f.Players)
            {
                var view = f.Rules.Project(p.PlayerId);
                Assert.That(view.CanObserveVote, Is.True);
                Assert.That(view.EligibleTargets.Count, Is.EqualTo(6));
            }
            for (var i = 0; i < 6; i++)
                Assert.That(f.Apply(i, (GameCommandKind)3, f.Players[0].PlayerId).Status,
                    Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(f.Rules.State.Deadline, Is.EqualTo(168));
            f.Clock.NowSeconds = 150;
            Assert.That(f.Apply(0, (GameCommandKind)3, null).Status, Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(f.Rules.State.Deadline, Is.EqualTo(168));
            f.Clock.NowSeconds = 168;
            Assert.That(f.Apply(0, (GameCommandKind)3, f.Players[1].PlayerId).Status,
                Is.EqualTo(GameCommandStatus.Rejected));
            f.Rules.Tick();
            Assert.That(f.Rules.State.CaptainId, Is.EqualTo(f.Players[0].PlayerId));
            Assert.That(f.Rules.State.Phase, Is.EqualTo((GamePhase)10));
            Assert.That(f.Rules.Apply(f.Players[0].PlayerId,
                new GameCommand(f.Session, f.Rules.State.GameId, electionTurn, Guid.NewGuid(),
                    100, GameCommandKind.ChooseTarget, f.Players[1].PlayerId)).Status,
                Is.EqualTo(GameCommandStatus.Rejected), "An election command must not become a village ballot");
        }

        [Test]
        public void NoBallotsElectsRandomLivingCaptainThenVillageAbstentionContinues()
        {
            var f = new Fixture();
            f.Clock.NowSeconds = 328; f.Rules.Tick();
            Assert.That(f.Rules.State.CaptainId, Is.EqualTo(f.Rules.Project(f.Players[0].PlayerId).Seats[0].PlayerId));
            Assert.That(f.Rules.State.Phase, Is.EqualTo((GamePhase)10));
            f.Clock.NowSeconds = 508; f.Rules.Tick();
            Assert.That(f.Rules.State.Phase, Is.EqualTo(GamePhase.NightAnnouncement));
            Assert.That(f.Rules.Project(f.Players[0].PlayerId).Seats.All(s => s.Alive), Is.True);
            Assert.That(f.Rules.State.NightNumber, Is.EqualTo(2));
            f.Clock.NowSeconds = 551; f.Rules.Tick();
            Assert.That(f.Rules.State.Phase, Is.EqualTo(GamePhase.VillageVote));
            f.Clock.NowSeconds = 731; f.Rules.Tick();
            Assert.That(f.Rules.State.NightNumber, Is.EqualTo(3));
            Assert.That(f.Rules.Project(f.Players[0].PlayerId).Seats.All(s => s.Alive), Is.True);
        }

        [Test]
        public void CaptainBreaksOnlyReceivedTieAndDeadObserverCannotAct()
        {
            var f = new Fixture();
            Assert.That(f.Apply(0, (GameCommandKind)3, f.Players[0].PlayerId).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            f.Clock.NowSeconds = 328; f.Rules.Tick();
            Assert.That(f.Apply(0, (GameCommandKind)3, f.Players[1].PlayerId).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(f.Apply(2, (GameCommandKind)3, f.Players[3].PlayerId).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            f.Clock.NowSeconds = 508; f.Rules.Tick();
            Assert.That(f.Rules.State.Phase, Is.EqualTo((GamePhase)11));
            Assert.That(f.Rules.Project(f.Players[0].PlayerId).EligibleTargets,
                Is.EquivalentTo(new[] { f.Players[1].PlayerId, f.Players[3].PlayerId }));
            Assert.That(f.Rules.Project(f.Players[2].PlayerId).CanObserveVote, Is.True);
            Assert.That(f.Rules.Project(f.Players[2].PlayerId).CanVote, Is.False);
            Assert.That(f.Apply(2, (GameCommandKind)4, f.Players[1].PlayerId).Status,
                Is.EqualTo(GameCommandStatus.Rejected));
            Assert.That(f.Apply(0, (GameCommandKind)4, f.Players[5].PlayerId).Status,
                Is.EqualTo(GameCommandStatus.Rejected));
            Assert.That(f.Apply(0, (GameCommandKind)4, f.Players[3].PlayerId).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(f.Rules.State.Phase, Is.EqualTo(GamePhase.NightAnnouncement));
            Assert.That(f.Rules.Project(f.Players[3].PlayerId).Seats.First(s => s.PlayerId == f.Players[3].PlayerId).Alive, Is.False);
        }

        [Test]
        public void ElectionSkippedWithTwoLivingAndNoCaptain()
        {
            var players = Enumerable.Range(0, 6).Select(i => new PlayerPresence(Guid.NewGuid(), "Joueur" + i, i)).ToArray();
            var clock = new Clock(); var session = Guid.NewGuid();
            var rules = new GameRules(session, players[0].PlayerId, clock, new Random());
            rules.TryStart(players[0].PlayerId, players,
                new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start));
            var wolves = players.Where(p => rules.Project(p.PlayerId).Role == GameRole.Wolf).ToArray();
            var village = players.Where(p => rules.Project(p.PlayerId).Role == GameRole.Villager).ToArray();
            rules.Disconnect(wolves[0].PlayerId);
            foreach (var member in village.Take(3)) rules.Disconnect(member.PlayerId);
            clock.NowSeconds = 148; rules.Tick();
            Assert.That(rules.State.Phase, Is.EqualTo(GamePhase.VillageVote));
            Assert.That(rules.State.CaptainId, Is.Null);
            var living = rules.Project(players[0].PlayerId).Seats.Where(s => s.Alive).ToArray();
            for (var i = 0; i < 2; i++)
                Assert.That(rules.Apply(living[i].PlayerId,
                    new GameCommand(session, rules.State.GameId, rules.State.TurnId,
                        Guid.NewGuid(), 2, GameCommandKind.ChooseTarget, living[1 - i].PlayerId)).Status,
                    Is.EqualTo(GameCommandStatus.Accepted));
            clock.NowSeconds = 168; rules.Tick();
            Assert.That(rules.State.Phase, Is.EqualTo(GamePhase.NightAnnouncement));
            Assert.That(rules.Project(players[0].PlayerId).Seats.Count(s => s.Alive), Is.EqualTo(2));
        }

        [Test]
        public void VillagePluralityNeedsNoAbsoluteMajorityAndCaptainHasOneBallot()
        {
            var f = new Fixture();
            Assert.That(f.Apply(0, GameCommandKind.ChooseTarget, f.Players[0].PlayerId).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            f.Clock.NowSeconds = 328; f.Rules.Tick();
            Assert.That(f.Apply(0, GameCommandKind.ChooseTarget, f.Players[1].PlayerId).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(f.Apply(2, GameCommandKind.ChooseTarget, f.Players[1].PlayerId).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(f.Apply(3, GameCommandKind.ChooseTarget, f.Players[4].PlayerId).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(f.Rules.Project(f.Players[5].PlayerId).Ballots.Count, Is.EqualTo(3));
            f.Clock.NowSeconds = 508; f.Rules.Tick();
            Assert.That(f.Rules.State.Phase, Is.EqualTo(GamePhase.NightAnnouncement));
            Assert.That(f.Rules.Project(f.Players[1].PlayerId).Seats
                .First(s => s.PlayerId == f.Players[1].PlayerId).Alive, Is.False);
        }

        [Test]
        public void TieDeadlineRejectsCaptainAndUsesOnlySurvivingCandidates()
        {
            var f = new Fixture();
            f.Apply(0, GameCommandKind.ChooseTarget, f.Players[0].PlayerId);
            f.Clock.NowSeconds = 328; f.Rules.Tick();
            f.Apply(0, GameCommandKind.ChooseTarget, f.Players[1].PlayerId);
            f.Apply(2, GameCommandKind.ChooseTarget, f.Players[3].PlayerId);
            f.Clock.NowSeconds = 508; f.Rules.Tick();
            Assert.That(f.Rules.State.Deadline, Is.EqualTo(538));
            f.Clock.NowSeconds = 538;
            Assert.That(f.Apply(0, GameCommandKind.ChooseTieTarget, f.Players[3].PlayerId).Status,
                Is.EqualTo(GameCommandStatus.Rejected));
            f.Rules.Tick();
            var seats = f.Rules.Project(f.Players[0].PlayerId).Seats;
            Assert.That(seats.Count(s => !s.Alive), Is.EqualTo(1));
            Assert.That(new[] { f.Players[1].PlayerId, f.Players[3].PlayerId },
                Does.Contain(seats.First(s => !s.Alive).PlayerId));
        }

        [Test]
        public void RemovingTieTargetRevokesItWithoutADeadVictim()
        {
            var f = new Fixture();
            f.Apply(0, GameCommandKind.ChooseTarget, f.Players[0].PlayerId);
            f.Clock.NowSeconds = 328; f.Rules.Tick();
            f.Apply(0, GameCommandKind.ChooseTarget, f.Players[1].PlayerId);
            f.Apply(2, GameCommandKind.ChooseTarget, f.Players[3].PlayerId);
            f.Clock.NowSeconds = 508; f.Rules.Tick();
            f.Rules.Disconnect(f.Players[3].PlayerId);
            Assert.That(f.Rules.State.Deadline, Is.EqualTo(538));
            f.Clock.NowSeconds = 537; f.Rules.Tick();
            Assert.That(f.Rules.State.Phase, Is.EqualTo(GamePhase.CaptainTieBreak));
            Assert.That(f.Rules.Project(f.Players[0].PlayerId).Seats.First(s => s.PlayerId == f.Players[1].PlayerId).Alive,
                Is.True);
            Assert.That(f.Rules.Project(f.Players[0].PlayerId).EligibleTargets,
                Is.EquivalentTo(new[] { f.Players[1].PlayerId }));
            Assert.That(f.Apply(0, GameCommandKind.ChooseTieTarget, f.Players[3].PlayerId).Status,
                Is.EqualTo(GameCommandStatus.Rejected));
            f.Clock.NowSeconds = 538; f.Rules.Tick();
            Assert.That(f.Rules.State.Phase, Is.EqualTo(GamePhase.NightAnnouncement));
            Assert.That(f.Rules.Project(f.Players[0].PlayerId).Seats.First(s => s.PlayerId == f.Players[1].PlayerId).Alive,
                Is.False);
        }

        [Test]
        public void PublicShorteningNeverExtendsATurnWithLessThanTwentySecondsLeft()
        {
            var voters = Enumerable.Range(0, 6).Select(_ => Guid.NewGuid()).ToArray();
            var vote = new GameVoting(GameVoteKind.Village, voters, voters, 328);
            for (var i = 0; i < voters.Length; i++)
                Assert.That(vote.ToggleChoice(voters[i], voters[0], true, 320), Is.True);
            Assert.That(vote.Deadline, Is.EqualTo(328));
            Assert.That(vote.ToggleChoice(voters[0], null, false, 321), Is.True);
            Assert.That(vote.Deadline, Is.EqualTo(328));
            Assert.That(vote.RemovePlayer(voters[1]), Is.True);
            vote.ShortenIfAllVoted(322);
            Assert.That(vote.Deadline, Is.EqualTo(328));
        }

        [Test]
        public void CaptainDisconnectDuringTieRevokesChoiceAndResolvesOnce()
        {
            var f = new Fixture();
            f.Apply(0, GameCommandKind.ChooseTarget, f.Players[0].PlayerId);
            f.Clock.NowSeconds = 328; f.Rules.Tick();
            f.Apply(0, GameCommandKind.ChooseTarget, f.Players[1].PlayerId);
            f.Apply(2, GameCommandKind.ChooseTarget, f.Players[3].PlayerId);
            f.Clock.NowSeconds = 508; f.Rules.Tick();
            f.Rules.Disconnect(f.Players[0].PlayerId);
            Assert.That(f.Rules.State.Phase, Is.EqualTo(GamePhase.NightAnnouncement));
            var alive = f.Rules.Project(f.Players[1].PlayerId).Seats;
            Assert.That(alive.Count(s => !s.Alive), Is.EqualTo(2));
            Assert.That(new[] { f.Players[1].PlayerId, f.Players[3].PlayerId },
                Does.Contain(alive.First(s => !s.Alive && s.PlayerId != f.Players[0].PlayerId).PlayerId));
            var turn = f.Rules.State.TurnId;
            f.Rules.Tick();
            Assert.That(f.Rules.State.TurnId, Is.EqualTo(turn));
        }
    }
}
