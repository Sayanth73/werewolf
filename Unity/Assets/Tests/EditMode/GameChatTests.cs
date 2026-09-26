using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class GameChatTests
    {
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }
        sealed class Random : IGameRandom { public int NextExclusive(int upperBound) => 0; }
        static (GameRules rules, Guid[] ids, Guid session, Clock clock) Start()
        {
            var ids = Enumerable.Range(0, 6).Select(_ => Guid.NewGuid()).ToArray();
            var session = Guid.NewGuid(); var clock = new Clock();
            var roster = ids.Select((id, i) => new PlayerPresence(id, "Joueur" + i, i)).ToArray();
            var rules = new GameRules(session, ids[0], clock, new Random());
            rules.TryStart(ids[0], roster,
                new GameCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start));
            return (rules, ids, session, clock);
        }
        static void Phase(GameState state, GamePhase phase)
            => typeof(GameState).GetProperty("Phase").SetValue(state, phase);
        static void Kill(GameState state, Guid id)
        {
            var participants = (IEnumerable)typeof(GameState).GetProperty("Participants",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(state);
            foreach (var participant in participants)
                if ((Guid)participant.GetType().GetField("Id", BindingFlags.Instance | BindingFlags.Public).GetValue(participant) == id)
                    participant.GetType().GetField("Alive", BindingFlags.Instance | BindingFlags.Public).SetValue(participant, false);
        }
        [Test]
        public void LobbyCommonMessageIsAcceptedAndProjected()
        {
            var chat = new GameChat(); var actor = Guid.NewGuid(); var session = Guid.NewGuid();
            var command = new ChatCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1,
                ChatChannel.Common, "Bonjour au village");
            Assert.That(chat.TrySend(actor, "Alice", session, null, true, command, 1).Status,
                Is.EqualTo(ChatStatus.Accepted));
            Assert.That(chat.GetView(ChatPermissions.For(null, actor, true)).Single().Text,
                Is.EqualTo("Bonjour au village"));
        }
        [Test]
        public void MatrixSeparatesReadAndWriteAcrossDayNightDeathAndResult()
        {
            var f = Start(); var wolf = f.ids.First(id => f.rules.Project(id).Role == GameRole.Wolf);
            var village = f.ids.First(id => f.rules.Project(id).Role == GameRole.Villager);
            var otherVillage = f.ids.First(id => f.rules.Project(id).Role == GameRole.Villager && id != village);
            var state = f.rules.State;
            Phase(state, GamePhase.Wolves);
            var wolfTurn = ChatPermissions.For(state, wolf, true);
            Assert.That(wolfTurn.CanWrite(ChatChannel.Wolves), Is.True);
            Assert.That(ChatPermissions.For(state, village, true).CanRead(ChatChannel.Wolves), Is.False);
            Assert.That(wolfTurn.CanWrite(ChatChannel.Common), Is.False);
            Kill(state, village);
            var dead = ChatPermissions.For(state, village, true);
            Assert.That(dead.CanRead(ChatChannel.Common), Is.True);
            Assert.That(dead.CanWrite(ChatChannel.Common), Is.False);
            Assert.That(dead.CanWrite(ChatChannel.Dead), Is.True);
            Kill(state, wolf);
            Assert.That(ChatPermissions.For(state, wolf, true).CanRead(ChatChannel.Wolves), Is.False);
            Phase(state, GamePhase.VillageVote);
            Assert.That(ChatPermissions.For(state, otherVillage, true)
                .CanWrite(ChatChannel.Common), Is.True);
            Phase(state, GamePhase.Result);
            Assert.That(ChatPermissions.For(state, village, true).CanWrite(ChatChannel.Common), Is.True);
            Assert.That(ChatPermissions.For(state, wolf, true).CanRead(ChatChannel.Wolves), Is.False);
            Assert.That(ChatPermissions.For(null, village, true).CanWrite(ChatChannel.Common), Is.True);
        }
        [Test]
        public void UnicodeRateDedupHistoryAndResetAreBounded()
        {
            var chat = new GameChat(); var actor = Guid.NewGuid(); var session = Guid.NewGuid();
            var valid = string.Concat(Enumerable.Repeat("e\u0301", 240));
            Assert.That(GameChat.TryNormalizeText(valid, out var clean), Is.True);
            Assert.That(GameChat.CountElements(clean), Is.EqualTo(240));
            Assert.That(GameChat.TryNormalizeText(valid + "x", out _), Is.False);
            Assert.That(GameChat.TryNormalizeText("<b>secret</b>", out _), Is.False);
            Assert.That(GameChat.TryNormalizeText("a\u200bb", out _), Is.False);
            Assert.That(GameChat.TryNormalizeText(new string('é', 240), out _), Is.True);
            for (var i = 1; i <= 5; i++)
            {
                var command = new ChatCommand(session, Guid.Empty, 0, Guid.NewGuid(), i,
                    ChatChannel.Common, "Message" + i);
                Assert.That(chat.TrySend(actor, "Alice", session, null, true, command, 1).Status,
                    Is.EqualTo(ChatStatus.Accepted));
                Assert.That(chat.TrySend(actor, "Alice", session, null, true, command, 1).Status,
                    Is.EqualTo(ChatStatus.Accepted), "replay must not consume rate budget");
            }
            var sixth = new ChatCommand(session, Guid.Empty, 0, Guid.NewGuid(), 6, ChatChannel.Common, "Sixième");
            Assert.That(chat.TrySend(actor, "Alice", session, null, true, sixth, 1).Status,
                Is.EqualTo(ChatStatus.RateLimited));
            var seventh = new ChatCommand(session, Guid.Empty, 0, Guid.NewGuid(), 7, ChatChannel.Common, "Après fenêtre");
            Assert.That(chat.TrySend(actor, "Alice", session, null, true, seventh, 6).Status,
                Is.EqualTo(ChatStatus.Accepted));
            for (var i = 8; i <= 110; i++)
                chat.TrySend(Guid.NewGuid(), "Alice", session, null, true,
                    new ChatCommand(session, Guid.Empty, 0, Guid.NewGuid(), i, ChatChannel.Common, "Suite" + i), 6);
            Assert.That(chat.GetView(ChatPermissions.For(null, actor, true)).Count, Is.EqualTo(100));
            chat.Reset();
            Assert.That(chat.GetView(ChatPermissions.For(null, actor, true)), Is.Empty);
        }
        [Test]
        public void ChatWireRejectsMalformedAndUsesSeparateChannelIds()
        {
            var chat = new GameChat(); var actor = Guid.NewGuid(); var session = Guid.NewGuid();
            foreach (var channel in new[] { ChatChannel.Common, ChatChannel.Dead, ChatChannel.Wolves })
            {
                var state = (GameState)null;
                var command = new ChatCommand(session, Guid.Empty, 0, Guid.NewGuid(),
                    (long)channel, channel, "Texte " + channel);
                var bytes = GameChatWire.WriteCommand(command);
                Assert.That(GameChatWire.ReadCommand(bytes).Text, Is.EqualTo(command.Text));
                Assert.Throws<InvalidDataException>(() => GameChatWire.ReadCommand(bytes.Concat(new byte[] { 0 }).ToArray()));
                Assert.Throws<InvalidDataException>(() => GameChatWire.ReadCommand(bytes.Take(bytes.Length - 1).ToArray()));
            }
            Assert.Throws<InvalidDataException>(() => GameChatWire.ReadCommand(new byte[68]));
            var page = new ChatPage { GameId = Guid.Empty, Context = 1, Channel = ChatChannel.Common,
                Index = 0, Total = 1, Entries = Array.AsReadOnly(new[] {
                    new ChatEntry(1, actor, "Alice", ChatChannel.Common, "Salut") }) };
            var frame = GameChatWire.WritePage(page);
            Assert.That(GameChatWire.ReadPage(frame).Entries[0].MessageId, Is.EqualTo(1));
            Assert.Throws<InvalidDataException>(() => GameChatWire.ReadPage(frame.Concat(new byte[] { 1 }).ToArray()));
        }
        [Test]
        public void ClientMergeKeepsNewestHundredAcrossReadableChannels()
        {
            using (var session = new LobbySession())
            {
                typeof(LobbySession).GetProperty("LocalChatPermissions").SetValue(session,
                    new ChatPermissions(ChatChannel.Common | ChatChannel.Dead, ChatChannel.None));
                var pages = (Dictionary<ChatChannel, List<ChatEntry>>)typeof(LobbySession)
                    .GetField("chatPages", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(session);
                var author = Guid.NewGuid();
                pages[ChatChannel.Dead] = new List<ChatEntry>
                { new ChatEntry(1, author, "Alice", ChatChannel.Dead, "Ancien", 1) };
                pages[ChatChannel.Common] = Enumerable.Range(1, 100)
                    .Select(i => new ChatEntry(i, author, "Bob", ChatChannel.Common, "Récent" + i, i + 1L))
                    .ToList();
                typeof(LobbySession).GetMethod("PublishClientChat", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(session, null);
                Assert.That(session.LocalChatEntries.Count, Is.EqualTo(100));
                Assert.That(session.LocalChatEntries.Any(e => e.Text == "Ancien"), Is.False);
                Assert.That(session.LocalChatEntries.Last().Text, Is.EqualTo("Récent100"));
            }
        }
    }
}
