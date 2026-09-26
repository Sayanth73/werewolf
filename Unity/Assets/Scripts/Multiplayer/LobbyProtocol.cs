using System;
using System.Collections.Generic;

namespace Werewolf.Multiplayer
{
    public enum LobbyState { Idle, Opening, Joining, Joined, Closing, Failed }
    public enum LobbyError { None, CodeInvalid, Unreachable, VersionMismatch, CertificateMismatch, Full, AccessDenied, HostClosed }
    public sealed class HostOptions
    {
        public string Nickname;
        public int BindPort;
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
        public LobbySnapshot(long revision, Guid hostPlayerId, IReadOnlyList<PlayerPresence> players)
        { Revision = revision; HostPlayerId = hostPlayerId; Players = players; }
    }
    public sealed class LobbyInvitation
    {
        public readonly string Endpoint;
        public readonly int Port;
        public readonly Guid LobbyId;
        public readonly byte[] Secret;
        public readonly byte[] Fingerprint;
        public LobbyInvitation(string endpoint, int port, Guid lobbyId, byte[] secret, byte[] fingerprint)
        { Endpoint = endpoint; Port = port; LobbyId = lobbyId; Secret = (byte[])secret.Clone(); Fingerprint = (byte[])fingerprint.Clone(); }
        public string Encode() { return "WW1"; }
        public static bool TryParse(string text, out LobbyInvitation invitation)
        { invitation = null; return false; }
    }
    public static class LobbyProtocol
    {
        public const int Version = 1;
        public const int MaxFrame = 32768;
        public static bool TryNormalizeNickname(string input, out string nickname)
        { nickname = null; return false; }
        public static bool FixedTimeEquals(byte[] a, byte[] b)
        { return false; }
    }
}
