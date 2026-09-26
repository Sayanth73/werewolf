using System;
using System.Collections.Generic;

namespace Werewolf.Game
{
    public enum GamePhase : byte { FirstNight = 1, Wolves = 2, Dawn = 3, Day = 4, Result = 5 }
    public enum GameRole : byte { Villager = 1, Wolf = 2 }
    public enum GameCamp : byte { Village = 1, Wolves = 2 }
    public enum GameCommandKind : byte { Start = 1 }
    public enum GameCommandStatus : byte { Accepted = 1, Rejected = 2, Duplicate = 3 }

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
        public CommandResult(Guid id, GameCommandStatus status, long recipientViewSequence)
        { CommandId = id; Status = status; Revision = recipientViewSequence; }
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
        internal List<GameParticipant> Participants { get; } = new List<GameParticipant>();
    }
    internal sealed class GameParticipant
    {
        public Guid Id;
        public string Name;
        public int SeatIndex;
        public GameRole Role;
        public GameCamp Camp;
        public bool Alive = true;
        public bool Connected = true;
    }

    public sealed class GameSeat
    {
        public Guid PlayerId { get; }
        public string Name { get; }
        public int SeatIndex { get; }
        public bool Alive { get; }
        public bool Connected { get; }
        public GameSeat(Guid id, string name, int seatIndex, bool alive = true, bool connected = true)
        { PlayerId = id; Name = name; SeatIndex = seatIndex; Alive = alive; Connected = connected; }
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
        public GameView(Guid sessionId, Guid gameId, long turnId, long revision, long permissionEpoch,
            GamePhase phase, int nightNumber, double deadline, double serverNow, Guid selfId,
            GameRole role, GameCamp camp, IReadOnlyList<GameSeat> seats,
            IReadOnlyList<GameSeat> wolfPartners, bool canSeeGaze, bool canSendGaze)
        { SessionId = sessionId; GameId = gameId; TurnId = turnId; Revision = revision;
          PermissionEpoch = permissionEpoch; Phase = phase; NightNumber = nightNumber;
          Deadline = deadline; ServerNow = serverNow; SelfId = selfId; Role = role; Camp = camp;
          Seats = seats; WolfPartners = wolfPartners; CanSeeGaze = canSeeGaze; CanSendGaze = canSendGaze; }
    }
}
