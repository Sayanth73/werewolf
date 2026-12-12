using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Werewolf.Multiplayer
{
    public sealed partial class LobbySession
    {
        public readonly struct GestureSample
        {
            public readonly Guid PlayerId;
            public readonly GestureKind Kind;
            public readonly float Yaw, Pitch;
            public GestureSample(Guid playerId, GestureKind kind, float yaw, float pitch)
            { PlayerId = playerId; Kind = kind; Yaw = yaw; Pitch = pitch; }
        }

        const double GestureCooldownSeconds = 1.5;
        readonly Dictionary<Guid, int> receivedGestureSequences = new Dictionary<Guid, int>();
        int localGestureSequence;
        long lastLocalGestureTicks;
        public event Action<GestureSample> GestureReceived;

        // This is only an avatar cue. The game command/vote pipeline is never used.
        public bool TrySendGesture(GestureKind kind, float yaw, float pitch)
        {
            if (State != LobbyState.Joined || LocalPlayerId == Guid.Empty ||
                (LocalGameView != null && !LocalGameView.CanSendGaze) ||
                !float.IsFinite(yaw) || localGestureSequence == int.MaxValue)
                return false;
            yaw = (yaw + 180f) % 360f;
            if (yaw < 0f) yaw += 360f;
            yaw -= 180f;
            if (!GestureWire.Valid(kind, yaw, pitch)) return false;
            var now = Stopwatch.GetTimestamp();
            if (lastLocalGestureTicks != 0 &&
                (now - lastLocalGestureTicks) / (double)Stopwatch.Frequency < GestureCooldownSeconds)
                return false;
            var epoch = LocalGameView?.PermissionEpoch ?? 0;
            var sequence = localGestureSequence + 1;
            if (isHost)
            {
                var actor = members.FirstOrDefault(m => m.Id == LocalPlayerId);
                if (actor == null || !AcceptGesture(actor, kind, sequence, yaw, pitch, epoch)) return false;
            }
            else
            {
                var peer = upstream;
                if (peer == null || lifetime == null) return false;
                var payload = GestureWire.WriteIntent(kind, sequence, yaw, pitch, epoch);
                var lifecycle = Volatile.Read(ref gameLifecycle);
                var current = generation;
                _ = SendGesture(peer, payload, epoch, lifecycle, current, lifetime.Token);
            }
            localGestureSequence = sequence;
            lastLocalGestureTicks = now;
            if (!isHost) GestureReceived?.Invoke(new GestureSample(LocalPlayerId, kind, yaw, pitch));
            return true;
        }

        async Task SendGesture(TlsPeer peer, byte[] payload, long epoch, long lifecycle,
            int current, CancellationToken token)
        {
            try
            {
                await peer.SendIfAsync(FrameType.GestureIntent, payload, token,
                    () => current == generation && ReferenceEquals(peer, upstream) &&
                        State == LobbyState.Joined && lifecycle == Volatile.Read(ref gameLifecycle) &&
                        epoch == Volatile.Read(ref gazeEpoch));
            }
            catch { peer.Dispose(); }
        }

        bool AcceptGesture(Member sender, GestureKind kind, int sequence,
            float yaw, float pitch, long epoch)
        {
            if (!isHost || State != LobbyState.Joined || !members.Contains(sender) ||
                !GestureWire.Valid(kind, yaw, pitch) || sequence <= 0 ||
                epoch != (gameRules?.State?.PermissionEpoch ?? 0) ||
                (gameRules?.State != null && gameRules.Project(sender.Id)?.CanSendGaze != true))
                return false;
            if (sender.LastGestureEpoch != epoch)
            { sender.LastGestureEpoch = epoch; sender.LastGestureSequence = 0; }
            if (sequence <= sender.LastGestureSequence) return false;
            sender.LastGestureSequence = sequence;
            var now = Stopwatch.GetTimestamp();
            if (sender.LastGestureTicks != 0 &&
                (now - sender.LastGestureTicks) / (double)Stopwatch.Frequency < GestureCooldownSeconds)
                return false;
            sender.LastGestureTicks = now;
            var sample = new GestureSample(sender.Id, kind, yaw, pitch);
            var own = gameRules?.State == null ? null : gameRules.Project(LocalPlayerId);
            if (sender.Id == LocalPlayerId || gameRules?.State == null ||
                own?.CanSeeGaze == true && own.VisiblePlayerIds.Contains(sender.Id))
                GestureReceived?.Invoke(sample);
            var projection = GestureWire.WriteView(sender.Id, kind, sequence, yaw, pitch, epoch);
            var expected = Volatile.Read(ref gazeEpoch);
            var lifecycle = Volatile.Read(ref gameLifecycle);
            var inLobby = gameRules?.State == null;
            foreach (var recipient in members.Where(m => m.Peer != null && m != sender &&
                CanSeeGesture(m.Id, sender.Id)))
                _ = SendSafe(recipient, FrameType.GestureView, projection,
                    () => lifecycle == Volatile.Read(ref gameLifecycle) &&
                        expected == Volatile.Read(ref gazeEpoch) &&
                        (inLobby ||
                         gazeSendPermissions.TryGetValue(sender.Id, out var senderEpoch) && senderEpoch == expected &&
                         gazeReceivePermissions.TryGetValue(recipient.Id, out var recipientEpoch) && recipientEpoch == expected));
            return true;
        }

        bool CanSeeGesture(Guid recipient, Guid sender)
        {
            if (gameRules?.State == null) return true;
            var view = gameRules.Project(recipient);
            return view?.CanSeeGaze == true && view.VisiblePlayerIds.Contains(sender);
        }

        void ResetGestures()
        {
            localGestureSequence = 0;
            lastLocalGestureTicks = 0;
            receivedGestureSequences.Clear();
            foreach (var member in members)
            { member.LastGestureSequence = 0; member.LastGestureEpoch = -1; member.LastGestureTicks = 0; }
        }
    }
}
