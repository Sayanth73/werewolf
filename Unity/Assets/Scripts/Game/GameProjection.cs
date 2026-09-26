using System;
using System.Linq;

namespace Werewolf.Game
{
    public static class GameProjection
    {
        // The only bridge from authority state to a client-view DTO.
        public static GameView ForRecipient(GameState state, Guid recipient, long sequence, IGameClock clock)
        {
            if (state == null) return null;
            var self = state.Participants.FirstOrDefault(p => p.Id == recipient);
            if (self == null) return null;
            var seats = Array.AsReadOnly(state.Participants.OrderBy(p => p.SeatIndex)
                .Select(p => new GameSeat(p.Id, p.Name, p.SeatIndex, p.Alive, p.Connected)).ToArray());
            var partners = self.Role == GameRole.Wolf
                ? Array.AsReadOnly(state.Participants.Where(p => p.Role == GameRole.Wolf && p.Id != recipient)
                    .OrderBy(p => p.SeatIndex).Select(p => new GameSeat(p.Id, p.Name, p.SeatIndex, p.Alive, p.Connected)).ToArray())
                : Array.AsReadOnly(Array.Empty<GameSeat>());
            return new GameView(state.SessionId, state.GameId, state.TurnId, sequence,
                state.PermissionEpoch, state.Phase, state.NightNumber, state.Deadline,
                clock.NowSeconds, recipient, self.Role, self.Camp,
                seats, partners, false, false);
        }

        // ServerNow is deliberately excluded: private actions must not create an
        // observable unchanged view or consume another recipient's sequence.
        public static bool SemanticallyEqual(GameView a, GameView b)
        {
            if (a == null || b == null) return a == b;
            return a.SessionId == b.SessionId && a.GameId == b.GameId && a.TurnId == b.TurnId &&
                a.PermissionEpoch == b.PermissionEpoch && a.Phase == b.Phase &&
                a.NightNumber == b.NightNumber && a.Deadline == b.Deadline && a.SelfId == b.SelfId &&
                a.Role == b.Role && a.Camp == b.Camp && a.CanSeeGaze == b.CanSeeGaze &&
                a.CanSendGaze == b.CanSendGaze && SameSeats(a.Seats, b.Seats) &&
                SameSeats(a.WolfPartners, b.WolfPartners);
        }
        static bool SameSeats(System.Collections.Generic.IReadOnlyList<GameSeat> a,
            System.Collections.Generic.IReadOnlyList<GameSeat> b)
        {
            if (a.Count != b.Count) return false;
            for (var i = 0; i < a.Count; i++)
                if (a[i].PlayerId != b[i].PlayerId || a[i].Name != b[i].Name ||
                    a[i].SeatIndex != b[i].SeatIndex || a[i].Alive != b[i].Alive ||
                    a[i].Connected != b[i].Connected) return false;
            return true;
        }
    }
}
