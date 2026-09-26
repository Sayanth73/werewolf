using System;

namespace Werewolf.Game
{
    public sealed class VoicePermissions
    {
        public bool CanSend { get; }
        public bool CanHear(Guid author) => false;
        public static VoicePermissions For(GameState state, Guid actor, bool connected, bool silenceAtNight)
            => new VoicePermissions();
        public static bool CanDeliver(GameState state, Guid author, Guid recipient, bool silenceAtNight)
            => false;
    }
}
