using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class GameWitchTests
    {
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }
        sealed class Random : IGameRandom { public int NextExclusive(int upperBound) => 0; }

        // Internal authority fixture. Production admission still excludes Witch at T1.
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
            var witch = people.Cast<object>().First(p =>
                (Guid)p.GetType().GetField("Id").GetValue(p) == roster[0].PlayerId);
            witch.GetType().GetField("Role").SetValue(witch, GameRole.Witch);
            typeof(GameState).GetProperty("Phase").SetValue(state, GamePhase.Witch);
            typeof(GameState).GetProperty("Deadline").SetValue(state, 130d);
            typeof(GameState).GetProperty("NightRoleIndex", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(state, 3);
            typeof(GameState).GetProperty("WolfResult", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(state, roster[0].PlayerId);
            var pending = (IList)typeof(GameState).GetProperty("PendingDeaths",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(state);
            var deathType = typeof(GameState).Assembly.GetType("Werewolf.Game.GamePendingDeath");
            var death = Activator.CreateInstance(deathType);
            deathType.GetField("TargetId").SetValue(death, roster[0].PlayerId);
            deathType.GetField("NightNumber").SetValue(death, 1);
            deathType.GetField("Reason").SetValue(death, "Wolves");
            pending.Add(death);
            typeof(GameState).GetProperty("Revision", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(state, 2L);
            return (rules, clock, roster, session);
        }

        [Test]
        public void HealRealWolfVictimConsumesLifeAndKeepsWitchAliveAtDawn()
        {
            var f = Fixture(); var witch = f.roster[0].PlayerId;
            var command = new GameCommand(f.session, f.rules.State.GameId, f.rules.State.TurnId,
                Guid.NewGuid(), 2, GameCommandKind.HealWolfVictim, witch);
            var result = f.rules.Apply(witch, command);
            Assert.That(result.Status, Is.EqualTo(GameCommandStatus.Accepted),
                "A living Witch can save the real pending Wolves victim");
            Assert.That((bool)typeof(GameState).GetProperty("WitchLifeUsed",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(f.rules.State), Is.True);
            f.clock.NowSeconds = 134; f.rules.Tick();
            Assert.That(f.rules.Project(witch).Seats.First(s => s.PlayerId == witch).Alive, Is.True);
            Assert.That(f.rules.Project(f.roster[1].PlayerId).Witch, Is.Null);
        }
    }
}
