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
        long shownRevision = -1;
        string shownRoster;
        public SeatRing Ring => ring;

        public void Initialize(LobbySession source, SeatRing seatRing)
        { session = source; ring = seatRing; }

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
        }
    }
}
