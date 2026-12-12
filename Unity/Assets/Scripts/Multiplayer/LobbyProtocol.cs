using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Werewolf.Game;

namespace Werewolf.Multiplayer
{
    public enum LobbyState { Idle, Opening, Joining, Joined, Closing, Failed }
    public enum LobbyError { None, CodeInvalid, Unreachable, VersionMismatch, CertificateMismatch, Full, AccessDenied, HostClosed }
    public sealed class HostOptions
    {
        public string Nickname;
        public int BindPort;
        public bool LoopbackOnly;
        public string AdvertisedEndpoint;
    }
    public sealed class PlayerPresence
    {
        public readonly Guid PlayerId;
        public readonly string Nickname;
        public readonly int SeatIndex;
        public PlayerPresence(Guid id, string nickname, int seatIndex) { PlayerId = id; Nickname = nickname; SeatIndex = seatIndex; }
    }
    public sealed class LobbySnapshot
    {
        public readonly long Revision;
        public readonly Guid HostPlayerId;
        public readonly IReadOnlyList<PlayerPresence> Players;
        public readonly GameComposition Composition;
        public readonly string CompositionIssue;
        public readonly bool SilenceVoiceAtNight;
        public LobbySnapshot(long revision, Guid hostPlayerId, IReadOnlyList<PlayerPresence> players)
            : this(revision, hostPlayerId, players, GameComposition.Preset(players.Count, CompositionMode.VillageAndWolves), "") { }
        public LobbySnapshot(long revision, Guid hostPlayerId, IReadOnlyList<PlayerPresence> players,
            GameComposition composition, string compositionIssue, bool silenceVoiceAtNight = false)
        { Revision = revision; HostPlayerId = hostPlayerId; Players = players;
          Composition = composition; CompositionIssue = compositionIssue;
          SilenceVoiceAtNight = silenceVoiceAtNight; }
    }
    public sealed class LobbyInvitation
    {
        public readonly string Endpoint;
        public readonly int Port;
        public readonly Guid LobbyId;
        public readonly byte[] Secret;
        public readonly byte[] Fingerprint;
        public readonly int ProtocolVersion;
        public LobbyInvitation(string endpoint, int port, Guid lobbyId, byte[] secret, byte[] fingerprint)
        { Endpoint = endpoint; Port = port; LobbyId = lobbyId; Secret = (byte[])secret.Clone(); Fingerprint = (byte[])fingerprint.Clone(); ProtocolVersion = LobbyProtocol.Version; }
        public string Encode()
        {
            if (!IsRoutableDestination(Endpoint) || Port < 1 || Port > 65535 || LobbyId == Guid.Empty ||
                Secret.Length != 32 || Fingerprint.Length != 32) throw new ArgumentException("Invalid invitation fields");
            var address = new UTF8Encoding(false, true).GetBytes(Endpoint);
            using (var buffer = new MemoryStream())
            {
                buffer.WriteByte(2); // Invitation format; independent of the network protocol.
                buffer.WriteByte((byte)ProtocolVersion);
                buffer.WriteByte((byte)(address.Length >> 8)); buffer.WriteByte((byte)address.Length);
                buffer.Write(address, 0, address.Length);
                buffer.WriteByte((byte)(Port >> 8)); buffer.WriteByte((byte)Port);
                var id = LobbyId.ToByteArray(); buffer.Write(id, 0, id.Length);
                buffer.Write(Secret, 0, 32); buffer.Write(Fingerprint, 0, 32);
                var body = buffer.ToArray();
                using (var sha = SHA256.Create())
                {
                    var hash = sha.ComputeHash(body);
                    buffer.Write(hash, 0, 8);
                }
                return "WW2" + Convert.ToBase64String(buffer.ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            }
        }
        public static bool TryParse(string text, out LobbyInvitation invitation)
        { return TryParse(text, out invitation, out _); }
        public static bool TryParse(string text, out LobbyInvitation invitation, out LobbyError error)
        {
            invitation = null;
            error = LobbyError.CodeInvalid;
            if (text == null) return false;
            text = text.Trim(' ');
            if (text.Length > 2048 || text.Length < 4) return false;
            var legacy = text.StartsWith("WW1", StringComparison.Ordinal);
            if (!legacy && !text.StartsWith("WW2", StringComparison.Ordinal)) return false;
            var encoded = text.Substring(3);
            if (encoded.Length == 0 || encoded.Any(c => !((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') ||
                (c >= '0' && c <= '9') || c == '-' || c == '_'))) return false;
            try
            {
                var b64 = encoded.Replace('-', '+').Replace('_', '/');
                var raw = Convert.FromBase64String(b64.PadRight((b64.Length + 3) / 4 * 4, '='));
                var header = legacy ? 3 : 4;
                if (raw.Length < header + 1 + 2 + 16 + 32 + 32 + 8 || raw[0] != (legacy ? 1 : 2) ||
                    Convert.ToBase64String(raw).TrimEnd('=').Replace('+', '-').Replace('/', '_') != encoded) return false;
                var protocol = legacy ? 1 : raw[1];
                var len = raw[header - 2] * 256 + raw[header - 1];
                if (len < 1 || len > 253 || raw.Length != header + len + 2 + 16 + 32 + 32 + 8) return false;
                using (var sha = SHA256.Create())
                {
                    var hash = sha.ComputeHash(raw, 0, raw.Length - 8);
                    var diff = 0;
                    for (var i = 0; i < 8; i++) diff |= hash[i] ^ raw[raw.Length - 8 + i];
                    if (diff != 0) return false;
                }
                var endpoint = new UTF8Encoding(false, true).GetString(raw, header, len);
                if (!IsRoutableDestination(endpoint)) return false;
                var offset = header + len;
                var port = raw[offset++] * 256 + raw[offset++];
                if (port == 0) return false;
                var idBytes = new byte[16]; Array.Copy(raw, offset, idBytes, 0, 16); offset += 16;
                var id = new Guid(idBytes);
                if (id == Guid.Empty) return false;
                var secret = new byte[32]; Array.Copy(raw, offset, secret, 0, 32); offset += 32;
                var pin = new byte[32]; Array.Copy(raw, offset, pin, 0, 32);
                if (protocol != LobbyProtocol.Version) { error = LobbyError.VersionMismatch; return false; }
                invitation = new LobbyInvitation(endpoint, port, id, secret, pin);
                error = LobbyError.None;
                return true;
            }
            catch (FormatException) { return false; }
            catch (DecoderFallbackException) { return false; }
            catch (ArgumentException) { return false; }
        }

        public static bool IsValidEndpoint(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length > 253 || value.Trim() != value) return false;
            if (IPAddress.TryParse(value, out _)) return true;
            if (value.Contains(":") || value.StartsWith(".") || value.EndsWith(".")) return false;
            var labels = value.Split('.');
            foreach (var label in labels)
            {
                if (label.Length < 1 || label.Length > 63 || label[0] == '-' || label[label.Length - 1] == '-') return false;
                foreach (var c in label)
                    if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-')) return false;
            }
            return true;
        }
        public static bool IsRoutableDestination(string value)
        {
            if (!IsValidEndpoint(value)) return false;
            if (!IPAddress.TryParse(value, out var ip)) return true;
            if (ip.Equals(IPAddress.Any) || ip.Equals(IPAddress.IPv6Any) ||
                ip.Equals(IPAddress.Broadcast) || ip.IsIPv6Multicast) return false;
            var bytes = ip.GetAddressBytes();
            return bytes.Length != 4 || (bytes[0] != 0 && bytes[0] < 224);
        }
    }
    public static class LobbyProtocol
    {
        public const int Version = 13;
        public const int MaxFrame = 32768;
        public static byte[] GazeIntent(int sequence, float yaw, float pitch, long epoch = 0)
        {
            using (var stream = new MemoryStream()) using (var writer = new BinaryWriter(stream))
            { writer.Write(sequence); writer.Write(yaw); writer.Write(pitch); writer.Write(epoch); return stream.ToArray(); }
        }
        public static bool TryReadGazeIntent(byte[] payload, out int sequence, out float yaw, out float pitch)
            => TryReadGazeIntent(payload, out sequence, out yaw, out pitch, out _);
        public static bool TryReadGazeIntent(byte[] payload, out int sequence, out float yaw, out float pitch,
            out long epoch)
        {
            sequence = 0; yaw = 0; pitch = 0; epoch = 0;
            if (payload == null || payload.Length != 20) return false;
            using (var reader = new BinaryReader(new MemoryStream(payload, false)))
            { sequence = reader.ReadInt32(); yaw = reader.ReadSingle(); pitch = reader.ReadSingle();
              epoch = reader.ReadInt64(); }
            return sequence > 0 && float.IsFinite(yaw) && float.IsFinite(pitch) &&
                yaw >= -180f && yaw <= 180f && pitch >= -60f && pitch <= 58f && epoch >= 0;
        }
        public static byte[] GazeView(Guid playerId, int sequence, float yaw, float pitch)
            => GazeView(playerId, sequence, yaw, pitch, 0);
        public static byte[] GazeView(Guid playerId, int sequence, float yaw, float pitch, long epoch)
        {
            var payload = new byte[36]; Array.Copy(playerId.ToByteArray(), payload, 16);
            Array.Copy(GazeIntent(sequence, yaw, pitch), 0, payload, 16, 12);
            Array.Copy(BitConverter.GetBytes(epoch), 0, payload, 28, 8); return payload;
        }
        public static bool TryReadGazeView(byte[] payload, out Guid playerId, out int sequence, out float yaw, out float pitch)
            => TryReadGazeView(payload, out playerId, out sequence, out yaw, out pitch, out _);
        public static bool TryReadGazeView(byte[] payload, out Guid playerId, out int sequence, out float yaw,
            out float pitch, out long epoch)
        {
            playerId = Guid.Empty; sequence = 0; yaw = 0; pitch = 0; epoch = 0;
            if (payload == null || payload.Length != 36) return false;
            var id = new byte[16]; Array.Copy(payload, id, 16); playerId = new Guid(id);
            var intent = new byte[20]; Array.Copy(payload, 16, intent, 0, 12);
            epoch = BitConverter.ToInt64(payload, 28);
            return playerId != Guid.Empty && epoch >= 0 && TryReadGazeIntent(intent, out sequence, out yaw, out pitch);
        }
        public static bool TryNormalizeNickname(string input, out string nickname)
        {
            nickname = null;
            if (input == null) return false;
            foreach (var c in input)
                if (char.IsControl(c) || CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.Format) return false;
            string normalized;
            try { normalized = input.Trim().Normalize(NormalizationForm.FormC); }
            catch (ArgumentException) { return false; }
            if (normalized.Length == 0 || normalized.IndexOfAny(new[] { '<', '>', '&' }) >= 0) return false;
            var elements = new StringInfo(normalized).LengthInTextElements;
            if (elements < 1 || elements > 24 || Encoding.UTF8.GetByteCount(normalized) > 96) return false;
            for (var i = 0; i < normalized.Length; i++)
            {
                var c = normalized[i];
                if (char.IsHighSurrogate(c) && i + 1 < normalized.Length && char.IsLowSurrogate(normalized[i + 1]))
                { i++; continue; }
                var category = CharUnicodeInfo.GetUnicodeCategory(c);
                if (char.IsControl(c) || category == UnicodeCategory.Format || category == UnicodeCategory.Surrogate ||
                    category == UnicodeCategory.PrivateUse || category == UnicodeCategory.OtherNotAssigned ||
                    category == UnicodeCategory.LineSeparator || category == UnicodeCategory.ParagraphSeparator) return false;
            }
            nickname = normalized;
            return true;
        }
        public static bool FixedTimeEquals(byte[] a, byte[] b)
        {
            var diff = 0;
            for (var i = 0; i < 32; i++) diff |= (a != null && i < a.Length ? a[i] : 0) ^ (b != null && i < b.Length ? b[i] : 0);
            return diff == 0 && a != null && b != null && a.Length == 32 && b.Length == 32;
        }
    }
}
