using System;
using System.Collections.Generic;
using System.Linq;
using Werewolf.Multiplayer;

namespace Werewolf.Game
{
    // All methods are called by LobbySession.Pump on the host's authority thread.
    public sealed class GameRules
    {
        sealed class History
        {
            public long HighWater;
            public readonly Dictionary<Guid, (GameCommand command, CommandResult result)> Results =
                new Dictionary<Guid, (GameCommand, CommandResult)>();
            public readonly Queue<Guid> Order = new Queue<Guid>();
        }
        readonly Guid sessionId, hostId;
        readonly IGameClock clock;
        readonly IGameRandom random;
        readonly Dictionary<Guid, History> histories = new Dictionary<Guid, History>();
        readonly Dictionary<Guid, GameView> projections = new Dictionary<Guid, GameView>();
        readonly Dictionary<Guid, long> projectionStateRevisions = new Dictionary<Guid, long>();
        public GameState State { get; private set; }
        public GameRules(Guid sessionId, Guid hostId, IGameClock clock, IGameRandom random)
        {
            if (sessionId == Guid.Empty || hostId == Guid.Empty) throw new ArgumentException("Missing authority identity");
            this.sessionId = sessionId; this.hostId = hostId;
            this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public CommandResult TryStart(Guid actor, IReadOnlyList<PlayerPresence> roster, GameCommand command)
        {
            if (command == null) return new CommandResult(Guid.Empty, GameCommandStatus.Rejected, ViewSequence(actor));
            if (!histories.TryGetValue(actor, out var history)) histories[actor] = history = new History();
            if (history.Results.TryGetValue(command.CommandId, out var old))
                return Same(old.command, command) ? old.result : Reject(actor, command);
            if (command.Sequence <= history.HighWater || command.CommandId == Guid.Empty)
                return Reject(actor, command);
            history.HighWater = command.Sequence;
            CommandResult result;
            if (actor != hostId || command.SessionId != sessionId || command.GameId != Guid.Empty ||
                command.TurnId != 0 || command.Kind != GameCommandKind.Start || command.TargetId.HasValue ||
                State != null || !ValidRoster(roster, hostId)) result = Reject(actor, command);
            else
            {
                var count = roster.Count;
                var roles = new GameRole[count];
                var wolfCount = count <= 8 ? 2 : 3;
                for (var i = 0; i < count; i++) roles[i] = i < wolfCount ? GameRole.Wolf : GameRole.Villager;
                Shuffle(roles);
                var seats = Enumerable.Range(0, count).ToArray();
                Shuffle(seats); // Separate Fisher–Yates pass and random draws.
                var state = new GameState { SessionId = sessionId, GameId = Guid.NewGuid(),
                    Revision = 1, PermissionEpoch = 1, TurnId = 1, Phase = GamePhase.FirstNight,
                    NightNumber = 1, Deadline = clock.NowSeconds + 10 };
                for (var i = 0; i < count; i++) state.Participants.Add(new GameParticipant
                {
                    Id = roster[i].PlayerId, Name = roster[i].Nickname,
                    SeatIndex = seats[i], Role = roles[i],
                    Camp = roles[i] == GameRole.Wolf ? GameCamp.Wolves : GameCamp.Village
                });
                State = state;
                result = new CommandResult(command.CommandId, GameCommandStatus.Accepted, Project(actor).Revision);
            }
            history.Results[command.CommandId] = (command, result); history.Order.Enqueue(command.CommandId);
            if (history.Order.Count > 256) history.Results.Remove(history.Order.Dequeue());
            return result;
        }

        public CommandResult Apply(Guid actorFromConnection, GameCommand command)
        {
            if (command == null) return Reject(actorFromConnection, null);
            if (!histories.TryGetValue(actorFromConnection, out var history))
                histories[actorFromConnection] = history = new History();
            if (history.Results.TryGetValue(command.CommandId, out var old))
                return Same(old.command, command) ? old.result : Reject(actorFromConnection, command);
            if (command.CommandId == Guid.Empty || command.Sequence <= history.HighWater)
                return Reject(actorFromConnection, command);
            history.HighWater = command.Sequence;
            // 03-02 adds phase actions here. The shared replay gate is in place now.
            var result = Reject(actorFromConnection, command);
            if (State == null || command.SessionId != sessionId || command.GameId != State.GameId ||
                command.TurnId != State.TurnId || !State.Participants.Any(p => p.Id == actorFromConnection))
                result = Reject(actorFromConnection, command);
            history.Results[command.CommandId] = (command, result); history.Order.Enqueue(command.CommandId);
            if (history.Order.Count > 256) history.Results.Remove(history.Order.Dequeue());
            return result;
        }
        public void Tick() { } // 03-02 owns first-night transitions.
        internal void AdvancePrivateRevision()
        {
            if (State != null) State.Revision++;
        }
        public void Disconnect(Guid participant)
        {
            var player = State?.Participants.FirstOrDefault(p => p.Id == participant);
            if (player == null || !player.Connected) return;
            player.Connected = false; player.Alive = false; State.Revision++;
            State.PermissionEpoch++;
        }
        public GameView Project(Guid recipient)
        {
            if (State == null) return null;
            projections.TryGetValue(recipient, out var previous);
            if (previous != null && projectionStateRevisions.TryGetValue(recipient, out var seen) &&
                seen == State.Revision) return previous;
            var candidate = GameProjection.ForRecipient(State, recipient, previous == null ? 1 : previous.Revision + 1, clock);
            if (candidate == null) return null;
            projectionStateRevisions[recipient] = State.Revision;
            if (GameProjection.SemanticallyEqual(previous, candidate)) return previous;
            projections[recipient] = candidate;
            return candidate;
        }
        long ViewSequence(Guid actor) => projections.TryGetValue(actor, out var view) ? view.Revision : 0;
        CommandResult Reject(Guid actor, GameCommand command)
            => new CommandResult(command?.CommandId ?? Guid.Empty, GameCommandStatus.Rejected, ViewSequence(actor));
        static bool Same(GameCommand a, GameCommand b) => a.SessionId == b.SessionId && a.GameId == b.GameId &&
            a.TurnId == b.TurnId && a.CommandId == b.CommandId && a.Sequence == b.Sequence &&
            a.Kind == b.Kind && a.TargetId == b.TargetId;
        static bool ValidRoster(IReadOnlyList<PlayerPresence> roster, Guid host)
        {
            if (roster == null || roster.Count < 6 || roster.Count > 12 || roster[0]?.PlayerId != host) return false;
            var ids = new HashSet<Guid>();
            for (var i = 0; i < roster.Count; i++)
                if (roster[i] == null || roster[i].PlayerId == Guid.Empty || !ids.Add(roster[i].PlayerId) ||
                    roster[i].SeatIndex != i || !LobbyProtocol.TryNormalizeNickname(roster[i].Nickname, out var name) ||
                    name != roster[i].Nickname) return false;
            return true;
        }
        void Shuffle<T>(T[] values)
        {
            for (var i = values.Length - 1; i > 0; i--)
            {
                var j = random.NextExclusive(i + 1);
                if (j < 0 || j > i) throw new InvalidOperationException("Invalid random source");
                (values[i], values[j]) = (values[j], values[i]);
            }
        }
    }
}
