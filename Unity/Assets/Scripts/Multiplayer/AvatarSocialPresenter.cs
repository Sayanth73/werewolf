using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using Werewolf.Phase01;

namespace Werewolf.Multiplayer
{
    // Reference 04 §§1–2,5,8. Gestures never invoke a vote/power. Speech uses permitted playback only.
    [DefaultExecutionOrder(150)]
    public sealed class AvatarSocialPresenter : MonoBehaviour
    {
        MultiplayerBootstrap bootstrap;
        SeatRing ring;
        SeatedView view;
        LobbySession session;
        long epoch = -1;
        public void Initialize(MultiplayerBootstrap owner, SeatRing seats, SeatedView cameraView)
        {
            bootstrap=owner; ring=seats; view=cameraView; session=owner.Session;
            session.GestureReceived += OnGesture;
        }
        void OnDestroy() { if (session != null) session.GestureReceived -= OnGesture; }
        void OnGesture(LobbySession.GestureSample sample)
        {
            if (ring == null || session.State != LobbyState.Joined) return;
            var game = session.LocalGameView;
            if (game != null && (!game.CanSeeGaze || (sample.PlayerId != session.LocalPlayerId && !game.VisiblePlayerIds.Contains(sample.PlayerId)))) return;
            foreach (var seat in ring.Seats)
                if (seat.PlayerId == sample.PlayerId.ToString("N") && seat.Avatar.activeInHierarchy)
                {
                    seat.Avatar.GetComponent<AvatarExpression>()?.PlayGesture(sample.Kind, sample.Yaw, sample.Pitch);
                    if (sample.PlayerId == session.LocalPlayerId)
                        seat.transform.Find("LocalBody")?.GetComponent<AvatarExpression>()?.PlayGesture(sample.Kind, sample.Yaw, sample.Pitch);
                }
        }
        void Update()
        {
            if (session == null || ring == null) return;
            var nextEpoch = session.LocalGameView?.PermissionEpoch ?? 0;
            if (nextEpoch != epoch || session.State != LobbyState.Joined)
            {
                foreach (var expression in ring.GetComponentsInChildren<AvatarExpression>(true)) expression.Clear();
                epoch=nextEpoch;
            }
            var keys = Keyboard.current;
            if (keys == null || view == null || bootstrap.Menu?.SceneInputAllowed != true) return;
            GestureKind kind = keys.pKey.wasPressedThisFrame ? GestureKind.Point : keys.yKey.wasPressedThisFrame ? GestureKind.Nod : keys.nKey.wasPressedThisFrame ? GestureKind.Shake : 0;
            if (kind != 0) session.TrySendGesture(kind, view.Yaw, view.Pitch);
        }
        void LateUpdate()
        {
            if (session == null || ring == null) return;
            foreach (var seat in ring.Seats)
            {
                if (seat.Avatar == null) continue;
                var expression=seat.Avatar.GetComponent<AvatarExpression>();
                if (expression == null) continue;
                float level = 0;
                if (session.State == LobbyState.Joined && seat.Avatar.activeInHierarchy && Guid.TryParse(seat.PlayerId, out var id))
                    level = id == session.LocalPlayerId ? bootstrap.VoiceController?.SpeechLevel ?? 0 : bootstrap.VoicePlayback?.SpeechLevel(id) ?? 0;
                expression.SetSpeech(level);
            }
        }
    }
}
