using System;
using System.Linq;
using NUnit.Framework;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class GameProjectionTests
    {
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }
        sealed class Random : IGameRandom { public int NextExclusive(int upperBound) => 0; }

        [Test]
        public void SecretBallotDoesNotChangeSleeperDtoOrBytes()
        {
            var roster = Enumerable.Range(0, 6).Select(i => new PlayerPresence(Guid.NewGuid(), "Joueur" + i, i)).ToArray();
            var clock = new Clock(); var session = Guid.NewGuid();
            var rules = new GameRules(session, roster[0].PlayerId, clock, new Random());
            rules.TryStart(roster[0].PlayerId, roster,
                new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start));
            clock.NowSeconds = 113; rules.Tick();
            var wolf = roster.First(p => rules.Project(p.PlayerId).Role == GameRole.Wolf);
            var sleeper = roster.First(p => rules.Project(p.PlayerId).Role == GameRole.Villager);
            var old = rules.Project(sleeper.PlayerId); var bytes = GameWire.WriteView(old);
            var target = roster.Last().PlayerId;
            Assert.That(rules.Apply(wolf.PlayerId, new GameCommand(session, rules.State.GameId,
                rules.State.TurnId, Guid.NewGuid(), 2, GameCommandKind.ToggleVote, target)).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            var after = rules.Project(sleeper.PlayerId);
            Assert.That(after.Revision, Is.EqualTo(old.Revision));
            Assert.That(GameWire.WriteView(after), Is.EqualTo(bytes));
            Assert.That(after.Ballots, Is.Empty);
            Assert.That(after.EligibleTargets, Is.Empty);
            Assert.That(after.OwnVote, Is.Null);
            Assert.That(after.WolfResult, Is.Null);
            Assert.That(after.VisiblePlayerIds, Is.Empty);
            Assert.That(after.IsAsleep, Is.True);
            var wolfView = GameWire.ReadView(GameWire.WriteView(rules.Project(wolf.PlayerId)));
            Assert.That(wolfView.CanVote, Is.True);
            Assert.That(wolfView.Ballots.Count, Is.EqualTo(1));
            Assert.That(wolfView.EligibleTargets.Count, Is.EqualTo(6));
            Assert.That(wolfView.VisiblePlayerIds.Count, Is.EqualTo(5));
        }

        [Test]
        public void DeadRecipientHasNoNightVotesOrVisibleAvatarsOnTheWire()
        {
            var roster = Enumerable.Range(0, 6).Select(i => new PlayerPresence(Guid.NewGuid(), "Joueur" + i, i)).ToArray();
            var clock = new Clock(); var session = Guid.NewGuid();
            var rules = new GameRules(session, roster[0].PlayerId, clock, new Random());
            rules.TryStart(roster[0].PlayerId, roster,
                new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start));
            var dead = roster.First(p => rules.Project(p.PlayerId).Role == GameRole.Villager);
            rules.Disconnect(dead.PlayerId);
            clock.NowSeconds = 113; rules.Tick();
            var view = GameWire.ReadView(GameWire.WriteView(rules.Project(dead.PlayerId)));
            Assert.That(view.IsAsleep, Is.True);
            Assert.That(view.CanVote || view.CanObserveVote || view.CanSeeGaze || view.CanSendGaze, Is.False);
            Assert.That(view.Ballots, Is.Empty); Assert.That(view.EligibleTargets, Is.Empty);
            Assert.That(view.VisiblePlayerIds, Is.Empty);
            Assert.That(view.Seats.First(s => s.PlayerId == dead.PlayerId).RevealedRole, Is.EqualTo(GameRole.Villager));
        }
    }
}
