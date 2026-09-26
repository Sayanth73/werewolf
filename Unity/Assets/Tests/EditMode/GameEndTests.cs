using System;
using System.Linq;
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
            Assert.That(view.Phase, Is.EqualTo(GamePhase.Result));
            Assert.That(view.Seats.Count(s => s.Alive), Is.EqualTo(2));
            Assert.That(view.GetType().GetProperty("WinnerIds"), Is.Not.Null, "Result needs all camp members, including dead ones");
            Assert.That((System.Collections.Generic.IReadOnlyList<Guid>)view.GetType().GetProperty("WinnerIds").GetValue(view),
                Is.EquivalentTo(village.Select(p => p.PlayerId)));
            var frozenTurn = view.TurnId;
            f.clock.NowSeconds = 10000; f.rules.Tick(); f.rules.Tick();
            Assert.That(f.rules.State.TurnId, Is.EqualTo(frozenTurn));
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
    }
}
