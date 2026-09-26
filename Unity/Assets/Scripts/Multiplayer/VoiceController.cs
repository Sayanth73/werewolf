using System;
using Werewolf.Game;

namespace Werewolf.Multiplayer
{
    public sealed class VoiceController
    {
        readonly IVoicePermission permission;
        readonly VoiceCapture capture;
        LobbySession session;
        LobbyUiPreferences preferences;
        string device;
        Guid sessionId;
        long epoch;
        int generation;
        bool enabled, stopped, failed, requiresGesture, waitingForPermission;
        public VoiceController(IVoicePermission permission = null, IVoiceInput input = null,
            Func<double> seconds = null)
        {
            this.permission = permission ?? new VoicePermission();
            capture = new VoiceCapture(input ?? new UnityVoiceInput(), seconds);
        }
        public bool LocalMicrophoneEnabled => enabled;
        public bool RequiresActivationGesture => requiresGesture;
        public bool CaptureActive => capture.Active && session?.LocalVoiceCanSend == true;
        public string StatusText
        {
            get
            {
                if (!enabled) return "Micro coupé";
                if (requiresGesture) return "Réactivez le micro pour confirmer son autorisation.";
                var access = permission.GetStatus();
                if (access == VoicePermissionStatus.Pending) return "Autorisation du micro en attente…";
                if (access == VoicePermissionStatus.Denied || access == VoicePermissionStatus.Restricted)
                    return "Accès au microphone refusé par le système. Vous pouvez continuer à écouter.";
                if (capture.NoDevice) return "Aucun microphone détecté. Vous pouvez continuer à écouter.";
                if (failed || capture.Failed) return "Micro indisponible. Vérifiez le périphérique et son autorisation.";
                if (session?.LocalVoiceCanSend != true)
                    return session?.PublicSnapshot?.SilenceVoiceAtNight == true &&
                        session.LocalGameView?.ScenePeriod == ScenePeriod.Night ?
                        "Micro activé — vocal coupé pendant la nuit" :
                        "Micro activé — canal momentanément fermé";
                return capture.Active ? "Micro actif" : "Activation du micro en cours…";
            }
        }
        public void Initialize(LobbySession owner, LobbyUiPreferences local)
        {
            StopCapture();
            session = owner; preferences = local;
            sessionId = Guid.Empty; epoch = 0; enabled = false; stopped = false;
            failed = false; requiresGesture = false; waitingForPermission = false;
        }
        public void SetMicrophoneEnabled(bool value)
        {
            if (stopped || session == null || session.State != LobbyState.Joined) return;
            if (!value)
            { enabled = false; failed = false; requiresGesture = false;
              waitingForPermission = false; permission.CancelPending(); StopCapture(); return; }
            enabled = true; failed = false; requiresGesture = false;
            var access = permission.GetStatus();
            if (access == VoicePermissionStatus.NotDetermined)
                access = permission.RequestAtUserGesture();
            waitingForPermission = access == VoicePermissionStatus.Pending;
        }
        public void SelectDevice(string selected)
        {
            if (device == selected) return;
            if (waitingForPermission)
            { permission.CancelPending(); waitingForPermission = false; requiresGesture = enabled; }
            device = selected; failed = false; StopCapture();
        }
        public void Tick()
        {
            if (stopped || session == null) return;
            if (session.State != LobbyState.Joined || session.SessionId == Guid.Empty)
            {
                if (enabled || capture.Active) StopCapture();
                permission.CancelPending();
                enabled = false; requiresGesture = false; waitingForPermission = false;
                sessionId = Guid.Empty; epoch = 0; return;
            }
            if (sessionId != session.SessionId)
            {
                if (sessionId != Guid.Empty)
                { permission.CancelPending(); StopCapture();
                  enabled = false; failed = false; requiresGesture = false;
                  waitingForPermission = false; }
                sessionId = session.SessionId; epoch = session.VoiceEpoch;
            }
            if (epoch != session.VoiceEpoch)
            {
                if (waitingForPermission)
                { permission.CancelPending(); waitingForPermission = false; requiresGesture = enabled; }
                StopCapture(); epoch = session.VoiceEpoch; failed = false;
            }
            if (!enabled || !session.LocalVoiceCanSend)
            { if (capture.Active || starting) StopCapture(); return; }
            if (requiresGesture) return;
            var access = permission.GetStatus();
            waitingForPermission = access == VoicePermissionStatus.Pending;
            if (access != VoicePermissionStatus.Authorized &&
                access != VoicePermissionStatus.UnknownDesktop)
            { if (capture.Active || starting) StopCapture(); return; }
            if (failed) return;
            if (!capture.Active && !capture.Failed && !starting)
            {
                starting = true;
                if (!capture.Start(device)) { failed = true; starting = false; return; }
            }
            var current = generation;
            capture.Tick(block =>
            {
                if (current == generation && enabled && session.LocalVoiceCanSend &&
                    session.VoiceEpoch == epoch) session.TrySendVoice(block);
            });
            if (capture.Failed) { failed = true; StopCapture(); }
        }
        bool starting;
        void StopCapture()
        {
            generation++;
            capture.Stop(); starting = false;
            session?.PurgeLocalVoiceSend();
        }
        public void Stop()
        {
            enabled = false; stopped = true; requiresGesture = false; waitingForPermission = false;
            permission.CancelPending(); StopCapture();
            session = null; preferences = null; sessionId = Guid.Empty;
        }
    }
}
