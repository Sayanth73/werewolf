using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Werewolf.Game
{
    [Flags] public enum ChatChannel : byte { None = 0, Common = 1, Dead = 2, Wolves = 4, Murmurs = 8 }
    public enum ChatStatus : byte { Accepted = 1, Refused = 2, TooLong = 3, RateLimited = 4 }

    public sealed class ChatCommand
    {
        public Guid SessionId { get; }
        public Guid GameId { get; }
        public long TurnId { get; }
        public Guid CommandId { get; }
        public long Sequence { get; }
        public ChatChannel Channel { get; }
        public string Text { get; }
        public ChatCommand(Guid sessionId, Guid gameId, long turnId, Guid commandId,
            long sequence, ChatChannel channel, string text)
        { SessionId = sessionId; GameId = gameId; TurnId = turnId; CommandId = commandId;
          Sequence = sequence; Channel = channel; Text = text; }
    }

    public sealed class ChatAck
    {
        public Guid CommandId { get; }
        public ChatStatus Status { get; }
        public ChatAck(Guid id, ChatStatus status) { CommandId = id; Status = status; }
    }

    public sealed class ChatPermissions
    {
        public ChatChannel Read { get; }
        public ChatChannel Write { get; }
        public ChatPermissions(ChatChannel read, ChatChannel write) { Read = read; Write = write; }
        public bool CanRead(ChatChannel channel) => (Read & channel) == channel;
        public bool CanWrite(ChatChannel channel) => (Write & channel) == channel;
        public static ChatPermissions For(GameState state, Guid actor, bool connected)
        {
            if (!connected) return new ChatPermissions(ChatChannel.None, ChatChannel.None);
            if (state == null) return new ChatPermissions(ChatChannel.Common, ChatChannel.Common);
            var self = state.Participants.FirstOrDefault(p => p.Id == actor);
            if (self == null || !self.Connected) return new ChatPermissions(ChatChannel.None, ChatChannel.None);
            var read = ChatChannel.Common; var write = ChatChannel.None;
            if (state.Phase == GamePhase.Result) write |= ChatChannel.Common;
            else
            {
                var day = state.Phase == GamePhase.Day || state.Phase == GamePhase.PreDay ||
                    state.Phase == GamePhase.CaptainElection || state.Phase == GamePhase.VillageVote ||
                    state.Phase == GamePhase.CaptainTieBreak ||
                    state.Phase == GamePhase.CaptainSuccession && state.Continuation?.ScenePeriod == ScenePeriod.Day;
                if (self.Alive && day) write |= ChatChannel.Common;
                if (!self.Alive) { read |= ChatChannel.Dead; write |= ChatChannel.Dead; }
                if (self.Alive && self.Role == GameRole.Wolf && state.Phase == GamePhase.Wolves)
                { read |= ChatChannel.Wolves; write |= ChatChannel.Wolves; }
                if (self.Alive && self.Role == GameRole.LittleGirl && state.Phase == GamePhase.Wolves)
                    read |= ChatChannel.Murmurs;
            }
            return new ChatPermissions(read, write);
        }
    }

    public sealed class ChatEntry
    {
        public long MessageId { get; }
        public Guid AuthorId { get; }
        public string DisplayName { get; }
        public ChatChannel Channel { get; }
        public string Text { get; }
        internal long Order { get; }
        public ChatEntry(long messageId, Guid authorId, string displayName, ChatChannel channel, string text)
            : this(messageId, authorId, displayName, channel, text, messageId) { }
        public ChatEntry(long messageId, Guid authorId, string displayName, ChatChannel channel, string text, long order)
        { MessageId = messageId; AuthorId = authorId; DisplayName = displayName; Channel = channel; Text = text; Order = order; }
    }

    public sealed class MurmurEntry
    {
        public int Alias { get; }
        public string Text { get; }
        public long Order { get; }
        public MurmurEntry(int alias, string text, long order)
        { Alias = alias; Text = text; Order = order; }
    }

    // Host-only bounded state. No instance is serialized; each recipient receives filtered entries.
    public sealed class GameChat
    {
        sealed class ActorHistory
        {
            public long HighWater;
            public readonly Dictionary<Guid, (ChatCommand command, ChatAck ack)> Results =
                new Dictionary<Guid, (ChatCommand, ChatAck)>();
            public readonly Queue<Guid> Order = new Queue<Guid>();
            public readonly Queue<double> AcceptedAt = new Queue<double>();
        }
        readonly Dictionary<Guid, ActorHistory> actors = new Dictionary<Guid, ActorHistory>();
        readonly Dictionary<ChatChannel, Queue<ChatEntry>> entries = new Dictionary<ChatChannel, Queue<ChatEntry>>
        { { ChatChannel.Common, new Queue<ChatEntry>() }, { ChatChannel.Dead, new Queue<ChatEntry>() },
          { ChatChannel.Wolves, new Queue<ChatEntry>() } };
        readonly Dictionary<ChatChannel, long> ids = new Dictionary<ChatChannel, long>
        { { ChatChannel.Common, 0 }, { ChatChannel.Dead, 0 }, { ChatChannel.Wolves, 0 } };
        readonly Queue<MurmurEntry> murmurs = new Queue<MurmurEntry>();
        readonly Dictionary<Guid, int> wolfAliases = new Dictionary<Guid, int>();
        readonly IGameRandom aliasRandom;
        Guid aliasGameId;
        long order;
        public GameChat(IGameRandom random = null)
        {
            aliasRandom = random;
        }
        void EnsureAliases(GameState state)
        {
            if (aliasGameId == state.GameId) return;
            aliasGameId = state.GameId; wolfAliases.Clear(); murmurs.Clear();
            var wolves = state.Participants.Where(p => p.Role == GameRole.Wolf)
                .Select(p => p.Id).OrderBy(id => id).ToArray();
            if (wolves.Length > 11) throw new InvalidOperationException("Wolf alias capacity exceeded");
            var aliases = Enumerable.Range(1, 11).ToArray();
            if (aliasRandom == null)
            {
                using (var crypto = new CryptoGameRandom()) ShuffleAliases(aliases, crypto);
            }
            else ShuffleAliases(aliases, aliasRandom);
            for (var i = 0; i < wolves.Length; i++) wolfAliases[wolves[i]] = aliases[i];
        }
        static void ShuffleAliases(int[] aliases, IGameRandom random)
        {
            for (var i = aliases.Length - 1; i > 0; i--)
            { var j = random.NextExclusive(i + 1); var tmp = aliases[i]; aliases[i] = aliases[j]; aliases[j] = tmp; }
        }
        public static int CountElements(string text)
        { try { return text == null ? 0 : new StringInfo(text.Normalize(NormalizationForm.FormC)).LengthInTextElements; }
          catch (ArgumentException) { return 0; } }
        public static bool TryNormalizeText(string text, out string clean)
        {
            clean = null;
            if (string.IsNullOrWhiteSpace(text) || text.Length > 4096) return false;
            try { text = text.Normalize(NormalizationForm.FormC); }
            catch (ArgumentException) { return false; }
            if (new StringInfo(text).LengthInTextElements > 240 || Encoding.UTF8.GetByteCount(text) > 4096 ||
                text.IndexOfAny(new[] { '<', '>', '&' }) >= 0) return false;
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                { i++; continue; }
                var category = CharUnicodeInfo.GetUnicodeCategory(c);
                if (char.IsControl(c) || category == UnicodeCategory.Format || category == UnicodeCategory.Surrogate ||
                    category == UnicodeCategory.PrivateUse || category == UnicodeCategory.OtherNotAssigned ||
                    category == UnicodeCategory.LineSeparator || category == UnicodeCategory.ParagraphSeparator) return false;
            }
            clean = text;
            return true;
        }
        static bool ValidChannel(ChatChannel channel) => channel == ChatChannel.Common ||
            channel == ChatChannel.Dead || channel == ChatChannel.Wolves;
        static bool Same(ChatCommand a, ChatCommand b) => a.SessionId == b.SessionId &&
            a.GameId == b.GameId && a.TurnId == b.TurnId && a.CommandId == b.CommandId &&
            a.Sequence == b.Sequence && a.Channel == b.Channel && a.Text == b.Text;

        public ChatAck TrySend(Guid actor, string displayName, Guid sessionId, GameState state,
            bool connected, ChatCommand command, double now)
        {
            if (command == null) return new ChatAck(Guid.Empty, ChatStatus.Refused);
            if (!actors.TryGetValue(actor, out var history)) actors[actor] = history = new ActorHistory();
            if (history.Results.TryGetValue(command.CommandId, out var previous))
                return Same(previous.command, command) ? previous.ack : new ChatAck(command.CommandId, ChatStatus.Refused);
            if (command.CommandId == Guid.Empty || command.Sequence <= history.HighWater)
                return new ChatAck(command.CommandId, ChatStatus.Refused);
            history.HighWater = command.Sequence;
            var status = ChatStatus.Refused;
            if (command.SessionId == sessionId && sessionId != Guid.Empty &&
                command.GameId == (state?.GameId ?? Guid.Empty) &&
                command.TurnId == (state?.TurnId ?? 0) && ValidChannel(command.Channel) &&
                (state == null || state.Phase == GamePhase.Result || now < state.Deadline) &&
                ChatPermissions.For(state, actor, connected).CanWrite(command.Channel))
            {
                if (!TryNormalizeText(command.Text, out var clean)) status = ChatStatus.TooLong;
                else
                {
                    while (history.AcceptedAt.Count > 0 && now - history.AcceptedAt.Peek() >= 5)
                        history.AcceptedAt.Dequeue();
                    if (history.AcceptedAt.Count >= 5) status = ChatStatus.RateLimited;
                    else
                    {
                        history.AcceptedAt.Enqueue(now);
                        var queue = entries[command.Channel];
                        queue.Enqueue(new ChatEntry(++ids[command.Channel], actor, displayName,
                            command.Channel, clean, ++order));
                        while (queue.Count > 100) queue.Dequeue();
                        if (command.Channel == ChatChannel.Wolves && state != null &&
                            state.Participants.Any(p => p.Role == GameRole.LittleGirl && p.Alive && p.Connected))
                        {
                            EnsureAliases(state);
                            if (wolfAliases.TryGetValue(actor, out var alias))
                            {
                                murmurs.Enqueue(new MurmurEntry(alias, clean, 0));
                                while (murmurs.Count > 100) murmurs.Dequeue();
                            }
                        }
                        status = ChatStatus.Accepted;
                    }
                }
            }
            var result = new ChatAck(command.CommandId, status);
            history.Results[command.CommandId] = (command, result); history.Order.Enqueue(command.CommandId);
            if (history.Order.Count > 256) history.Results.Remove(history.Order.Dequeue());
            return result;
        }

        public IReadOnlyList<ChatEntry> GetView(ChatPermissions permission)
        {
            var selected = entries.Where(pair => permission.CanRead(pair.Key))
                .SelectMany(pair => pair.Value).OrderBy(e => e.Order) // Order is never serialized.
                .ToArray();
            selected = selected.Skip(Math.Max(0, selected.Length - 100)).ToArray();
            return Array.AsReadOnly(selected.Select((e, index) =>
                new ChatEntry(e.MessageId, e.AuthorId, e.DisplayName, e.Channel, e.Text, index + 1)).ToArray());
        }
        public IReadOnlyList<ChatEntry> GetChannel(ChatChannel channel, ChatPermissions permission)
        { return ValidChannel(channel) && permission.CanRead(channel) ? Array.AsReadOnly(entries[channel].ToArray()) :
            Array.AsReadOnly(Array.Empty<ChatEntry>()); }
        public IReadOnlyList<MurmurEntry> GetMurmurs(GameState state, Guid recipient, bool connected)
        {
            if (state == null || !ChatPermissions.For(state, recipient, connected).CanRead(ChatChannel.Murmurs) ||
                state.GameId != aliasGameId) return Array.AsReadOnly(Array.Empty<MurmurEntry>());
            return Array.AsReadOnly(murmurs.Select((entry, index) =>
                new MurmurEntry(entry.Alias, entry.Text, index + 1)).ToArray());
        }
        public void RevokeMurmurs() => murmurs.Clear();
        public void Reset()
        {
            actors.Clear(); murmurs.Clear(); wolfAliases.Clear(); aliasGameId = Guid.Empty;
            order = 0;
            foreach (var channel in entries.Keys.ToArray()) { entries[channel].Clear(); ids[channel] = 0; }
        }
    }
}
