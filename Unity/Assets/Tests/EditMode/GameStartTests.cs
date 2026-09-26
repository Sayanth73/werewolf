using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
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
        static GameView WithPartners(GameView view, IReadOnlyList<GameSeat> partners)
            => new GameView(view.SessionId, view.GameId, view.TurnId, view.Revision,
                view.PermissionEpoch, view.Phase, view.NightNumber, view.Deadline, view.ServerNow,
                view.SelfId, view.Role, view.Camp, view.Seats, partners, view.CanSeeGaze,
                view.CanSendGaze, view.IsAsleep, view.CanVote, view.CanObserveVote,
                view.OwnVote, view.WolfResult, view.EligibleTargets, view.Ballots,
                view.VisiblePlayerIds, view.CaptainId, view.ScenePeriod, view.Outcome,
                view.WinnerIds, view.SurvivorIds);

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
        public void InvalidRosterAndUnavailableRoleCommandAreRejected()
        {
            var roster = Roster(6); var session = Guid.NewGuid();
            var rules = new GameRules(session, roster[0].PlayerId, new Clock(), new Random());
            roster[5] = new PlayerPresence(roster[1].PlayerId, "Doublon", 5);
            Assert.That(rules.TryStart(roster[0].PlayerId, roster,
                new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start)).Status,
                Is.EqualTo(GameCommandStatus.Rejected));
            roster[5] = new PlayerPresence(Guid.NewGuid(), "Reprise", 5);
            Assert.That(rules.TryStart(roster[0].PlayerId, roster,
                new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 2, (GameCommandKind)255)).Status,
                Is.EqualTo(GameCommandStatus.Rejected));
            Assert.That(() => GameWire.WriteCommand(new GameCommand(session, Guid.Empty, 0,
                Guid.NewGuid(), 3, (GameCommandKind)255)), Throws.TypeOf<InvalidDataException>());
            Assert.That(rules.State, Is.Null);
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

        [Test]
        public void RecipientWireHasOnlyOwnRoleAndAuthorizedPartners()
        {
            var roster = Roster(8); var session = Guid.NewGuid();
            var rules = new GameRules(session, roster[0].PlayerId, new Clock(), new Random());
            rules.TryStart(roster[0].PlayerId, roster,
                new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start));
            foreach (var player in roster)
            {
                var own = rules.Project(player.PlayerId);
                var bytes = GameWire.WriteView(own);
                var read = GameWire.ReadView(bytes);
                Assert.That(read.SelfId, Is.EqualTo(player.PlayerId));
                Assert.That(read.Role, Is.EqualTo(own.Role));
                Assert.That(read.WolfPartners.Count, Is.EqualTo(own.Role == GameRole.Wolf ? 1 : 0));
                Assert.That(bytes.Length, Is.LessThan(1024));
                Assert.That(() => GameWire.ReadView(bytes.Concat(new byte[] { 0 }).ToArray()), Throws.TypeOf<InvalidDataException>());
                if (own.Role == GameRole.Villager)
                    Assert.That(read.WolfPartners, Is.Empty, "No third-party wolf list on village wire");
            }
        }

        [Test]
        public void CustomFiveWolvesKeepFourDistinctPartnersOnPrivateWire()
        {
            var roster = Roster(6); var session = Guid.NewGuid();
            var rules = new GameRules(session, roster[0].PlayerId, new Clock(), new Random());
            var composition = new GameComposition(1, 5, 0, 0, 0, CompositionMode.Custom);
            Assert.That(rules.TryStart(roster[0].PlayerId, roster, composition,
                new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start)).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            foreach (var player in roster)
            {
                var view = rules.Project(player.PlayerId);
                GameView read = null;
                Assert.DoesNotThrow(() => read = GameWire.ReadView(GameWire.WriteView(view)),
                    "Every accepted custom composition must produce a decodable recipient view");
                var expected = view.Role == GameRole.Wolf ? 4 : 0;
                Assert.That(read.WolfPartners.Count, Is.EqualTo(expected));
                Assert.That(read.WolfPartners.Select(p => p.PlayerId).Distinct().Count(), Is.EqualTo(expected));
                Assert.That(read.WolfPartners.All(p => p.PlayerId != player.PlayerId &&
                    read.Seats.Any(s => s.PlayerId == p.PlayerId && s.SeatIndex == p.SeatIndex)), Is.True);
            }
        }

        [Test]
        public void PartnerCodecRejectsDuplicatesForeignSeatsAndNonWolfRecipients()
        {
            var roster = Roster(6); var session = Guid.NewGuid();
            var rules = new GameRules(session, roster[0].PlayerId, new Clock(), new Random());
            Assert.That(rules.TryStart(roster[0].PlayerId, roster,
                new GameComposition(1, 5, 0, 0, 0, CompositionMode.Custom),
                new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start)).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            var views = roster.Select(p => rules.Project(p.PlayerId)).ToArray();
            var wolf = views.First(v => v.Role == GameRole.Wolf);
            var villager = views.Single(v => v.Role == GameRole.Villager);
            var partners = wolf.WolfPartners.ToArray();
            Assert.That(() => GameWire.WriteView(WithPartners(wolf,
                new[] { partners[0], partners[0] })), Throws.TypeOf<InvalidDataException>());
            Assert.That(() => GameWire.WriteView(WithPartners(wolf,
                new[] { new GameSeat(Guid.NewGuid(), "Intrus", 0) })), Throws.TypeOf<InvalidDataException>());
            Assert.That(() => GameWire.WriteView(WithPartners(wolf,
                new[] { wolf.Seats.Single(s => s.PlayerId == wolf.SelfId) })),
                Throws.TypeOf<InvalidDataException>());
            Assert.That(() => GameWire.WriteView(WithPartners(villager,
                new[] { partners[0] })), Throws.TypeOf<InvalidDataException>());

            var wire = GameWire.WriteView(wolf);
            var original = partners[1].PlayerId.ToByteArray();
            var replacement = partners[0].PlayerId.ToByteArray();
            var last = -1;
            for (var i = 0; i <= wire.Length - original.Length; i++)
                if (wire.Skip(i).Take(original.Length).SequenceEqual(original)) last = i;
            Assert.That(last, Is.GreaterThanOrEqualTo(0));
            Array.Copy(replacement, 0, wire, last, replacement.Length);
            wire[last + replacement.Length] = (byte)partners[0].SeatIndex;
            Assert.That(() => GameWire.ReadView(wire), Throws.TypeOf<InvalidDataException>(),
                "A decoded view cannot repeat a wolf partner");
        }

        [Test]
        public void ElevenWolvesFitWithinTwelveSeatWireBoundary()
        {
            var roster = Roster(12); var session = Guid.NewGuid();
            var rules = new GameRules(session, roster[0].PlayerId, new Clock(), new Random());
            Assert.That(rules.TryStart(roster[0].PlayerId, roster,
                new GameComposition(1, 11, 0, 0, 0, CompositionMode.Custom),
                new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start)).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            foreach (var player in roster)
            {
                var view = rules.Project(player.PlayerId);
                Assert.That(GameWire.ReadView(GameWire.WriteView(view)).WolfPartners.Count,
                    Is.EqualTo(view.Role == GameRole.Wolf ? 10 : 0));
            }
        }

        [Test]
        public void StartCacheRejectsChangedIdAndEvictedSequence()
        {
            var roster = Roster(6); var session = Guid.NewGuid();
            var rules = new GameRules(session, roster[0].PlayerId, new Clock(), new Random());
            var id = Guid.NewGuid();
            var first = new GameCommand(session, Guid.Empty, 0, id, 1, GameCommandKind.Start);
            Assert.That(rules.TryStart(roster[0].PlayerId, roster, first).Status, Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(rules.TryStart(roster[0].PlayerId, roster,
                new GameCommand(session, Guid.Empty, 0, id, 2, GameCommandKind.Start)).Status,
                Is.EqualTo(GameCommandStatus.Rejected));
            for (var i = 2; i <= 258; i++) rules.TryStart(roster[0].PlayerId, roster,
                new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), i, GameCommandKind.Start));
            Assert.That(rules.TryStart(roster[0].PlayerId, roster, first).Status, Is.EqualTo(GameCommandStatus.Rejected));
            Assert.That(rules.State.GameId, Is.Not.EqualTo(Guid.Empty));
        }

        [Test]
        public void TimeProgressDoesNotChangeARecipientsViewSequence()
        {
            var roster = Roster(6); var session = Guid.NewGuid(); var clock = new Clock();
            var rules = new GameRules(session, roster[0].PlayerId, clock, new Random());
            rules.TryStart(roster[0].PlayerId, roster,
                new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start));
            var first = rules.Project(roster[1].PlayerId);
            var bytes = GameWire.WriteView(first);
            Assert.That(first.Deadline, Is.EqualTo(22));
            clock.NowSeconds = 19;
            Assert.That(GameWire.WriteView(rules.Project(roster[1].PlayerId)), Is.EqualTo(bytes));
            Assert.That(rules.Project(roster[1].PlayerId).Revision, Is.EqualTo(first.Revision));
        }

        [Test]
        public void WireRejectsMalformedCommandAndUtf8()
        {
            var session = Guid.NewGuid();
            var command = new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start);
            var bytes = GameWire.WriteCommand(command);
            Assert.That(GameWire.ReadCommand(bytes).CommandId, Is.EqualTo(command.CommandId));
            Assert.That(() => GameWire.ReadCommand(bytes.Concat(new byte[] { 0 }).ToArray()), Throws.TypeOf<InvalidDataException>());
            bytes[64] = 255;
            Assert.That(() => GameWire.ReadCommand(bytes), Throws.TypeOf<InvalidDataException>());

            var roster = Roster(6); var rules = new GameRules(session, roster[0].PlayerId, new Clock(), new Random());
            rules.TryStart(roster[0].PlayerId, roster, command);
            var viewBytes = GameWire.WriteView(rules.Project(roster[0].PlayerId));
            var marker = System.Text.Encoding.UTF8.GetBytes("Personne0");
            var offset = Enumerable.Range(0, viewBytes.Length - marker.Length + 1)
                .First(i => viewBytes.Skip(i).Take(marker.Length).SequenceEqual(marker));
            viewBytes[offset] = 0xff;
            Assert.That(() => GameWire.ReadView(viewBytes), Throws.TypeOf<System.Text.DecoderFallbackException>());
        }
    }
}
