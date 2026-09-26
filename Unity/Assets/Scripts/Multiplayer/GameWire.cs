using System;
using System.IO;
using System.Linq;
using System.Text;
using Werewolf.Game;

namespace Werewolf.Multiplayer
{
    // Explicit codecs: GameState is deliberately not accepted by any writer.
    public static class GameWire
    {
        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        static void Id(BinaryWriter writer, Guid value) { writer.Write(value.ToByteArray()); }
        static Guid Id(BinaryReader reader)
        {
            var bytes = reader.ReadBytes(16);
            if (bytes.Length != 16) throw new InvalidDataException("Truncated ID");
            return new Guid(bytes);
        }
        static void Name(BinaryWriter writer, string value)
        {
            if (!LobbyProtocol.TryNormalizeNickname(value, out var clean) || clean != value)
                throw new InvalidDataException("Invalid name");
            var bytes = Utf8.GetBytes(value);
            writer.Write((byte)bytes.Length); writer.Write(bytes);
        }
        static string Name(BinaryReader reader)
        {
            var length = reader.ReadByte();
            if (length == 0 || length > 96) throw new InvalidDataException("Invalid name length");
            var bytes = reader.ReadBytes(length);
            if (bytes.Length != length) throw new InvalidDataException("Truncated name");
            var name = Utf8.GetString(bytes);
            if (!LobbyProtocol.TryNormalizeNickname(name, out var clean) || clean != name)
                throw new InvalidDataException("Invalid name");
            return name;
        }
        public static byte[] WriteCommand(GameCommand command)
        {
            if (command == null || command.SessionId == Guid.Empty || command.CommandId == Guid.Empty ||
                command.Sequence <= 0 || !Enum.IsDefined(typeof(GameCommandKind), command.Kind))
                throw new InvalidDataException("Invalid command");
            using (var stream = new MemoryStream()) using (var writer = new BinaryWriter(stream))
            {
                Id(writer, command.SessionId); Id(writer, command.GameId); writer.Write(command.TurnId);
                Id(writer, command.CommandId); writer.Write(command.Sequence); writer.Write((byte)command.Kind);
                writer.Write(command.TargetId.HasValue);
                if (command.TargetId.HasValue) Id(writer, command.TargetId.Value);
                return stream.ToArray();
            }
        }
        public static GameCommand ReadCommand(byte[] bytes)
        {
            if (bytes == null || (bytes.Length != 66 && bytes.Length != 82)) throw new InvalidDataException("Command length");
            using (var stream = new MemoryStream(bytes, false)) using (var reader = new BinaryReader(stream))
            {
                var session = Id(reader); var game = Id(reader); var turn = reader.ReadInt64();
                var command = Id(reader); var sequence = reader.ReadInt64(); var kind = (GameCommandKind)reader.ReadByte();
                var targetFlag = reader.ReadByte();
                if (targetFlag > 1) throw new InvalidDataException("Target flag");
                Guid? target = targetFlag == 1 ? Id(reader) : (Guid?)null;
                if (stream.Position != stream.Length || session == Guid.Empty || command == Guid.Empty || sequence <= 0 ||
                    !Enum.IsDefined(typeof(GameCommandKind), kind)) throw new InvalidDataException("Invalid command");
                return new GameCommand(session, game, turn, command, sequence, kind, target);
            }
        }
        public static byte[] WriteResult(CommandResult result)
        {
            using (var stream = new MemoryStream()) using (var writer = new BinaryWriter(stream))
            { Id(writer, result.CommandId); writer.Write((byte)result.Status); writer.Write(result.Revision);
              writer.Write((byte)result.Error); return stream.ToArray(); }
        }
        public static CommandResult ReadResult(byte[] bytes)
        {
            if (bytes == null || bytes.Length != 26) throw new InvalidDataException("Result length");
            using (var reader = new BinaryReader(new MemoryStream(bytes, false)))
            {
                var id = Id(reader); var status = (GameCommandStatus)reader.ReadByte(); var revision = reader.ReadInt64();
                var error = (GameCommandError)reader.ReadByte();
                if (id == Guid.Empty || !Enum.IsDefined(typeof(GameCommandStatus), status) || revision < 0 ||
                    !Enum.IsDefined(typeof(GameCommandError), error) ||
                    status == GameCommandStatus.Accepted && error != GameCommandError.None)
                    throw new InvalidDataException("Invalid result");
                return new CommandResult(id, status, revision, error);
            }
        }
        static void Seat(BinaryWriter writer, GameSeat seat)
        { Id(writer, seat.PlayerId); writer.Write((byte)seat.SeatIndex);
          writer.Write(seat.Alive); writer.Write(seat.Connected);
          writer.Write((byte)(seat.RevealedRole.HasValue ? seat.RevealedRole.Value : 0));
          writer.Write((byte)(seat.DeathReason == "Witch" ? 4 :
              seat.DeathReason == "Disconnected" ? 3 : seat.DeathReason == "Village" ? 2 :
              seat.DeathReason == "Wolves" ? 1 : 0)); Name(writer, seat.Name); }
        static GameSeat Seat(BinaryReader reader, bool terminal = false)
        {
            var id = Id(reader); var index = reader.ReadByte();
            var aliveByte = reader.ReadByte(); var connectedByte = reader.ReadByte();
            var revealed = reader.ReadByte(); var death = reader.ReadByte(); var name = Name(reader);
            if (aliveByte > 1 || connectedByte > 1 || connectedByte == 0 && aliveByte != 0 && !terminal)
                throw new InvalidDataException("Invalid seat status");
            if (revealed > 5 || death > 4 || aliveByte == 1 && revealed != 0 && !terminal ||
                aliveByte == 1 && death != 0) throw new InvalidDataException("Invalid reveal");
            if (id == Guid.Empty || index >= 12) throw new InvalidDataException("Invalid seat");
            return new GameSeat(id, name, index, aliveByte == 1, connectedByte == 1,
                revealed == 0 ? (GameRole?)null : (GameRole)revealed,
                death == 4 ? "Witch" : death == 3 ? "Disconnected" :
                death == 2 ? "Village" : death == 1 ? "Wolves" : null);
        }
        public static byte[] WriteView(GameView view)
        {
            if (view == null || view.Seats == null || view.WolfPartners == null || view.Seats.Count < 6 ||
                view.Seats.Count > 12 || view.WolfPartners.Count >= view.Seats.Count ||
                view.Role != GameRole.Wolf && view.WolfPartners.Count != 0 ||
                view.WolfPartners.Select(p => p.PlayerId).Distinct().Count() != view.WolfPartners.Count ||
                view.WolfPartners.Any(p => p.PlayerId == view.SelfId ||
                    !view.Seats.Any(s => s.PlayerId == p.PlayerId && s.SeatIndex == p.SeatIndex)) ||
                view.EligibleTargets.Count > 12 || view.Ballots.Count > 12 || view.VisiblePlayerIds.Count > 12 ||
                (!view.CanObserveVote && (view.Ballots.Count != 0 || view.OwnVote.HasValue)) ||
                (!view.CanObserveVote && !view.CanConsult && view.Witch?.CanAct != true &&
                    view.EligibleTargets.Count != 0) ||
                (view.Witch != null && (view.Role != GameRole.Witch ||
                    view.Witch.NightNumber != view.NightNumber ||
                    (view.Witch.WolfVictimId.HasValue && !view.Seats.Any(s =>
                        s.PlayerId == view.Witch.WolfVictimId.Value)) ||
                    (view.Witch.CanAct && (view.Phase != GamePhase.Witch || view.IsAsleep ||
                        view.CanVote || view.CanObserveVote || view.CanConsult)))) ||
                (view.CanConsult && (view.Role != GameRole.Seer || view.Phase != GamePhase.Seer ||
                    view.CanVote || view.CanObserveVote || view.IsAsleep || view.EligibleTargets.Count == 0)) ||
                (view.SeerLastResult != null && (view.Role != GameRole.Seer ||
                    view.SeerLastResult.TargetId == Guid.Empty || view.SeerLastResult.NightNumber < 1 ||
                    view.SeerLastResult.NightNumber > view.NightNumber ||
                    !Enum.IsDefined(typeof(GameRole), view.SeerLastResult.Role) ||
                    !view.Seats.Any(s => s.PlayerId == view.SeerLastResult.TargetId))) ||
                (view.CanConsult && view.SeerLastResult?.NightNumber == view.NightNumber) ||
                (view.Phase == GamePhase.RoleTransition && !view.UpcomingRole.HasValue) ||
                (view.UpcomingRole.HasValue && (view.Phase != GamePhase.RoleTransition ||
                    view.UpcomingRole != GamePhase.Seer && view.UpcomingRole != GamePhase.Wolves &&
                    view.UpcomingRole != GamePhase.Witch)))
                throw new InvalidDataException("Invalid view");
            using (var stream = new MemoryStream()) using (var writer = new BinaryWriter(stream))
            {
                Id(writer, view.SessionId); Id(writer, view.GameId); writer.Write(view.TurnId);
                writer.Write(view.Revision); writer.Write(view.PermissionEpoch); writer.Write((byte)view.Phase);
                writer.Write((byte)view.NightNumber); writer.Write(view.Deadline); writer.Write(view.ServerNow);
                Id(writer, view.SelfId); writer.Write((byte)view.Role); writer.Write((byte)view.Camp);
                writer.Write(view.CanSeeGaze); writer.Write(view.CanSendGaze);
                writer.Write((byte)view.Seats.Count);
                foreach (var seat in view.Seats) Seat(writer, seat);
                writer.Write((byte)view.WolfPartners.Count);
                foreach (var partner in view.WolfPartners) Seat(writer, partner);
                writer.Write(view.IsAsleep); writer.Write(view.CanVote); writer.Write(view.CanObserveVote);
                writer.Write(view.OwnVote.HasValue); if (view.OwnVote.HasValue) Id(writer, view.OwnVote.Value);
                writer.Write(view.WolfResult.HasValue); if (view.WolfResult.HasValue) Id(writer, view.WolfResult.Value);
                writer.Write(view.CaptainId.HasValue); if (view.CaptainId.HasValue) Id(writer, view.CaptainId.Value);
                writer.Write((byte)view.EligibleTargets.Count);
                foreach (var id in view.EligibleTargets) Id(writer, id);
                writer.Write((byte)view.Ballots.Count);
                foreach (var ballot in view.Ballots) { Id(writer, ballot.VoterId); Id(writer, ballot.TargetId); }
                writer.Write((byte)view.VisiblePlayerIds.Count);
                foreach (var id in view.VisiblePlayerIds) Id(writer, id);
                writer.Write((byte)view.ScenePeriod); writer.Write((byte)view.Outcome);
                writer.Write((byte)view.WinnerIds.Count); foreach (var id in view.WinnerIds) Id(writer, id);
                writer.Write((byte)view.SurvivorIds.Count); foreach (var id in view.SurvivorIds) Id(writer, id);
                writer.Write(view.CanConsult);
                writer.Write(view.SeerLastResult != null);
                if (view.SeerLastResult != null)
                { Id(writer, view.SeerLastResult.TargetId); writer.Write((byte)view.SeerLastResult.Role);
                  writer.Write((byte)view.SeerLastResult.NightNumber); }
                writer.Write((byte)(view.UpcomingRole.HasValue ? view.UpcomingRole.Value : 0));
                writer.Write(view.Witch != null);
                if (view.Witch != null)
                {
                    writer.Write(view.Witch.LifeAvailable); writer.Write(view.Witch.DeathAvailable);
                    writer.Write(view.Witch.CanAct); writer.Write(view.Witch.WolfVictimId.HasValue);
                    if (view.Witch.WolfVictimId.HasValue) Id(writer, view.Witch.WolfVictimId.Value);
                    writer.Write((byte)view.Witch.NightNumber);
                }
                if (stream.Length > LobbyProtocol.MaxFrame - 6) throw new InvalidDataException("View exceeds frame");
                return stream.ToArray();
            }
        }
        public static GameView ReadView(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 96 || bytes.Length > LobbyProtocol.MaxFrame - 6)
                throw new InvalidDataException("View length");
            using (var stream = new MemoryStream(bytes, false)) using (var reader = new BinaryReader(stream))
            {
                var session = Id(reader); var game = Id(reader); var turn = reader.ReadInt64();
                var sequence = reader.ReadInt64(); var epoch = reader.ReadInt64(); var phase = (GamePhase)reader.ReadByte();
                var night = reader.ReadByte(); var deadline = reader.ReadDouble(); var now = reader.ReadDouble();
                var self = Id(reader); var role = (GameRole)reader.ReadByte(); var camp = (GameCamp)reader.ReadByte();
                var seeByte = reader.ReadByte(); var sendByte = reader.ReadByte();
                if (seeByte > 1 || sendByte > 1) throw new InvalidDataException("Invalid permissions");
                var see = seeByte == 1; var send = sendByte == 1;
                var count = reader.ReadByte();
                if (count < 6 || count > 12) throw new InvalidDataException("Seat count");
                var seats = new GameSeat[count];
                for (var i = 0; i < count; i++) seats[i] = Seat(reader, phase == GamePhase.Result);
                var partnerCount = reader.ReadByte();
                if (partnerCount >= count) throw new InvalidDataException("Partner count");
                var partners = new GameSeat[partnerCount];
                for (var i = 0; i < partnerCount; i++) partners[i] = Seat(reader);
                var asleep = reader.ReadByte(); var canVote = reader.ReadByte(); var observe = reader.ReadByte();
                var ownFlag = reader.ReadByte(); Guid? own = ownFlag == 1 ? Id(reader) : (Guid?)null;
                var resultFlag = reader.ReadByte(); Guid? result = resultFlag == 1 ? Id(reader) : (Guid?)null;
                var captainFlag = reader.ReadByte(); Guid? captain = captainFlag == 1 ? Id(reader) : (Guid?)null;
                if (asleep > 1 || canVote > 1 || observe > 1 || ownFlag > 1 || resultFlag > 1 || captainFlag > 1)
                    throw new InvalidDataException("Invalid vote flags");
                var targetCount = reader.ReadByte(); if (targetCount > 12) throw new InvalidDataException("Target count");
                var targets = new Guid[targetCount]; for (var i = 0; i < targetCount; i++) targets[i] = Id(reader);
                var ballotCount = reader.ReadByte(); if (ballotCount > 12) throw new InvalidDataException("Ballot count");
                var ballots = new GameBallot[ballotCount];
                for (var i = 0; i < ballotCount; i++) ballots[i] = new GameBallot(Id(reader), Id(reader));
                var visibleCount = reader.ReadByte(); if (visibleCount > 12) throw new InvalidDataException("Visible count");
                var visible = new Guid[visibleCount]; for (var i = 0; i < visibleCount; i++) visible[i] = Id(reader);
                var period = (ScenePeriod)reader.ReadByte(); var outcome = (GameOutcome)reader.ReadByte();
                var winnerCount = reader.ReadByte(); if (winnerCount > 12) throw new InvalidDataException("Winner count");
                var winners = new Guid[winnerCount]; for (var i = 0; i < winnerCount; i++) winners[i] = Id(reader);
                var survivorCount = reader.ReadByte(); if (survivorCount > 12) throw new InvalidDataException("Survivor count");
                var survivors = new Guid[survivorCount]; for (var i = 0; i < survivorCount; i++) survivors[i] = Id(reader);
                var consultFlag = reader.ReadByte(); var seerFlag = reader.ReadByte();
                if (consultFlag > 1 || seerFlag > 1) throw new InvalidDataException("Seer flags");
                SeerResultView seerResult = null;
                if (seerFlag == 1)
                {
                    var target = Id(reader); var targetRole = (GameRole)reader.ReadByte();
                    var resultNight = reader.ReadByte();
                    if (target == Guid.Empty || !Enum.IsDefined(typeof(GameRole), targetRole) ||
                        resultNight == 0 || resultNight > night || role != GameRole.Seer ||
                        !seats.Any(s => s.PlayerId == target)) throw new InvalidDataException("Seer result");
                    seerResult = new SeerResultView(target, targetRole, resultNight);
                }
                var upcomingByte = reader.ReadByte();
                GamePhase? upcoming = upcomingByte == 0 ? (GamePhase?)null : (GamePhase)upcomingByte;
                var witchFlag = reader.ReadByte();
                if (witchFlag > 1) throw new InvalidDataException("Witch flag");
                WitchView witch = null;
                if (witchFlag == 1)
                {
                    var life = reader.ReadByte(); var death = reader.ReadByte();
                    var canAct = reader.ReadByte(); var victimFlag = reader.ReadByte();
                    if (life > 1 || death > 1 || canAct > 1 || victimFlag > 1)
                        throw new InvalidDataException("Witch permissions");
                    Guid? victim = victimFlag == 1 ? Id(reader) : (Guid?)null;
                    var witchNight = reader.ReadByte();
                    if (role != GameRole.Witch || witchNight != night ||
                        (victim.HasValue && !seats.Any(s => s.PlayerId == victim.Value)) ||
                        (canAct == 1 && (phase != GamePhase.Witch || asleep == 1 ||
                            canVote == 1 || observe == 1 || consultFlag == 1)))
                        throw new InvalidDataException("Witch view");
                    witch = new WitchView(life == 1, death == 1, canAct == 1, victim, witchNight);
                }
                if (stream.Position != stream.Length || session == Guid.Empty || game == Guid.Empty || self == Guid.Empty ||
                    turn <= 0 || sequence <= 0 || epoch <= 0 || night == 0 ||
                    !Enum.IsDefined(typeof(GamePhase), phase) || !Enum.IsDefined(typeof(GameRole), role) ||
                    !Enum.IsDefined(typeof(GameCamp), camp) || !Enum.IsDefined(typeof(ScenePeriod), period) ||
                    (upcoming.HasValue && (phase != GamePhase.RoleTransition ||
                        upcoming != GamePhase.Seer && upcoming != GamePhase.Wolves && upcoming != GamePhase.Witch)) ||
                    (phase == GamePhase.RoleTransition && !upcoming.HasValue) ||
                    !Enum.IsDefined(typeof(GameOutcome), outcome) ||
                    (phase == GamePhase.Result) != (outcome != GameOutcome.None) ||
                    (role == GameRole.Wolf ? camp != GameCamp.Wolves : camp != GameCamp.Village) ||
                    role != GameRole.Wolf && partnerCount != 0 ||
                    double.IsNaN(deadline) || double.IsInfinity(deadline) || double.IsNaN(now) || double.IsInfinity(now) ||
                    seats.Select(s => s.PlayerId).Distinct().Count() != count ||
                    seats.Select(s => s.SeatIndex).Distinct().Count() != count ||
                    seats.Any(s => s.SeatIndex >= count) ||
                    !seats.Any(s => s.PlayerId == self) ||
                    (phase == GamePhase.Result && seats.Any(s => !s.RevealedRole.HasValue)) ||
                    partners.Select(p => p.PlayerId).Distinct().Count() != partnerCount ||
                    partners.Any(p => p.PlayerId == self || !seats.Any(s => s.PlayerId == p.PlayerId && s.SeatIndex == p.SeatIndex)) ||
                    (observe != 1 && (ballotCount != 0 || own.HasValue)) ||
                    (observe != 1 && consultFlag != 1 && witch?.CanAct != true && targetCount != 0) ||
                    (canVote == 1 && observe != 1) || (asleep == 1 && (see || send || visibleCount != 0)) ||
                    targets.Any(id => !seats.Any(s => s.PlayerId == id && s.Alive && s.Connected)) ||
                    visible.Any(id => !seats.Any(s => s.PlayerId == id && s.Alive && s.Connected)) ||
                    (captain.HasValue && !seats.Any(s => s.PlayerId == captain.Value)) ||
                    ballots.Any(b => !seats.Any(s => s.PlayerId == b.VoterId && s.Alive && s.Connected) ||
                        !seats.Any(s => s.PlayerId == b.TargetId && s.Alive && s.Connected)) ||
                    winners.Distinct().Count() != winnerCount || survivors.Distinct().Count() != survivorCount ||
                    winners.Any(id => !seats.Any(s => s.PlayerId == id)) ||
                    survivors.Any(id => !seats.Any(s => s.PlayerId == id && s.Alive)) ||
                    (outcome == GameOutcome.None && (winnerCount != 0 || survivorCount != 0)))
                    throw new InvalidDataException("Invalid view");
                if (consultFlag == 1 && (role != GameRole.Seer || phase != GamePhase.Seer || asleep == 1 ||
                    canVote == 1 || observe == 1 || targetCount == 0 || seerResult != null && seerResult.NightNumber == night))
                    throw new InvalidDataException("Invalid consultation");
                return new GameView(session, game, turn, sequence, epoch, phase, night, deadline, now,
                    self, role, camp, Array.AsReadOnly(seats), Array.AsReadOnly(partners), see, send,
                    asleep == 1, canVote == 1, observe == 1, own, result,
                    Array.AsReadOnly(targets), Array.AsReadOnly(ballots), Array.AsReadOnly(visible), captain,
                    period, outcome, Array.AsReadOnly(winners), Array.AsReadOnly(survivors),
                    consultFlag == 1, seerResult, upcoming, witch);
            }
        }
    }
}
