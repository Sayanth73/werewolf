using System;
using System.Collections.Generic;
using Werewolf.Game;

namespace Werewolf.Audio
{
    // Pure recipient-view policy. Plugin reference: 01 §§2,4–5 and 04 §§4–5,8.
    public static class VillageSoundCuePolicy
    {
        public static IReadOnlyList<string> ForTransition(GameView previous, GameView next)
        {
            var cues = new List<string>();
            if (previous == null || next == null || previous.GameId != next.GameId ||
                next.Revision <= previous.Revision) return cues;
            if (previous.ScenePeriod != next.ScenePeriod)
                cues.Add(next.ScenePeriod == ScenePeriod.Night ? "dusk" : "dawn");
            if (next.TurnId == previous.TurnId && next.OwnVote != previous.OwnVote)
                cues.Add(!next.OwnVote.HasValue ? "vote-cancel" :
                    previous.OwnVote.HasValue ? "vote-change" : "vote");
            if (next.TurnId != previous.TurnId && IsOwnTurn(next))
                cues.Add("turn");
            if (next.SeerLastResult != null &&
                (previous.SeerLastResult == null ||
                 next.SeerLastResult.NightNumber != previous.SeerLastResult.NightNumber ||
                 next.SeerLastResult.TargetId != previous.SeerLastResult.TargetId))
                cues.Add("seer");
            if (next.Witch != null && previous.Witch != null &&
                next.Witch.NightNumber == previous.Witch.NightNumber)
            {
                if (previous.Witch.LifeAvailable && !next.Witch.LifeAvailable) cues.Add("potion-life");
                if (previous.Witch.DeathAvailable && !next.Witch.DeathAvailable) cues.Add("potion-death");
            }
            if (next.CaptainId.HasValue && next.CaptainId != previous.CaptainId)
                cues.Add("mayor");
            if (next.Seats != null && previous.Seats != null)
            {
                var wasAlive = new Dictionary<Guid, bool>();
                foreach (var seat in previous.Seats) wasAlive[seat.PlayerId] = seat.Alive;
                foreach (var seat in next.Seats)
                    if (!seat.Alive && wasAlive.TryGetValue(seat.PlayerId, out var alive) && alive)
                    { cues.Add("death"); break; }
            }
            if (previous.Outcome == GameOutcome.None && next.Outcome != GameOutcome.None)
                cues.Add(next.Outcome == GameOutcome.Draw ? "draw" :
                    Contains(next.WinnerIds, next.SelfId) ? "victory" : "defeat");
            return cues;
        }
        static bool Contains(IReadOnlyList<Guid> ids, Guid id)
        {
            if (ids == null) return false;
            foreach (var value in ids) if (value == id) return true;
            return false;
        }
        public static bool IsOwnTurn(GameView view) => view != null && !view.IsAsleep &&
            (view.CanVote || view.Phase == GamePhase.Seer && view.Role == GameRole.Seer && view.CanConsult ||
             view.Phase == GamePhase.Witch && view.Witch?.CanAct == true ||
             view.Phase == GamePhase.CaptainSuccession && view.CaptainId == view.SelfId);
        public static bool CanWarn(GameView view) => IsOwnTurn(view) && view.Outcome == GameOutcome.None;
    }
}
