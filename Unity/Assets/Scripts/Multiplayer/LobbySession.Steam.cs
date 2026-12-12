using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Werewolf.Game;

namespace Werewolf.Multiplayer
{
    // Steam is transport only: all views, role permissions and authority remain in LobbySession.
    public sealed partial class LobbySession
    {
        private SteamOnline steam;
        public bool UsesSteam => steam != null;
        public string OnlineError { get; private set; }

        public async Task HostSteamAsync(string nickname, CancellationToken token)
        {
            await lifecycle.WaitAsync(token);
            try
            {
                if (State != LobbyState.Idle && State != LobbyState.Failed) throw new InvalidOperationException("Already active");
                CloseCore(); State = LobbyState.Opening; Error = LobbyError.None; OnlineError = null;
                if (!LobbyProtocol.TryNormalizeNickname(nickname, out var name))
                { Fail(LobbyError.CodeInvalid); return; }
                lifetime = CancellationTokenSource.CreateLinkedTokenSource(token);
                lobbyId = Guid.NewGuid(); secret = new byte[32];
                using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(secret);
                LocalPlayerId = Guid.NewGuid(); members.Add(new Member { Id = LocalPlayerId, Name = name });
                composition = GameComposition.Preset(1, CompositionMode.VillageAndWolves);
                gameClock = GameClockFactory();
                var random = GameRandomFactory(); gameRandomLifetime = random as IDisposable;
                gameRules = new GameRules(lobbyId, LocalPlayerId, gameClock, random);
                gameRules.PermissionChanging += RevokeGazeBeforeTransition;
                gameRules.PermissionChanging += RevokeChatBeforeTransition;
                gameRules.PermissionChanging += RevokeVoiceBeforeTransition;
                revision = 1; isHost = true; ++generation;
                steam = SteamOnline.Instance;
                steam.IncomingPeer += OnSteamPeer;
                steam.SessionLost += OnSteamLost;
                // Existing hello envelope, never a real TCP address or certificate. Steam authenticates transport identity.
                var wire = new LobbyInvitation("127.0.0.1", 7777, lobbyId, secret, new byte[32]).Encode();
                HostInvitation = await steam.CreateAsync(wire, lifetime.Token);
                token.ThrowIfCancellationRequested();
                CertificateBackend = "Steam P2P / SpaceWar 480";
                silenceVoiceAtNight = false; voicePublicStamp = null;
                RebuildSnapshot(); State = LobbyState.Joined; ResetVoice(true); BroadcastChatViews();
            }
            catch (OperationCanceledException) { CloseCore(); State = LobbyState.Idle; }
            catch (Exception error)
            { OnlineError = error.Message; CloseCore(); Fail(LobbyError.Unreachable); }
            finally { lifecycle.Release(); }
        }

        private void OnSteamPeer(TlsPeer peer, ulong identity)
        {
            if (!isHost || State != LobbyState.Joined || lifetime == null)
            { peer.Dispose(); return; }
            if (Interlocked.Increment(ref sockets) > 16)
            { peer.Dispose(); Interlocked.Decrement(ref sockets); return; }
            _ = AcceptSteamPeer(peer, identity, generation, lifetime.Token);
        }
        private async Task AcceptSteamPeer(TlsPeer peer, ulong identity, int current, CancellationToken token)
        {
            lock (admissionGate) pendingPeers.Add(peer);
            try
            {
                using (var deadline = CancellationTokenSource.CreateLinkedTokenSource(token))
                {
                    deadline.CancelAfter(HelloTimeoutMilliseconds);
                    var hello = await peer.ReceiveAsync(deadline.Token);
                    // Distinct synthetic rate-limit key derived from authenticated Steam ID, never payload identity.
                    var addressBytes = new byte[16]; addressBytes[0] = 0xfd;
                    Array.Copy(BitConverter.GetBytes(identity), 0, addressBytes, 8, 8);
                    var address = new IPAddress(addressBytes);
                    if (hello.Type != FrameType.Hello || !Queue(current,
                        () => Admit(peer, hello.Payload, address, current), hello.Payload.Length))
                        throw new InvalidDataException();
                }
            }
            catch
            {
                lock (admissionGate) pendingPeers.Remove(peer);
                peer.Dispose(); if (current == generation) Interlocked.Decrement(ref sockets);
            }
        }

        public async Task JoinSteamAsync(string invitation, string nickname, CancellationToken token)
        {
            await lifecycle.WaitAsync(token);
            try
            {
                if (State != LobbyState.Idle && State != LobbyState.Failed) throw new InvalidOperationException("Already active");
                CloseCore(); State = LobbyState.Joining; Error = LobbyError.None; OnlineError = null;
                if (!LobbyProtocol.TryNormalizeNickname(nickname, out var name))
                { Fail(LobbyError.CodeInvalid); return; }
                lifetime = CancellationTokenSource.CreateLinkedTokenSource(token);
                var current = ++generation;
                steam = SteamOnline.Instance;
                steam.SessionLost += OnSteamLost;
                var joined = await steam.JoinAsync(invitation, lifetime.Token);
                upstream = joined.Peer;
                if (!LobbyInvitation.TryParse(joined.WireInvitation, out var code, out _))
                    throw new InvalidDataException("Invitation de partie Steam invalide.");
                lobbyId = code.LobbyId;
                await upstream.SendAsync(FrameType.Hello, LobbyWire.Hello(code.LobbyId, code.Secret, name), lifetime.Token);
                using (var deadline = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token))
                {
                    deadline.CancelAfter(HelloTimeoutMilliseconds);
                    var response = await upstream.ReceiveAsync(deadline.Token);
                    if (response.Type == FrameType.Reject)
                    { var reason = LobbyWire.Rejection(response.Payload); CloseCore(); Fail(reason); return; }
                    if (response.Type != FrameType.Welcome || response.Payload.Length < 16) throw new InvalidDataException();
                    var id = new byte[16]; Array.Copy(response.Payload, id, 16); LocalPlayerId = new Guid(id);
                    var snapshot = new byte[response.Payload.Length - 16];
                    Array.Copy(response.Payload, 16, snapshot, 0, snapshot.Length);
                    PublicSnapshot = LobbyWire.ReadSnapshot(snapshot);
                    lifetime.Token.ThrowIfCancellationRequested();
                    State = LobbyState.Joined; _ = ReadUpstream(upstream, current, lifetime.Token);
                    _ = Heartbeat(upstream, lifetime.Token);
                }
            }
            catch (OperationCanceledException) { CloseCore(); State = LobbyState.Idle; }
            catch (Exception error)
            { OnlineError = error.Message; CloseCore(); Fail(LobbyError.Unreachable); }
            finally { lifecycle.Release(); }
        }
        private void OnSteamLost(string message)
        {
            var interrupted = LocalGameView != null && LocalGameView.Phase != GamePhase.Result;
            OnlineError = message;
            CloseCore(); Fail(LobbyError.HostClosed); WasGameInterrupted = interrupted;
        }
        private void CloseSteam()
        {
            if (steam == null) return;
            var active = steam; steam = null;
            active.IncomingPeer -= OnSteamPeer;
            active.SessionLost -= OnSteamLost;
            active.Leave();
        }
    }
}
