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

        // Internal authority fixture: production admission still rejects Seer until T2 is complete.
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
    }
}
