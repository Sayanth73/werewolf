using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Steamworks;
using UnityEngine;

namespace Werewolf.Multiplayer
{
    public sealed class SteamJoinInfo
    {
        public TlsPeer Peer { get; internal set; }
        public string WireInvitation { get; internal set; }
        public ulong LobbyId { get; internal set; }
    }

    // Infrastructure adaptation of reference-plugin/04 §§1-6,10: transport never
    // publishes role/visibility/chat data. Lobby metadata can be queried by Steam
    // clients; the bearer invitation is therefore never the sole admission check.
    public sealed class SteamOnline : MonoBehaviour
    {
        const string Project = "werewolf-unity-online-v1";
        const string ProjectKey = "wg_project";
        const string ProtocolKey = "wg_protocol";
        const string WireKey = "wg_wire_invitation";
        const int VirtualPort = 0;
        const int DeadlineSeconds = 20;
        const int MaxMessagesPerFrame = 64;
        static SteamOnline instance;
        readonly Dictionary<HSteamNetConnection, SteamStream> streams = new Dictionary<HSteamNetConnection, SteamStream>();
        readonly Dictionary<ulong, HSteamNetConnection> remoteConnections = new Dictionary<ulong, HSteamNetConnection>();
        sealed class PendingIncoming
        { internal ulong Remote; internal HSteamNetConnection Connection; internal DateTime Deadline; }
        readonly Dictionary<ulong, PendingIncoming> pendingIncoming = new Dictionary<ulong, PendingIncoming>();
        readonly object dispatchGate = new object();
        readonly Queue<Action> dispatch = new Queue<Action>();
        readonly HashSet<HSteamNetConnection> queuedCloses = new HashSet<HSteamNetConnection>();
        int mainThread;
        Callback<SteamNetConnectionStatusChangedCallback_t> connectionCallback;
        Callback<GameLobbyJoinRequested_t> inviteCallback;
        Callback<LobbyChatUpdate_t> membershipCallback;
        readonly List<IDisposable> nativeCalls = new List<IDisposable>();
        TaskCompletionSource<string> creating;
        TaskCompletionSource<SteamJoinInfo> joining;
        string pendingWire;
        ulong lobbyId, originalOwner, localId, expectedOwner, pendingJoinTarget;
        HSteamListenSocket listener = HSteamListenSocket.Invalid;
        HSteamNetConnection pendingJoinConnection = HSteamNetConnection.Invalid;
        bool ownsSteam, available;
        string status = "Steam is not initialized";

        public static SteamOnline Instance
        {
            get
            {
                if (instance != null) return instance;
                var go = new GameObject("SteamOnline");
                DontDestroyOnLoad(go);
                return go.AddComponent<SteamOnline>();
            }
        }
        public bool Available => available;
        public string Status => status;
        public string LastJoinRequested { get; private set; }
        public event Action<TlsPeer, ulong> IncomingPeer;
        public event Action<string> SessionLost;

        void Awake()
        {
            mainThread = Thread.CurrentThread.ManagedThreadId;
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);
            RetryInitialization();
        }

        public bool RetryInitialization()
        {
            if (available) return true;
            if (mainThread != Thread.CurrentThread.ManagedThreadId)
                throw new InvalidOperationException("Steam initialization requires the Unity main thread");
            connectionCallback?.Dispose(); connectionCallback = null;
            inviteCallback?.Dispose(); inviteCallback = null;
            membershipCallback?.Dispose(); membershipCallback = null;
            if (ownsSteam) { SteamAPI.Shutdown(); ownsSteam = false; }
            try
            {
                // App 480 is a development stand-in; do not call RestartAppIfNecessary.
                Environment.SetEnvironmentVariable("SteamAppId", "480");
                Environment.SetEnvironmentVariable("SteamGameId", "480");
                if (!SteamAPI.Init()) { status = "Steam indisponible : démarrez Steam et connectez-vous"; return false; }
                ownsSteam = available = true;
                SteamNetworkingUtils.InitRelayNetworkAccess();
                localId = SteamUser.GetSteamID().m_SteamID;
                connectionCallback = Callback<SteamNetConnectionStatusChangedCallback_t>.Create(OnConnectionChanged);
                inviteCallback = Callback<GameLobbyJoinRequested_t>.Create(OnJoinRequested);
                membershipCallback = Callback<LobbyChatUpdate_t>.Create(OnMembershipChanged);
                status = "Steam ready (development App 480)";
                return true;
            }
            catch (Exception error)
            {
                status = "Steam unavailable: " + error.GetType().Name + " — " + error.Message;
                available = false;
                return false;
            }
        }

        void Update()
        {
            if (!available) return;
            try
            {
                for (var i = 0; i < 32; i++)
                {
                    Action action;
                    lock (dispatchGate) { if (dispatch.Count == 0) break; action = dispatch.Dequeue(); }
                    action();
                }
                SteamAPI.RunCallbacks();
                if (!SteamUser.BLoggedOn()) { FailAndLeave("Connexion Steam perdue : reconnectez-vous à Steam"); return; }
                if (lobbyId != 0 && SteamMatchmaking.GetLobbyOwner(new CSteamID(lobbyId)).m_SteamID != originalOwner)
                { FailAndLeave("Steam lobby owner changed"); return; }
                foreach (var request in new List<PendingIncoming>(pendingIncoming.Values))
                {
                    if (IsAdmitted(request.Remote))
                    {
                        pendingIncoming.Remove(request.Remote);
                        if (SteamNetworkingSockets.AcceptConnection(request.Connection) == EResult.k_EResultOK)
                            remoteConnections[request.Remote] = request.Connection;
                        else Close(request.Connection);
                    }
                    else if (DateTime.UtcNow >= request.Deadline)
                    { pendingIncoming.Remove(request.Remote); Close(request.Connection); }
                }
                var total = 0;
                foreach (var stream in new List<SteamStream>(streams.Values))
                {
                    if (!stream.Connected) continue;
                    if (!IsAdmitted(stream.RemoteId)) { Close(stream.Connection); continue; }
                    SteamStream.PendingFrame pending;
                    for (var i = 0; i < 8 && total < MaxMessagesPerFrame && stream.TryTakePermitted(out pending); i++, total++)
                    {
                        try
                        {
                            if (pending.Token.IsCancellationRequested)
                                pending.Completion.TrySetCanceled();
                            else if (pending.Permit != null && !pending.Permit())
                                pending.Completion.TrySetResult(false);
                            else
                            {
                                var frame = pending.Factory();
                                if (frame == null || frame.Length > LobbyProtocol.MaxFrame + 4)
                                    throw new InvalidDataException("Invalid Steam frame");
                                if (frame.Length == 0) { pending.Completion.TrySetResult(false); continue; }
                                SendNative(stream, frame);
                                pending.Completion.TrySetResult(true);
                            }
                        }
                        catch (Exception error) { pending.Completion.TrySetException(error); Close(stream.Connection); break; }
                    }
                    byte[] bytes;
                    for (var i = 0; i < 8 && total < MaxMessagesPerFrame && stream.TryTakeOutgoing(out bytes); i++, total++)
                    {
                        try { SendNative(stream, bytes); }
                        catch { Close(stream.Connection); break; }
                    }
                    if (!stream.Connected) continue;
                    var pointers = new IntPtr[8];
                    var count = SteamNetworkingSockets.ReceiveMessagesOnConnection(stream.Connection, pointers, pointers.Length);
                    for (var i = 0; i < count; i++)
                    {
                        var message = Marshal.PtrToStructure<SteamNetworkingMessage_t>(pointers[i]);
                        try
                        {
                            if (message.m_cbSize <= 0 || message.m_cbSize > 256 * 1024) { Close(stream.Connection); continue; }
                            bytes = new byte[message.m_cbSize];
                            Marshal.Copy(message.m_pData, bytes, 0, bytes.Length);
                            if (!stream.Receive(bytes)) Close(stream.Connection);
                        }
                        finally { SteamNetworkingMessage_t.Release(pointers[i]); }
                    }
                }
            }
            catch (Exception error) { FailAndLeave("Steam transport failed: " + error.Message); }
        }
        static void SendNative(SteamStream stream, byte[] bytes)
        {
            var snapshot = new SteamNetConnectionRealTimeStatus_t();
            var lane = new SteamNetConnectionRealTimeLaneStatus_t();
            var status = SteamNetworkingSockets.GetConnectionRealTimeStatus(stream.Connection, ref snapshot, 0, ref lane);
            if (status != EResult.k_EResultOK || snapshot.m_cbPendingReliable + bytes.Length > 256 * 1024)
                throw new IOException("Steam reliable send buffer full");
            var pin = GCHandle.Alloc(bytes, GCHandleType.Pinned);
            try
            {
                var result = SteamNetworkingSockets.SendMessageToConnection(stream.Connection,
                    pin.AddrOfPinnedObject(), (uint)bytes.Length, Constants.k_nSteamNetworkingSend_ReliableNoNagle, out _);
                if (result != EResult.k_EResultOK) throw new IOException("Steam send failed: " + result);
            }
            finally { pin.Free(); }
        }

        public async Task<string> CreateAsync(string wireInvitation, CancellationToken cancellationToken)
        {
            RequireReady();
            if (!LobbyInvitation.TryParse(wireInvitation, out _)) throw new ArgumentException("Invalid wire invitation", nameof(wireInvitation));
            if (lobbyId != 0 || creating != null || joining != null) throw new InvalidOperationException("Steam lobby is already active");
            if (nativeCalls.Count >= 8) throw new InvalidOperationException("Steam is still resolving earlier lobby requests");
            cancellationToken.ThrowIfCancellationRequested();
            var attempt = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            creating = attempt;
            pendingWire = wireInvitation;
            var task = attempt.Task;
            CallResult<LobbyCreated_t> call = null;
            call = CallResult<LobbyCreated_t>.Create((created, failed) =>
            {
                try
                {
                    if (creating != attempt)
                    {
                        if (!failed && created.m_eResult == EResult.k_EResultOK && created.m_ulSteamIDLobby != 0 &&
                            created.m_ulSteamIDLobby != lobbyId)
                            SteamMatchmaking.LeaveLobby(new CSteamID(created.m_ulSteamIDLobby));
                        return;
                    }
                    if (failed || created.m_eResult != EResult.k_EResultOK || created.m_ulSteamIDLobby == 0)
                        throw new IOException("Steam lobby creation failed: " + created.m_eResult);
                    lobbyId = created.m_ulSteamIDLobby;
                    originalOwner = localId;
                    var id = new CSteamID(lobbyId);
                    if (!SteamMatchmaking.SetLobbyData(id, ProjectKey, Project) ||
                        !SteamMatchmaking.SetLobbyData(id, ProtocolKey, LobbyProtocol.Version.ToString(CultureInfo.InvariantCulture)) ||
                        !SteamMatchmaking.SetLobbyData(id, WireKey, wireInvitation))
                        throw new IOException("Steam lobby metadata could not be published");
                    listener = SteamNetworkingSockets.CreateListenSocketP2P(VirtualPort, 0, null);
                    if (listener == HSteamListenSocket.Invalid) throw new IOException("Steam P2P listener unavailable");
                    status = "Steam private lobby ready";
                    attempt.TrySetResult("WG480:" + lobbyId.ToString(CultureInfo.InvariantCulture));
                }
                catch (Exception error) { attempt.TrySetException(error); if (creating == attempt) Leave(); }
                finally
                {
                    if (creating == attempt) { creating = null; pendingWire = null; }
                    nativeCalls.Remove(call); call.Dispose();
                }
            });
            nativeCalls.Add(call);
            call.Set(SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypePrivate, 12));
            try { return await AwaitBounded(task, cancellationToken); }
            catch { Leave(); throw; }
        }

        public async Task<SteamJoinInfo> JoinAsync(string code, CancellationToken cancellationToken)
        {
            RequireReady();
            if (!TryParseCode(code, out var destination)) throw new ArgumentException("Invalid Steam invitation code", nameof(code));
            if (lobbyId != 0 || creating != null || joining != null) throw new InvalidOperationException("Steam lobby is already active");
            if (nativeCalls.Count >= 8) throw new InvalidOperationException("Steam is still resolving earlier lobby requests");
            cancellationToken.ThrowIfCancellationRequested();
            var attempt = new TaskCompletionSource<SteamJoinInfo>(TaskCreationOptions.RunContinuationsAsynchronously);
            joining = attempt;
            pendingJoinTarget = destination;
            var task = attempt.Task;
            CallResult<LobbyEnter_t> call = null;
            call = CallResult<LobbyEnter_t>.Create((entered, failed) =>
            {
                try
                {
                    if (joining != attempt)
                    {
                        if (!failed && entered.m_EChatRoomEnterResponse == (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess &&
                            entered.m_ulSteamIDLobby != 0 && entered.m_ulSteamIDLobby != lobbyId &&
                            entered.m_ulSteamIDLobby != pendingJoinTarget)
                            SteamMatchmaking.LeaveLobby(new CSteamID(entered.m_ulSteamIDLobby));
                        return;
                    }
                    if (failed || entered.m_EChatRoomEnterResponse != (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess ||
                        entered.m_ulSteamIDLobby != destination)
                        throw new IOException("Steam invitation required or lobby unavailable: " + entered.m_EChatRoomEnterResponse);
                    lobbyId = destination;
                    var id = new CSteamID(lobbyId);
                    if (SteamMatchmaking.GetLobbyData(id, ProjectKey) != Project ||
                        SteamMatchmaking.GetLobbyData(id, ProtocolKey) != LobbyProtocol.Version.ToString(CultureInfo.InvariantCulture))
                        throw new IOException("Incompatible Steam lobby project or protocol");
                    var wire = SteamMatchmaking.GetLobbyData(id, WireKey);
                    if (!LobbyInvitation.TryParse(wire, out _)) throw new IOException("Host wire invitation is unavailable");
                    originalOwner = expectedOwner = SteamMatchmaking.GetLobbyOwner(id).m_SteamID;
                    if (expectedOwner == 0 || expectedOwner == localId || !IsAdmitted(expectedOwner))
                        throw new IOException("Steam lobby owner cannot be authenticated");
                    var identity = new SteamNetworkingIdentity(); identity.SetSteamID64(expectedOwner);
                    pendingJoinConnection = SteamNetworkingSockets.ConnectP2P(ref identity, VirtualPort, 0, null);
                    if (pendingJoinConnection == HSteamNetConnection.Invalid) throw new IOException("Steam P2P connection unavailable");
                    pendingWire = wire;
                    status = "Connecting to Steam lobby owner";
                }
                catch (Exception error) { attempt.TrySetException(error); if (joining == attempt) Leave(); }
                finally { nativeCalls.Remove(call); call.Dispose(); }
            });
            nativeCalls.Add(call);
            call.Set(SteamMatchmaking.JoinLobby(new CSteamID(destination)));
            try { return await AwaitBounded(task, cancellationToken); }
            catch { Leave(); throw; }
            finally { if (joining != null && joining.Task == task) joining = null; }
        }

        static async Task<T> AwaitBounded<T>(Task<T> task, CancellationToken cancellation)
        {
            using (var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellation))
            {
                var timeout = Task.Delay(TimeSpan.FromSeconds(DeadlineSeconds), deadline.Token);
                var done = await Task.WhenAny(task, timeout).ConfigureAwait(false);
                if (done != task) throw cancellation.IsCancellationRequested
                    ? new OperationCanceledException(cancellation) : new TimeoutException("Steam operation timed out after 20 seconds");
                deadline.Cancel(); return await task.ConfigureAwait(false);
            }
        }

        void OnConnectionChanged(SteamNetConnectionStatusChangedCallback_t change)
        {
            var connection = change.m_hConn;
            var remote = change.m_info.m_identityRemote.GetSteamID64();
            var state = change.m_info.m_eState;
            if (state == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connecting &&
                listener != HSteamListenSocket.Invalid && change.m_info.m_hListenSocket == listener)
            {
                if (remote == 0 || remote == localId || remoteConnections.ContainsKey(remote) ||
                    pendingIncoming.ContainsKey(remote) || pendingIncoming.Count + remoteConnections.Count >= 16)
                    SteamNetworkingSockets.CloseConnection(connection, 0, "not admitted", false);
                else pendingIncoming[remote] = new PendingIncoming { Remote = remote, Connection = connection,
                    Deadline = DateTime.UtcNow.AddSeconds(5) };
                return;
            }
            if (state == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connected)
            {
                if (remote == 0 || remote == localId || !IsAdmitted(remote) ||
                    (remoteConnections.TryGetValue(remote, out var existing) && existing != connection) ||
                    (listener == HSteamListenSocket.Invalid && (connection != pendingJoinConnection || remote != expectedOwner)))
                { Close(connection); return; }
                if (!streams.ContainsKey(connection))
                {
                    var stream = new SteamStream(connection, remote);
                    streams.Add(connection, stream);
                    remoteConnections[remote] = connection;
                    var peer = new TlsPeer(stream, () => stream.Connected, () => Close(stream.Connection));
                    if (connection == pendingJoinConnection && joining != null)
                    {
                        pendingJoinConnection = HSteamNetConnection.Invalid;
                        status = "Connected to Steam lobby owner";
                        joining.TrySetResult(new SteamJoinInfo { Peer = peer, WireInvitation = pendingWire, LobbyId = lobbyId });
                        joining = null; pendingWire = null;
                    }
                    else IncomingPeer?.Invoke(peer, remote);
                }
                return;
            }
            if (state == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ClosedByPeer ||
                state == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ProblemDetectedLocally)
            {
                Close(connection);
                if (connection == pendingJoinConnection && joining != null)
                { joining.TrySetException(new IOException("Steam P2P connection failed: " + change.m_info.m_eEndReason)); Leave(); }
                else if (remote == originalOwner && listener == HSteamListenSocket.Invalid) FailAndLeave("Steam host disconnected");
            }
        }

        void OnMembershipChanged(LobbyChatUpdate_t update)
        {
            if (update.m_ulSteamIDLobby != lobbyId) return;
            foreach (var stream in new List<SteamStream>(streams.Values))
                if (!IsAdmitted(stream.RemoteId)) Close(stream.Connection);
        }
        void OnJoinRequested(GameLobbyJoinRequested_t request)
        { LastJoinRequested = "WG480:" + request.m_steamIDLobby.m_SteamID.ToString(CultureInfo.InvariantCulture); }
        public string ConsumeJoinRequest()
        { var result = LastJoinRequested; LastJoinRequested = null; return result; }
        bool IsAdmitted(ulong steamId)
        {
            if (lobbyId == 0 || steamId == 0) return false;
            var id = new CSteamID(lobbyId);
            var count = SteamMatchmaking.GetNumLobbyMembers(id);
            for (var i = 0; i < count; i++)
                if (SteamMatchmaking.GetLobbyMemberByIndex(id, i).m_SteamID == steamId) return true;
            return false;
        }
        public void ShowInviteOverlay()
        {
            RequireReady();
            if (lobbyId == 0 || originalOwner != localId) throw new InvalidOperationException("Host a Steam lobby first");
            SteamFriends.ActivateGameOverlayInviteDialog(new CSteamID(lobbyId));
        }
        public bool InviteUser(ulong steamId)
        {
            RequireReady();
            return lobbyId != 0 && originalOwner == localId && steamId != 0 && steamId != localId &&
                SteamMatchmaking.InviteUserToLobby(new CSteamID(lobbyId), new CSteamID(steamId));
        }
        public bool InviteFriend(ulong steamId) => InviteUser(steamId);
        public (ulong Id, string Name)[] GetFriends()
        {
            RequireReady();
            var count = Math.Min(64, Math.Max(0, SteamFriends.GetFriendCount(EFriendFlags.k_EFriendFlagImmediate)));
            var friends = new (ulong Id, string Name)[count];
            for (var i = 0; i < count; i++)
            {
                var id = SteamFriends.GetFriendByIndex(i, EFriendFlags.k_EFriendFlagImmediate);
                friends[i] = (id.m_SteamID, SteamFriends.GetFriendPersonaName(id));
            }
            return friends;
        }
        public void Leave()
        {
            if (available)
            {
                foreach (var request in new List<PendingIncoming>(pendingIncoming.Values)) Close(request.Connection);
                foreach (var connection in new List<HSteamNetConnection>(remoteConnections.Values)) Close(connection);
                foreach (var connection in new List<HSteamNetConnection>(streams.Keys)) Close(connection);
                if (pendingJoinConnection != HSteamNetConnection.Invalid) Close(pendingJoinConnection);
                if (listener != HSteamListenSocket.Invalid) SteamNetworkingSockets.CloseListenSocket(listener);
                if (lobbyId != 0) SteamMatchmaking.LeaveLobby(new CSteamID(lobbyId));
            }
            listener = HSteamListenSocket.Invalid; pendingJoinConnection = HSteamNetConnection.Invalid;
            lobbyId = originalOwner = expectedOwner = pendingJoinTarget = 0;
            pendingIncoming.Clear(); remoteConnections.Clear(); streams.Clear();
            pendingWire = null;
            creating?.TrySetException(new IOException("Steam lobby closed")); creating = null;
            joining?.TrySetException(new IOException("Steam lobby closed")); joining = null;
            status = available ? "Steam ready (development App 480)" : status;
        }
        void Close(HSteamNetConnection connection)
        {
            if (connection == HSteamNetConnection.Invalid) return;
            if (Thread.CurrentThread.ManagedThreadId != mainThread)
            {
                lock (dispatchGate)
                {
                    if (queuedCloses.Add(connection)) dispatch.Enqueue(() =>
                    { lock (dispatchGate) queuedCloses.Remove(connection); Close(connection); });
                }
                return;
            }
            if (streams.TryGetValue(connection, out var stream))
            { streams.Remove(connection); stream.CloseFromOwner(); remoteConnections.Remove(stream.RemoteId); }
            else
            {
                foreach (var pair in new List<KeyValuePair<ulong, PendingIncoming>>(pendingIncoming))
                    if (pair.Value.Connection == connection) pendingIncoming.Remove(pair.Key);
                foreach (var pair in new List<KeyValuePair<ulong, HSteamNetConnection>>(remoteConnections))
                    if (pair.Value == connection) remoteConnections.Remove(pair.Key);
            }
            if (available) SteamNetworkingSockets.CloseConnection(connection, 0, "closed", false);
        }
        void FailAndLeave(string reason)
        {
            var hadSession = lobbyId != 0 || creating != null || joining != null;
            Leave(); status = reason;
            if (hadSession) SessionLost?.Invoke(reason);
        }
        void RequireReady()
        {
            if (!available && !RetryInitialization()) throw new InvalidOperationException(status);
            if (!SteamUser.BLoggedOn()) throw new InvalidOperationException("Steam n'est pas connecté");
        }
        public static bool TryParseCode(string code, out ulong id)
        {
            id = 0;
            return code != null && code.StartsWith("WG480:", StringComparison.Ordinal) &&
                ulong.TryParse(code.Substring(6), NumberStyles.None, CultureInfo.InvariantCulture, out id) && id != 0;
        }
        void OnDestroy()
        {
            if (instance != this) return;
            Leave(); connectionCallback?.Dispose(); inviteCallback?.Dispose(); membershipCallback?.Dispose();
            foreach (var call in nativeCalls) call.Dispose(); nativeCalls.Clear();
            if (ownsSteam) SteamAPI.Shutdown();
            instance = null; available = false;
        }
    }
}
