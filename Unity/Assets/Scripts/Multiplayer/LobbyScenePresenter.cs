using System;
using System.Linq;
using UnityEngine;
using Werewolf.Phase01;

namespace Werewolf.Multiplayer
{
    public sealed class LobbyScenePresenter : MonoBehaviour
    {
        LobbySession session;
        SeatRing ring;
        SeatedView view;
        long shownRevision = -1;
        string shownRoster;
        public SeatRing Ring => ring;

        public void Initialize(LobbySession source, SeatRing seatRing)
        {
            if (session != null) session.GazeReceived -= ApplyGaze;
            session = source; ring = seatRing;
            view = seatRing != null ? seatRing.GetComponentInChildren<SeatedView>() : null;
            if (session != null) session.GazeReceived += ApplyGaze;
        }

        void OnDestroy() { if (session != null) session.GazeReceived -= ApplyGaze; }

        void ApplyGaze(LobbySession.GazeSample sample)
        {
            if (session == null || ring == null || session.State != LobbyState.Joined ||
                sample.PlayerId == session.LocalPlayerId) return;
            var id = sample.PlayerId.ToString("N");
            foreach (var seat in ring.Seats)
                if (seat.PlayerId == id)
                {
                    seat.Avatar.GetComponent<ExternalGaze>()?.SetRemoteAngles(sample.Yaw, sample.Pitch);
                    return;
                }
        }

        void Update()
        {
            if (session == null || ring == null) return;
            var snapshot = session.PublicSnapshot;
            if (session.State != LobbyState.Joined || snapshot == null || session.LocalPlayerId == Guid.Empty)
            {
                if (shownRevision >= 0) { ring.ClearParticipants(); shownRevision = -1; shownRoster = null; }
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
