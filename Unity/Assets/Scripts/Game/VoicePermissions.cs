using System;
using System.Linq;

namespace Werewolf.Game
{
    public sealed class VoicePermissions
    {
        public bool CanSend { get; }
        private readonly GameState state;
        private readonly Guid recipient;
        private readonly bool silenceAtNight;
        private VoicePermissions(GameState state, Guid recipient, bool canSend, bool silenceAtNight)
        { this.state = state; this.recipient = recipient; CanSend = canSend; this.silenceAtNight = silenceAtNight; }
        public bool CanHear(Guid author) => CanDeliver(state, author, recipient, silenceAtNight);
        public static bool IsNight(GameState state) => state != null && state.Phase != GamePhase.Result &&
            (state.Phase == GamePhase.CaptainSuccession
                ? state.Continuation?.ScenePeriod == ScenePeriod.Night
                : state.Phase == GamePhase.FirstNight || state.Phase == GamePhase.NightAnnouncement ||
                  state.Phase == GamePhase.RoleTransition || state.Phase == GamePhase.Seer ||
                  state.Phase == GamePhase.Wolves || state.Phase == GamePhase.Witch ||
                  state.Phase == GamePhase.NightEndTransition);
        public static VoicePermissions For(GameState state, Guid actor, bool connected, bool silenceAtNight)
        {
            if (state == null) return new VoicePermissions(null, actor, connected, false);
            var self = state.Participants.FirstOrDefault(p => p.Id == actor);
            var canSend = connected && self?.Connected == true &&
                (state.Phase == GamePhase.Result || !self.Alive || !silenceAtNight || !IsNight(state));
            return new VoicePermissions(state, actor, canSend, silenceAtNight);
        }
        public static bool CanDeliver(GameState state, Guid author, Guid recipient, bool silenceAtNight)
        {
            if (author == recipient || author == Guid.Empty || recipient == Guid.Empty || state == null) return false;
            var sender = state.Participants.FirstOrDefault(p => p.Id == author);
            var listener = state.Participants.FirstOrDefault(p => p.Id == recipient);
            if (sender?.Connected != true || listener?.Connected != true) return false;
            if (state.Phase == GamePhase.Result) return true;
            if (!sender.Alive) return !listener.Alive;
            if (silenceAtNight && IsNight(state)) return false;
            return true;
        }
    }
}
