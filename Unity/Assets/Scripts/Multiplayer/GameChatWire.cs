using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Werewolf.Game;

namespace Werewolf.Multiplayer
{
    public sealed class ChatAccess
    {
        public Guid SessionId, GameId;
        public long Context, TurnId, PermissionEpoch;
        public ChatPermissions Permissions;
    }
    public sealed class ChatPage
    {
        public Guid GameId;
        public long Context, TurnId, PermissionEpoch;
        public ChatChannel Channel;
        public byte Index, Total;
        public IReadOnlyList<ChatEntry> Entries;
        public IReadOnlyList<MurmurEntry> Murmurs;
    }
    // Chat has its own strict codec; authority objects never enter a frame.
    public static class GameChatWire
    {
        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        static void Id(BinaryWriter writer, Guid value) => writer.Write(value.ToByteArray());
        static Guid Id(BinaryReader reader)
        { var value = reader.ReadBytes(16); if (value.Length != 16) throw new InvalidDataException(); return new Guid(value); }
        static bool Channel(ChatChannel value) => value == ChatChannel.Common || value == ChatChannel.Dead || value == ChatChannel.Wolves;
        static bool PageChannel(ChatChannel value) => Channel(value) || value == ChatChannel.Murmurs;
        static byte[] Encoded(string value, int max)
        { var bytes = Utf8.GetBytes(value); if (bytes.Length == 0 || bytes.Length > max) throw new InvalidDataException(); return bytes; }
        public static byte[] WriteCommand(ChatCommand command)
        {
            if (command == null || command.CommandId == Guid.Empty || command.Sequence <= 0 ||
                command.SessionId == Guid.Empty || !Channel(command.Channel) || command.Text == null)
                throw new InvalidDataException("Invalid chat command");
            var content = Encoded(command.Text, 4096);
            using (var stream = new MemoryStream()) using (var writer = new BinaryWriter(stream))
            { Id(writer, command.SessionId); Id(writer, command.GameId); writer.Write(command.TurnId);
              Id(writer, command.CommandId); writer.Write(command.Sequence); writer.Write((byte)command.Channel);
              writer.Write((ushort)content.Length); writer.Write(content); return stream.ToArray(); }
        }
        public static ChatCommand ReadCommand(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 68 || bytes.Length > 4163) throw new InvalidDataException();
            using (var stream = new MemoryStream(bytes, false)) using (var reader = new BinaryReader(stream))
            {
                var session = Id(reader); var game = Id(reader); var turn = reader.ReadInt64();
                var id = Id(reader); var sequence = reader.ReadInt64(); var channel = (ChatChannel)reader.ReadByte();
                var length = reader.ReadUInt16();
                if (length == 0 || length > 4096 || stream.Length - stream.Position != length) throw new InvalidDataException();
                var text = Utf8.GetString(reader.ReadBytes(length));
                if (session == Guid.Empty || id == Guid.Empty || sequence <= 0 || !Channel(channel) ||
                    !GameChat.TryNormalizeText(text, out var clean) || clean != text) throw new InvalidDataException();
                return new ChatCommand(session, game, turn, id, sequence, channel, text);
            }
        }
        public static byte[] WriteAck(ChatAck ack)
        { using (var stream = new MemoryStream()) using (var writer = new BinaryWriter(stream))
          { Id(writer, ack.CommandId); writer.Write((byte)ack.Status); return stream.ToArray(); } }
        public static ChatAck ReadAck(byte[] bytes)
        { if (bytes == null || bytes.Length != 17) throw new InvalidDataException();
          using (var reader = new BinaryReader(new MemoryStream(bytes, false)))
          { var id = Id(reader); var status = (ChatStatus)reader.ReadByte();
            if (id == Guid.Empty || !Enum.IsDefined(typeof(ChatStatus), status)) throw new InvalidDataException();
            return new ChatAck(id, status); } }
        public static byte[] WriteAccess(ChatAccess access)
        { if (access?.Permissions == null ||
              (access.Permissions.Read & ~(ChatChannel.Common | ChatChannel.Dead | ChatChannel.Wolves | ChatChannel.Murmurs)) != 0 ||
              (access.Permissions.Write & ~access.Permissions.Read) != 0 ||
              (access.Permissions.Write & ChatChannel.Murmurs) != 0) throw new InvalidDataException();
          using (var stream = new MemoryStream()) using (var writer = new BinaryWriter(stream))
          { Id(writer, access.SessionId); Id(writer, access.GameId); writer.Write(access.Context);
            writer.Write(access.TurnId); writer.Write(access.PermissionEpoch);
            writer.Write((byte)access.Permissions.Read); writer.Write((byte)access.Permissions.Write);
            return stream.ToArray(); } }
        public static ChatAccess ReadAccess(byte[] bytes)
        { if (bytes == null || bytes.Length != 58) throw new InvalidDataException();
          using (var reader = new BinaryReader(new MemoryStream(bytes, false)))
          { var access = new ChatAccess { SessionId = Id(reader), GameId = Id(reader), Context = reader.ReadInt64(),
              TurnId = reader.ReadInt64(), PermissionEpoch = reader.ReadInt64() };
            var read = (ChatChannel)reader.ReadByte(); var write = (ChatChannel)reader.ReadByte();
            if (access.SessionId == Guid.Empty || access.Context <= 0 ||
                (read & ~(ChatChannel.Common | ChatChannel.Dead | ChatChannel.Wolves | ChatChannel.Murmurs)) != 0 ||
                (write & ~read) != 0 || (write & ChatChannel.Murmurs) != 0) throw new InvalidDataException();
            access.Permissions = new ChatPermissions(read, write); return access; } }
        public static byte[] WritePage(ChatPage page)
        {
            if (page == null || !PageChannel(page.Channel) || page.Context <= 0 ||
                page.Total == 0 || page.Total > 17 || page.Index >= page.Total ||
                (page.Channel == ChatChannel.Murmurs
                    ? page.Murmurs == null || page.Entries != null || page.Murmurs.Count > 6
                    : page.Entries == null || page.Murmurs != null || page.Entries.Count > 6))
                throw new InvalidDataException();
            using (var stream = new MemoryStream()) using (var writer = new BinaryWriter(stream))
            {
                Id(writer, page.GameId); writer.Write(page.Context); writer.Write(page.TurnId);
                writer.Write(page.PermissionEpoch); writer.Write((byte)page.Channel);
                writer.Write(page.Index); writer.Write(page.Total);
                if (page.Channel == ChatChannel.Murmurs)
                {
                    writer.Write((byte)page.Murmurs.Count);
                    long prior = 0;
                    foreach (var murmur in page.Murmurs)
                    {
                        if (murmur == null || murmur.Alias < 1 || murmur.Alias > 11 ||
                            murmur.Order <= prior || murmur.Order > 100 ||
                            !GameChat.TryNormalizeText(murmur.Text, out var normalized) || normalized != murmur.Text)
                            throw new InvalidDataException();
                        var body = Encoded(murmur.Text, 4096);
                        writer.Write((byte)murmur.Alias); writer.Write(murmur.Order);
                        writer.Write((ushort)body.Length); writer.Write(body); prior = murmur.Order;
                    }
                }
                else
                {
                writer.Write((byte)page.Entries.Count);
                foreach (var entry in page.Entries)
                {
                    if (entry.Channel != page.Channel || entry.MessageId <= 0 ||
                        !GameChat.TryNormalizeText(entry.Text, out var clean) || clean != entry.Text ||
                        !LobbyProtocol.TryNormalizeNickname(entry.DisplayName, out var name) || name != entry.DisplayName)
                        throw new InvalidDataException();
                    var title = Encoded(entry.DisplayName, 96); var body = Encoded(entry.Text, 4096);
                    writer.Write(entry.MessageId); writer.Write(entry.Order); Id(writer, entry.AuthorId);
                    writer.Write((byte)title.Length); writer.Write(title);
                    writer.Write((ushort)body.Length); writer.Write(body);
                }
                }
                if (stream.Length > LobbyProtocol.MaxFrame - 6) throw new InvalidDataException();
                return stream.ToArray();
            }
        }
        public static ChatPage ReadPage(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 44 || bytes.Length > LobbyProtocol.MaxFrame - 6)
                throw new InvalidDataException();
            using (var stream = new MemoryStream(bytes, false)) using (var reader = new BinaryReader(stream))
            {
                var page = new ChatPage { GameId = Id(reader), Context = reader.ReadInt64(),
                    TurnId = reader.ReadInt64(), PermissionEpoch = reader.ReadInt64(),
                    Channel = (ChatChannel)reader.ReadByte(), Index = reader.ReadByte(), Total = reader.ReadByte() };
                var count = reader.ReadByte();
                if (!PageChannel(page.Channel) || page.Context <= 0 || page.Total == 0 || page.Total > 17 ||
                    page.Index >= page.Total || count > 6) throw new InvalidDataException();
                if (page.Channel == ChatChannel.Murmurs)
                {
                    var murmurs = new MurmurEntry[count]; long previousOrder = 0;
                    for (var i = 0; i < count; i++)
                    {
                        var alias = reader.ReadByte(); var order = reader.ReadInt64();
                        var length = reader.ReadUInt16();
                        if (alias < 1 || alias > 11 || order <= previousOrder || order > 100 ||
                            length == 0 || length > 4096 || stream.Length - stream.Position < length)
                            throw new InvalidDataException();
                        var text = Utf8.GetString(reader.ReadBytes(length));
                        if (!GameChat.TryNormalizeText(text, out var cleanText) || cleanText != text)
                            throw new InvalidDataException();
                        murmurs[i] = new MurmurEntry(alias, text, order); previousOrder = order;
                    }
                    if (stream.Position != stream.Length) throw new InvalidDataException();
                    page.Murmurs = Array.AsReadOnly(murmurs); return page;
                }
                var result = new ChatEntry[count]; long previous = 0;
                for (var i = 0; i < count; i++)
                {
                    var number = reader.ReadInt64(); var order = reader.ReadInt64();
                    var author = Id(reader); var nameLength = reader.ReadByte();
                    if (nameLength == 0 || nameLength > 96) throw new InvalidDataException();
                    var name = Utf8.GetString(reader.ReadBytes(nameLength)); var length = reader.ReadUInt16();
                    if (length == 0 || length > 4096 || stream.Length - stream.Position < length) throw new InvalidDataException();
                    var text = Utf8.GetString(reader.ReadBytes(length));
                    if (number <= previous || order <= 0 || order > 100 || author == Guid.Empty ||
                        !LobbyProtocol.TryNormalizeNickname(name, out var cleanName) || cleanName != name ||
                        !GameChat.TryNormalizeText(text, out var cleanText) || cleanText != text) throw new InvalidDataException();
                    result[i] = new ChatEntry(number, author, name, page.Channel, text, order); previous = number;
                }
                if (stream.Position != stream.Length) throw new InvalidDataException();
                page.Entries = Array.AsReadOnly(result); return page;
            }
        }
    }
}
