using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    // Reference: 04-visibilite-chats-et-interactions §§1-6, 02 roles Voyante/Sorciere/Petite Fille,
    // 01 cycle §§3-5. These are authority DTO/codec tests; TLS writers have separate PlayMode coverage.
    public sealed class GameFiveRolePrivacyTests
    {
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }
        sealed class FixedRandom : IGameRandom { public int NextExclusive(int upperBound) => 0; }

        sealed class Fixture
        {
            public readonly Clock Clock = new Clock();
            public readonly Guid Session = Guid.NewGuid();
            public readonly PlayerPresence[] Roster = Enumerable.Range(0, 6)
                .Select(i => new PlayerPresence(Guid.NewGuid(), "Joueur" + i, i)).ToArray();
            public readonly GameRules Rules;
            readonly Dictionary<GameRole, List<Guid>> roles = new Dictionary<GameRole, List<Guid>>();
            long sequence = 2;

            public Fixture()
            {
                Rules = new GameRules(Session, Roster[0].PlayerId, Clock, new FixedRandom());
                var start = new GameCommand(Session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start);
                Assert.That(Rules.TryStart(Roster[0].PlayerId, Roster,
                    GameComposition.Preset(6, CompositionMode.FiveRoles), start).Status,
                    Is.EqualTo(GameCommandStatus.Accepted));
                foreach (var player in Roster)
                {
                    var role = Rules.Project(player.PlayerId).Role;
                    if (!roles.ContainsKey(role)) roles.Add(role, new List<Guid>());
                    roles[role].Add(player.PlayerId);
                }
            }

            public Guid One(GameRole role) => roles[role][0];
            public Guid OtherWolf => roles[GameRole.Wolf][1];
            public GameCommand Command(GameCommandKind kind, Guid? target = null) =>
                new GameCommand(Session, Rules.State.GameId, Rules.State.TurnId,
                    Guid.NewGuid(), sequence++, kind, target);
            public void Advance(double now)
            { Clock.NowSeconds = now; Rules.Tick(); }
            public GameView Wire(Guid id) => GameWire.ReadView(GameWire.WriteView(Rules.Project(id)));
            public IEnumerable<Guid> All => Roster.Select(p => p.PlayerId);
        }

        static void AssertSecretBoundaries(Fixture f, GamePhase phase)
        {
            Assert.That(f.Rules.State.Phase, Is.EqualTo(phase));
            var seer = f.One(GameRole.Seer); var witch = f.One(GameRole.Witch);
            var girl = f.One(GameRole.LittleGirl); var villager = f.One(GameRole.Villager);
            foreach (var id in f.All)
            {
                var dto = f.Rules.Project(id);
                var bytes = GameWire.WriteView(dto);
                var view = GameWire.ReadView(bytes);
                Assert.That(view.SelfId, Is.EqualTo(id));
                Assert.That(view.Role, Is.EqualTo(dto.Role));
                Assert.That(view.Seats.Count, Is.EqualTo(6));
                Assert.That(view.Seats.Where(s => s.Alive).All(s => !s.RevealedRole.HasValue), Is.True);
                Assert.That(view.WolfPartners.Count, Is.EqualTo(view.Role == GameRole.Wolf ? 1 : 0));
                Assert.That(view.Witch != null, Is.EqualTo(id == witch));
                Assert.That(view.SeerLastResult != null, Is.EqualTo(id == seer && dto.SeerLastResult != null));
                var self = view.Seats.Single(s => s.PlayerId == id);
                Assert.That(view.CanConsult, Is.EqualTo(phase == GamePhase.Seer && id == seer && self.Alive));
                Assert.That(view.Witch?.CanAct == true, Is.EqualTo(phase == GamePhase.Witch && id == witch && self.Alive));
                var awake = self.Alive && ((phase == GamePhase.Seer && id == seer) ||
                    (phase == GamePhase.Wolves && view.Role == GameRole.Wolf) ||
                    (phase == GamePhase.Witch && id == witch));
                Assert.That(view.IsAsleep, Is.EqualTo(!awake), id.ToString());
                Assert.That(view.CanSeeGaze, Is.EqualTo(awake));
                Assert.That(view.CanSendGaze, Is.EqualTo(awake));
                Assert.That(view.VisiblePlayerIds.Count, Is.EqualTo(awake ?
                    view.Seats.Count(s => s.Alive && s.Connected) - 1 : 0));
                var chat = ChatPermissions.For(f.Rules.State, id, self.Connected);
                Assert.That(chat.CanRead(ChatChannel.Murmurs),
                    Is.EqualTo(phase == GamePhase.Wolves && id == girl && self.Alive));
                Assert.That(chat.CanWrite(ChatChannel.Wolves),
                    Is.EqualTo(phase == GamePhase.Wolves && view.Role == GameRole.Wolf && self.Alive));
                Assert.That(chat.CanWrite(ChatChannel.Murmurs), Is.False);
                if (id == girl || id == villager)
                {
                    Assert.That(view.WolfResult, Is.Null);
                    Assert.That(view.Ballots, Is.Empty);
                    Assert.That(view.EligibleTargets, Is.Empty);
                }
                Assert.That(GameWire.WriteView(view), Is.EqualTo(bytes));
            }
        }

        [Test]
        public void SixRecipientsKeepRoleBoundariesThroughNightAndPublicDay()
        {
            var f = new Fixture();
            f.Advance(110); // first night -> role transition
            Assert.That(f.Rules.State.Phase, Is.EqualTo(GamePhase.RoleTransition));
            Assert.That(f.Wire(f.One(GameRole.LittleGirl)).VisiblePlayerIds, Is.Empty);
            f.Advance(113);
            AssertSecretBoundaries(f, GamePhase.Seer);
            var seer = f.One(GameRole.Seer); var target = f.One(GameRole.Witch);
            Assert.That(f.Rules.Apply(seer, f.Command(GameCommandKind.ConsultRole, target)).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(f.Wire(seer).SeerLastResult.Role, Is.EqualTo(GameRole.Witch));
            foreach (var id in f.All.Where(id => id != seer))
                Assert.That(f.Wire(id).SeerLastResult, Is.Null);
            f.Advance(116);
            AssertSecretBoundaries(f, GamePhase.Wolves);
            var wolf = f.One(GameRole.Wolf); var victim = f.OtherWolf;
            var sleeper = f.One(GameRole.LittleGirl);
            var before = f.Wire(sleeper); var beforeBytes = GameWire.WriteView(before);
            Assert.That(f.Rules.Apply(wolf, f.Command(GameCommandKind.ToggleVote, victim)).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(f.Wire(wolf).Ballots.Single().TargetId, Is.EqualTo(victim));
            Assert.That(f.Wire(f.OtherWolf).Ballots.Single().TargetId, Is.EqualTo(victim));
            Assert.That(f.Wire(sleeper).Revision, Is.EqualTo(before.Revision));
            Assert.That(GameWire.WriteView(f.Wire(sleeper)), Is.EqualTo(beforeBytes));
            f.Advance(146);
            Assert.That(f.Rules.State.Phase, Is.EqualTo(GamePhase.RoleTransition));
            f.Advance(149);
            AssertSecretBoundaries(f, GamePhase.Witch);
            Assert.That(f.Wire(f.One(GameRole.Witch)).Witch.WolfVictimId, Is.EqualTo(victim));
            foreach (var id in f.All.Where(id => id != f.One(GameRole.Witch)))
                Assert.That(f.Wire(id).Witch, Is.Null);
            Assert.That(f.Rules.Apply(f.One(GameRole.Witch),
                f.Command(GameCommandKind.PassWitch)).Status, Is.EqualTo(GameCommandStatus.Accepted));
            f.Advance(152);
            Assert.That(f.Rules.State.Phase, Is.EqualTo(GamePhase.PreDay));
            foreach (var id in f.All)
            {
                var view = f.Wire(id);
                Assert.That(view.Seats.Single(s => s.PlayerId == victim).RevealedRole,
                    Is.EqualTo(GameRole.Wolf));
                Assert.That(view.Seats.Single(s => s.PlayerId == victim).DeathReason, Is.EqualTo("Night"));
                Assert.That(view.VisiblePlayerIds.Contains(victim), Is.False);
                Assert.That(view.CanSeeGaze, Is.True);
                Assert.That(view.SeerLastResult != null, Is.EqualTo(id == seer));
            }
            Assert.That(f.Wire(victim).IsAsleep, Is.False);
            Assert.That(f.Wire(victim).CanSendGaze, Is.False);
            Assert.That(f.Wire(victim).CanVote, Is.False);
            Assert.That(f.Wire(victim).WolfPartners.Single().PlayerId, Is.EqualTo(wolf));
            Assert.That(ChatPermissions.For(f.Rules.State, victim, true).CanWrite(ChatChannel.Dead), Is.True);

            // A connected dead Wolf remains an audience when the next night begins.
            f.Advance(154); // election
            f.Advance(334); // village vote; the unopposed first candidate becomes captain
            f.Advance(514); // no elimination, next night announcement
            f.Advance(519); // role transition
            f.Advance(522); // Seer, with one Wolf dead
            AssertSecretBoundaries(f, GamePhase.Seer);
            Assert.That(f.Wire(victim).VisiblePlayerIds, Is.Empty);
            Assert.That(f.Wire(victim).SeerLastResult, Is.Null);
            Assert.That(f.Wire(seer).SeerLastResult.NightNumber, Is.EqualTo(1));

            // With the last Wolf removed, verdict is public and reset purges all private state.
            f.Rules.Disconnect(wolf);
            Assert.That(f.Rules.State.Phase, Is.EqualTo(GamePhase.Result));
            foreach (var id in f.All)
            {
                var result = f.Wire(id);
                Assert.That(result.Outcome, Is.EqualTo(GameOutcome.Village));
                Assert.That(result.Seats.All(s => s.RevealedRole.HasValue), Is.True);
                Assert.That(result.SeerLastResult != null, Is.EqualTo(id == seer));
            }
            var oldGame = f.Rules.State.GameId;
            Assert.That(f.Rules.ReturnToLobby(f.Roster[0].PlayerId,
                new GameCommand(f.Session, oldGame, f.Rules.State.TurnId,
                    Guid.NewGuid(), 100, GameCommandKind.ReturnToLobby)), Is.True);
            Assert.That(f.Rules.State, Is.Null);
            Assert.That(f.Rules.TryStart(f.Roster[0].PlayerId, f.Roster,
                GameComposition.Preset(6, CompositionMode.FiveRoles),
                new GameCommand(f.Session, Guid.Empty, 0, Guid.NewGuid(), 101,
                    GameCommandKind.Start)).Status, Is.EqualTo(GameCommandStatus.Accepted));
            Assert.That(f.Rules.State.GameId, Is.Not.EqualTo(oldGame));
            foreach (var id in f.All)
            {
                var reset = f.Wire(id);
                Assert.That(reset.SeerLastResult, Is.Null);
                Assert.That(reset.Witch?.LifeAvailable, Is.EqualTo(id == f.One(GameRole.Witch) ? (bool?)true : null));
                Assert.That(reset.Witch?.DeathAvailable, Is.EqualTo(id == f.One(GameRole.Witch) ? (bool?)true : null));
            }
        }

        [Test]
        public void SuccessionSuspendsSeerWithoutExtendingItsDeadlineOrPublishingResult()
        {
            var f = new Fixture();
            f.Advance(197); // complete the first night with no attack or power action
            f.Advance(199); // public captain election
            var seer = f.One(GameRole.Seer); var captain = f.One(GameRole.Villager);
            Assert.That(f.Rules.Apply(captain,
                f.Command(GameCommandKind.ChooseTarget, captain)).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            f.Advance(379); // election resolves to the sole voted candidate
            Assert.That(f.Rules.State.CaptainId, Is.EqualTo(captain));
            f.Advance(559); // no village elimination; second night
            f.Advance(564); // transition
            f.Advance(567); // Seer
            var deadline = f.Rules.State.Deadline;
            f.Rules.Disconnect(captain);
            Assert.That(f.Rules.State.Phase, Is.EqualTo(GamePhase.CaptainSuccession));
            foreach (var id in f.All)
            {
                var view = f.Wire(id);
                Assert.That(view.ScenePeriod, Is.EqualTo(ScenePeriod.Night));
                Assert.That(view.IsAsleep, Is.True);
                Assert.That(view.VisiblePlayerIds, Is.Empty);
                Assert.That(view.CanConsult, Is.False);
                Assert.That(view.CanVote, Is.False, "Disconnected captain has no live TLS action");
            }
            var interrupted = f.Command(GameCommandKind.ConsultRole, f.One(GameRole.Witch));
            Assert.That(f.Rules.Apply(seer, interrupted).Status, Is.EqualTo(GameCommandStatus.Rejected));
            // A disconnected former captain cannot send on TLS. The real 30 s expiry resumes authority.
            f.Advance(582);
            Assert.That(f.Rules.State.Phase, Is.EqualTo(GamePhase.CaptainSuccession));
            f.Advance(597);
            Assert.That(f.Rules.State.Phase, Is.EqualTo(GamePhase.RoleTransition));
            Assert.That(f.Rules.State.Deadline, Is.EqualTo(600).Within(.001));
            Assert.That(f.Wire(seer).SeerLastResult, Is.Null);
            Assert.That(f.Rules.Apply(seer, interrupted).Status, Is.EqualTo(GameCommandStatus.Rejected));
            Assert.That(deadline, Is.EqualTo(582).Within(.001));
        }

        [Test]
        public void DecoderRejectsNewPhaseRoleFlagsCountsAndTrailingBytes()
        {
            var f = new Fixture(); var valid = GameWire.WriteView(f.Wire(f.One(GameRole.Seer)));
            Assert.Throws<InvalidDataException>(() => GameWire.ReadView(null));
            Assert.That(() => GameWire.ReadView(valid.Take(valid.Length - 1).ToArray()),
                Throws.InstanceOf<IOException>());
            Assert.Throws<InvalidDataException>(() => GameWire.ReadView(valid.Concat(new byte[] { 0 }).ToArray()));
            foreach (var mutation in new[] { (56, (byte)255), (90, (byte)255),
                (92, (byte)2), (93, (byte)2), (94, (byte)13) })
            {
                var invalid = (byte[])valid.Clone(); invalid[mutation.Item1] = mutation.Item2;
                Assert.Throws<InvalidDataException>(() => GameWire.ReadView(invalid));
            }
            var command = f.Command(GameCommandKind.ConsultRole, f.One(GameRole.Witch));
            var commandBytes = GameWire.WriteCommand(command);
            foreach (var mutation in new[] { (64, (byte)255), (65, (byte)2) })
            {
                var invalid = (byte[])commandBytes.Clone(); invalid[mutation.Item1] = mutation.Item2;
                Assert.Throws<InvalidDataException>(() => GameWire.ReadCommand(invalid));
            }
            Assert.Throws<InvalidDataException>(() => GameWire.ReadCommand(commandBytes.Concat(new byte[] { 0 }).ToArray()));
            var ack = GameWire.WriteResult(new CommandResult(Guid.NewGuid(), GameCommandStatus.Rejected,
                1, GameCommandError.InvalidTarget));
            foreach (var mutation in new[] { (16, (byte)255), (25, (byte)255) })
            {
                var invalid = (byte[])ack.Clone(); invalid[mutation.Item1] = mutation.Item2;
                Assert.Throws<InvalidDataException>(() => GameWire.ReadResult(invalid));
            }
            Assert.Throws<InvalidDataException>(() => GameWire.ReadResult(ack.Concat(new byte[] { 0 }).ToArray()));
        }
    }
}
