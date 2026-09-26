using System;
using System.Collections.Generic;

namespace Werewolf.Game
{
    public enum GamePhase : byte { FirstNight = 1, Wolves = 2, Dawn = 3, Day = 4, Result = 5,
        RoleTransition = 6, PreDay = 7, NightAnnouncement = 8,
        CaptainElection = 9, VillageVote = 10, CaptainTieBreak = 11, NightEndTransition = 12,
        CaptainSuccession = 13, Seer = 14, Witch = 15 }
    public enum GameRole : byte { Villager = 1, Wolf = 2, Seer = 3, Witch = 4, LittleGirl = 5 }
    public enum GameCamp : byte { Village = 1, Wolves = 2 }
    public enum GameCommandKind : byte { Start = 1, ToggleVote = 2, ChooseTarget = 3, ChooseTieTarget = 4,
        ChooseSuccessor = 5, ReturnToLobby = 6, ConsultRole = 7,
        HealWolfVictim = 8, PoisonTarget = 9, PassWitch = 10 }
    public enum GameOutcome : byte { None = 0, Village = 1, Wolves = 2, Draw = 3 }
    public enum ScenePeriod : byte { Day = 1, Night = 2 }
    internal enum ContinuationKind : byte { ClosedTurn = 1, InterruptedTurn = 2 }
    internal enum NextPhase : byte { PreDay = 1, NextNight = 2 }
    public enum GameCommandStatus : byte { Accepted = 1, Rejected = 2, Duplicate = 3 }
    public enum GameCommandError : byte { None = 0, TurnClosed = 1, InvalidTarget = 2,
        AlreadyCondemned = 3, ResourceUnavailable = 4, Forbidden = 5 }

    public sealed class GameCommand
    {
        public Guid SessionId { get; }
        public Guid GameId { get; }
        public long TurnId { get; }
        public Guid CommandId { get; }
        public long Sequence { get; }
        public GameCommandKind Kind { get; }
        public Guid? TargetId { get; }
        public GameCommand(Guid sessionId, Guid gameId, long turnId, Guid commandId,
            long sequence, GameCommandKind kind, Guid? targetId = null)
        { SessionId = sessionId; GameId = gameId; TurnId = turnId; CommandId = commandId;
          Sequence = sequence; Kind = kind; TargetId = targetId; }
    }

    public sealed class CommandResult
    {
        public Guid CommandId { get; }
        public GameCommandStatus Status { get; }
        public long Revision { get; }
        public GameCommandError Error { get; }
        public CommandResult(Guid id, GameCommandStatus status, long recipientViewSequence,
            GameCommandError error = GameCommandError.None)
        { CommandId = id; Status = status; Revision = recipientViewSequence; Error = error; }
    }

    public sealed class SeerResultView
    {
        public Guid TargetId { get; }
        public GameRole Role { get; }
        public int NightNumber { get; }
        public SeerResultView(Guid targetId, GameRole role, int nightNumber)
        { TargetId = targetId; Role = role; NightNumber = nightNumber; }
    }
    public sealed class WitchView
    {
        public bool LifeAvailable { get; }
        public bool DeathAvailable { get; }
        public bool CanAct { get; }
        public Guid? WolfVictimId { get; }
        public int NightNumber { get; }
        public WitchView(bool lifeAvailable, bool deathAvailable, bool canAct,
            Guid? wolfVictimId, int nightNumber)
        { LifeAvailable = lifeAvailable; DeathAvailable = deathAvailable; CanAct = canAct;
          WolfVictimId = wolfVictimId; NightNumber = nightNumber; }
    }

    // Authority state never crosses GameWire or reaches Unity presentation code.
    public sealed class GameState
    {
        public Guid SessionId { get; internal set; }
        public Guid GameId { get; internal set; }
        internal long Revision { get; set; }
        internal long PermissionEpoch { get; set; }
        public long TurnId { get; internal set; }
        public GamePhase Phase { get; internal set; }
        public int NightNumber { get; internal set; }
        public double Deadline { get; internal set; }
        public Guid? CaptainId { get; internal set; }
        internal HashSet<Guid> TieCandidates { get; } = new HashSet<Guid>();
        internal PendingContinuation Continuation { get; set; }
        internal List<GameParticipant> Participants { get; } = new List<GameParticipant>();
        internal GameVoting Voting { get; set; }
        internal List<GamePendingDeath> PendingDeaths { get; } = new List<GamePendingDeath>();
        internal Guid? WolfResult { get; set; }
        internal Guid? SeerResultOwner { get; set; }
        internal SeerResultView SeerLastResult { get; set; }
        internal int SeerUsedNight { get; set; }
        internal bool WitchLifeUsed { get; set; }
        internal bool WitchDeathUsed { get; set; }
        internal int WitchUsedNight { get; set; }
        internal int NightRoleIndex { get; set; }
        internal GamePhase PendingRole { get; set; }
        public GameCamp? Winner { get; internal set; }
        public bool IsDraw { get; internal set; }
        public GameOutcome Outcome { get; internal set; }
        internal string DeathReason { get; set; }
    }
    // Exactly one continuation exists while succession owns the public phase.
    internal sealed class PendingContinuation
    {
        public ContinuationKind Kind;
        public ScenePeriod ScenePeriod;
        public NextPhase NextPhase;
        public GamePhase InterruptedPhase;
        public double OriginalDeadline;
        public GameVoting Ballots;
        public Guid OldCaptainId;
        public GamePhase PendingRole;
    }
    internal sealed class GamePendingDeath { public Guid TargetId; public int NightNumber; public string Reason; }
    internal sealed class GameParticipant
    {
        public Guid Id;
        public string Name;
        public int SeatIndex;
        public GameRole Role;
        public GameCamp Camp;
        public bool Alive = true;
        public bool Connected = true;
        public string DeathReason;
    }

    public sealed class GameSeat
    {
        public Guid PlayerId { get; }
        public string Name { get; }
        public int SeatIndex { get; }
        public bool Alive { get; }
        public bool Connected { get; }
        public GameRole? RevealedRole { get; }
        public string DeathReason { get; }
        public GameSeat(Guid id, string name, int seatIndex, bool alive = true, bool connected = true,
            GameRole? revealedRole = null, string deathReason = null)
        { PlayerId = id; Name = name; SeatIndex = seatIndex; Alive = alive; Connected = connected;
          RevealedRole = revealedRole; DeathReason = deathReason; }
    }
    public sealed class GameView
    {
        public Guid SessionId { get; }
        public Guid GameId { get; }
        public long TurnId { get; }
        public long Revision { get; }
        public long PermissionEpoch { get; }
        public GamePhase Phase { get; }
        public int NightNumber { get; }
        public double Deadline { get; }
        public double ServerNow { get; }
        public Guid SelfId { get; }
        public GameRole Role { get; }
        public GameCamp Camp { get; }
        public IReadOnlyList<GameSeat> Seats { get; }
        public IReadOnlyList<GameSeat> WolfPartners { get; }
        public bool CanSeeGaze { get; }
        public bool CanSendGaze { get; }
        public bool IsAsleep { get; }
        public bool CanVote { get; }
        public bool CanObserveVote { get; }
        public bool CanConsult { get; }
        public SeerResultView SeerLastResult { get; }
        public WitchView Witch { get; }
        public GamePhase? UpcomingRole { get; }
        public Guid? OwnVote { get; }
        public Guid? WolfResult { get; }
        public Guid? CaptainId { get; }
        public ScenePeriod ScenePeriod { get; }
        public GameOutcome Outcome { get; }
        public IReadOnlyList<Guid> WinnerIds { get; }
        public IReadOnlyList<Guid> SurvivorIds { get; }
        public IReadOnlyList<Guid> EligibleTargets { get; }
        public IReadOnlyList<GameBallot> Ballots { get; }
        public IReadOnlyList<Guid> VisiblePlayerIds { get; }
        public GameView(Guid sessionId, Guid gameId, long turnId, long revision, long permissionEpoch,
            GamePhase phase, int nightNumber, double deadline, double serverNow, Guid selfId,
            GameRole role, GameCamp camp, IReadOnlyList<GameSeat> seats,
            IReadOnlyList<GameSeat> wolfPartners, bool canSeeGaze, bool canSendGaze,
            bool isAsleep = true, bool canVote = false, bool canObserveVote = false,
            Guid? ownVote = null, Guid? wolfResult = null,
            IReadOnlyList<Guid> eligibleTargets = null, IReadOnlyList<GameBallot> ballots = null,
            IReadOnlyList<Guid> visiblePlayerIds = null, Guid? captainId = null,
            ScenePeriod scenePeriod = ScenePeriod.Night, GameOutcome outcome = GameOutcome.None,
            IReadOnlyList<Guid> winnerIds = null, IReadOnlyList<Guid> survivorIds = null,
            bool canConsult = false, SeerResultView seerLastResult = null,
            GamePhase? upcomingRole = null, WitchView witch = null)
        { SessionId = sessionId; GameId = gameId; TurnId = turnId; Revision = revision;
          PermissionEpoch = permissionEpoch; Phase = phase; NightNumber = nightNumber;
          Deadline = deadline; ServerNow = serverNow; SelfId = selfId; Role = role; Camp = camp;
          Seats = seats; WolfPartners = wolfPartners; CanSeeGaze = canSeeGaze; CanSendGaze = canSendGaze;
          IsAsleep = isAsleep; CanVote = canVote; CanObserveVote = canObserveVote;
          CanConsult = canConsult; SeerLastResult = seerLastResult; UpcomingRole = upcomingRole; Witch = witch;
          OwnVote = ownVote; WolfResult = wolfResult; CaptainId = captainId;
          EligibleTargets = eligibleTargets ?? Array.AsReadOnly(Array.Empty<Guid>());
          Ballots = ballots ?? Array.AsReadOnly(Array.Empty<GameBallot>());
          VisiblePlayerIds = visiblePlayerIds ?? Array.AsReadOnly(Array.Empty<Guid>());
          ScenePeriod = scenePeriod; Outcome = outcome;
          WinnerIds = winnerIds ?? Array.AsReadOnly(Array.Empty<Guid>());
          SurvivorIds = survivorIds ?? Array.AsReadOnly(Array.Empty<Guid>()); }
    }
}
