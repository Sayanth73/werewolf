using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Werewolf.Game;

namespace Werewolf.Multiplayer
{
    public sealed partial class LobbySession : IDisposable
    {
        private sealed class Member
        {
            public Guid Id; public string Name; public TlsPeer Peer;
            public double Credits = 40; public DateTime LastCommand = DateTime.UtcNow;
            public int LastGazeSequence;
            public int LastGestureSequence;
            public long LastGestureEpoch = -1;
            public long LastGestureTicks;
            public int Departed;
            public double VoiceCredits = 6; public long VoiceTick = Stopwatch.GetTimestamp();
            public uint LastVoiceSequence;
        }
        public readonly struct GazeSample
        {
            public readonly Guid PlayerId;
            public readonly int Sequence;
            public readonly float Yaw, Pitch;
            public GazeSample(Guid id, int sequence, float yaw, float pitch)
            { PlayerId = id; Sequence = sequence; Yaw = yaw; Pitch = pitch; }
        }
        private readonly List<Member> members = new List<Member>();
        private GameComposition composition;
        private readonly ConcurrentQueue<(Action action, int bytes)> events = new ConcurrentQueue<(Action, int)>();
        private readonly SemaphoreSlim lifecycle = new SemaphoreSlim(1, 1);
        private readonly SemaphoreSlim handshakes = new SemaphoreSlim(4, 4);
        private readonly object eventGate = new object();
        private readonly object voiceGate = new object();
        private readonly List<(Guid author, long epoch, uint sequence, byte[] block, long admitted)> voiceIncoming =
            new List<(Guid, long, uint, byte[], long)>();
        private readonly List<(Guid author, long epoch, uint sequence, byte[] block, long admitted)> voiceIntents =
            new List<(Guid, long, uint, byte[], long)>();
        private bool preferVoiceIntent = true;
        private readonly Dictionary<Guid, uint> receivedVoiceSequences = new Dictionary<Guid, uint>();
        private long voiceEpoch;
        private uint localVoiceSequence;
        private bool localVoiceCanSend;
        private long localVoiceSendGeneration;
        private readonly HashSet<Guid> localVoiceAudible = new HashSet<Guid>();
        private readonly HashSet<Guid> voiceSendAllowed = new HashSet<Guid>();
        private readonly Dictionary<Guid, HashSet<Guid>> voiceRoutes = new Dictionary<Guid, HashSet<Guid>>();
        private string voicePublicStamp;
        private bool silenceVoiceAtNight;
        public event Action<Guid, long, uint, byte[]> VoiceReceived;
        public event Action<long, bool> VoiceAccessChanged;
        public long VoiceEpoch => Volatile.Read(ref voiceEpoch);
        public bool LocalVoiceCanSend { get { lock (voiceGate) return State == LobbyState.Joined && localVoiceCanSend; } }
        public int QueuedVoiceCount { get { lock (voiceGate) return voiceIncoming.Count; } }
        private static bool VoiceFresh(long admitted) => admitted > 0 &&
            Stopwatch.GetTimestamp() - admitted <= Stopwatch.Frequency / 5;
        private static (Guid author, long epoch, uint sequence, byte[] block, long admitted)
            TakeRotating(List<(Guid author, long epoch, uint sequence, byte[] block, long admitted)> queue)
        {
            var selected = queue[0]; queue.RemoveAt(0);
            // Move this author's remaining blocks behind the other authors, preserving its order.
            for (int remaining = queue.Count, index = 0; remaining > 0; remaining--)
            {
                if (queue[index].author != selected.author) { index++; continue; }
                var later = queue[index]; queue.RemoveAt(index); queue.Add(later);
            }
            return selected;
        }
        private readonly object admissionGate = new object();
        private readonly object gazeGate = new object();
        private readonly Dictionary<IPAddress, Queue<DateTime>> authFailures = new Dictionary<IPAddress, Queue<DateTime>>();
        private readonly HashSet<TlsPeer> pendingPeers = new HashSet<TlsPeer>();
        private readonly ConcurrentQueue<Action> criticalEvents = new ConcurrentQueue<Action>();
        private readonly Dictionary<Guid, int> receivedGazeSequences = new Dictionary<Guid, int>();
        private readonly Dictionary<Guid, long> sentGameSequences = new Dictionary<Guid, long>();
        private readonly ConcurrentDictionary<Guid, long> latestGameSequences = new ConcurrentDictionary<Guid, long>();
        private readonly ConcurrentDictionary<Guid, long> gazeSendPermissions = new ConcurrentDictionary<Guid, long>();
        private readonly ConcurrentDictionary<Guid, long> gazeReceivePermissions = new ConcurrentDictionary<Guid, long>();
        private readonly Dictionary<ChatChannel, List<ChatEntry>> chatPages = new Dictionary<ChatChannel, List<ChatEntry>>();
        private readonly Dictionary<ChatChannel, int> chatNextPage = new Dictionary<ChatChannel, int>();
        private readonly List<MurmurEntry> murmurPages = new List<MurmurEntry>();
        private int murmurNextPage;
        private readonly ConcurrentDictionary<Guid, ChatChannel> chatReadPermissions = new ConcurrentDictionary<Guid, ChatChannel>();
        private readonly ConcurrentDictionary<Guid, long> chatRecipientVersions = new ConcurrentDictionary<Guid, long>();
        private readonly ConcurrentDictionary<Guid, string> chatAccessSnapshots = new ConcurrentDictionary<Guid, string>();
        private readonly Dictionary<Guid, string> chatProjectionStamps = new Dictionary<Guid, string>();
        private readonly ConcurrentDictionary<ChatChannel, long> chatChannelVersions = new ConcurrentDictionary<ChatChannel, long>();
        private sealed class ChatSendSlot
        {
            public readonly object Gate = new object();
            public byte[][] Pending;
            public Func<bool> PendingPermit;
            public long Version;
            public bool Running;
        }
        private readonly Dictionary<(Guid, ChatChannel), ChatSendSlot> chatSlots =
            new Dictionary<(Guid, ChatChannel), ChatSendSlot>();
        private GameChat chat = new GameChat();
        private long chatContext = 1, receivedChatContext, chatSendVersion, localChatSequence;
        private Guid localChatGameId;
        private long localChatEpoch, localChatTurn;
        private CancellationTokenSource lifetime;
        private TcpListener listener;
        private SessionCertificate certificate;
        private TlsPeer upstream;
        private Guid lobbyId;
        private byte[] secret;
        private long revision;
        private int generation, sockets, queuedCount, queuedBytes;
        private long gameLifecycle;
        private readonly HashSet<Guid> retiredGameIds = new HashSet<Guid>();
        private readonly Dictionary<Guid, (long lifecycle, Guid gameId)> pendingGameResults =
            new Dictionary<Guid, (long, Guid)>();
        private readonly Queue<Guid> pendingGameResultOrder = new Queue<Guid>();
        private bool isHost;
        private int localGazeSequence;
        private long localCommandSequence;
        private GameCommand lastStartCommand;
        private int gazeEpoch;
        private GameRules gameRules;
        private IGameClock gameClock;
        private IDisposable gameRandomLifetime;
        public Func<IGameClock> GameClockFactory { get; set; } = () => new MonotonicGameClock();
        public Func<IGameRandom> GameRandomFactory { get; set; } = () => new CryptoGameRandom();
        private DateTime lastGazeSent = DateTime.MinValue;
        private byte[] pendingGaze;
        private int pendingGazeEpoch;
        private long pendingGazeLifecycle;
        private bool gazeWriterActive;
        public event Action<GazeSample> GazeReceived;
        public LobbyState State { get; private set; } = LobbyState.Idle;
        public LobbyError Error { get; private set; } = LobbyError.None;
        public bool WasGameInterrupted { get; private set; }
        public Guid LocalPlayerId { get; private set; }
        public Guid SessionId => lobbyId;
        public GameView LocalGameView { get; private set; }
        public event Action<GameView> GameViewChanged;
        public CommandResult LastGameResult { get; private set; }
        public event Action<CommandResult> GameResultChanged;
        public IReadOnlyList<ChatEntry> LocalChatEntries { get; private set; } = Array.AsReadOnly(Array.Empty<ChatEntry>());
        public IReadOnlyList<MurmurEntry> LocalMurmurs { get; private set; } = Array.AsReadOnly(Array.Empty<MurmurEntry>());
        public ChatPermissions LocalChatPermissions { get; private set; } =
            new ChatPermissions(ChatChannel.None, ChatChannel.None);
        public event Action ChatChanged;
        public bool TrySendChat(ChatChannel channel, string text, out Guid commandId)
        {
            commandId = Guid.Empty;
            if (State != LobbyState.Joined || !LocalChatPermissions.CanWrite(channel) ||
                !GameChat.TryNormalizeText(text, out var clean)) return false;
            var view = LocalGameView;
            var command = new ChatCommand(lobbyId, view?.GameId ?? Guid.Empty, view?.TurnId ?? 0,
                Guid.NewGuid(), ++localChatSequence, channel, clean);
            commandId = command.CommandId;
            if (isHost)
            {
                AcceptChat(LocalPlayerId, command);
                return true;
            }
            if (upstream == null || lifetime == null) return false;
            try { _ = upstream.SendAsync(FrameType.ChatCommand, GameChatWire.WriteCommand(command), lifetime.Token); return true; }
            catch { return false; }
        }
        // The caller supplies only encoded audio. Membership and routing stay authoritative.
        public bool TrySendVoice(byte[] ima)
        {
            if (ima == null || ima.Length != VoiceWire.BlockBytes || ima[2] > 88 || ima[3] != 0) return false;
            long currentEpoch, sendGeneration; uint sequence;
            lock (voiceGate)
            {
                if (State != LobbyState.Joined || !localVoiceCanSend || voiceEpoch <= 0) return false;
                currentEpoch = voiceEpoch; sendGeneration = localVoiceSendGeneration;
                sequence = ++localVoiceSequence;
                if (sequence == 0) return false;
            }
            if (isHost)
            {
                RouteVoice(LocalPlayerId, currentEpoch, sequence, ima, Stopwatch.GetTimestamp());
                return true;
            }
            return upstream != null && upstream.TryQueueVoice(FrameType.VoiceIntent,
                VoiceWire.WriteIntent(currentEpoch, sequence, ima),
                () => sendGeneration == Interlocked.Read(ref localVoiceSendGeneration) &&
                    VoiceCanSend(LocalPlayerId, currentEpoch), LocalPlayerId, currentEpoch);
        }
        public void PurgeLocalVoiceSend()
        {
            Interlocked.Increment(ref localVoiceSendGeneration);
            var author = LocalPlayerId;
            if (author == Guid.Empty) return;
            upstream?.PurgeVoice(author);
            foreach (var member in members) member.Peer?.PurgeVoice(author);
            lock (voiceGate) voiceIntents.RemoveAll(item => item.author == author);
        }
        private bool VoiceCanSend(Guid author, long epoch)
        { lock (voiceGate) return State == LobbyState.Joined && voiceEpoch == epoch &&
            (isHost ? voiceSendAllowed.Contains(author) : author == LocalPlayerId && localVoiceCanSend); }
        private bool VoiceCanDeliver(Guid author, Guid recipient, long epoch)
        { lock (voiceGate) return State == LobbyState.Joined && voiceEpoch == epoch &&
            voiceRoutes.TryGetValue(author, out var recipients) && recipients.Contains(recipient); }
        private void ResetVoice(bool enableLobby)
            => PublishVoiceAccess(enableLobby, false);
        private void PublishVoiceAccess(bool enableLobby, bool enableGame)
        {
            var epoch = isHost ? Interlocked.Increment(ref voiceEpoch) : VoiceEpoch;
            var state = enableGame ? gameRules?.State : null;
            var identities = members.Select(m => m.Id).ToArray();
            lock (voiceGate)
            {
                localVoiceSequence = 0; localVoiceCanSend = false;
                voiceIncoming.Clear(); voiceIntents.Clear(); receivedVoiceSequences.Clear(); preferVoiceIntent = true;
                localVoiceAudible.Clear(); voiceSendAllowed.Clear(); voiceRoutes.Clear();
                if (isHost && (enableLobby || state != null))
                    foreach (var author in identities)
                    {
                        var allowed = enableLobby || VoicePermissions.For(state, author, true, silenceVoiceAtNight).CanSend;
                        if (!allowed) continue;
                        voiceSendAllowed.Add(author);
                        voiceRoutes[author] = new HashSet<Guid>(identities.Where(recipient =>
                            enableLobby ? recipient != author :
                            VoicePermissions.CanDeliver(state, author, recipient, silenceVoiceAtNight)));
                    }
                localVoiceCanSend = isHost && voiceSendAllowed.Contains(LocalPlayerId);
                if (isHost)
                    foreach (var author in identities)
                        if (VoiceCanDeliverLocal(author)) localVoiceAudible.Add(author);
                foreach (var member in members)
                { member.LastVoiceSequence = 0; member.VoiceCredits = 6; }
            }
            upstream?.PurgeVoice();
            foreach (var member in members)
                member.Peer?.PurgeVoice();
            if (isHost && State == LobbyState.Joined)
            {
                foreach (var member in members.Where(m => m.Peer != null))
                {
                    Guid[] audible;
                    bool canSend;
                    lock (voiceGate)
                    {
                        canSend = voiceSendAllowed.Contains(member.Id);
                        audible = voiceRoutes.Where(route => route.Value.Contains(member.Id))
                            .Select(route => route.Key).ToArray();
                    }
                    _ = SendSafe(member, FrameType.VoiceAccess, VoiceWire.WriteAccess(epoch, canSend, audible),
                        () => State == LobbyState.Joined && VoiceEpoch >= epoch);
                }
            }
            VoiceAccessChanged?.Invoke(epoch, localVoiceCanSend);
        }
        private bool VoiceCanDeliverLocal(Guid author) =>
            voiceRoutes.TryGetValue(author, out var recipients) && recipients.Contains(LocalPlayerId);
        private void RevokeVoiceBeforeTransition(long _)
        { voicePublicStamp = null; ResetVoice(false); }
        private void PublishGameVoiceIfChanged()
        {
            var state = gameRules?.State;
            if (state == null) return;
            var stamp = state.GameId + ":" + state.Phase + ":" + VoicePermissions.IsNight(state) + ":" +
                silenceVoiceAtNight + ":" + string.Join(",", state.Participants
                    .OrderBy(p => p.SeatIndex).Select(p => p.Id + "/" + p.Alive + "/" + p.Connected));
            if (stamp == voicePublicStamp) return;
            voicePublicStamp = stamp;
            PublishVoiceAccess(false, true);
        }
        private bool AdmitVoice(Guid author, long epoch, uint sequence, byte[] block, long admitted)
        {
            lock (voiceGate)
            {
                if (State != LobbyState.Joined || epoch != voiceEpoch ||
                    !localVoiceAudible.Contains(author) || author == Guid.Empty ||
                    author == LocalPlayerId || !VoiceFresh(admitted))
                    return false;
                if (voiceIncoming.Count(v => v.author == author) >= 4)
                    voiceIncoming.RemoveAt(voiceIncoming.FindIndex(v => v.author == author));
                if (voiceIncoming.Count >= 48) voiceIncoming.RemoveAt(0);
                voiceIncoming.Add((author, epoch, sequence, block, admitted)); return true;
            }
        }
        private void RouteVoice(Guid author, long epoch, uint sequence, byte[] block, long admitted)
        {
            if (!isHost || !VoiceCanSend(author, epoch) ||
                !VoiceFresh(admitted) ||
                !members.Any(m => m.Id == author && (m.Peer == null || Volatile.Read(ref m.Departed) == 0))) return;
            if (author != LocalPlayerId) AdmitVoice(author, epoch, sequence, block, admitted);
            var frame = VoiceWire.WriteFrame(author, epoch, sequence, block);
            var localGeneration = Interlocked.Read(ref localVoiceSendGeneration);
            foreach (var recipient in members.Where(m => m.Peer != null && m.Id != author &&
                VoiceCanDeliver(author, m.Id, epoch)))
                recipient.Peer.TryQueueVoice(FrameType.VoiceFrame, frame,
                    () => VoiceCanDeliver(author, recipient.Id, epoch) &&
                        (author != LocalPlayerId || localGeneration == Interlocked.Read(ref localVoiceSendGeneration)) &&
                        Volatile.Read(ref recipient.Departed) == 0, author, epoch);
        }
        public ChatAck LastChatAck { get; private set; }
        public event Action<ChatAck> ChatAcknowledged;
        private static double ChatNow => (double)System.Diagnostics.Stopwatch.GetTimestamp() /
            System.Diagnostics.Stopwatch.Frequency;
        private void AcceptChat(Guid actor, ChatCommand command)
        {
            if (!isHost || State != LobbyState.Joined) return;
            var member = members.FirstOrDefault(m => m.Id == actor);
            if (member == null || member.Peer != null && Volatile.Read(ref member.Departed) != 0) return;
            var result = chat.TrySend(actor, member.Name, lobbyId, gameRules?.State, true, command,
                gameRules?.State == null ? ChatNow : gameClock.NowSeconds);
            if (member.Peer != null) _ = SendSafe(member, FrameType.ChatAck, GameChatWire.WriteAck(result));
            else { LastChatAck = result; ChatAcknowledged?.Invoke(result); }
            if (result.Status == ChatStatus.Accepted)
            {
                BroadcastChatChannel(command.Channel);
                if (command.Channel == ChatChannel.Wolves) BroadcastChatChannel(ChatChannel.Murmurs);
            }
        }
        private void ResetChat()
        {
            Interlocked.Increment(ref chatContext);
            Interlocked.Increment(ref chatSendVersion);
            chat.Reset(); chatPages.Clear(); chatNextPage.Clear(); murmurPages.Clear(); murmurNextPage = 0;
            chatReadPermissions.Clear(); chatRecipientVersions.Clear(); chatAccessSnapshots.Clear();
            chatProjectionStamps.Clear(); chatChannelVersions.Clear();
            foreach (var slot in chatSlots.Values)
                lock (slot.Gate) { slot.Version++; slot.Pending = null; slot.PendingPermit = null; }
            chatSlots.Clear();
            LastChatAck = null; localChatSequence = 0;
            localChatGameId = Guid.Empty; localChatEpoch = 0; localChatTurn = 0;
            LocalChatEntries = Array.AsReadOnly(Array.Empty<ChatEntry>());
            LocalMurmurs = Array.AsReadOnly(Array.Empty<MurmurEntry>());
            LocalChatPermissions = new ChatPermissions(ChatChannel.None, ChatChannel.None);
            ChatChanged?.Invoke();
        }
        private void RevokeChatBeforeTransition(long nextEpoch)
        {
            Interlocked.Increment(ref chatSendVersion); chatReadPermissions.Clear();
            chatAccessSnapshots.Clear(); chat.RevokeMurmurs();
            foreach (var slot in chatSlots.Values)
                lock (slot.Gate) { slot.Version++; slot.Pending = null; slot.PendingPermit = null; }
            murmurPages.Clear(); murmurNextPage = 0;
            LocalMurmurs = Array.AsReadOnly(Array.Empty<MurmurEntry>());
        }
        private void ApplyLocalChat(ChatPermissions permission)
        {
            var entries = chat.GetView(permission);
            LocalChatPermissions = permission; LocalChatEntries = entries;
            LocalMurmurs = chat.GetMurmurs(gameRules?.State, LocalPlayerId, true);
            ChatChanged?.Invoke();
        }
        private void BroadcastChatViews()
        {
            if (!isHost || State != LobbyState.Joined) return;
            var state = gameRules?.State;
            var own = ChatPermissions.For(state, LocalPlayerId, true);
            if (own.Read != LocalChatPermissions.Read || own.Write != LocalChatPermissions.Write ||
                state?.GameId != localChatGameId || state?.PermissionEpoch != localChatEpoch ||
                state?.TurnId != localChatTurn)
            {
                ApplyLocalChat(own); localChatGameId = state?.GameId ?? Guid.Empty;
                localChatEpoch = state?.PermissionEpoch ?? 0; localChatTurn = state?.TurnId ?? 0;
            }
            var pending = new List<(Member member, ChatPermissions permission, string stamp)>();
            foreach (var member in members.Where(m => m.Peer != null))
            {
                var permission = ChatPermissions.For(state, member.Id, Volatile.Read(ref member.Departed) == 0);
                var stamp = (state?.GameId ?? Guid.Empty).ToString("N") + ":" +
                    (state?.TurnId ?? 0) + ":" + (state?.PermissionEpoch ?? 0) + ":" +
                    Volatile.Read(ref chatContext) + ":" + (byte)permission.Read + ":" + (byte)permission.Write;
                if (chatProjectionStamps.TryGetValue(member.Id, out var old) && old == stamp) continue;
                pending.Add((member, permission, stamp));
            }
            if (pending.Count == 0) return;
            var version = Volatile.Read(ref chatSendVersion);
            foreach (var item in pending)
            {
                var member = item.member; var permission = item.permission;
                var recipientVersion = chatRecipientVersions.AddOrUpdate(member.Id, 1, (_, old) => old + 1);
                chatProjectionStamps[member.Id] = item.stamp;
                chatReadPermissions[member.Id] = permission.Read;
                chatAccessSnapshots[member.Id] = item.stamp;
                var access = new ChatAccess { SessionId = lobbyId, GameId = state?.GameId ?? Guid.Empty,
                    Context = Volatile.Read(ref chatContext), TurnId = state?.TurnId ?? 0,
                    PermissionEpoch = state?.PermissionEpoch ?? 0, Permissions = permission };
                var expectedLife = Volatile.Read(ref gameLifecycle);
                Func<bool> permit = () => State == LobbyState.Joined && Volatile.Read(ref member.Departed) == 0 &&
                    expectedLife == Volatile.Read(ref gameLifecycle) &&
                    version == Volatile.Read(ref chatSendVersion) &&
                    chatRecipientVersions.TryGetValue(member.Id, out var currentVersion) &&
                    currentVersion == recipientVersion &&
                    chatAccessSnapshots.TryGetValue(member.Id, out var currentStamp) && currentStamp == item.stamp;
                _ = SendSafe(member, FrameType.ChatAccess, GameChatWire.WriteAccess(access), permit);
                var visible = chat.GetView(permission);
                foreach (var channel in new[] { ChatChannel.Common, ChatChannel.Dead, ChatChannel.Wolves, ChatChannel.Murmurs })
                {
                    if (!permission.CanRead(channel)) continue;
                    if (channel == ChatChannel.Murmurs)
                        SendMurmurPages(member, access, chat.GetMurmurs(state, member.Id, true), permit);
                    else SendChatPages(member, access, channel, visible.Where(e => e.Channel == channel).ToArray(), permit);
                }
            }
        }
        private void BroadcastChatChannel(ChatChannel channel)
        {
            if (!isHost || State != LobbyState.Joined) return;
            ApplyLocalChat(ChatPermissions.For(gameRules?.State, LocalPlayerId, true));
            var token = chatChannelVersions.AddOrUpdate(channel, 1, (_, old) => old + 1);
            var state = gameRules?.State;
            foreach (var member in members.Where(m => m.Peer != null &&
                chatReadPermissions.TryGetValue(m.Id, out var mask) && (mask & channel) == channel))
            {
                var access = new ChatAccess { SessionId = lobbyId, GameId = state?.GameId ?? Guid.Empty,
                    Context = Volatile.Read(ref chatContext), TurnId = state?.TurnId ?? 0,
                    PermissionEpoch = state?.PermissionEpoch ?? 0,
                    Permissions = ChatPermissions.For(state, member.Id, true) };
                var version = Volatile.Read(ref chatSendVersion);
                var life = Volatile.Read(ref gameLifecycle);
                var visible = chat.GetView(access.Permissions);
                var expectedStamp = (state?.GameId ?? Guid.Empty).ToString("N") + ":" +
                    (state?.TurnId ?? 0) + ":" + (state?.PermissionEpoch ?? 0) + ":" +
                    Volatile.Read(ref chatContext) + ":" + (byte)access.Permissions.Read + ":" +
                    (byte)access.Permissions.Write;
                chatRecipientVersions.TryGetValue(member.Id, out var recipientVersion);
                Func<bool> permit = () => State == LobbyState.Joined && Volatile.Read(ref member.Departed) == 0 &&
                        version == Volatile.Read(ref chatSendVersion) &&
                        life == Volatile.Read(ref gameLifecycle) &&
                        chatChannelVersions.TryGetValue(channel, out var latest) && latest == token &&
                        chatRecipientVersions.TryGetValue(member.Id, out var currentVersion) &&
                        currentVersion == recipientVersion &&
                        chatReadPermissions.TryGetValue(member.Id, out var mask) && (mask & channel) == channel &&
                        chatAccessSnapshots.TryGetValue(member.Id, out var currentStamp) &&
                        currentStamp == expectedStamp;
                foreach (var readable in new[] { ChatChannel.Common, ChatChannel.Dead, ChatChannel.Wolves, ChatChannel.Murmurs })
                    if (access.Permissions.CanRead(readable))
                    {
                        if (readable == ChatChannel.Murmurs)
                            SendMurmurPages(member, access, chat.GetMurmurs(state, member.Id, true), permit);
                        else SendChatPages(member, access, readable,
                            visible.Where(e => e.Channel == readable).ToArray(), permit);
                    }
            }
        }
        private void SendChatPages(Member member, ChatAccess access, ChatChannel channel,
            ChatEntry[] items, Func<bool> permit)
        {
            var total = Math.Max(1, (items.Length + 5) / 6);
            var payloads = new byte[total][];
            for (var index = 0; index < total; index++)
            {
                var page = new ChatPage { GameId = access.GameId, Context = access.Context,
                    TurnId = access.TurnId, PermissionEpoch = access.PermissionEpoch,
                    Channel = channel, Index = (byte)index, Total = (byte)total,
                    Entries = Array.AsReadOnly(items.Skip(index * 6).Take(6).ToArray()) };
                payloads[index] = GameChatWire.WritePage(page);
            }
            var key = (member.Id, channel);
            if (!chatSlots.TryGetValue(key, out var slot)) chatSlots[key] = slot = new ChatSendSlot();
            lock (slot.Gate)
            {
                slot.Pending = payloads; slot.PendingPermit = permit; slot.Version++;
                if (slot.Running) return;
                slot.Running = true;
            }
            _ = FlushChatPages(member, slot);
        }
        private void SendMurmurPages(Member member, ChatAccess access,
            IReadOnlyList<MurmurEntry> items, Func<bool> permit)
        {
            var total = Math.Max(1, (items.Count + 5) / 6);
            var payloads = new byte[total][];
            for (var index = 0; index < total; index++)
                payloads[index] = GameChatWire.WritePage(new ChatPage { GameId = access.GameId,
                    Context = access.Context, TurnId = access.TurnId, PermissionEpoch = access.PermissionEpoch,
                    Channel = ChatChannel.Murmurs, Index = (byte)index, Total = (byte)total,
                    Murmurs = Array.AsReadOnly(items.Skip(index * 6).Take(6).ToArray()) });
            var key = (member.Id, ChatChannel.Murmurs);
            if (!chatSlots.TryGetValue(key, out var slot)) chatSlots[key] = slot = new ChatSendSlot();
            lock (slot.Gate)
            {
                slot.Pending = payloads; slot.PendingPermit = permit; slot.Version++;
                if (slot.Running) return;
                slot.Running = true;
            }
            _ = FlushChatPages(member, slot);
        }
        private async Task FlushChatPages(Member member, ChatSendSlot slot)
        {
            try
            {
                while (true)
                {
                    byte[][] payloads; Func<bool> permit; long version;
                    lock (slot.Gate)
                    {
                        payloads = slot.Pending; permit = slot.PendingPermit;
                        version = slot.Version; slot.Pending = null; slot.PendingPermit = null;
                        if (payloads == null) { slot.Running = false; return; }
                    }
                    foreach (var payload in payloads)
                    {
                        if (!await member.Peer.SendIfAsync(FrameType.ChatPage, payload, lifetime.Token,
                            () => permit() && version == Volatile.Read(ref slot.Version))) break;
                    }
                }
            }
            catch { member.Peer.Dispose(); lock (slot.Gate) slot.Running = false; }
        }
        private void ApplyChatAccess(ChatAccess access)
        {
            if (State != LobbyState.Joined || access.SessionId != lobbyId ||
                access.Context < receivedChatContext || access.GameId != (LocalGameView?.GameId ?? Guid.Empty) ||
                access.PermissionEpoch != (LocalGameView?.PermissionEpoch ?? 0) ||
                access.TurnId != (LocalGameView?.TurnId ?? 0)) return;
            if (access.Context > receivedChatContext)
            { chatPages.Clear(); chatNextPage.Clear(); murmurPages.Clear(); murmurNextPage = 0;
              receivedChatContext = access.Context; }
            foreach (var channel in chatPages.Keys.ToArray())
                if (!access.Permissions.CanRead(channel)) { chatPages.Remove(channel); chatNextPage.Remove(channel); }
            if (!access.Permissions.CanRead(ChatChannel.Murmurs)) { murmurPages.Clear(); murmurNextPage = 0; }
            LocalChatPermissions = access.Permissions;
            PublishClientChat();
        }
        private void ApplyChatPage(ChatPage page)
        {
            if (State != LobbyState.Joined || page.Context != receivedChatContext ||
                page.GameId != (LocalGameView?.GameId ?? Guid.Empty) ||
                page.PermissionEpoch != (LocalGameView?.PermissionEpoch ?? 0) ||
                page.TurnId != (LocalGameView?.TurnId ?? 0) ||
                !LocalChatPermissions.CanRead(page.Channel)) return;
            if (page.Channel == ChatChannel.Murmurs)
            {
                if (page.Index == 0) { murmurPages.Clear(); murmurNextPage = 0; }
                if (murmurNextPage != page.Index || murmurPages.Count + page.Murmurs.Count > 100 ||
                    page.Murmurs.Count > 0 && murmurPages.Count > 0 &&
                    page.Murmurs[0].Order <= murmurPages[murmurPages.Count - 1].Order) return;
                murmurPages.AddRange(page.Murmurs); murmurNextPage++;
                if (murmurNextPage == page.Total) PublishClientChat();
                return;
            }
            if (page.Index == 0)
            { chatPages[page.Channel] = new List<ChatEntry>(); chatNextPage[page.Channel] = 0; }
            if (!chatNextPage.TryGetValue(page.Channel, out var next) || next != page.Index) return;
            chatPages[page.Channel].AddRange(page.Entries); chatNextPage[page.Channel] = next + 1;
            if (next + 1 == page.Total) PublishClientChat();
        }
        private void PublishClientChat()
        {
            LocalChatEntries = Array.AsReadOnly(chatPages.Where(p => LocalChatPermissions.CanRead(p.Key))
                .SelectMany(p => p.Value).OrderBy(e => e.Order).TakeLast(100).ToArray());
            LocalMurmurs = LocalChatPermissions.CanRead(ChatChannel.Murmurs)
                ? Array.AsReadOnly(murmurPages.ToArray()) : Array.AsReadOnly(Array.Empty<MurmurEntry>());
            ChatChanged?.Invoke();
        }
        private void RevokeGazeBeforeTransition(long nextEpoch)
        {
            Volatile.Write(ref gazeEpoch, checked((int)nextEpoch));
            gazeSendPermissions.Clear(); gazeReceivePermissions.Clear();
            lock (gazeGate) pendingGaze = null;
            receivedGestureSequences.Clear();
        }
        public bool TryVote(Guid? target, out Guid commandId)
        {
            commandId = Guid.Empty;
            var view = LocalGameView;
            if (view == null || !view.CanVote) return false;
            commandId = Guid.NewGuid();
            return TryGameCommand(new GameCommand(lobbyId, view.GameId, view.TurnId,
                commandId, ++localCommandSequence,
                view.Phase == GamePhase.Wolves ? GameCommandKind.ToggleVote :
                view.Phase == GamePhase.CaptainTieBreak ? GameCommandKind.ChooseTieTarget :
                view.Phase == GamePhase.CaptainSuccession ? GameCommandKind.ChooseSuccessor :
                GameCommandKind.ChooseTarget, target));
        }
        public bool TryConsultRole(Guid target, out Guid commandId)
        {
            commandId = Guid.Empty;
            var view = LocalGameView;
            if (view == null || !view.CanConsult || !view.EligibleTargets.Contains(target)) return false;
            commandId = Guid.NewGuid();
            return TryGameCommand(new GameCommand(lobbyId, view.GameId, view.TurnId,
                commandId, ++localCommandSequence, GameCommandKind.ConsultRole, target));
        }
        public bool TryUseWitch(GameCommandKind kind, Guid? target, out Guid commandId)
        {
            commandId = Guid.Empty;
            var view = LocalGameView;
            var witch = view?.Witch;
            if (witch?.CanAct != true) return false;
            if (kind == GameCommandKind.PassWitch)
            {
                if (target.HasValue) return false;
            }
            else
            {
                if (!target.HasValue || !view.EligibleTargets.Contains(target.Value)) return false;
                if (kind == GameCommandKind.HealWolfVictim)
                {
                    if (!witch.LifeAvailable || witch.WolfVictimId != target) return false;
                }
                else if (kind == GameCommandKind.PoisonTarget)
                {
                    if (!witch.DeathAvailable || witch.WolfVictimId == target) return false;
                }
                else return false;
            }
            commandId = Guid.NewGuid();
            return TryGameCommand(new GameCommand(lobbyId, view.GameId, view.TurnId,
                commandId, ++localCommandSequence, kind, target));
        }
        public bool TryStartGame(Guid commandId)
        {
            if (!isHost || State != LobbyState.Joined || gameRules == null || commandId == Guid.Empty) return false;
            // Admissions and Remove actions run on the same Unity/Pump authority thread.
            // ReadMember marks departure before queueing Remove, so a click between
            // socket read and the next Pump cannot launch from the stale UI snapshot.
            foreach (var departed in members.Where(m => m.Peer != null &&
                (Volatile.Read(ref m.Departed) != 0 || !m.Peer.Connected)).ToArray())
                Remove(departed);
            var effectiveRoster = members.Select((m, i) => new PlayerPresence(m.Id, m.Name, i)).ToArray();
            var command = lastStartCommand?.CommandId == commandId ? lastStartCommand :
                new GameCommand(lobbyId, Guid.Empty, 0, commandId,
                    ++localCommandSequence, GameCommandKind.Start);
            lastStartCommand = command;
            var result = gameRules.TryStart(LocalPlayerId, effectiveRoster, composition, command);
            LastGameResult = result;
            if (result.Status != GameCommandStatus.Accepted) return false;
            // GameRules returns the cached Accepted result for an idempotent
            // command retry. Only the first launch may revoke lobby voice and
            // publish the initial game access; a replay must preserve its epoch.
            if (LocalGameView == null)
            {
                ResetVoice(false);
                voicePublicStamp = null;
                BroadcastGameViews();
            }
            return true;
        }
        public bool TrySetComposition(GameComposition chosen)
        {
            if (!isHost || State != LobbyState.Joined || gameRules?.State != null || chosen == null ||
                !Enum.IsDefined(typeof(CompositionMode), chosen.Mode) ||
                chosen.Villagers < 0 || chosen.Villagers > 12 || chosen.Wolves < 0 || chosen.Wolves > 12 ||
                chosen.Seers < 0 || chosen.Seers > 1 || chosen.Witches < 0 || chosen.Witches > 1 ||
                chosen.LittleGirls < 0 || chosen.LittleGirls > 1) return false;
            composition = chosen.Mode == CompositionMode.Custom ? chosen :
                GameComposition.Preset(members.Count, chosen.Mode);
            revision++; RebuildSnapshot();
            var snapshot = LobbyWire.Snapshot(PublicSnapshot);
            foreach (var member in members.Where(m => m.Peer != null))
                _ = SendSafe(member, FrameType.Snapshot, snapshot);
            return true;
        }
        public bool TrySetNightVoiceSilence(bool enabled)
        {
            if (!isHost || State != LobbyState.Joined || gameRules?.State != null) return false;
            if (silenceVoiceAtNight == enabled) return true;
            silenceVoiceAtNight = enabled;
            revision++; RebuildSnapshot();
            var snapshot = LobbyWire.Snapshot(PublicSnapshot);
            foreach (var member in members.Where(m => m.Peer != null))
                _ = SendSafe(member, FrameType.Snapshot, snapshot);
            ResetVoice(true);
            return true;
        }
        public bool TryReturnToLobby()
        {
            var view = LocalGameView;
            if (!isHost || State != LobbyState.Joined || view?.Phase != GamePhase.Result) return false;
            var command = new GameCommand(lobbyId, view.GameId, view.TurnId, Guid.NewGuid(),
                ++localCommandSequence, GameCommandKind.ReturnToLobby);
            if (!gameRules.ReturnToLobby(LocalPlayerId, command)) return false;
            ResetGameView();
            revision++; RebuildSnapshot();
            var snapshot = LobbyWire.Snapshot(PublicSnapshot);
            foreach (var member in members.Where(m => m.Peer != null))
                _ = SendSafe(member, FrameType.LobbyReset, snapshot);
            // The reliable reset must reach guests before the new voice access.
            ResetVoice(true);
            BroadcastChatViews();
            return true;
        }
        private void ResetGameView()
        {
            Interlocked.Increment(ref gameLifecycle);
            ResetVoice(false);
            ResetChat();
            if (LocalGameView != null) retiredGameIds.Add(LocalGameView.GameId);
            LocalGameView = null; LastGameResult = null; lastStartCommand = null;
            pendingGameResults.Clear(); pendingGameResultOrder.Clear();
            GameViewChanged?.Invoke(null);
            sentGameSequences.Clear(); latestGameSequences.Clear();
            gazeSendPermissions.Clear(); gazeReceivePermissions.Clear(); receivedGazeSequences.Clear();
            ResetGestures();
            lock (gazeGate) pendingGaze = null;
            Volatile.Write(ref gazeEpoch, 0);
        }
        public bool TryGameCommand(GameCommand command)
        {
            if (State != LobbyState.Joined || command == null || command.SessionId != lobbyId) return false;
            if (isHost)
            {
                LastGameResult = gameRules?.Apply(LocalPlayerId, command);
                if (LastGameResult != null) GameResultChanged?.Invoke(LastGameResult);
                if (LastGameResult?.Status == GameCommandStatus.Accepted) BroadcastGameViews();
                return LastGameResult?.Status == GameCommandStatus.Accepted;
            }
            if (upstream == null || lifetime == null) return false;
            try
            {
                var payload = GameWire.WriteCommand(command);
                if (!pendingGameResults.ContainsKey(command.CommandId))
                {
                    if (pendingGameResultOrder.Count == 256)
                        pendingGameResults.Remove(pendingGameResultOrder.Dequeue());
                    pendingGameResultOrder.Enqueue(command.CommandId);
                }
                pendingGameResults[command.CommandId] =
                    (Volatile.Read(ref gameLifecycle), LocalGameView?.GameId ?? Guid.Empty);
                _ = upstream.SendAsync(FrameType.GameCommand, payload, lifetime.Token);
                return true;
            }
            catch { return false; }
        }
        private void BroadcastGameViews()
        {
            if (gameRules?.State == null) return;
            PublishGameVoiceIfChanged();
            if (LocalGameView == null) ResetChat();
            var own = gameRules.Project(LocalPlayerId);
            if (own != null && own.PermissionEpoch != Volatile.Read(ref gazeEpoch))
            { Volatile.Write(ref gazeEpoch, checked((int)own.PermissionEpoch));
              lock (gazeGate) pendingGaze = null; }
            foreach (var participant in gameRules.State.Participants)
            {
                var permission = gameRules.Project(participant.Id);
                if (permission?.CanSendGaze == true)
                    gazeSendPermissions[participant.Id] = permission.PermissionEpoch;
                else gazeSendPermissions.TryRemove(participant.Id, out _);
                if (permission?.CanSeeGaze == true)
                    gazeReceivePermissions[participant.Id] = permission.PermissionEpoch;
                else gazeReceivePermissions.TryRemove(participant.Id, out _);
            }
            if (own != null && (LocalGameView == null || own.Revision > LocalGameView.Revision))
            { LocalGameView = own; GameViewChanged?.Invoke(own); }
            foreach (var member in members.Where(m => m.Peer != null))
            {
                var view = gameRules.Project(member.Id);
                if (view == null || sentGameSequences.TryGetValue(member.Id, out var seen) && seen >= view.Revision)
                    continue;
                sentGameSequences[member.Id] = view.Revision;
                latestGameSequences[member.Id] = view.Revision;
                var expected = Volatile.Read(ref gazeEpoch);
                var expectedLifecycle = Volatile.Read(ref gameLifecycle);
                _ = SendSafe(member, FrameType.GameView, GameWire.WriteView(view),
                    () => expectedLifecycle == Volatile.Read(ref gameLifecycle) &&
                        expected == Volatile.Read(ref gazeEpoch) &&
                        latestGameSequences.TryGetValue(member.Id, out var latest) && latest == view.Revision);
            }
            BroadcastChatViews();
        }
        public LobbySnapshot PublicSnapshot { get; private set; }
        public string HostInvitation { get; private set; }
        public string CertificateBackend { get; private set; }
        public Func<DateTime> BudgetClock { get; set; } = () => DateTime.UtcNow;
        public int HelloTimeoutMilliseconds { get; set; } = 5000;
        public int QueuedEventCount { get { lock (eventGate) return queuedCount; } }

        public async Task HostAsync(HostOptions options, CancellationToken token)
        {
            await lifecycle.WaitAsync(token);
            try
            {
                if (State != LobbyState.Idle && State != LobbyState.Failed) throw new InvalidOperationException("Already active");
                CloseCore(); State = LobbyState.Opening; Error = LobbyError.None;
                if (options == null || !LobbyProtocol.TryNormalizeNickname(options.Nickname, out var name) ||
                    !LobbyInvitation.IsRoutableDestination(options.AdvertisedEndpoint) ||
                    options.BindPort < 0 || options.BindPort > 65535) { Fail(LobbyError.CodeInvalid); return; }
                // Key generation can take seconds on Mono; keep the menu responsive.
                certificate = await Task.Run(() => SessionCertificate.Create(), token);
                token.ThrowIfCancellationRequested();
                CertificateBackend = certificate.Backend;
                listener = new TcpListener(options.LoopbackOnly ? IPAddress.Loopback : IPAddress.IPv6Any, options.BindPort);
                if (!options.LoopbackOnly) listener.Server.DualMode = true;
                listener.Start(16);
                lifetime = CancellationTokenSource.CreateLinkedTokenSource(token);
                lobbyId = Guid.NewGuid(); secret = new byte[32];
                using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(secret);
                LocalPlayerId = Guid.NewGuid(); members.Add(new Member { Id = LocalPlayerId, Name = name });
                composition = GameComposition.Preset(1, CompositionMode.VillageAndWolves);
                gameClock = GameClockFactory();
                var random = GameRandomFactory();
                gameRandomLifetime = random as IDisposable;
                gameRules = new GameRules(lobbyId, LocalPlayerId, gameClock, random);
                gameRules.PermissionChanging += RevokeGazeBeforeTransition;
                gameRules.PermissionChanging += RevokeChatBeforeTransition;
                gameRules.PermissionChanging += RevokeVoiceBeforeTransition;
                revision = 1;
                HostInvitation = new LobbyInvitation(options.AdvertisedEndpoint,
                    ((IPEndPoint)listener.LocalEndpoint).Port, lobbyId, secret, certificate.Fingerprint).Encode();
                token.ThrowIfCancellationRequested();
                silenceVoiceAtNight = false; voicePublicStamp = null;
                isHost = true; RebuildSnapshot(); State = LobbyState.Joined;
                ResetVoice(true);
                BroadcastChatViews();
                var current = ++generation; _ = AcceptLoop(current, lifetime.Token);
            }
            catch (OperationCanceledException) { CloseCore(); State = LobbyState.Idle; }
            catch { CloseCore(); Fail(LobbyError.Unreachable); }
            finally { lifecycle.Release(); }
        }

        public async Task JoinAsync(string invitation, string nickname, CancellationToken token)
        {
            await lifecycle.WaitAsync(token);
            try
            {
                if (State != LobbyState.Idle && State != LobbyState.Failed) throw new InvalidOperationException("Already active");
                CloseCore(); State = LobbyState.Joining; Error = LobbyError.None;
                // Access epochs are scoped to the authenticated lobby, not to a previous host.
                Volatile.Write(ref voiceEpoch, 0);
                if (!LobbyInvitation.TryParse(invitation, out var code, out var invitationError))
                { Fail(invitationError); return; }
                if (!LobbyProtocol.TryNormalizeNickname(nickname, out var name))
                { Fail(LobbyError.CodeInvalid); return; }
                lobbyId = code.LobbyId;
                lifetime = CancellationTokenSource.CreateLinkedTokenSource(token);
                var current = ++generation;
                try { upstream = await TlsTransport.ConnectAsync(code.Endpoint, code.Port, code.Fingerprint, lifetime.Token); }
                catch (System.Security.Authentication.AuthenticationException)
                { Fail(LobbyError.CertificateMismatch); return; }
                catch (OperationCanceledException) { CloseCore(); State = LobbyState.Idle; return; }
                catch { Fail(LobbyError.Unreachable); return; }
                try
                {
                    await upstream.SendAsync(FrameType.Hello, LobbyWire.Hello(code.LobbyId, code.Secret, name), lifetime.Token);
                    using (var deadline = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token))
                    {
                        deadline.CancelAfter(TimeSpan.FromMilliseconds(HelloTimeoutMilliseconds));
                        var response = await upstream.ReceiveAsync(deadline.Token);
                        if (response.Type == FrameType.Reject)
                        { Fail(LobbyWire.Rejection(response.Payload)); upstream.Dispose(); upstream = null; return; }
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
                catch { upstream?.Dispose(); upstream = null; Fail(LobbyError.HostClosed); }
            }
            finally { lifecycle.Release(); }
        }

        public async Task LeaveAsync()
        {
            await lifecycle.WaitAsync();
            try { State = LobbyState.Closing; CloseCore(); State = LobbyState.Idle; Error = LobbyError.None; }
            finally { lifecycle.Release(); }
        }
        public bool TrySendGaze(float yaw, float pitch)
        {
            if (State != LobbyState.Joined || LocalPlayerId == Guid.Empty ||
                (LocalGameView != null && !LocalGameView.CanSendGaze) ||
                !float.IsFinite(yaw) || !float.IsFinite(pitch) || pitch < -60f || pitch > 58f) return false;
            var now = DateTime.UtcNow;
            if ((now - lastGazeSent).TotalSeconds < 0.1) return false;
            yaw = (yaw + 180f) % 360f;
            if (yaw < 0) yaw += 360f;
            yaw -= 180f;
            var sequence = ++localGazeSequence;
            lastGazeSent = now;
            if (isHost)
            {
                var host = members.FirstOrDefault(m => m.Id == LocalPlayerId);
                return host != null && AcceptGaze(host, sequence, yaw, pitch,
                    gameRules?.State?.PermissionEpoch ?? 0);
            }
            var peer = upstream;
            if (peer == null || lifetime == null) return false;
            lock (gazeGate)
            {
                pendingGaze = LobbyProtocol.GazeIntent(sequence, yaw, pitch, Volatile.Read(ref gazeEpoch));
                pendingGazeEpoch = Volatile.Read(ref gazeEpoch);
                pendingGazeLifecycle = Volatile.Read(ref gameLifecycle);
                if (!gazeWriterActive)
                {
                    gazeWriterActive = true;
                    _ = FlushGaze(peer, lifetime.Token);
                }
            }
            return true;
        }
        private async Task FlushGaze(TlsPeer peer, CancellationToken token)
        {
            var current = generation;
            var failed = false;
            try
            {
                while (!token.IsCancellationRequested)
                {
                    byte[] next;
                    int expected;
                    long lifecycleAtEnqueue;
                    lock (gazeGate)
                    {
                        next = pendingGaze; expected = pendingGazeEpoch;
                        lifecycleAtEnqueue = pendingGazeLifecycle; pendingGaze = null;
                        if (next == null) { gazeWriterActive = false; return; }
                    }
                    await peer.SendIfAsync(FrameType.GazeIntent, next, token,
                        () => lifecycleAtEnqueue == Volatile.Read(ref gameLifecycle) &&
                            expected == Volatile.Read(ref gazeEpoch) &&
                            (LocalGameView == null || LocalGameView.CanSendGaze));
                }
            }
            catch { failed = true; peer.Dispose(); }
            finally
            {
                lock (gazeGate)
                    if (failed && current == generation && peer == upstream)
                    { pendingGaze = null; gazeWriterActive = false; }
            }
        }
        private bool AcceptGaze(Member sender, int sequence, float yaw, float pitch, long epoch)
        {
            if (!isHost || !members.Contains(sender) || sequence <= sender.LastGazeSequence ||
                epoch != (gameRules?.State?.PermissionEpoch ?? 0) ||
                (gameRules?.State != null && !gameRules.Project(sender.Id).CanSendGaze)) return false;
            sender.LastGazeSequence = sequence;
            var sample = new GazeSample(sender.Id, sequence, yaw, pitch);
            if (gameRules?.State == null || gameRules.Project(LocalPlayerId)?.CanSeeGaze == true)
                GazeReceived?.Invoke(sample);
            var projection = LobbyProtocol.GazeView(sender.Id, sequence, yaw, pitch,
                gameRules?.State?.PermissionEpoch ?? 0);
            var expected = Volatile.Read(ref gazeEpoch);
            var expectedLifecycle = Volatile.Read(ref gameLifecycle);
            foreach (var destination in members.Where(m => m.Peer != null && m != sender &&
                (gameRules?.State == null || gameRules.Project(m.Id).CanSeeGaze)))
                _ = SendSafe(destination, FrameType.GazeView, projection,
                    () => expectedLifecycle == Volatile.Read(ref gameLifecycle) &&
                        expected == Volatile.Read(ref gazeEpoch) &&
                        (gameRules?.State == null ||
                         gazeSendPermissions.TryGetValue(sender.Id, out var senderEpoch) && senderEpoch == expected &&
                         gazeReceivePermissions.TryGetValue(destination.Id, out var receiverEpoch) && receiverEpoch == expected));
            return true;
        }
        public void Pump()
        {
            while (criticalEvents.TryDequeue(out var critical)) critical();
            if (isHost && gameRules?.State != null)
            { var old = gameRules.State.Revision; gameRules.Tick();
              if (gameRules.State.Revision != old) BroadcastGameViews(); }
            var budget = 64;
            while (budget-- > 0 && events.TryDequeue(out var item))
            {
                lock (eventGate) { queuedCount--; queuedBytes -= item.bytes; }
                item.action();
            }
            while (criticalEvents.TryDequeue(out var critical)) critical();
            // Voice runs only after authority time, commands and critical transitions.
            var voiceDeadline = Stopwatch.GetTimestamp() + Stopwatch.Frequency / 500;
            for (int i = 0; i < 24 && Stopwatch.GetTimestamp() < voiceDeadline; i++)
            {
                (Guid author, long epoch, uint sequence, byte[] block, long admitted) item;
                bool route;
                lock (voiceGate)
                {
                    if (voiceIntents.Count == 0 && voiceIncoming.Count == 0) break;
                    route = voiceIntents.Count != 0 && (voiceIncoming.Count == 0 || preferVoiceIntent);
                    item = TakeRotating(route ? voiceIntents : voiceIncoming);
                    preferVoiceIntent = !route;
                }
                if (!VoiceFresh(item.admitted) || item.epoch != VoiceEpoch) continue;
                if (route)
                { RouteVoice(item.author, item.epoch, item.sequence, item.block, item.admitted); continue; }
                bool audible;
                lock (voiceGate) audible = item.epoch == voiceEpoch && localVoiceAudible.Contains(item.author);
                if (State == LobbyState.Joined && item.epoch == voiceEpoch && audible)
                    VoiceReceived?.Invoke(item.author, item.epoch, item.sequence, item.block);
            }
        }
        private bool Queue(int current, Action action, int bytes)
        {
            lock (eventGate)
            {
                if (current != generation || queuedCount >= 64 || queuedBytes + bytes > 256 * 1024) return false;
                queuedCount++; queuedBytes += bytes; events.Enqueue((action, bytes)); return true;
            }
        }
        private async Task AcceptLoop(int current, CancellationToken token)
        {
            while (!token.IsCancellationRequested && current == generation)
            {
                TcpClient socket;
                try { socket = await listener.AcceptTcpClientAsync(); } catch { break; }
                if (Interlocked.Increment(ref sockets) > 16 || !handshakes.Wait(0))
                { socket.Close(); Interlocked.Decrement(ref sockets); continue; }
                _ = AcceptPeer(socket, current, token);
            }
        }
        private async Task AcceptPeer(TcpClient socket, int current, CancellationToken token)
        {
            TlsPeer peer = null;
            var address = ((IPEndPoint)socket.Client.RemoteEndPoint).Address;
            try
            {
                peer = await TlsTransport.AuthenticateServerAsync(socket, certificate, token);
                using (var deadline = CancellationTokenSource.CreateLinkedTokenSource(token))
                {
                    deadline.CancelAfter(TimeSpan.FromMilliseconds(HelloTimeoutMilliseconds));
                    var hello = await peer.ReceiveAsync(deadline.Token);
                    var acceptedPeer = peer;
                    lock (admissionGate) pendingPeers.Add(acceptedPeer);
                    if (hello.Type != FrameType.Hello || !Queue(current, () => Admit(acceptedPeer, hello.Payload, address, current), hello.Payload.Length))
                        throw new InvalidDataException();
                    peer = null;
                }
            }
            catch
            {
                if (peer != null) { lock (admissionGate) pendingPeers.Remove(peer); peer.Dispose(); }
                socket.Close(); if (current == generation) Interlocked.Decrement(ref sockets);
            }
            finally { handshakes.Release(); }
        }
        private void Admit(TlsPeer peer, byte[] payload, IPAddress address, int current)
        {
            lock (admissionGate) pendingPeers.Remove(peer);
            if (current != generation || !isHost) { peer.Dispose(); return; }
            LobbyError reason;
            var validHello = LobbyWire.TryReadHello(payload, out var version, out var id, out var provided, out var name);
            if (TooManyFailures(address)) reason = LobbyError.AccessDenied;
            else if (!validHello) reason = LobbyError.AccessDenied;
            else if (version != LobbyProtocol.Version) reason = LobbyError.VersionMismatch;
            else if (id != lobbyId || !LobbyProtocol.FixedTimeEquals(provided, secret)) reason = LobbyError.AccessDenied;
            else if (gameRules?.State != null) reason = LobbyError.AccessDenied;
            else if (members.Count >= 12) reason = LobbyError.Full;
            else reason = LobbyError.None;
            if (reason != LobbyError.None)
            {
                if (reason == LobbyError.AccessDenied || reason == LobbyError.VersionMismatch) RecordFailure(address);
                _ = RejectAndClose(peer, reason); Interlocked.Decrement(ref sockets); return;
            }
            var member = new Member { Id = Guid.NewGuid(), Name = name, Peer = peer };
            members.Add(member); revision++; RebuildSnapshot();
            _ = SendWelcome(member);
            ResetVoice(true);
            BroadcastChatViews();
            var snapshot = LobbyWire.Snapshot(PublicSnapshot);
            foreach (var other in members.Where(x => x.Peer != null && x != member))
                _ = SendSafe(other, FrameType.Snapshot, snapshot);
            _ = ReadMember(member, current, lifetime.Token);
            _ = Heartbeat(peer, lifetime.Token);
        }
        private static async Task RejectAndClose(TlsPeer peer, LobbyError reason)
        {
            try { await peer.SendAsync(FrameType.Reject, new[] { (byte)reason }, CancellationToken.None); }
            catch { }
            finally { peer.Dispose(); }
        }
        private async Task SendWelcome(Member member)
        {
            var snapshot = LobbyWire.Snapshot(PublicSnapshot); var payload = new byte[16 + snapshot.Length];
            Array.Copy(member.Id.ToByteArray(), payload, 16); Array.Copy(snapshot, 0, payload, 16, snapshot.Length);
            await SendSafe(member, FrameType.Welcome, payload);
        }
        private async Task SendSafe(Member member, FrameType type, byte[] payload, Func<bool> permit = null)
        {
            try { await member.Peer.SendIfAsync(type, payload, lifetime.Token, permit); }
            catch { member.Peer.Dispose(); }
        }
        private async Task ReadMember(Member member, int current, CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    var frame = await member.Peer.ReceiveAsync(token);
                    if (frame.Type == FrameType.VoiceIntent)
                    {
                        if (!VoiceWire.TryReadIntent(frame.Payload, out var voiceEpochValue, out var voiceSequence, out var block))
                            throw new InvalidDataException("Invalid voice intent");
                        var now = Stopwatch.GetTimestamp();
                        // Audio has its own bounded admission, never the reliable Unity event queue.
                        lock (voiceGate)
                        {
                            member.VoiceCredits = Math.Min(6, member.VoiceCredits +
                                Math.Max(0, now - member.VoiceTick) * 60.0 / Stopwatch.Frequency);
                            member.VoiceTick = now;
                            if (member.VoiceCredits < 1 || voiceEpochValue != voiceEpoch ||
                                voiceSequence <= member.LastVoiceSequence ||
                                !voiceSendAllowed.Contains(member.Id)) continue;
                            member.VoiceCredits--; member.LastVoiceSequence = voiceSequence;
                            if (current != generation) continue;
                            if (voiceIntents.Count(v => v.author == member.Id) >= 4)
                                voiceIntents.RemoveAt(voiceIntents.FindIndex(v => v.author == member.Id));
                            if (voiceIntents.Count >= 48) voiceIntents.RemoveAt(0);
                            voiceIntents.Add((member.Id, voiceEpochValue, voiceSequence, block, now));
                        }
                        continue;
                    }
                    if (!ConsumeCommand(member)) throw new InvalidDataException("Command budget exceeded");
                    if (frame.Type == FrameType.Leave)
                    { Interlocked.Exchange(ref member.Departed, 1); break; }
                    if (frame.Type == FrameType.GazeIntent)
                    {
                        if (!LobbyProtocol.TryReadGazeIntent(frame.Payload, out var sequence, out var yaw,
                            out var pitch, out var epoch))
                            throw new InvalidDataException("Invalid gaze intent");
                        if (!Queue(current, () => AcceptGaze(member, sequence, yaw, pitch, epoch), frame.Payload.Length))
                            throw new InvalidDataException("Queue full");
                        continue;
                    }
                    if (frame.Type == FrameType.GestureIntent)
                    {
                        if (!GestureWire.TryReadIntent(frame.Payload, out var kind, out var sequence,
                            out var yaw, out var pitch, out var epoch))
                            throw new InvalidDataException("Invalid gesture intent");
                        if (!Queue(current, () => AcceptGesture(member, kind, sequence, yaw, pitch, epoch),
                            frame.Payload.Length)) throw new InvalidDataException("Queue full");
                        continue;
                    }
                    if (frame.Type == FrameType.GameCommand)
                    {
                        var command = GameWire.ReadCommand(frame.Payload);
                        if (!Queue(current, () => ApplyMemberCommand(member, command), frame.Payload.Length))
                            throw new InvalidDataException("Queue full");
                        continue;
                    }
                    if (frame.Type == FrameType.ChatCommand)
                    {
                        var command = GameChatWire.ReadCommand(frame.Payload);
                        if (!Queue(current, () => AcceptChat(member.Id, command), frame.Payload.Length))
                            throw new InvalidDataException("Queue full");
                        continue;
                    }
                    if (frame.Type == FrameType.Ping && frame.Payload.Length == 0)
                        await member.Peer.SendAsync(FrameType.Pong, Array.Empty<byte>(), token);
                    else if (frame.Type != FrameType.Pong || frame.Payload.Length != 0)
                        throw new InvalidDataException("Authority frame from client");
                }
            }
            catch { }
            finally
            {
                Interlocked.Exchange(ref member.Departed, 1);
                member.Peer.Dispose();
                if (!Queue(current, () => Remove(member), 0) && current == generation)
                    criticalEvents.Enqueue(() => { if (current == generation) Remove(member); });
            }
        }
        private void Remove(Member member)
        {
            if (!members.Remove(member)) return;
            ResetVoice(false);
            gameRules?.Disconnect(member.Id);
            chatReadPermissions.TryRemove(member.Id, out _);
            chatAccessSnapshots.TryRemove(member.Id, out _);
            receivedGazeSequences.Remove(member.Id);
            receivedGestureSequences.Remove(member.Id);
            latestGameSequences.TryRemove(member.Id, out _);
            gazeSendPermissions.TryRemove(member.Id, out _);
            gazeReceivePermissions.TryRemove(member.Id, out _);
            Interlocked.Decrement(ref sockets);
            if (gameRules?.State != null) { BroadcastGameViews(); return; } // Seats remain frozen.
            revision++; RebuildSnapshot();
            var snapshot = LobbyWire.Snapshot(PublicSnapshot);
            foreach (var other in members.Where(x => x.Peer != null)) _ = SendSafe(other, FrameType.Snapshot, snapshot);
            ResetVoice(true);
            BroadcastChatViews();
        }
        private void ApplyMemberCommand(Member member, GameCommand command)
        {
            if (!members.Contains(member) || gameRules == null) return;
            // Actor is always the TLS member; no actor field exists on the wire.
            var result = command.Kind == GameCommandKind.Start
                ? gameRules.TryStart(member.Id, PublicSnapshot.Players, composition, command)
                : gameRules.Apply(member.Id, command);
            var expectedLifecycle = Volatile.Read(ref gameLifecycle);
            _ = SendSafe(member, FrameType.GameResult, GameWire.WriteResult(result),
                () => expectedLifecycle == Volatile.Read(ref gameLifecycle));
            if (result.Status == GameCommandStatus.Accepted) BroadcastGameViews();
        }
        private async Task ReadUpstream(TlsPeer peer, int current, CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    var frame = await peer.ReceiveAsync(token);
                    if (frame.Type == FrameType.Snapshot)
                    {
                        var snapshot = LobbyWire.ReadSnapshot(frame.Payload);
                        if (!Queue(current, () => { if (snapshot.Revision > PublicSnapshot.Revision) PublicSnapshot = snapshot; }, frame.Payload.Length))
                            throw new InvalidDataException("Queue full");
                    }
                    else if (frame.Type == FrameType.GazeView)
                    {
                        if (!LobbyProtocol.TryReadGazeView(frame.Payload, out var playerId, out var sequence,
                            out var yaw, out var pitch, out var epoch)) throw new InvalidDataException("Invalid gaze projection");
                        if (!Queue(current, () =>
                        {
                            if (State != LobbyState.Joined || PublicSnapshot == null ||
                                (LocalGameView != null && !LocalGameView.CanSeeGaze) ||
                                epoch != (LocalGameView?.PermissionEpoch ?? 0) ||
                                !PublicSnapshot.Players.Any(p => p.PlayerId == playerId) ||
                                (LocalGameView != null && !LocalGameView.VisiblePlayerIds.Contains(playerId)) ||
                                (receivedGazeSequences.TryGetValue(playerId, out var previous) && sequence <= previous)) return;
                            receivedGazeSequences[playerId] = sequence;
                            GazeReceived?.Invoke(new GazeSample(playerId, sequence, yaw, pitch));
                        }, frame.Payload.Length)) throw new InvalidDataException("Queue full");
                    }
                    else if (frame.Type == FrameType.GestureView)
                    {
                        if (!GestureWire.TryReadView(frame.Payload, out var playerId, out var kind,
                            out var sequence, out var yaw, out var pitch, out var epoch))
                            throw new InvalidDataException("Invalid gesture view");
                        if (!Queue(current, () =>
                        {
                            if (State != LobbyState.Joined || PublicSnapshot == null ||
                                (LocalGameView != null && !LocalGameView.CanSeeGaze) ||
                                epoch != (LocalGameView?.PermissionEpoch ?? 0) ||
                                !PublicSnapshot.Players.Any(p => p.PlayerId == playerId) ||
                                (LocalGameView != null && !LocalGameView.VisiblePlayerIds.Contains(playerId)) ||
                                (receivedGestureSequences.TryGetValue(playerId, out var previous) &&
                                 sequence <= previous)) return;
                            receivedGestureSequences[playerId] = sequence;
                            GestureReceived?.Invoke(new GestureSample(playerId, kind, yaw, pitch));
                        }, frame.Payload.Length)) throw new InvalidDataException("Queue full");
                    }
                    else if (frame.Type == FrameType.GameView)
                    {
                        var view = GameWire.ReadView(frame.Payload);
                        if (!Queue(current, () =>
                        {
                            if (State != LobbyState.Joined || retiredGameIds.Contains(view.GameId) ||
                                view.SelfId != LocalPlayerId || view.SessionId != lobbyId ||
                                (LocalGameView != null && (view.GameId != LocalGameView.GameId ||
                                view.PermissionEpoch < LocalGameView.PermissionEpoch ||
                                view.Revision <= LocalGameView.Revision))) return;
                            var previousGameId = LocalGameView?.GameId ?? Guid.Empty;
                            var previousEpoch = LocalGameView?.PermissionEpoch ?? 0;
                            var previousTurn = LocalGameView?.TurnId ?? 0;
                            LocalGameView = view;
                            // Reliable VoiceAccess precedes the first view and owns the audio generation.
                            if (previousGameId != view.GameId) ResetChat();
                            else if (previousEpoch != view.PermissionEpoch || previousTurn != view.TurnId)
                            {
                                chatPages.Clear(); chatNextPage.Clear(); murmurPages.Clear(); murmurNextPage = 0;
                                LocalChatEntries = Array.AsReadOnly(Array.Empty<ChatEntry>());
                                LocalMurmurs = Array.AsReadOnly(Array.Empty<MurmurEntry>());
                                LocalChatPermissions = new ChatPermissions(ChatChannel.None, ChatChannel.None);
                                ChatChanged?.Invoke();
                            }
                            if (view.PermissionEpoch != Volatile.Read(ref gazeEpoch))
                            { Volatile.Write(ref gazeEpoch, checked((int)view.PermissionEpoch));
                              lock (gazeGate) pendingGaze = null;
                              receivedGazeSequences.Clear(); receivedGestureSequences.Clear(); }
                            GameViewChanged?.Invoke(view);
                        }, frame.Payload.Length)) throw new InvalidDataException("Queue full");
                    }
                    else if (frame.Type == FrameType.GameResult)
                    {
                        var result = GameWire.ReadResult(frame.Payload);
                        if (!Queue(current, () =>
                        {
                            if (State != LobbyState.Joined ||
                                !pendingGameResults.TryGetValue(result.CommandId, out var pending) ||
                                pending.lifecycle != Volatile.Read(ref gameLifecycle) ||
                                pending.gameId != (LocalGameView?.GameId ?? Guid.Empty)) return;
                            pendingGameResults.Remove(result.CommandId);
                            pendingGameResultOrder.Clear();
                            foreach (var id in pendingGameResults.Keys) pendingGameResultOrder.Enqueue(id);
                            LastGameResult = result; GameResultChanged?.Invoke(result);
                        }, frame.Payload.Length))
                            throw new InvalidDataException("Queue full");
                    }
                    else if (frame.Type == FrameType.ChatAccess)
                    {
                        var access = GameChatWire.ReadAccess(frame.Payload);
                        if (!Queue(current, () => ApplyChatAccess(access), frame.Payload.Length))
                            throw new InvalidDataException("Queue full");
                    }
                    else if (frame.Type == FrameType.VoiceAccess)
                    {
                        if (!VoiceWire.TryReadAccess(frame.Payload, out var accessEpoch, out var canSend, out var audible))
                            throw new InvalidDataException("Invalid voice access");
                        if (!Queue(current, () =>
                        {
                            if (State != LobbyState.Joined || accessEpoch <= VoiceEpoch) return;
                            lock (voiceGate)
                            {
                                Volatile.Write(ref voiceEpoch, accessEpoch); localVoiceSequence = 0;
                                localVoiceCanSend = canSend;
                                voiceIncoming.Clear(); voiceIntents.Clear(); receivedVoiceSequences.Clear();
                                preferVoiceIntent = true;
                                localVoiceAudible.Clear(); foreach (var id in audible) localVoiceAudible.Add(id);
                            }
                            upstream?.PurgeVoice(); VoiceAccessChanged?.Invoke(accessEpoch, canSend);
                        }, frame.Payload.Length)) throw new InvalidDataException("Queue full");
                    }
                    else if (frame.Type == FrameType.VoiceFrame)
                    {
                        if (!VoiceWire.TryReadFrame(frame.Payload, out var author, out var frameEpoch,
                            out var frameSequence, out var block)) throw new InvalidDataException("Invalid voice frame");
                        lock (voiceGate)
                        {
                            if (frameEpoch != VoiceEpoch || !localVoiceAudible.Contains(author) ||
                                receivedVoiceSequences.TryGetValue(author, out var seen) && frameSequence <= seen)
                                continue;
                            receivedVoiceSequences[author] = frameSequence;
                        }
                        AdmitVoice(author, frameEpoch, frameSequence, block, Stopwatch.GetTimestamp());
                    }
                    else if (frame.Type == FrameType.ChatPage)
                    {
                        var page = GameChatWire.ReadPage(frame.Payload);
                        if (!Queue(current, () => ApplyChatPage(page), frame.Payload.Length))
                            throw new InvalidDataException("Queue full");
                    }
                    else if (frame.Type == FrameType.ChatAck)
                    {
                        var ack = GameChatWire.ReadAck(frame.Payload);
                        if (!Queue(current, () => { if (State == LobbyState.Joined)
                        { LastChatAck = ack; ChatAcknowledged?.Invoke(ack); } }, frame.Payload.Length))
                            throw new InvalidDataException("Queue full");
                    }
                    else if (frame.Type == FrameType.LobbyReset)
                    {
                        var snapshot = LobbyWire.ReadSnapshot(frame.Payload);
                        if (!Queue(current, () =>
                        {
                            if (State != LobbyState.Joined) return;
                            ResetGameView(); PublicSnapshot = snapshot;
                            // A fresh reliable access follows this reset before any salon audio.
                        }, frame.Payload.Length)) throw new InvalidDataException("Queue full");
                    }
                    else if (frame.Type == FrameType.Ping && frame.Payload.Length == 0)
                        await peer.SendAsync(FrameType.Pong, Array.Empty<byte>(), token);
                    else if (frame.Type != FrameType.Pong || frame.Payload.Length != 0)
                        throw new InvalidDataException("Invalid host frame");
                }
            }
            catch { }
            finally
            {
                peer.Dispose();
                if (!Queue(current, () => Fail(LobbyError.HostClosed), 0) && current == generation)
                    criticalEvents.Enqueue(() => { if (current == generation) Fail(LobbyError.HostClosed); });
            }
        }
        private static async Task Heartbeat(TlsPeer peer, CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested && peer.Connected)
                {
                    await Task.Delay(2000, token);
                    if (peer.SinceLastReceive > TimeSpan.FromSeconds(10)) break;
                    await peer.SendAsync(FrameType.Ping, Array.Empty<byte>(), token);
                }
            }
            catch { }
            finally { peer.Dispose(); }
        }
        private bool ConsumeCommand(Member member)
        {
            var now = BudgetClock();
            var elapsed = Math.Max(0, (now - member.LastCommand).TotalSeconds);
            member.Credits = Math.Min(40, member.Credits + elapsed * 20);
            member.LastCommand = now;
            if (member.Credits < 1) return false;
            member.Credits -= 1;
            return true;
        }
        private bool TooManyFailures(IPAddress address)
        {
            var now = BudgetClock();
            lock (admissionGate)
            {
                if (!authFailures.TryGetValue(address, out var attempts)) return false;
                while (attempts.Count > 0 && now - attempts.Peek() >= TimeSpan.FromSeconds(30)) attempts.Dequeue();
                if (attempts.Count == 0) { authFailures.Remove(address); return false; }
                return attempts.Count >= 5;
            }
        }
        private void RecordFailure(IPAddress address)
        {
            var now = BudgetClock();
            lock (admissionGate)
            {
                if (!authFailures.TryGetValue(address, out var attempts))
                {
                    if (authFailures.Count >= 64)
                    {
                        var oldest = authFailures.OrderBy(p => p.Value.Count == 0 ? DateTime.MinValue : p.Value.Peek()).First().Key;
                        authFailures.Remove(oldest);
                    }
                    attempts = new Queue<DateTime>(); authFailures.Add(address, attempts);
                }
                while (attempts.Count > 0 && now - attempts.Peek() >= TimeSpan.FromSeconds(30)) attempts.Dequeue();
                attempts.Enqueue(now);
            }
        }
        private void RebuildSnapshot()
        {
            var list = members.Select((m, i) => new PlayerPresence(m.Id, m.Name, i)).ToArray();
            if (composition == null) composition = GameComposition.Preset(list.Length, CompositionMode.VillageAndWolves);
            else if (composition.Mode != CompositionMode.Custom)
                composition = GameComposition.Preset(list.Length, composition.Mode);
            PublicSnapshot = new LobbySnapshot(revision, members[0].Id, Array.AsReadOnly(list),
                composition, composition.Issue(list.Length, GameRules.SupportedRoles), silenceVoiceAtNight);
        }
        private void Fail(LobbyError error)
        {
            State = LobbyState.Failed; Error = error;
            ResetVoice(false);
            if (error == LobbyError.HostClosed && LocalGameView != null &&
                LocalGameView.Phase != GamePhase.Result)
            { WasGameInterrupted = true; ResetGameView(); }
        }
        private void CloseCore()
        {
            CloseSteam();
            ResetVoice(false);
            generation++; lifetime?.Cancel(); listener?.Stop(); listener = null;
            // Keep the session generation monotone across close/rehost on this object.
            receivedChatContext = 0;
            upstream?.Dispose(); upstream = null;
            foreach (var member in members) member.Peer?.Dispose(); members.Clear();
            lock (admissionGate)
            {
                foreach (var peer in pendingPeers) peer.Dispose();
                pendingPeers.Clear(); authFailures.Clear();
            }
            certificate?.Dispose(); certificate = null;
            gameRandomLifetime?.Dispose(); gameRandomLifetime = null; gameRules = null; gameClock = null;
            ResetChat();
            if (LocalGameView != null) { LocalGameView = null; GameViewChanged?.Invoke(null); }
            LastGameResult = null; localCommandSequence = 0; gazeEpoch = 0;
            pendingGameResults.Clear(); pendingGameResultOrder.Clear();
            lastStartCommand = null;
            WasGameInterrupted = false;
            Interlocked.Increment(ref gameLifecycle); retiredGameIds.Clear();
            lifetime?.Dispose(); lifetime = null;
            isHost = false; secret = null; HostInvitation = null; CertificateBackend = null; PublicSnapshot = null;
            LocalPlayerId = Guid.Empty; revision = 0; sockets = 0;
            localGazeSequence = 0; lastGazeSent = DateTime.MinValue; receivedGazeSequences.Clear();
            ResetGestures();
            sentGameSequences.Clear();
            latestGameSequences.Clear();
            gazeSendPermissions.Clear(); gazeReceivePermissions.Clear();
            lock (gazeGate) { pendingGaze = null; gazeWriterActive = false; }
            lock (eventGate)
            {
                while (events.TryDequeue(out _)) { }
                queuedCount = 0; queuedBytes = 0;
            }
            while (criticalEvents.TryDequeue(out _)) { }
        }
        public void Dispose()
        {
            // Immediate shutdown avoids waiting on a continuation scheduled on Unity's main thread.
            CloseCore(); State = LobbyState.Idle; Error = LobbyError.None;
            // In-flight tasks may still release the semaphore and handshake gate.
        }
    }

    internal static class LobbyWire
    {
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        public static byte[] Hello(Guid lobby, byte[] secret, string name)
        {
            var nick = Utf8.GetBytes(name);
            using (var stream = new MemoryStream()) using (var writer = new BinaryWriter(stream))
            {
                writer.Write((byte)LobbyProtocol.Version); writer.Write(lobby.ToByteArray()); writer.Write(secret);
                writer.Write((byte)nick.Length); writer.Write(nick); return stream.ToArray();
            }
        }
        public static bool TryReadHello(byte[] bytes, out int version, out Guid lobby, out byte[] secret, out string name)
        {
            version = 0; lobby = Guid.Empty; secret = null; name = null;
            if (bytes == null || bytes.Length < 51 || bytes.Length > 146) return false;
            try
            {
                version = bytes[0]; var id = new byte[16]; Array.Copy(bytes, 1, id, 0, 16); lobby = new Guid(id);
                secret = new byte[32]; Array.Copy(bytes, 17, secret, 0, 32);
                var length = bytes[49];
                return length >= 1 && bytes.Length == 50 + length &&
                    LobbyProtocol.TryNormalizeNickname(Utf8.GetString(bytes, 50, length), out name);
            }
            catch { return false; }
        }
        public static byte[] Snapshot(LobbySnapshot snapshot)
        {
            using (var stream = new MemoryStream()) using (var writer = new BinaryWriter(stream))
            {
                writer.Write(snapshot.Revision); writer.Write(snapshot.HostPlayerId.ToByteArray());
                writer.Write((byte)snapshot.Players.Count);
                foreach (var player in snapshot.Players)
                {
                    var nick = Utf8.GetBytes(player.Nickname);
                    writer.Write(player.PlayerId.ToByteArray()); writer.Write((byte)player.SeatIndex);
                    writer.Write((byte)nick.Length); writer.Write(nick);
                }
                var composition = snapshot.Composition;
                writer.Write((byte)composition.Mode);
                writer.Write((byte)composition.Villagers); writer.Write((byte)composition.Wolves);
                writer.Write((byte)composition.Seers); writer.Write((byte)composition.Witches);
                writer.Write((byte)composition.LittleGirls);
                var issue = Utf8.GetBytes(snapshot.CompositionIssue ?? "");
                if (issue.Length > 192) throw new InvalidDataException("Composition issue too long");
                writer.Write((byte)issue.Length); writer.Write(issue);
                writer.Write((byte)(snapshot.SilenceVoiceAtNight ? 1 : 0));
                return stream.ToArray();
            }
        }
        public static LobbySnapshot ReadSnapshot(byte[] bytes)
        {
            using (var stream = new MemoryStream(bytes, false)) using (var reader = new BinaryReader(stream))
            {
                var revision = reader.ReadInt64(); var host = new Guid(reader.ReadBytes(16));
                var count = reader.ReadByte(); if (count < 1 || count > 12) throw new InvalidDataException();
                var players = new PlayerPresence[count];
                for (var i = 0; i < count; i++)
                {
                    var id = new Guid(reader.ReadBytes(16)); var seat = reader.ReadByte(); var len = reader.ReadByte();
                    if (seat != i || len == 0 || len > 96) throw new InvalidDataException();
                    var nick = Utf8.GetString(reader.ReadBytes(len));
                    if (!LobbyProtocol.TryNormalizeNickname(nick, out var clean) || clean != nick) throw new InvalidDataException();
                    players[i] = new PlayerPresence(id, nick, seat);
                }
                if (players[0].PlayerId != host || stream.Length - stream.Position < 8)
                    throw new InvalidDataException();
                var mode = (CompositionMode)reader.ReadByte();
                var villagers = reader.ReadByte(); var wolves = reader.ReadByte();
                var seers = reader.ReadByte(); var witches = reader.ReadByte(); var littleGirls = reader.ReadByte();
                var issueLength = reader.ReadByte();
                if (issueLength > 192 || stream.Length - stream.Position != issueLength + 1 ||
                    !Enum.IsDefined(typeof(CompositionMode), mode) || villagers > 12 || wolves > 12 ||
                    seers > 1 || witches > 1 || littleGirls > 1) throw new InvalidDataException();
                var issue = Utf8.GetString(reader.ReadBytes(issueLength));
                var silence = reader.ReadByte();
                if (silence > 1) throw new InvalidDataException("Invalid night silence");
                var composition = new GameComposition(villagers, wolves, seers, witches, littleGirls, mode);
                if (issue != composition.Issue(count, GameRules.SupportedRoles)) throw new InvalidDataException();
                return new LobbySnapshot(revision, host, Array.AsReadOnly(players), composition, issue, silence == 1);
            }
        }
        public static LobbyError Rejection(byte[] payload)
        {
            return payload.Length == 1 && Enum.IsDefined(typeof(LobbyError), (int)payload[0])
                ? (LobbyError)payload[0] : LobbyError.AccessDenied;
        }
    }
}
