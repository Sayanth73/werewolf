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
            clock.NowSeconds = 143; rules.Tick();
            Assert.That(rules.Project(target.PlayerId).Seats.First(s => s.PlayerId == target.PlayerId).Alive, Is.False);
        }
    }
}
