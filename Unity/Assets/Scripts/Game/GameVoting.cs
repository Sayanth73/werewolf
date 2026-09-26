using System;
using System.Collections.Generic;
using System.Linq;

namespace Werewolf.Game
{
    public enum GameVoteKind : byte { Wolves = 1, Election = 2, Village = 3 }
    public sealed class GameBallot
    {
        public Guid VoterId { get; }
        public Guid TargetId { get; }
        public GameBallot(Guid voterId, Guid targetId) { VoterId = voterId; TargetId = targetId; }
    }
    // One authority-owned ballot per eligible voter. The public projection selects its audience.
    public sealed class GameVoting
    {
        public GameVoteKind Kind { get; }
        public HashSet<Guid> EligibleVoters { get; }
        public HashSet<Guid> EligibleTargets { get; }
        public Dictionary<Guid, Guid> Ballots { get; } = new Dictionary<Guid, Guid>();
        public double Deadline { get; private set; }
        readonly double finalWindow;
        public GameVoting(GameVoteKind kind, IEnumerable<Guid> voters, IEnumerable<Guid> targets, double deadline)
        { Kind = kind; EligibleVoters = new HashSet<Guid>(voters); EligibleTargets = new HashSet<Guid>(targets);
          Deadline = deadline; finalWindow = kind == GameVoteKind.Wolves ? 10 : 20; }
        public bool ToggleChoice(Guid actor, Guid? target, bool newIntent, double now)
        {
            if (now >= Deadline || !EligibleVoters.Contains(actor)) return false;
            if (newIntent)
            {
                if (!target.HasValue || !EligibleTargets.Contains(target.Value)) return false;
                if (Ballots.TryGetValue(actor, out var existing) && existing == target.Value) return false;
                Ballots[actor] = target.Value;
            }
            else
            {
                if (target.HasValue || !Ballots.Remove(actor)) return false;
            }
            ShortenIfAllVoted(now);
            return true;
        }
        public void ShortenIfAllVoted(double now)
        {
            if (now < Deadline && EligibleVoters.Count > 0 && EligibleVoters.All(Ballots.ContainsKey))
                Deadline = Math.Min(Deadline, now + finalWindow);
        }
        public bool RemovePlayer(Guid id)
        {
            var changed = EligibleVoters.Remove(id) | EligibleTargets.Remove(id) | Ballots.Remove(id);
            foreach (var voter in Ballots.Where(b => b.Value == id).Select(b => b.Key).ToArray())
            { Ballots.Remove(voter); changed = true; }
            return changed;
        }
        public Guid? Resolve(IGameRandom random, Func<Guid, bool> isWolf)
        {
            var valid = Ballots.Values.Where(EligibleTargets.Contains).GroupBy(id => id)
                .Select(group => new { Id = group.Key, Count = group.Count() }).ToArray();
            if (valid.Length == 0) return null;
            var max = valid.Max(v => v.Count);
            var leaders = valid.Where(v => v.Count == max).Select(v => v.Id).ToArray();
            if (leaders.Length == 1) return leaders[0];
            var nonWolves = leaders.Where(id => !isWolf(id)).ToArray();
            return nonWolves.Length == 0 ? (Guid?)null : nonWolves[random.NextExclusive(nonWolves.Length)];
        }
        public Guid[] Leaders()
        {
            var groups = Ballots.Values.Where(EligibleTargets.Contains).GroupBy(id => id)
                .Select(g => new { Id = g.Key, Count = g.Count() }).ToArray();
            if (groups.Length == 0) return Array.Empty<Guid>();
            var max = groups.Max(g => g.Count);
            return groups.Where(g => g.Count == max).Select(g => g.Id).OrderBy(id => id).ToArray();
        }
    }
}
