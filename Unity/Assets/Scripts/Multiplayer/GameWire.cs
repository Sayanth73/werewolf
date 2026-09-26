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
            { Id(writer, result.CommandId); writer.Write((byte)result.Status); writer.Write(result.Revision); return stream.ToArray(); }
        }
        public static CommandResult ReadResult(byte[] bytes)
        {
            if (bytes == null || bytes.Length != 25) throw new InvalidDataException("Result length");
            using (var reader = new BinaryReader(new MemoryStream(bytes, false)))
            {
                var id = Id(reader); var status = (GameCommandStatus)reader.ReadByte(); var revision = reader.ReadInt64();
                if (id == Guid.Empty || !Enum.IsDefined(typeof(GameCommandStatus), status) || revision < 0)
                    throw new InvalidDataException("Invalid result");
                return new CommandResult(id, status, revision);
            }
        }
        static void Seat(BinaryWriter writer, GameSeat seat)
        { Id(writer, seat.PlayerId); writer.Write((byte)seat.SeatIndex);
          writer.Write(seat.Alive); writer.Write(seat.Connected); Name(writer, seat.Name); }
        static GameSeat Seat(BinaryReader reader)
        {
            var id = Id(reader); var index = reader.ReadByte();
            var aliveByte = reader.ReadByte(); var connectedByte = reader.ReadByte(); var name = Name(reader);
            if (aliveByte > 1 || connectedByte > 1 || connectedByte == 0 && aliveByte != 0)
                throw new InvalidDataException("Invalid seat status");
            if (id == Guid.Empty || index >= 12) throw new InvalidDataException("Invalid seat");
            return new GameSeat(id, name, index, aliveByte == 1, connectedByte == 1);
        }
        public static byte[] WriteView(GameView view)
        {
            if (view == null || view.Seats == null || view.WolfPartners == null || view.Seats.Count < 6 ||
                view.Seats.Count > 12 || view.WolfPartners.Count > 2 || view.Role == GameRole.Villager && view.WolfPartners.Count != 0)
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
                if (stream.Length > LobbyProtocol.MaxFrame - 6) throw new InvalidDataException("View exceeds frame");
                return stream.ToArray();
            }
        }
        public static GameView ReadView(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 88 || bytes.Length > LobbyProtocol.MaxFrame - 6)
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
                for (var i = 0; i < count; i++) seats[i] = Seat(reader);
                var partnerCount = reader.ReadByte();
                if (partnerCount > 2) throw new InvalidDataException("Partner count");
                var partners = new GameSeat[partnerCount];
                for (var i = 0; i < partnerCount; i++) partners[i] = Seat(reader);
                if (stream.Position != stream.Length || session == Guid.Empty || game == Guid.Empty || self == Guid.Empty ||
                    turn <= 0 || sequence <= 0 || epoch <= 0 || night == 0 ||
                    !Enum.IsDefined(typeof(GamePhase), phase) || !Enum.IsDefined(typeof(GameRole), role) ||
                    !Enum.IsDefined(typeof(GameCamp), camp) ||
                    (role == GameRole.Wolf ? camp != GameCamp.Wolves : camp != GameCamp.Village) ||
                    role == GameRole.Villager && partnerCount != 0 ||
                    double.IsNaN(deadline) || double.IsInfinity(deadline) || double.IsNaN(now) || double.IsInfinity(now) ||
                    seats.Select(s => s.PlayerId).Distinct().Count() != count ||
                    seats.Select(s => s.SeatIndex).Distinct().Count() != count ||
                    seats.Any(s => s.SeatIndex >= count) ||
                    !seats.Any(s => s.PlayerId == self) ||
                    partners.Any(p => p.PlayerId == self || !seats.Any(s => s.PlayerId == p.PlayerId && s.SeatIndex == p.SeatIndex)))
                    throw new InvalidDataException("Invalid view");
                return new GameView(session, game, turn, sequence, epoch, phase, night, deadline, now,
                    self, role, camp, Array.AsReadOnly(seats), Array.AsReadOnly(partners), see, send);
            }
        }
    }
}
