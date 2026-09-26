using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Werewolf.Game;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class GameStartTests
    {
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 12; }
        sealed class Random : IGameRandom
        {
            int next;
            public int NextExclusive(int upperBound) => next++ % upperBound;
        }
        static List<PlayerPresence> Roster(int count) => Enumerable.Range(0, count)
            .Select(i => new PlayerPresence(Guid.NewGuid(), "Personne" + i, i)).ToList();

        [TestCase(6, 2)] [TestCase(7, 2)] [TestCase(8, 2)]
        [TestCase(9, 3)] [TestCase(10, 3)] [TestCase(11, 3)] [TestCase(12, 3)]
        public void PresetAndSeatsAreAssignedWithoutReplacement(int count, int wolves)
        {
            var roster = Roster(count); var session = Guid.NewGuid();
            var rules = new GameRules(session, roster[0].PlayerId, new Clock(), new Random());
            var command = new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start);
            var result = rules.TryStart(roster[0].PlayerId, roster, command);
            Assert.That(result.Status, Is.EqualTo(GameCommandStatus.Accepted));
            var views = roster.Select(p => rules.Project(p.PlayerId)).ToArray();
            Assert.That(views.All(v => v != null && v.GameId == views[0].GameId), Is.True);
            Assert.That(views.Count(v => v.Role == GameRole.Wolf), Is.EqualTo(wolves));
            Assert.That(views[0].Seats.Select(s => s.SeatIndex).Distinct().Count(), Is.EqualTo(count));
            Assert.That(views[0].Seats.Select(s => s.PlayerId).Distinct().Count(), Is.EqualTo(count));
            Assert.That(views.Where(v => v.Role == GameRole.Villager).All(v => v.WolfPartners.Count == 0), Is.True);
        }

        [TestCase(5)] [TestCase(13)]
        public void InvalidHeadcountCannotStart(int count)
        {
            var roster = Roster(count); var session = Guid.NewGuid();
            var rules = new GameRules(session, roster[0].PlayerId, new Clock(), new Random());
            Assert.That(rules.TryStart(roster[0].PlayerId, roster,
                new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start)).Status,
                Is.EqualTo(GameCommandStatus.Rejected));
        }

        [Test]
        public void GuestAndRepeatedStartCannotRedistribute()
        {
            var roster = Roster(6); var session = Guid.NewGuid(); var id = Guid.NewGuid();
            var rules = new GameRules(session, roster[0].PlayerId, new Clock(), new Random());
            var command = new GameCommand(session, Guid.Empty, 0, id, 1, GameCommandKind.Start);
            Assert.That(rules.TryStart(roster[1].PlayerId, roster, command).Status, Is.EqualTo(GameCommandStatus.Rejected));
            Assert.That(rules.TryStart(roster[0].PlayerId, roster, command).Status, Is.EqualTo(GameCommandStatus.Accepted));
            var game = rules.State.GameId;
            Assert.That(rules.TryStart(roster[0].PlayerId, roster, command).Status, Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(rules.TryStart(roster[0].PlayerId, roster,
                new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 2, GameCommandKind.Start)).Status,
                Is.EqualTo(GameCommandStatus.Rejected));
            Assert.That(rules.State.GameId, Is.EqualTo(game));
        }
    }
}
