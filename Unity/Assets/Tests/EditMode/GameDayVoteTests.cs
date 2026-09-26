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
                Clock.NowSeconds = 145; Rules.Tick();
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
            Assert.That(f.Rules.State.Deadline, Is.EqualTo(325));
            foreach (var p in f.Players)
            {
                var view = f.Rules.Project(p.PlayerId);
                Assert.That(view.CanObserveVote, Is.True);
                Assert.That(view.EligibleTargets.Count, Is.EqualTo(6));
            }
            for (var i = 0; i < 6; i++)
                Assert.That(f.Apply(i, (GameCommandKind)3, f.Players[0].PlayerId).Status,
                    Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(f.Rules.State.Deadline, Is.EqualTo(165));
            f.Clock.NowSeconds = 147;
            Assert.That(f.Apply(0, (GameCommandKind)3, null).Status, Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(f.Rules.State.Deadline, Is.EqualTo(165));
            f.Clock.NowSeconds = 165;
            Assert.That(f.Apply(0, (GameCommandKind)3, f.Players[1].PlayerId).Status,
                Is.EqualTo(GameCommandStatus.Rejected));
            f.Rules.Tick();
            Assert.That(f.Rules.State.CaptainId, Is.EqualTo(f.Players[0].PlayerId));
            Assert.That(f.Rules.State.Phase, Is.EqualTo((GamePhase)10));
        }

        [Test]
        public void NoBallotsElectsRandomLivingCaptainThenVillageAbstentionContinues()
        {
            var f = new Fixture();
            f.Clock.NowSeconds = 325; f.Rules.Tick();
            Assert.That(f.Rules.State.CaptainId, Is.EqualTo(f.Players[0].PlayerId));
            Assert.That(f.Rules.State.Phase, Is.EqualTo((GamePhase)10));
            f.Clock.NowSeconds = 505; f.Rules.Tick();
            Assert.That(f.Rules.State.Phase, Is.EqualTo(GamePhase.NightAnnouncement));
            Assert.That(f.Rules.Project(f.Players[0].PlayerId).Seats.All(s => s.Alive), Is.True);
            Assert.That(f.Rules.State.NightNumber, Is.EqualTo(2));
        }

        [Test]
        public void CaptainBreaksOnlyReceivedTieAndDeadObserverCannotAct()
        {
            var f = new Fixture();
            f.Clock.NowSeconds = 325; f.Rules.Tick();
            Assert.That(f.Apply(0, (GameCommandKind)3, f.Players[1].PlayerId).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(f.Apply(2, (GameCommandKind)3, f.Players[3].PlayerId).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            f.Clock.NowSeconds = 505; f.Rules.Tick();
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
            var f = new Fixture();
            // A second fixture begins at the first dawn; remove four participants before PreDay ends.
            // The assertion verifies that a leaderless late game does not reopen an election.
            f.Rules.Disconnect(f.Players[1].PlayerId);
            f.Rules.Disconnect(f.Players[2].PlayerId);
            f.Rules.Disconnect(f.Players[3].PlayerId);
            f.Rules.Disconnect(f.Players[4].PlayerId);
            Assert.That(f.Rules.State.Phase, Is.Not.EqualTo((GamePhase)9));
        }
    }
}
