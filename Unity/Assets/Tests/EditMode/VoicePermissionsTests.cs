using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class VoicePermissionsTests
    {
        sealed class Clock : IGameClock { public double NowSeconds => 100; }
        sealed class Random : IGameRandom { public int NextExclusive(int upperBound) => 0; }
        [Test]
        public void LivingDeadNightAndResultUsePublicStateOnly()
        {
            var ids = Enumerable.Range(0, 6).Select(_ => Guid.NewGuid()).ToArray();
            var session = Guid.NewGuid();
            var rules = new GameRules(session, ids[0], new Clock(), new Random());
            var roster = ids.Select((id, i) => new PlayerPresence(id, "P" + i, i)).ToArray();
            Assert.That(rules.TryStart(ids[0], roster,
                new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start)).Status,
                Is.EqualTo(GameCommandStatus.Accepted));
            var state = rules.State;
            var participants = ((System.Collections.IEnumerable)typeof(GameState).GetProperty("Participants",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(state)).Cast<object>().ToArray();
            participants[2].GetType().GetField("Alive").SetValue(participants[2], false);
            participants[3].GetType().GetField("Alive").SetValue(participants[3], false);
            Assert.That(VoicePermissions.CanDeliver(state, ids[0], ids[1], false), Is.True);
            Assert.That(VoicePermissions.CanDeliver(state, ids[0], ids[2], false), Is.True);
            Assert.That(VoicePermissions.CanDeliver(state, ids[2], ids[3], false), Is.True);
            Assert.That(VoicePermissions.CanDeliver(state, ids[2], ids[0], false), Is.False);
            Assert.That(VoicePermissions.CanDeliver(state, ids[0], ids[1], true), Is.False);
            Assert.That(VoicePermissions.CanDeliver(state, ids[2], ids[3], true), Is.True);
            participants[1].GetType().GetField("Connected").SetValue(participants[1], false);
            Assert.That(VoicePermissions.CanDeliver(state, ids[0], ids[1], false), Is.False);
            typeof(GameState).GetProperty("Phase").SetValue(state, GamePhase.Result);
            Assert.That(VoicePermissions.CanDeliver(state, ids[2], ids[0], true), Is.True);
        }
        [Test]
        public void NightSuccessionStaysSilentForEveryRoleAndPendingSecret()
        {
            var ids = Enumerable.Range(0, 6).Select(_ => Guid.NewGuid()).ToArray();
            var session = Guid.NewGuid();
            var rules = new GameRules(session, ids[0], new Clock(), new Random());
            var roster = ids.Select((id, i) => new PlayerPresence(id, "P" + i, i)).ToArray();
            rules.TryStart(ids[0], roster,
                new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start));
            var state = rules.State;
            var participants = ((System.Collections.IEnumerable)typeof(GameState).GetProperty("Participants",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(state)).Cast<object>().ToArray();
            var continuationType = typeof(GameState).Assembly.GetType("Werewolf.Game.PendingContinuation");
            var continuation = Activator.CreateInstance(continuationType, true);
            continuationType.GetField("ScenePeriod").SetValue(continuation, ScenePeriod.Night);
            typeof(GameState).GetProperty("Continuation", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(state, continuation);
            typeof(GameState).GetProperty("Phase").SetValue(state, GamePhase.CaptainSuccession);
            foreach (var role in Enum.GetValues(typeof(GameRole)).Cast<GameRole>())
            {
                participants[0].GetType().GetField("Role").SetValue(participants[0], role);
                Assert.That(VoicePermissions.For(state, ids[0], true, true).CanSend, Is.False, role.ToString());
                Assert.That(VoicePermissions.CanDeliver(state, ids[0], ids[1], true), Is.False);
            }
            continuationType.GetField("ScenePeriod").SetValue(continuation, ScenePeriod.Day);
            Assert.That(VoicePermissions.CanDeliver(state, ids[0], ids[1], true), Is.True);
        }
    }
}
