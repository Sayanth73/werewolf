using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class GameMurmurTests
    {
        sealed class FixedRandom : IGameRandom
        { public int NextExclusive(int upperBound) => upperBound - 1; }
        static void Set(object target, string name, object value) =>
            target.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .SetValue(target, value);
        static GameState State(params (Guid id, GameRole role)[] roles)
        {
            var state = new GameState();
            Set(state, "GameId", Guid.NewGuid()); Set(state, "Phase", GamePhase.Wolves);
            Set(state, "TurnId", 2L); Set(state, "Deadline", 200d);
            var participants = (IList)typeof(GameState).GetProperty("Participants",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(state);
            var participantType = typeof(GameState).Assembly.GetType("Werewolf.Game.GameParticipant");
            foreach (var item in roles)
            {
                var participant = Activator.CreateInstance(participantType);
                participantType.GetField("Id").SetValue(participant, item.id);
                participantType.GetField("Role").SetValue(participant, item.role);
                participants.Add(participant);
            }
            return state;
        }
        static ChatAck Send(GameChat chat, GameState state, Guid actor, string text, long sequence = 1)
        {
            var session = Guid.NewGuid();
            return chat.TrySend(actor, "NomSecret", session, state, true,
                new ChatCommand(session, state.GameId, state.TurnId, Guid.NewGuid(), sequence,
                    ChatChannel.Wolves, text), 100);
        }
        static bool ContainsBytes(byte[] payload, byte[] pattern)
        {
            for (var i = 0; i <= payload.Length - pattern.Length; i++)
                if (payload.Skip(i).Take(pattern.Length).SequenceEqual(pattern)) return true;
            return false;
        }

        [Test]
        public void EligibleLittleGirlReceivesAnonymousWolfTextInInternalAuthorityFixture()
        {
            var session = Guid.NewGuid(); var wolf = Guid.NewGuid(); var girl = Guid.NewGuid();
            var state = State((wolf, GameRole.Wolf), (girl, GameRole.LittleGirl));
            var chat = new GameChat();
            var command = new ChatCommand(session, state.GameId, state.TurnId, Guid.NewGuid(), 1,
                ChatChannel.Wolves, "Choisissons le puits");
            Assert.That(chat.TrySend(wolf, "NomSecret", session, state, true, command, 100).Status,
                Is.EqualTo(ChatStatus.Accepted));
            Assert.That(ChatPermissions.For(state, girl, true).CanRead(ChatChannel.Murmurs), Is.True);
            var murmur = chat.GetMurmurs(state, girl, true);
            Assert.That(murmur.Count, Is.EqualTo(1));
            Assert.That(murmur[0].Text, Is.EqualTo(command.Text));
            Assert.That(murmur[0].Alias, Is.InRange(1, 11));
        }

        [Test]
        public void CodecContainsOnlyAnonymousFieldsAndRejectsMalformedPages()
        {
            var author = Guid.NewGuid(); var girl = Guid.NewGuid(); var canary = "NomSecret";
            var state = State((author, GameRole.Wolf), (girl, GameRole.LittleGirl));
            var chat = new GameChat(new FixedRandom());
            Assert.That(Send(chat, state, author, "Texte prive").Status, Is.EqualTo(ChatStatus.Accepted));
            var wolfView = chat.GetChannel(ChatChannel.Wolves,
                ChatPermissions.For(state, author, true)).Single();
            Assert.That(wolfView.AuthorId, Is.EqualTo(author));
            Assert.That(wolfView.DisplayName, Is.EqualTo(canary));
            Assert.That(wolfView.MessageId, Is.GreaterThan(0));
            var page = new ChatPage { GameId = Guid.NewGuid(), Context = 1, TurnId = 2,
                PermissionEpoch = 3, Channel = ChatChannel.Murmurs, Total = 1, Index = 0,
                Murmurs = chat.GetMurmurs(state, girl, true) };
            var payload = GameChatWire.WritePage(page);
            Assert.That(payload.Length, Is.LessThan(LobbyProtocol.MaxFrame - 6));
            Assert.That(ContainsBytes(payload, author.ToByteArray()), Is.False);
            Assert.That(System.Text.Encoding.UTF8.GetString(payload), Does.Not.Contain(canary));
            var parsed = GameChatWire.ReadPage(payload);
            Assert.That(parsed.Entries, Is.Null);
            Assert.That(parsed.Murmurs.Single().Alias, Is.InRange(1, 11));
            Assert.That(parsed.Murmurs.Single().Order, Is.EqualTo(1));
            Assert.That(parsed.Murmurs.Single().Text, Is.EqualTo(wolfView.Text));
            Assert.That(payload.Length, Is.EqualTo(44 + 1 + 8 + 2 +
                System.Text.Encoding.UTF8.GetByteCount(wolfView.Text)),
                "The anonymous DTO has no source message ID, author GUID, or display name fields");
            Assert.Throws<InvalidDataException>(() => GameChatWire.ReadPage(payload.Take(payload.Length - 1).ToArray()));
            Assert.Throws<InvalidDataException>(() => GameChatWire.ReadPage(payload.Concat(new byte[] { 0 }).ToArray()));
            var illegal = new ChatPage { GameId = page.GameId, Context = 1, Channel = ChatChannel.Murmurs,
                Total = 1, Murmurs = Array.AsReadOnly(new[] { new MurmurEntry(12, "Texte", 1) }) };
            Assert.Throws<InvalidDataException>(() => GameChatWire.WritePage(illegal));
            illegal.Murmurs = Array.AsReadOnly(new[] { new MurmurEntry(1, "Texte", 101) });
            Assert.Throws<InvalidDataException>(() => GameChatWire.WritePage(illegal));
            illegal.Murmurs = Array.AsReadOnly(new[] { new MurmurEntry(1, "e\u0301", 1) });
            Assert.Throws<InvalidDataException>(() => GameChatWire.WritePage(illegal));
            Assert.Throws<InvalidDataException>(() => GameChatWire.WriteCommand(new ChatCommand(Guid.NewGuid(),
                page.GameId, 2, Guid.NewGuid(), 1, ChatChannel.Murmurs, "Forge")));
            Assert.Throws<InvalidDataException>(() => GameChatWire.WriteCommand(new ChatCommand(Guid.NewGuid(),
                page.GameId, 2, Guid.NewGuid(), 1, ChatChannel.Wolves | ChatChannel.Murmurs, "Forge")));
            Assert.Throws<InvalidDataException>(() => GameChatWire.WriteAccess(new ChatAccess { SessionId = Guid.NewGuid(),
                Context = 1, Permissions = new ChatPermissions(ChatChannel.Murmurs, ChatChannel.Murmurs) }));
        }

        [Test]
        [TestCase(10)] [TestCase(11)]
        public void LargeWolfGroupsHaveUniqueStableAliasesIndependentOfRosterOrder(int count)
        {
            var wolves = Enumerable.Range(0, count).Select(_ => Guid.NewGuid()).ToArray();
            var girl = Guid.NewGuid();
            var roles = wolves.Select(id => (id, GameRole.Wolf)).Append((girl, GameRole.LittleGirl)).ToArray();
            var state = State(roles);
            var chat = new GameChat(new FixedRandom());
            foreach (var wolf in wolves)
                Assert.That(Send(chat, state, wolf, wolf.ToString("N")).Status, Is.EqualTo(ChatStatus.Accepted));
            var first = chat.GetMurmurs(state, girl, true);
            Assert.That(first.Select(m => m.Alias).Distinct().Count(), Is.EqualTo(count));
            var reorder = State(roles.Reverse().ToArray());
            var otherChat = new GameChat(new FixedRandom());
            foreach (var wolf in wolves)
                Assert.That(Send(otherChat, reorder, wolf, wolf.ToString("N")).Status, Is.EqualTo(ChatStatus.Accepted));
            Assert.That(otherChat.GetMurmurs(reorder, girl, true).Select(m => m.Alias),
                Is.EqualTo(first.Select(m => m.Alias)));
            chat.RevokeMurmurs();
            Assert.That(chat.GetMurmurs(state, girl, true), Is.Empty);
            Assert.That(Send(chat, state, wolves[0], "Nuit suivante", 2).Status, Is.EqualTo(ChatStatus.Accepted));
            Assert.That(chat.GetMurmurs(state, girl, true).Single().Alias, Is.EqualTo(first[0].Alias));
            var deadWolf = (IList)typeof(GameState).GetProperty("Participants",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(state);
            foreach (var participant in deadWolf)
                if ((Guid)participant.GetType().GetField("Id").GetValue(participant) == wolves[0])
                    participant.GetType().GetField("Alive").SetValue(participant, false);
            chat.RevokeMurmurs();
            Assert.That(Send(chat, state, wolves[1], "Après décès", 2).Status, Is.EqualTo(ChatStatus.Accepted));
            Assert.That(chat.GetMurmurs(state, girl, true).Single().Alias, Is.EqualTo(first[1].Alias));
        }

        [Test]
        public void SixAudiencesAndResultPermissionsExcludePrivateListening()
        {
            var wolf = Guid.NewGuid(); var girl = Guid.NewGuid(); var village = Guid.NewGuid();
            var seer = Guid.NewGuid(); var witch = Guid.NewGuid(); var dead = Guid.NewGuid();
            var state = State((wolf, GameRole.Wolf), (girl, GameRole.LittleGirl),
                (village, GameRole.Villager), (seer, GameRole.Seer), (witch, GameRole.Witch),
                (dead, GameRole.LittleGirl));
            var participants = (IList)typeof(GameState).GetProperty("Participants",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(state);
            foreach (var participant in participants)
                if ((Guid)participant.GetType().GetField("Id").GetValue(participant) == dead)
                    participant.GetType().GetField("Alive").SetValue(participant, false);
            var chat = new GameChat(new FixedRandom());
            Assert.That(Send(chat, state, wolf, "Écoute", 1).Status, Is.EqualTo(ChatStatus.Accepted));
            foreach (var recipient in new[] { wolf, village, seer, witch, dead })
            {
                Assert.That(ChatPermissions.For(state, recipient, true).CanRead(ChatChannel.Murmurs), Is.False);
                Assert.That(chat.GetMurmurs(state, recipient, true), Is.Empty);
            }
            Assert.That(chat.GetMurmurs(state, girl, true).Count, Is.EqualTo(1));
            Assert.That(ChatPermissions.For(state, girl, true).CanWrite(ChatChannel.Murmurs), Is.False);
            Assert.That(ChatPermissions.For(state, girl, false).CanRead(ChatChannel.Murmurs), Is.False);
            Set(state, "Phase", GamePhase.Result);
            foreach (var recipient in new[] { wolf, girl, village, seer, witch, dead })
            {
                var rights = ChatPermissions.For(state, recipient, true);
                Assert.That(rights.CanWrite(ChatChannel.Common), Is.True);
                Assert.That(rights.CanRead(ChatChannel.Murmurs), Is.False);
                Assert.That(rights.CanRead(ChatChannel.Wolves), Is.False);
            }
        }

        [Test]
        public void FiveMessageBurstDeduplicatesAndSixthIsRateLimited()
        {
            var wolf = Guid.NewGuid(); var girl = Guid.NewGuid(); var session = Guid.NewGuid();
            var state = State((wolf, GameRole.Wolf), (girl, GameRole.LittleGirl));
            var chat = new GameChat(new FixedRandom());
            ChatCommand first = null;
            for (var i = 1; i <= 5; i++)
            {
                var command = new ChatCommand(session, state.GameId, state.TurnId, Guid.NewGuid(), i,
                    ChatChannel.Wolves, "Burst" + i);
                if (i == 1) first = command;
                Assert.That(chat.TrySend(wolf, "Nom", session, state, true, command, 100).Status,
                    Is.EqualTo(ChatStatus.Accepted));
            }
            Assert.That(chat.TrySend(wolf, "Nom", session, state, true, first, 100).Status,
                Is.EqualTo(ChatStatus.Accepted));
            var sixth = new ChatCommand(session, state.GameId, state.TurnId, Guid.NewGuid(), 6,
                ChatChannel.Wolves, "Refusé");
            Assert.That(chat.TrySend(wolf, "Nom", session, state, true, sixth, 100).Status,
                Is.EqualTo(ChatStatus.RateLimited));
            Assert.That(chat.GetMurmurs(state, girl, true).Count, Is.EqualTo(5));
            var seventh = new ChatCommand(session, state.GameId, state.TurnId, Guid.NewGuid(), 7,
                ChatChannel.Wolves, "Fenêtre suivante");
            Assert.That(chat.TrySend(wolf, "Nom", session, state, true, seventh, 105).Status,
                Is.EqualTo(ChatStatus.Accepted));
            Assert.That(chat.GetMurmurs(state, girl, true).Count, Is.EqualTo(6));
        }

        [Test]
        public void RevocationAndResetDoNotReplayRawWolfHistory()
        {
            var wolf = Guid.NewGuid(); var girl = Guid.NewGuid(); var village = Guid.NewGuid();
            var state = State((wolf, GameRole.Wolf), (girl, GameRole.LittleGirl), (village, GameRole.Villager));
            var chat = new GameChat(new FixedRandom());
            Assert.That(Send(chat, state, wolf, "Avant").Status, Is.EqualTo(ChatStatus.Accepted));
            Assert.That(chat.GetMurmurs(state, village, true), Is.Empty);
            Assert.That(chat.GetMurmurs(state, girl, false), Is.Empty);
            Set(state, "Phase", GamePhase.CaptainSuccession);
            chat.RevokeMurmurs();
            Assert.That(chat.GetMurmurs(state, girl, true), Is.Empty);
            Set(state, "Phase", GamePhase.Wolves);
            Assert.That(chat.GetMurmurs(state, girl, true), Is.Empty);
            Assert.That(Send(chat, state, wolf, "Après", 2).Status, Is.EqualTo(ChatStatus.Accepted));
            Assert.That(chat.GetMurmurs(state, girl, true).Select(m => m.Text), Is.EqualTo(new[] { "Après" }));
            chat.Reset();
            Assert.That(chat.GetMurmurs(state, girl, true), Is.Empty);
            var aliasMap = (IDictionary)typeof(GameChat).GetField("wolfAliases",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(chat);
            Assert.That(aliasMap.Count, Is.Zero);
            var nextGame = State((wolf, GameRole.Wolf), (girl, GameRole.LittleGirl));
            Assert.That(Send(chat, nextGame, wolf, "Nouveau jeu").Status, Is.EqualTo(ChatStatus.Accepted));
            Assert.That(chat.GetMurmurs(nextGame, girl, true).Select(m => m.Text),
                Is.EqualTo(new[] { "Nouveau jeu" }));
            Assert.That(chat.GetMurmurs(state, girl, true), Is.Empty);
        }

        [Test]
        public void HundredMessageWindowAndForbiddenHistoryDoNotShiftMurmurCursor()
        {
            var wolf = Guid.NewGuid(); var girl = Guid.NewGuid();
            var state = State((wolf, GameRole.Wolf), (girl, GameRole.LittleGirl));
            Set(state, "Deadline", 1000d);
            var a = new GameChat(new FixedRandom()); var b = new GameChat(new FixedRandom());
            var prior = Guid.NewGuid();
            Assert.That(b.TrySend(prior, "Avant", prior, null, true,
                new ChatCommand(prior, Guid.Empty, 0, Guid.NewGuid(), 1, ChatChannel.Common, "Interdit au témoin"),
                1).Status, Is.EqualTo(ChatStatus.Accepted));
            for (var i = 1; i <= 101; i++)
            {
                var text = "Mot" + i;
                foreach (var chat in new[] { a, b })
                {
                    var session = Guid.NewGuid();
                    Assert.That(chat.TrySend(wolf, "Secret", session, state, true,
                        new ChatCommand(session, state.GameId, state.TurnId, Guid.NewGuid(), i,
                            ChatChannel.Wolves, text), 100 + i).Status, Is.EqualTo(ChatStatus.Accepted));
                }
            }
            var first = a.GetMurmurs(state, girl, true);
            var second = b.GetMurmurs(state, girl, true);
            Assert.That(first.Count, Is.EqualTo(100));
            Assert.That(first.First().Text, Is.EqualTo("Mot2"));
            Assert.That(first.Last().Text, Is.EqualTo("Mot101"));
            Assert.That(first.Select(m => m.Order), Is.EqualTo(Enumerable.Range(1, 100).Select(i => (long)i)));
            Assert.That(first.Select(m => (m.Alias, m.Text, m.Order)),
                Is.EqualTo(second.Select(m => (m.Alias, m.Text, m.Order))));
            Assert.That(GameChatWire.WritePage(new ChatPage { GameId = state.GameId, Context = 1,
                Channel = ChatChannel.Murmurs, Total = 17, Index = 16,
                Murmurs = Array.AsReadOnly(first.Skip(96).ToArray()) }).Length,
                Is.LessThan(LobbyProtocol.MaxFrame - 6));
        }

        [Test]
        public void MurmurCodecEnforcesPageAndTextBounds()
        {
            var six = Enumerable.Range(1, 6).Select(i => new MurmurEntry(i,
                new string('é', 240), i)).ToArray();
            var page = new ChatPage { GameId = Guid.NewGuid(), Context = 1,
                Channel = ChatChannel.Murmurs, Total = 17, Index = 0,
                Murmurs = Array.AsReadOnly(six) };
            var bytes = GameChatWire.WritePage(page);
            Assert.That(GameChatWire.ReadPage(bytes).Murmurs.Count, Is.EqualTo(6));
            page.Murmurs = Array.AsReadOnly(six.Append(new MurmurEntry(7, "Plus", 7)).ToArray());
            Assert.Throws<InvalidDataException>(() => GameChatWire.WritePage(page));
            page.Murmurs = Array.AsReadOnly(new[] { new MurmurEntry(1, new string('x', 241), 1) });
            Assert.Throws<InvalidDataException>(() => GameChatWire.WritePage(page));
            page.Murmurs = Array.AsReadOnly(six);
            page.Total = 18;
            Assert.Throws<InvalidDataException>(() => GameChatWire.WritePage(page));
            page.Total = 17;
            var invalid = (byte[])bytes.Clone(); invalid[44] = 12;
            Assert.Throws<InvalidDataException>(() => GameChatWire.ReadPage(invalid));
            invalid = (byte[])bytes.Clone(); invalid[42] = 18;
            Assert.Throws<InvalidDataException>(() => GameChatWire.ReadPage(invalid));
            invalid = (byte[])bytes.Clone(); invalid[44 + 1 + 8 + 2] = 0xFF;
            Assert.Throws<System.Text.DecoderFallbackException>(() => GameChatWire.ReadPage(invalid));
        }
    }
}
