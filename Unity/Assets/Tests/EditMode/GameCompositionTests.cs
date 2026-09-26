using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class GameCompositionTests
    {
        sealed class Clock : IGameClock { public double NowSeconds => 0; }
        sealed class CountingRandom : IGameRandom
        {
            public int Draws;
            public int NextExclusive(int upperBound) { Draws++; return Draws % upperBound; }
        }
        static List<PlayerPresence> Roster(int count) => Enumerable.Range(0, count)
            .Select(i => new PlayerPresence(Guid.NewGuid(), "Joueur" + i, i)).ToList();
        static GameComposition Custom(int villagers, int wolves, int seers = 0, int witches = 0,
            int littleGirls = 0) => new GameComposition(villagers, wolves, seers, witches,
                littleGirls, CompositionMode.Custom);

        [TestCase(6, 2)] [TestCase(7, 2)] [TestCase(8, 2)] [TestCase(9, 3)]
        [TestCase(10, 3)] [TestCase(11, 3)] [TestCase(12, 3)]
        public void BothPresetsSumToRosterAndKeepSpecialMaximum(int count, int wolves)
        {
            var basic = GameComposition.Preset(count, CompositionMode.VillageAndWolves);
            var five = GameComposition.Preset(count, CompositionMode.FiveRoles);
            Assert.That(basic.Total, Is.EqualTo(count));
            Assert.That(basic.Wolves, Is.EqualTo(wolves));
            Assert.That(basic.Seers + basic.Witches + basic.LittleGirls, Is.Zero);
            Assert.That(basic.Issue(count, GameRules.SupportedRoles), Is.Empty);
            Assert.That(five.Total, Is.EqualTo(count));
            Assert.That(five.Wolves, Is.EqualTo(wolves));
            Assert.That(five.Seers, Is.EqualTo(1));
            Assert.That(five.Witches, Is.EqualTo(1));
            Assert.That(five.LittleGirls, Is.EqualTo(1));
            Assert.That(five.Issue(count, GameRules.SupportedRoles), Is.Empty);
        }

        [Test]
        public void InvalidCustomCountsExplainExactBlocker()
        {
            Assert.That(Custom(4, 1).Issue(6, GameRules.SupportedRoles), Does.Contain("Total 5 / 6"));
            Assert.That(Custom(12, 1).Issue(6, GameRules.SupportedRoles), Does.Contain("Total 13 / 6"));
            Assert.That(Custom(6, 0).Issue(6, GameRules.SupportedRoles), Does.Contain("au moins un Loup"));
            Assert.That(Custom(0, 6).Issue(6, GameRules.SupportedRoles), Does.Contain("membre du village"));
            Assert.That(Custom(3, 1, 2).Issue(6, GameRules.SupportedRoles), Does.Contain("limité à 1"));
            Assert.That(Custom(-1, 7).Issue(6, GameRules.SupportedRoles), Does.Contain("entre 0 et 12"));
            Assert.That(Custom(5, 1).Issue(5, GameRules.SupportedRoles), Does.Contain("6 à 12"));
            Assert.That(Custom(12, 1).Issue(13, GameRules.SupportedRoles), Does.Contain("6 à 12"));
        }

        [Test]
        public void ChosenCountsAreCopiedIntoPrivateRolesWithSeparateSeatDraws()
        {
            var roster = Roster(6); var session = Guid.NewGuid(); var random = new CountingRandom();
            var rules = new GameRules(session, roster[0].PlayerId, new Clock(), random);
            var composition = Custom(5, 1);
            var command = new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start);
            Assert.That(rules.TryStart(roster[0].PlayerId, roster, composition, command).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(random.Draws, Is.EqualTo(10), "Role and seat Fisher–Yates passes both draw");
            Assert.That(roster.Count(p => rules.Project(p.PlayerId).Role == GameRole.Wolf), Is.EqualTo(1));
            Assert.That(rules.Project(roster[0].PlayerId).Seats.Select(p => p.SeatIndex).Distinct().Count(),
                Is.EqualTo(6));
            Assert.That(composition.Wolves, Is.EqualTo(1), "Input counts remain immutable");
            Assert.That(rules.TryStart(roster[0].PlayerId, roster, Custom(4, 2),
                new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 2, GameCommandKind.Start)).Status,
                Is.EqualTo(GameCommandStatus.Rejected));
            Assert.That(roster.Count(p => rules.Project(p.PlayerId).Role == GameRole.Wolf), Is.EqualTo(1));
        }

        [Test]
        public void AuthorityAdmitsFiveRolesForHostButRejectsNonHost()
        {
            var roster = Roster(6); var session = Guid.NewGuid();
            var rules = new GameRules(session, roster[0].PlayerId, new Clock(), new CountingRandom());
            var command = new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start);
            Assert.That(rules.TryStart(roster[1].PlayerId, roster, Custom(5, 1), command).Status,
                Is.EqualTo(GameCommandStatus.Rejected));
            Assert.That(rules.State, Is.Null);
            Assert.That(rules.TryStart(roster[0].PlayerId, roster, GameComposition.Preset(6,
                CompositionMode.FiveRoles), command).Status, Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(roster.Select(p => rules.Project(p.PlayerId).Role).Distinct().Count(), Is.EqualTo(5));
            Assert.That(GameComposition.Preset(6, CompositionMode.FiveRoles).Issue(6,
                Array.AsReadOnly(new[] { GameRole.Villager, GameRole.Wolf, GameRole.Seer, GameRole.Witch })),
                Does.Contain("pas encore jouables"));
        }
    }
}
