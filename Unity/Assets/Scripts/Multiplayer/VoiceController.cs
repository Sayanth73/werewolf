using System;

namespace Werewolf.Multiplayer
{
    public sealed class VoiceController
    {
        public VoiceController(IVoicePermission permission = null, IVoiceInput input = null,
            Func<double> seconds = null) { }
        public bool LocalMicrophoneEnabled => false;
        public bool CaptureActive => false;
        public string StatusText => "Micro coupé";
        public void Initialize(LobbySession session, LobbyUiPreferences preferences) { }
        public void SetMicrophoneEnabled(bool enabled) { }
        public void SelectDevice(string device) { }
        public void Tick() { }
        public void Stop() { }
    }
}
