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
        long permissionEpochCounter;
        public event Action<long> PermissionChanging;
        public GameState State { get; private set; }
        public static readonly IReadOnlyCollection<GameRole> SupportedRoles =
            Array.AsReadOnly(new[] { GameRole.Villager, GameRole.Wolf, GameRole.Seer, GameRole.Witch,
                GameRole.LittleGirl });
        static readonly GamePhase[] NightRoles = { GamePhase.Seer, GamePhase.Wolves, GamePhase.Witch };
        public GameRules(Guid sessionId, Guid hostId, IGameClock clock, IGameRandom random)
        {
            if (sessionId == Guid.Empty || hostId == Guid.Empty) throw new ArgumentException("Missing authority identity");
            this.sessionId = sessionId; this.hostId = hostId;
            this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public CommandResult TryStart(Guid actor, IReadOnlyList<PlayerPresence> roster, GameCommand command)
            => TryStart(actor, roster, GameComposition.Preset(Math.Max(1, Math.Min(12, roster?.Count ?? 1)),
                CompositionMode.VillageAndWolves), command);

        public CommandResult TryStart(Guid actor, IReadOnlyList<PlayerPresence> roster,
            GameComposition composition, GameCommand command)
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
                State != null || !ValidRoster(roster, hostId) || composition == null ||
                composition.Issue(roster.Count, SupportedRoles).Length != 0) result = Reject(actor, command);
            else
            {
                var count = roster.Count;
                var roles = new GameRole[count];
                var index = 0;
                for (var i = 0; i < composition.Villagers; i++) roles[index++] = GameRole.Villager;
                for (var i = 0; i < composition.Wolves; i++) roles[index++] = GameRole.Wolf;
                for (var i = 0; i < composition.Seers; i++) roles[index++] = GameRole.Seer;
                for (var i = 0; i < composition.Witches; i++) roles[index++] = GameRole.Witch;
                for (var i = 0; i < composition.LittleGirls; i++) roles[index++] = GameRole.LittleGirl;
                Shuffle(roles);
                var seats = Enumerable.Range(0, count).ToArray();
                Shuffle(seats); // Separate Fisher–Yates pass and random draws.
                var state = new GameState { SessionId = sessionId, GameId = Guid.NewGuid(),
                    Revision = 1, PermissionEpoch = ++permissionEpochCounter, TurnId = 1, Phase = GamePhase.FirstNight,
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
            if (command.Kind == GameCommandKind.ConsultRole)
                result = ConsultRole(actorFromConnection, command);
            else if (command.Kind == GameCommandKind.HealWolfVictim ||
                command.Kind == GameCommandKind.PoisonTarget ||
                command.Kind == GameCommandKind.PassWitch)
                result = UseWitch(actorFromConnection, command);
            else if (State != null && command.SessionId == sessionId && command.GameId == State.GameId &&
                command.TurnId == State.TurnId && clock.NowSeconds < State.Deadline &&
                State.Participants.Any(p => p.Id == actorFromConnection && p.Alive && p.Connected) &&
                ((State.Phase == GamePhase.Wolves && command.Kind == GameCommandKind.ToggleVote &&
                    State.Participants.Any(p => p.Id == actorFromConnection && p.Role == GameRole.Wolf)) ||
                 ((State.Phase == GamePhase.CaptainElection || State.Phase == GamePhase.VillageVote) &&
                    command.Kind == GameCommandKind.ChooseTarget)))
            {
                if (State.Voting.ToggleChoice(actorFromConnection, command.TargetId,
                    command.TargetId.HasValue, clock.NowSeconds))
                {
                    State.Deadline = State.Voting.Deadline;
                    State.Revision++;
                    result = new CommandResult(command.CommandId, GameCommandStatus.Accepted,
                        Project(actorFromConnection).Revision);
                }
            }
            else if (State != null && command.SessionId == sessionId && command.GameId == State.GameId &&
                command.TurnId == State.TurnId && State.Phase == GamePhase.CaptainTieBreak &&
                command.Kind == GameCommandKind.ChooseTieTarget && clock.NowSeconds < State.Deadline &&
                State.CaptainId == actorFromConnection && command.TargetId.HasValue &&
                State.TieCandidates.Contains(command.TargetId.Value) && IsLiving(command.TargetId.Value))
            {
                var chosen = command.TargetId.Value;
                ResolveVillageDeath(chosen, clock.NowSeconds);
                result = new CommandResult(command.CommandId, GameCommandStatus.Accepted,
                    Project(actorFromConnection).Revision);
            }
            else if (State != null && command.SessionId == sessionId && command.GameId == State.GameId &&
                command.TurnId == State.TurnId && State.Phase == GamePhase.CaptainSuccession &&
                command.Kind == GameCommandKind.ChooseSuccessor && clock.NowSeconds < State.Deadline &&
                State.Continuation != null && State.Continuation.OldCaptainId == actorFromConnection &&
                State.Participants.Any(p => p.Id == actorFromConnection && p.Connected) &&
                command.TargetId.HasValue && IsLiving(command.TargetId.Value))
            {
                CompleteSuccession(command.TargetId.Value);
                result = new CommandResult(command.CommandId, GameCommandStatus.Accepted,
                    Project(actorFromConnection).Revision);
            }
            history.Results[command.CommandId] = (command, result); history.Order.Enqueue(command.CommandId);
            if (history.Order.Count > 256) history.Results.Remove(history.Order.Dequeue());
            return result;
        }
        CommandResult ConsultRole(Guid actor, GameCommand command)
        {
            if (State == null || command.SessionId != sessionId || command.GameId != State.GameId ||
                command.TurnId != State.TurnId || State.Phase != GamePhase.Seer ||
                clock.NowSeconds >= State.Deadline)
                return Reject(actor, command, GameCommandError.TurnClosed);
            var seer = State.Participants.FirstOrDefault(p => p.Id == actor);
            if (seer == null || !seer.Alive || !seer.Connected || seer.Role != GameRole.Seer)
                return Reject(actor, command, GameCommandError.Forbidden);
            if (State.SeerUsedNight == State.NightNumber)
                return Reject(actor, command, GameCommandError.ResourceUnavailable);
            if (!command.TargetId.HasValue || command.TargetId.Value == actor ||
                !IsLiving(command.TargetId.Value))
                return Reject(actor, command, GameCommandError.InvalidTarget);
            var target = State.Participants.First(p => p.Id == command.TargetId.Value);
            State.SeerUsedNight = State.NightNumber;
            State.SeerResultOwner = actor;
            State.SeerLastResult = new SeerResultView(target.Id, target.Role, State.NightNumber);
            State.Revision++;
            CloseNightRole(clock.NowSeconds);
            return new CommandResult(command.CommandId, GameCommandStatus.Accepted,
                Project(actor).Revision);
        }
        CommandResult UseWitch(Guid actor, GameCommand command)
        {
            if (State == null || command.SessionId != sessionId || command.GameId != State.GameId ||
                command.TurnId != State.TurnId || State.Phase != GamePhase.Witch ||
                clock.NowSeconds >= State.Deadline)
                return Reject(actor, command, GameCommandError.TurnClosed);
            var witch = State.Participants.FirstOrDefault(p => p.Id == actor);
            if (witch == null || !witch.Alive || !witch.Connected || witch.Role != GameRole.Witch)
                return Reject(actor, command, GameCommandError.Forbidden);
            if (State.WitchUsedNight == State.NightNumber)
                return Reject(actor, command, GameCommandError.ResourceUnavailable);
            if (command.Kind == GameCommandKind.PassWitch)
            {
                if (command.TargetId.HasValue)
                    return Reject(actor, command, GameCommandError.InvalidTarget);
            }
            else if (command.Kind == GameCommandKind.HealWolfVictim)
            {
                if (State.WitchLifeUsed)
                    return Reject(actor, command, GameCommandError.ResourceUnavailable);
                if (!command.TargetId.HasValue || !IsLiving(command.TargetId.Value))
                    return Reject(actor, command, GameCommandError.InvalidTarget);
                var attack = State.PendingDeaths.FirstOrDefault(d => d.NightNumber == State.NightNumber &&
                    d.Reason == "Wolves" && d.TargetId == command.TargetId.Value);
                if (attack == null)
                    return Reject(actor, command, GameCommandError.InvalidTarget);
                State.PendingDeaths.Remove(attack);
                State.WitchLifeUsed = true;
            }
            else
            {
                if (State.WitchDeathUsed)
                    return Reject(actor, command, GameCommandError.ResourceUnavailable);
                if (!command.TargetId.HasValue || !IsLiving(command.TargetId.Value))
                    return Reject(actor, command, GameCommandError.InvalidTarget);
                if (State.PendingDeaths.Any(d => d.NightNumber == State.NightNumber &&
                    d.TargetId == command.TargetId.Value))
                    return Reject(actor, command, GameCommandError.AlreadyCondemned);
                State.PendingDeaths.Add(new GamePendingDeath { TargetId = command.TargetId.Value,
                    NightNumber = State.NightNumber, Reason = "Witch" });
                State.WitchDeathUsed = true;
            }
            State.WitchUsedNight = State.NightNumber;
            State.Revision++;
            CloseNightRole(clock.NowSeconds);
            return new CommandResult(command.CommandId, GameCommandStatus.Accepted, Project(actor).Revision);
        }
        public void Tick() => Tick(null);
        void Tick(double? resumedExpiredTurnAt)
        {
            if (State == null || State.Phase == GamePhase.Result) return;
            // Transition from the preceding authoritative deadline, not delayed Pump time.
            for (var transitions = 0; transitions < 16 && clock.NowSeconds >= State.Deadline; transitions++)
            {
                var endedAt = transitions == 0 && resumedExpiredTurnAt.HasValue ?
                    resumedExpiredTurnAt.Value : State.Deadline;
                switch (State.Phase)
                {
                    case GamePhase.FirstNight:
                    case GamePhase.NightAnnouncement:
                        EnterNextNightRole(endedAt); break;
                    case GamePhase.RoleTransition:
                        if (!RolePresent(State.PendingRole)) { EnterNextNightRole(endedAt); break; }
                        Enter(State.PendingRole, endedAt + (State.PendingRole == GamePhase.Seer ? 15 : 30));
                        State.PendingRole = 0;
                        if (State.Phase == GamePhase.Wolves)
                            State.Voting = new GameVoting(GameVoteKind.Wolves,
                                State.Participants.Where(p => p.Alive && p.Connected && p.Role == GameRole.Wolf).Select(p => p.Id),
                                State.Participants.Where(p => p.Alive && p.Connected).Select(p => p.Id), State.Deadline);
                        break;
                    case GamePhase.Seer:
                    case GamePhase.Witch:
                        CloseNightRole(endedAt);
                        break;
                    case GamePhase.Wolves:
                        var target = State.Voting.Resolve(random, id =>
                            State.Participants.Any(p => p.Id == id && p.Role == GameRole.Wolf));
                        State.WolfResult = target;
                        if (target.HasValue) State.PendingDeaths.Add(new GamePendingDeath
                        { TargetId = target.Value, NightNumber = State.NightNumber, Reason = "Wolves" });
                        State.Voting = null;
                        CloseNightRole(endedAt);
                        break;
                    case GamePhase.NightEndTransition:
                        Enter(GamePhase.Dawn, endedAt);
                        ResolveDawn();
                        if (State.Phase == GamePhase.Dawn) Enter(GamePhase.PreDay, endedAt + 2);
                        break;
                    case GamePhase.Dawn:
                        ResolveDawn();
                        if (State.Phase == GamePhase.Dawn) Enter(GamePhase.PreDay, endedAt + 2);
                        break;
                    case GamePhase.PreDay:
                        if (!State.CaptainId.HasValue && Living().Length > 2)
                            StartPublicVote(GamePhase.CaptainElection, GameVoteKind.Election, endedAt);
                        else StartPublicVote(GamePhase.VillageVote, GameVoteKind.Village, endedAt);
                        break;
                    case GamePhase.CaptainElection:
                        var leaders = State.Voting.Leaders();
                        var living = Living();
                        State.CaptainId = Pick(leaders.Length == 0 ? living : leaders);
                        State.Voting = null;
                        StartPublicVote(GamePhase.VillageVote, GameVoteKind.Village, endedAt);
                        break;
                    case GamePhase.VillageVote:
                        var top = State.Voting.Leaders();
                        if (top.Length > 1 && State.CaptainId.HasValue && IsLiving(State.CaptainId.Value))
                        {
                            State.TieCandidates.Clear();
                            foreach (var id in top) State.TieCandidates.Add(id);
                            State.TurnId++;
                            Enter(GamePhase.CaptainTieBreak, endedAt + 30);
                        }
                        else ResolveVillageDeath(top.Length == 1 ? (Guid?)top[0] : null, endedAt);
                        break;
                    case GamePhase.CaptainTieBreak:
                        ResolveVillageDeath(Pick(State.TieCandidates.Where(IsLiving).OrderBy(id => id).ToArray()), endedAt);
                        break;
                    case GamePhase.CaptainSuccession:
                        CompleteSuccession(Pick(Living()));
                        break;
                    default: return;
                }
            }
        }
        void Enter(GamePhase phase, double deadline)
        { PermissionChanging?.Invoke(State.PermissionEpoch + 1);
          State.Phase = phase; State.Deadline = deadline; State.Revision++; State.PermissionEpoch++;
          permissionEpochCounter = Math.Max(permissionEpochCounter, State.PermissionEpoch); }
        bool RolePresent(GamePhase phase) => phase == GamePhase.Seer
            ? State.Participants.Any(p => p.Alive && p.Connected && p.Role == GameRole.Seer)
            : phase == GamePhase.Wolves
                ? State.Participants.Any(p => p.Alive && p.Connected && p.Role == GameRole.Wolf)
                : phase == GamePhase.Witch && State.Participants.Any(p => p.Alive && p.Connected && p.Role == GameRole.Witch);
        void EnterNextNightRole(double startedAt)
        {
            while (State.NightRoleIndex < NightRoles.Length && !RolePresent(NightRoles[State.NightRoleIndex]))
                State.NightRoleIndex++;
            if (State.NightRoleIndex == NightRoles.Length)
            { State.PendingRole = 0; Enter(GamePhase.NightEndTransition, startedAt + 3); return; }
            State.PendingRole = NightRoles[State.NightRoleIndex++];
            Enter(GamePhase.RoleTransition, startedAt + 3);
        }
        void CloseNightRole(double endedAt)
        {
            State.Voting = null;
            EnterNextNightRole(endedAt);
        }
        Guid[] Living() => State.Participants.Where(p => p.Alive && p.Connected)
            .OrderBy(p => p.SeatIndex).Select(p => p.Id).ToArray();
        bool IsLiving(Guid id) => State.Participants.Any(p => p.Id == id && p.Alive && p.Connected);
        Guid? Pick(Guid[] candidates) => candidates.Length == 0 ? (Guid?)null :
            candidates[random.NextExclusive(candidates.Length)];
        void StartPublicVote(GamePhase phase, GameVoteKind kind, double startedAt)
        {
            var living = Living();
            State.TurnId++;
            Enter(phase, startedAt + 180);
            State.Voting = new GameVoting(kind, living, living, State.Deadline);
        }
        void ResolveVillageDeath(Guid? target, double endedAt)
        {
            if (target.HasValue) EffectiveDeath(target.Value, "Village");
            State.Voting = null; State.TieCandidates.Clear();
            CheckTerminal();
            if (State.Phase == GamePhase.Result) return;
            if (NeedsSuccession()) OpenSuccession(new PendingContinuation { Kind = ContinuationKind.ClosedTurn,
                ScenePeriod = ScenePeriod.Day, NextPhase = NextPhase.NextNight,
                OldCaptainId = State.CaptainId.Value });
            else BeginNextNight(endedAt);
        }
        // Invoked by the day authority after its vote resolves (03-03).
        public void BeginNextNight()
        {
            if (State == null || (State.Phase != GamePhase.Day && State.Phase != GamePhase.VillageVote &&
                State.Phase != GamePhase.CaptainTieBreak)) return;
            BeginNextNight(clock.NowSeconds);
        }
        void BeginNextNight(double startedAt)
        {
            State.NightNumber++; State.TurnId++; State.WolfResult = null;
            State.NightRoleIndex = 0; State.PendingRole = 0;
            Enter(GamePhase.NightAnnouncement, startedAt + 5);
        }
        void ResolveDawn()
        {
            foreach (var pending in State.PendingDeaths.Where(d => d.NightNumber == State.NightNumber).ToArray())
                EffectiveDeath(pending.TargetId, pending.Reason);
            State.PendingDeaths.Clear();
            CheckTerminal();
            if (State.Phase != GamePhase.Result && NeedsSuccession())
                OpenSuccession(new PendingContinuation { Kind = ContinuationKind.ClosedTurn,
                    ScenePeriod = ScenePeriod.Day, NextPhase = NextPhase.PreDay,
                    OldCaptainId = State.CaptainId.Value });
        }
        bool EffectiveDeath(Guid id, string reason)
        {
            var player = State.Participants.FirstOrDefault(p => p.Id == id);
            if (player == null || !player.Alive) return false;
            player.Alive = false; player.DeathReason = reason;
            State.Voting?.RemovePlayer(id); State.Continuation?.Ballots?.RemovePlayer(id);
            State.TieCandidates.Remove(id); State.Revision++;
            return true;
        }
        bool NeedsSuccession() => State.CaptainId.HasValue && !IsLiving(State.CaptainId.Value) &&
            State.Phase != GamePhase.CaptainSuccession && State.Phase != GamePhase.Result;
        void OpenSuccession(PendingContinuation continuation)
        {
            State.Continuation = continuation;
            State.Voting = null;
            State.TurnId++;
            Enter(GamePhase.CaptainSuccession, clock.NowSeconds + 30);
        }
        void CompleteSuccession(Guid? successor)
        {
            if (State.Phase != GamePhase.CaptainSuccession || State.Continuation == null) return;
            var continuation = State.Continuation;
            State.CaptainId = successor.HasValue && IsLiving(successor.Value) ? successor : Pick(Living());
            State.Continuation = null; State.TurnId++;
            if (continuation.Kind == ContinuationKind.InterruptedTurn)
            {
                State.PendingRole = continuation.PendingRole;
                Enter(continuation.InterruptedPhase, continuation.OriginalDeadline);
                State.Voting = continuation.Ballots;
                if (State.Voting != null && State.Voting.Deadline < State.Deadline)
                    State.Deadline = State.Voting.Deadline;
                if (State.Phase == GamePhase.RoleTransition && !RolePresent(State.PendingRole))
                    EnterNextNightRole(clock.NowSeconds);
                else if ((State.Phase == GamePhase.Seer || State.Phase == GamePhase.Witch) &&
                    !RolePresent(State.Phase))
                    CloseNightRole(clock.NowSeconds);
                else if (clock.NowSeconds >= State.Deadline) Tick(clock.NowSeconds);
            }
            else if (continuation.NextPhase == NextPhase.PreDay)
                Enter(GamePhase.PreDay, clock.NowSeconds + 2);
            else BeginNextNight(clock.NowSeconds);
        }
        void CheckTerminal()
        {
            if (State.Phase == GamePhase.Result) return;
            var village = State.Participants.Any(p => p.Alive && p.Camp == GameCamp.Village);
            var wolves = State.Participants.Any(p => p.Alive && p.Camp == GameCamp.Wolves);
            if (village && wolves) return;
            State.Winner = village ? GameCamp.Village : wolves ? GameCamp.Wolves : (GameCamp?)null;
            State.IsDraw = !village && !wolves;
            State.Outcome = village ? GameOutcome.Village : wolves ? GameOutcome.Wolves : GameOutcome.Draw;
            State.PendingDeaths.Clear(); State.Voting = null; State.Continuation = null;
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
            if (State.Phase == GamePhase.Result)
            {
                player.Connected = false; State.Revision++; State.PermissionEpoch++;
                permissionEpochCounter = Math.Max(permissionEpochCounter, State.PermissionEpoch);
                return;
            }
            var tieCaptain = State.Phase == GamePhase.CaptainTieBreak && State.CaptainId == participant;
            var interruptedDeadline = State.Deadline;
            var lostCaptain = State.CaptainId == participant;
            player.Connected = false; EffectiveDeath(participant, "Disconnected");
            State.Voting?.RemovePlayer(participant);
            State.TieCandidates.Remove(participant);
            if (State.Voting != null && State.Phase != GamePhase.CaptainTieBreak && !lostCaptain)
            { State.Voting.ShortenIfAllVoted(clock.NowSeconds); State.Deadline = State.Voting.Deadline; }
            State.PendingDeaths.RemoveAll(d => d.TargetId == participant); State.Revision++;
            State.PermissionEpoch++; permissionEpochCounter = Math.Max(permissionEpochCounter, State.PermissionEpoch);
            if (tieCaptain)
            {
                ResolveVillageDeath(Pick(State.TieCandidates.Where(IsLiving).OrderBy(id => id).ToArray()),
                    clock.NowSeconds);
                return;
            }
            CheckTerminal();
            if (State.Phase == GamePhase.Result) return;
            if (NeedsSuccession())
                OpenSuccession(new PendingContinuation { Kind = ContinuationKind.InterruptedTurn,
                    ScenePeriod = IsNight(State.Phase) ? ScenePeriod.Night : ScenePeriod.Day,
                    InterruptedPhase = State.Phase, OriginalDeadline = interruptedDeadline,
                    Ballots = State.Voting, OldCaptainId = participant, PendingRole = State.PendingRole });
            else if ((State.Phase == GamePhase.Seer || State.Phase == GamePhase.Witch) &&
                !RolePresent(State.Phase))
                CloseNightRole(clock.NowSeconds);
        }
        static bool IsNight(GamePhase phase) => phase == GamePhase.FirstNight || phase == GamePhase.NightAnnouncement ||
            phase == GamePhase.RoleTransition || phase == GamePhase.Seer || phase == GamePhase.Wolves ||
            phase == GamePhase.Witch || phase == GamePhase.NightEndTransition;

        public bool ReturnToLobby(Guid actor, GameCommand command)
        {
            if (actor != hostId || State == null || State.Phase != GamePhase.Result || command == null ||
                command.Kind != GameCommandKind.ReturnToLobby || command.SessionId != sessionId ||
                command.GameId != State.GameId || command.TurnId != State.TurnId || command.CommandId == Guid.Empty)
                return false;
            permissionEpochCounter = Math.Max(permissionEpochCounter, State.PermissionEpoch) + 1;
            PermissionChanging?.Invoke(permissionEpochCounter);
            State = null; projections.Clear(); projectionStateRevisions.Clear();
            return true;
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
        CommandResult Reject(Guid actor, GameCommand command, GameCommandError error = GameCommandError.None)
            => new CommandResult(command?.CommandId ?? Guid.Empty, GameCommandStatus.Rejected, ViewSequence(actor), error);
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
