using System;
using System.Linq;
using UnityEngine;
using Werewolf.Phase01;
using Werewolf.Game;

namespace Werewolf.Multiplayer
{
    public sealed class LobbyScenePresenter : MonoBehaviour
    {
        LobbySession session;
        SeatRing ring;
        SeatedView view;
        long shownRevision = -1;
        string shownRoster;
        GameView gameView;
        public SeatRing Ring => ring;

        public void Initialize(LobbySession source, SeatRing seatRing)
        {
            if (session != null) { session.GazeReceived -= ApplyGaze; session.GameViewChanged -= ApplyGameView; }
            session = source; ring = seatRing;
            view = seatRing != null ? seatRing.GetComponentInChildren<SeatedView>() : null;
            if (session != null) { session.GazeReceived += ApplyGaze; session.GameViewChanged += ApplyGameView; }
        }

        void OnDestroy()
        { if (session != null) { session.GazeReceived -= ApplyGaze; session.GameViewChanged -= ApplyGameView; } }

        void ApplyGameView(GameView received)
        {
            gameView = received;
            if (received == null && session?.State == LobbyState.Failed && ring != null)
            { ring.ClearParticipants(); shownRoster = null; shownRevision = -1; return; }
            ConfigureGameSeats();
        }
        void ConfigureGameSeats()
        {
            if (gameView == null || ring == null || session == null) return;
            var ordered = gameView.Seats.OrderBy(p => p.SeatIndex).Select(p => p.PlayerId.ToString("N")).ToArray();
            var signature = string.Join(",", ordered);
            if (signature != shownRoster)
            {
                if (!ring.ConfigureParticipants(ordered, session.LocalPlayerId.ToString("N"))) return;
                shownRoster = signature;
            }
            foreach (var seat in ring.Seats)
            {
                if (seat.PlayerId == session.LocalPlayerId.ToString("N")) continue;
                var participant = gameView.Seats.FirstOrDefault(p => p.PlayerId.ToString("N") == seat.PlayerId);
                var visible = participant != null && participant.Alive && participant.Connected &&
                    gameView.VisiblePlayerIds.Contains(participant.PlayerId);
                if (visible && !seat.Avatar.activeSelf)
                    seat.Avatar.GetComponent<ExternalGaze>()?.SetRemoteAngles(0, 0);
                if (!visible)
                {
                    seat.Avatar.GetComponent<StandingMotion>()?.SetLook(0, 0);
                    seat.Avatar.GetComponent<AvatarExpression>()?.Clear();
                }
                seat.Avatar.SetActive(visible);
            }
        }

        void ApplyGaze(LobbySession.GazeSample sample)
        {
            if (session == null || ring == null || session.State != LobbyState.Joined ||
                (gameView != null && (!gameView.CanSeeGaze ||
                    !gameView.VisiblePlayerIds.Contains(sample.PlayerId))) ||
                sample.PlayerId == session.LocalPlayerId) return;
            var id = sample.PlayerId.ToString("N");
            foreach (var seat in ring.Seats)
                if (seat.PlayerId == id)
                {
                    seat.Avatar.GetComponent<ExternalGaze>()?.SetRemoteAngles(sample.Yaw, sample.Pitch);
                    seat.Avatar.GetComponent<StandingMotion>()?.SetLook(sample.Yaw, sample.Pitch);
                    return;
                }
        }

        void Update()
        {
            if (session == null || ring == null) return;
            if (session.LocalGameView != null)
            { if (gameView != session.LocalGameView) gameView = session.LocalGameView;
              ConfigureGameSeats(); return; }
            var snapshot = session.PublicSnapshot;
            if (session.State != LobbyState.Joined || snapshot == null || session.LocalPlayerId == Guid.Empty)
            {
                if (shownRoster != null) { ring.ClearParticipants(); shownRevision = -1; shownRoster = null; }
                gameView = null;
                return;
            }
            if (snapshot.Revision <= shownRevision) return;
            var ordered = snapshot.Players.OrderBy(p => p.SeatIndex).Select(p => p.PlayerId.ToString("N")).ToArray();
            var signature = string.Join(",", ordered);
            if (signature != shownRoster)
            {
                if (!ring.ConfigureParticipants(ordered, session.LocalPlayerId.ToString("N"))) return;
                shownRoster = signature;
            }
            shownRevision = snapshot.Revision;
            if (view == null) view = FindFirstObjectByType<SeatedView>();
        }
        void LateUpdate()
        {
            if (session?.State == LobbyState.Joined && view != null)
                session.TrySendGaze(view.Yaw, view.Pitch);
        }
    }
}
