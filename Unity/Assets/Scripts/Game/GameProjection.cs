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
                .Select(p => new GameSeat(p.Id, p.Name, p.SeatIndex, p.Alive, p.Connected,
                    state.Phase == GamePhase.Result || !p.Alive ? p.Role : (GameRole?)null,
                    p.DeathReason == "Wolves" || p.DeathReason == "Witch" ? "Night" :
                        p.DeathReason)).ToArray());
            var partners = self.Role == GameRole.Wolf
                ? Array.AsReadOnly(state.Participants.Where(p => p.Role == GameRole.Wolf && p.Id != recipient)
                    .OrderBy(p => p.SeatIndex).Select(p => new GameSeat(p.Id, p.Name, p.SeatIndex, p.Alive, p.Connected)).ToArray())
                : Array.AsReadOnly(Array.Empty<GameSeat>());
            var wolfTurn = state.Phase == GamePhase.Wolves && self.Alive && self.Connected && self.Role == GameRole.Wolf;
            var seerTurn = state.Phase == GamePhase.Seer && self.Alive && self.Connected &&
                self.Role == GameRole.Seer && state.SeerUsedNight != state.NightNumber;
            var witchTurn = state.Phase == GamePhase.Witch && self.Alive && self.Connected &&
                self.Role == GameRole.Witch && state.WitchUsedNight != state.NightNumber;
            var wolfResultAudience = self.Alive && self.Connected && self.Role == GameRole.Wolf &&
                state.WolfResult.HasValue;
            var wolfVictim = state.PendingDeaths.FirstOrDefault(d => d.NightNumber == state.NightNumber &&
                d.Reason == "Wolves");
            var knowsWolfVictim = self.Alive && self.Connected &&
                (state.Phase == GamePhase.Witch || state.Phase == GamePhase.CaptainSuccession &&
                    state.Continuation?.InterruptedPhase == GamePhase.Witch);
            var witch = self.Role == GameRole.Witch ? new WitchView(!state.WitchLifeUsed,
                !state.WitchDeathUsed, witchTurn,
                knowsWolfVictim ? wolfVictim?.TargetId : null, state.NightNumber) : null;
            var dayVote = state.Phase == GamePhase.CaptainElection || state.Phase == GamePhase.VillageVote;
            var tie = state.Phase == GamePhase.CaptainTieBreak;
            var scenePeriod = state.Phase == GamePhase.CaptainSuccession ?
                state.Continuation.ScenePeriod :
                state.Phase == GamePhase.PreDay || state.Phase == GamePhase.Day ||
                state.Phase == GamePhase.Result || dayVote || tie || state.Phase == GamePhase.Dawn
                    ? ScenePeriod.Day : ScenePeriod.Night;
            var day = state.Phase == GamePhase.PreDay || state.Phase == GamePhase.Day ||
                state.Phase == GamePhase.Result ||
                dayVote || tie || state.Phase == GamePhase.CaptainSuccession && scenePeriod == ScenePeriod.Day;
            var visible = day || wolfTurn || seerTurn || witchTurn
                ? Array.AsReadOnly(state.Participants.Where(p => p.Alive && p.Connected && p.Id != recipient)
                    .OrderBy(p => p.SeatIndex).Select(p => p.Id).ToArray())
                : Array.AsReadOnly(Array.Empty<Guid>());
            var publicVote = dayVote || tie;
            var canTie = tie && self.Alive && self.Connected && state.CaptainId == recipient;
            var canSucceed = state.Phase == GamePhase.CaptainSuccession && self.Connected &&
                state.Continuation?.OldCaptainId == recipient;
            var voting = wolfTurn || publicVote ? state.Voting : null;
            Guid ownChoice;
            var ownVote = voting != null && (wolfTurn || dayVote) && voting.Ballots.TryGetValue(recipient, out ownChoice)
                ? ownChoice : (Guid?)null;
            var ballots = voting == null ? Array.AsReadOnly(Array.Empty<GameBallot>()) :
                Array.AsReadOnly(voting.Ballots.OrderBy(b => state.Participants.First(p => p.Id == b.Key).SeatIndex)
                    .Select(b => new GameBallot(b.Key, b.Value)).ToArray());
            var targets = !(wolfTurn || seerTurn || witchTurn ||
                (dayVote && self.Alive && self.Connected) || canTie || canSucceed)
                ? Array.AsReadOnly(Array.Empty<Guid>()) :
                Array.AsReadOnly(state.Participants.Where(p => p.Alive && p.Connected &&
                    (seerTurn ? p.Id != recipient : witchTurn ?
                        (!state.WitchDeathUsed && !state.PendingDeaths.Any(d =>
                            d.NightNumber == state.NightNumber && d.TargetId == p.Id) ||
                         !state.WitchLifeUsed && wolfVictim?.TargetId == p.Id) :
                        canTie ? state.TieCandidates.Contains(p.Id) :
                        canSucceed || voting.EligibleTargets.Contains(p.Id)))
                    .OrderBy(p => p.SeatIndex).Select(p => p.Id).ToArray());
            return new GameView(state.SessionId, state.GameId, state.TurnId, sequence,
                state.PermissionEpoch, state.Phase, state.NightNumber, state.Deadline,
                clock.NowSeconds, recipient, self.Role, self.Camp,
                seats, partners, state.Phase != GamePhase.Result && (day || wolfTurn || seerTurn || witchTurn),
                state.Phase != GamePhase.Result && self.Alive && self.Connected &&
                    (day || wolfTurn || seerTurn || witchTurn),
                !day && !wolfTurn && !seerTurn && !witchTurn,
                wolfTurn || (dayVote && self.Alive && self.Connected) || canTie || canSucceed,
                wolfTurn || publicVote || canSucceed, ownVote,
                wolfResultAudience ? state.WolfResult : (Guid?)null, targets, ballots, visible,
                state.CaptainId, scenePeriod, state.Outcome,
                Array.AsReadOnly(state.Participants.Where(p => state.Winner.HasValue && p.Camp == state.Winner.Value)
                    .OrderBy(p => p.SeatIndex).Select(p => p.Id).ToArray()),
                Array.AsReadOnly(state.Participants.Where(p => state.Phase == GamePhase.Result && p.Alive)
                    .OrderBy(p => p.SeatIndex).Select(p => p.Id).ToArray()),
                seerTurn, state.SeerResultOwner == recipient ? state.SeerLastResult : null,
                state.Phase == GamePhase.RoleTransition ? state.PendingRole : (GamePhase?)null,
                witch);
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
                a.CanSendGaze == b.CanSendGaze && a.IsAsleep == b.IsAsleep &&
                a.CanVote == b.CanVote && a.CanObserveVote == b.CanObserveVote &&
                a.CanConsult == b.CanConsult && SameSeerResult(a.SeerLastResult, b.SeerLastResult) &&
                SameWitch(a.Witch, b.Witch) &&
                a.UpcomingRole == b.UpcomingRole &&
                a.OwnVote == b.OwnVote && a.WolfResult == b.WolfResult && a.CaptainId == b.CaptainId &&
                a.ScenePeriod == b.ScenePeriod && a.Outcome == b.Outcome &&
                SameIds(a.WinnerIds, b.WinnerIds) && SameIds(a.SurvivorIds, b.SurvivorIds) &&
                SameIds(a.EligibleTargets, b.EligibleTargets) && SameIds(a.VisiblePlayerIds, b.VisiblePlayerIds) &&
                SameBallots(a.Ballots, b.Ballots) && SameSeats(a.Seats, b.Seats) &&
                SameSeats(a.WolfPartners, b.WolfPartners);
        }
        static bool SameSeerResult(SeerResultView a, SeerResultView b) =>
            a == null || b == null ? a == b :
            a.TargetId == b.TargetId && a.Role == b.Role && a.NightNumber == b.NightNumber;
        static bool SameWitch(WitchView a, WitchView b) =>
            a == null || b == null ? a == b :
            a.LifeAvailable == b.LifeAvailable && a.DeathAvailable == b.DeathAvailable &&
            a.CanAct == b.CanAct && a.WolfVictimId == b.WolfVictimId &&
            a.NightNumber == b.NightNumber;
        static bool SameIds(System.Collections.Generic.IReadOnlyList<Guid> a,
            System.Collections.Generic.IReadOnlyList<Guid> b)
        { return a.Count == b.Count && !a.Where((id, i) => id != b[i]).Any(); }
        static bool SameBallots(System.Collections.Generic.IReadOnlyList<GameBallot> a,
            System.Collections.Generic.IReadOnlyList<GameBallot> b)
        { return a.Count == b.Count && !a.Where((vote, i) =>
            vote.VoterId != b[i].VoterId || vote.TargetId != b[i].TargetId).Any(); }
        static bool SameSeats(System.Collections.Generic.IReadOnlyList<GameSeat> a,
            System.Collections.Generic.IReadOnlyList<GameSeat> b)
        {
            if (a.Count != b.Count) return false;
            for (var i = 0; i < a.Count; i++)
                if (a[i].PlayerId != b[i].PlayerId || a[i].Name != b[i].Name ||
                    a[i].SeatIndex != b[i].SeatIndex || a[i].Alive != b[i].Alive ||
                    a[i].Connected != b[i].Connected || a[i].RevealedRole != b[i].RevealedRole ||
                    a[i].DeathReason != b[i].DeathReason) return false;
            return true;
        }
    }
}
