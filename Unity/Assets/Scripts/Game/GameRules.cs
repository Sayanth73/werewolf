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
        public event Action<long> PermissionChanging;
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
            var result = Reject(actorFromConnection, command);
            if (State != null && command.SessionId == sessionId && command.GameId == State.GameId &&
                command.TurnId == State.TurnId && State.Phase == GamePhase.Wolves &&
                command.Kind == GameCommandKind.ToggleVote && clock.NowSeconds < State.Deadline &&
                State.Participants.Any(p => p.Id == actorFromConnection && p.Alive && p.Connected && p.Role == GameRole.Wolf))
            {
                var before = State.Voting.Deadline;
                if (State.Voting.ToggleChoice(actorFromConnection, command.TargetId,
                    command.TargetId.HasValue, clock.NowSeconds))
                {
                    State.Deadline = State.Voting.Deadline;
                    State.Revision++;
                    result = new CommandResult(command.CommandId, GameCommandStatus.Accepted,
                        Project(actorFromConnection).Revision);
                }
            }
            history.Results[command.CommandId] = (command, result); history.Order.Enqueue(command.CommandId);
            if (history.Order.Count > 256) history.Results.Remove(history.Order.Dequeue());
            return result;
        }
        public void Tick()
        {
            if (State == null || State.Phase == GamePhase.Result) return;
            // Transition from the preceding authoritative deadline, not delayed Pump time.
            for (var transitions = 0; transitions < 16 && clock.NowSeconds >= State.Deadline; transitions++)
            {
                var endedAt = State.Deadline;
                switch (State.Phase)
                {
                    case GamePhase.FirstNight:
                    case GamePhase.NightAnnouncement:
                        Enter(GamePhase.RoleTransition, endedAt + 3); break;
                    case GamePhase.RoleTransition:
                        Enter(GamePhase.Wolves, endedAt + 30);
                        State.Voting = new GameVoting(GameVoteKind.Wolves,
                            State.Participants.Where(p => p.Alive && p.Connected && p.Role == GameRole.Wolf).Select(p => p.Id),
                            State.Participants.Where(p => p.Alive && p.Connected).Select(p => p.Id), State.Deadline);
                        break;
                    case GamePhase.Wolves:
                        var target = State.Voting.Resolve(random, id =>
                            State.Participants.Any(p => p.Id == id && p.Role == GameRole.Wolf));
                        State.WolfResult = target;
                        if (target.HasValue) State.PendingDeaths.Add(new GamePendingDeath
                        { TargetId = target.Value, NightNumber = State.NightNumber, Reason = "Wolves" });
                        State.Voting = null;
                        Enter(GamePhase.Dawn, endedAt);
                        ResolveDawn();
                        if (State.Phase != GamePhase.Result) Enter(GamePhase.PreDay, endedAt + 2);
                        break;
                    case GamePhase.Dawn:
                        ResolveDawn();
                        if (State.Phase != GamePhase.Result) Enter(GamePhase.PreDay, endedAt + 2);
                        break;
                    case GamePhase.PreDay:
                        Enter(GamePhase.Day, double.MaxValue); return; // 03-03 owns day votes.
                    default: return;
                }
            }
        }
        void Enter(GamePhase phase, double deadline)
        { PermissionChanging?.Invoke(State.PermissionEpoch + 1);
          State.Phase = phase; State.Deadline = deadline; State.Revision++; State.PermissionEpoch++; }
        // Invoked by the day authority after its vote resolves (03-03).
        public void BeginNextNight()
        {
            if (State == null || State.Phase != GamePhase.Day) return;
            State.NightNumber++; State.TurnId++; State.WolfResult = null;
            Enter(GamePhase.NightAnnouncement, clock.NowSeconds + 5);
        }
        void ResolveDawn()
        {
            foreach (var pending in State.PendingDeaths.Where(d => d.NightNumber == State.NightNumber).ToArray())
            {
                var victim = State.Participants.FirstOrDefault(p => p.Id == pending.TargetId);
                if (victim != null && victim.Alive)
                { victim.Alive = false; State.Voting?.RemovePlayer(victim.Id); State.Revision++; }
            }
            State.PendingDeaths.Clear();
            CheckTerminal();
        }
        void CheckTerminal()
        {
            if (State.Phase == GamePhase.Result) return;
            var village = State.Participants.Any(p => p.Alive && p.Camp == GameCamp.Village);
            var wolves = State.Participants.Any(p => p.Alive && p.Camp == GameCamp.Wolves);
            if (village && wolves) return;
            State.Winner = village ? GameCamp.Village : wolves ? GameCamp.Wolves : (GameCamp?)null;
            State.IsDraw = !village && !wolves;
            State.PendingDeaths.Clear(); State.Voting = null;
            Enter(GamePhase.Result, double.MaxValue);
        }
        internal void AdvancePrivateRevision()
        {
            if (State != null) State.Revision++;
        }
        public void Disconnect(Guid participant)
        {
            var player = State?.Participants.FirstOrDefault(p => p.Id == participant);
            if (player == null || !player.Connected) return;
            PermissionChanging?.Invoke(State.PermissionEpoch + 1);
            player.Connected = false; player.Alive = false; State.Voting?.RemovePlayer(participant);
            if (State.Phase == GamePhase.Wolves && State.Voting != null)
            { State.Voting.ShortenIfAllVoted(clock.NowSeconds); State.Deadline = State.Voting.Deadline; }
            State.PendingDeaths.RemoveAll(d => d.TargetId == participant); State.Revision++;
            State.PermissionEpoch++;
            CheckTerminal();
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
