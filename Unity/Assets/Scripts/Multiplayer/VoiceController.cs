using System;
using System.Diagnostics;
using System.Threading;
using UnityEngine;
using Werewolf.Game;

namespace Werewolf.Multiplayer
{
    public sealed class VoiceController
    {
        readonly IVoicePermission permission;
        readonly VoiceCapture capture;
        readonly IVoiceInput input;
        LobbySession session;
        LobbyUiPreferences preferences;
        string device;
        Guid sessionId;
        long epoch;
        int generation;
        bool enabled, stopped, failed, requiresGesture, waitingForPermission;
        float speechLevel;
        long lastSpeechTicks;
        // Local capture energy from blocks accepted for voice sending in the current epoch.
        public float SpeechLevel
        {
            get
            {
                if (!enabled || stopped || failed || requiresGesture || !capture.Active ||
                    session == null || session.State != LobbyState.Joined ||
                    session.SessionId != sessionId || session.VoiceEpoch != epoch ||
                    !session.LocalVoiceCanSend || permission.GetStatus() != VoicePermissionStatus.Authorized &&
                    !(permission.GetStatus() == VoicePermissionStatus.UnknownDesktop &&
                      Application.platform != RuntimePlatform.OSXPlayer)) return 0f;
                var at = Volatile.Read(ref lastSpeechTicks);
                return at != 0 && Stopwatch.GetTimestamp() - at <= Stopwatch.Frequency / 10 ?
                    Volatile.Read(ref speechLevel) : 0f;
            }
        }
        public VoiceController(IVoicePermission permission = null, IVoiceInput input = null,
            Func<double> seconds = null)
        {
            this.permission = permission ?? new VoicePermission();
            this.input = input ?? new UnityVoiceInput();
            capture = new VoiceCapture(this.input, seconds);
        }
        public string SelectedDevice => device ?? "";
        public string[] AvailableDevices
        {
            get { try { return (string[])(input.Devices?.Clone() ?? Array.Empty<string>()); }
                catch (Exception) { return Array.Empty<string>(); } }
        }
        public bool LocalMicrophoneEnabled => enabled;
        public bool NeedsActivationRetry => enabled && (requiresGesture || failed || capture.Failed ||
            permission.GetStatus() == VoicePermissionStatus.Denied ||
            permission.GetStatus() == VoicePermissionStatus.Restricted ||
            permission.GetStatus() == VoicePermissionStatus.UnknownDesktop &&
                Application.platform == RuntimePlatform.OSXPlayer);
        public bool RequiresActivationGesture => requiresGesture;
        public bool CaptureActive => capture.Active && !failed && session?.LocalVoiceCanSend == true &&
            (string.IsNullOrEmpty(device) || Array.IndexOf(AvailableDevices, device) >= 0);
        public string StatusText
        {
            get
            {
                if (!enabled) return session?.PublicSnapshot?.SilenceVoiceAtNight == true &&
                    session.LocalGameView?.ScenePeriod == ScenePeriod.Night &&
                    session.LocalVoiceCanSend == false ?
                    "Micro coupé — vocal coupé pendant la nuit" : "Micro coupé";
                var access = permission.GetStatus();
                if (access == VoicePermissionStatus.Pending) return "Autorisation du micro en attente…";
                if (access == VoicePermissionStatus.Denied || access == VoicePermissionStatus.Restricted)
                    return Application.platform == RuntimePlatform.OSXPlayer ?
                        "Accès au microphone refusé sur macOS. Autorisez-le dans Confidentialité et sécurité, puis réessayez. Vous pouvez continuer à écouter." :
                        "Accès au microphone refusé par le système. Autorisez-le dans les réglages de confidentialité, puis réessayez. Vous pouvez continuer à écouter.";
                if (capture.NoDevice) return "Aucun microphone détecté. Vous pouvez continuer à écouter.";
                if (!string.IsNullOrEmpty(device) && Array.IndexOf(AvailableDevices, device) < 0)
                    return "Ce microphone n’est plus disponible. Choisissez un autre périphérique dans Réglages audio.";
                if (access == VoicePermissionStatus.UnknownDesktop && Application.platform == RuntimePlatform.OSXPlayer)
                    return "Autorisation du micro indisponible sur ce Mac. Vérifiez les réglages de macOS, puis réessayez.";
                if (access == VoicePermissionStatus.NotDetermined)
                    return "Autorisation du micro non confirmée. Réessayez l’activation.";
                if (requiresGesture) return "Réactivez le micro pour confirmer son autorisation.";
                if (failed || capture.Failed) return "Activation échouée. Vérifiez le périphérique et son autorisation, puis réessayez. Vous pouvez continuer à écouter.";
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
            device = local?.InputDeviceId ?? "";
            sessionId = Guid.Empty; epoch = 0; enabled = false; stopped = false;
            failed = false; requiresGesture = false; waitingForPermission = false;
        }
        public void SetMicrophoneEnabled(bool value)
        {
            if (stopped || session == null || session.State != LobbyState.Joined) return;
            if (!value)
            { enabled = false; failed = false; requiresGesture = false;
              waitingForPermission = false; permission.CancelPending(); StopCapture(); return; }
            if (failed || capture.Failed) StopCapture();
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
            if (preferences != null && preferences.InputDeviceId != (selected ?? ""))
                preferences.SetInputDevice(selected ?? "");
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
                // Never reinterpret samples from the old capture during the transition tick.
                return;
            }
            if (!enabled || !session.LocalVoiceCanSend)
            { if (capture.Active || starting) StopCapture(); return; }
            if (requiresGesture) return;
            if (!string.IsNullOrEmpty(device) && Array.IndexOf(AvailableDevices, device) < 0)
            { failed = true; if (capture.Active || starting) StopCapture(); return; }
            var access = permission.GetStatus();
            waitingForPermission = access == VoicePermissionStatus.Pending;
            if (access != VoicePermissionStatus.Authorized &&
                !(access == VoicePermissionStatus.UnknownDesktop && Application.platform != RuntimePlatform.OSXPlayer))
            {
                if (access == VoicePermissionStatus.NotDetermined ||
                    access == VoicePermissionStatus.Denied || access == VoicePermissionStatus.Restricted ||
                    access == VoicePermissionStatus.UnknownDesktop && Application.platform == RuntimePlatform.OSXPlayer)
                    requiresGesture = true;
                if (capture.Active || starting) StopCapture(); return;
            }
            if (failed) return;
            if (!capture.Active && !capture.Failed && !starting)
            {
                if (string.IsNullOrEmpty(device) && AvailableDevices.Length > 0)
                {
                    device = AvailableDevices[0];
                    preferences?.SetInputDevice(device);
                }
                starting = true;
                if (!capture.Start(device)) { failed = true; starting = false; return; }
            }
            var current = generation;
            var sentBlock = false;
            capture.Tick(block =>
            {
                if (current == generation && enabled && session.LocalVoiceCanSend &&
                    session.VoiceEpoch == epoch && session.TrySendVoice(block))
                {
                    // Decode the accepted 20 ms block once; no work is added to the audio callback.
                    var measured = VoiceSpeechEnvelope.FromPcm(VoiceCodec.DecodeBlock(block));
                    Volatile.Write(ref speechLevel, VoiceSpeechEnvelope.Follow(speechLevel, measured));
                    sentBlock = true;
                }
            });
            if (capture.Failed) { failed = true; StopCapture(); }
            else if (sentBlock) Volatile.Write(ref lastSpeechTicks, Stopwatch.GetTimestamp());
        }
        bool starting;
        void StopCapture()
        {
            generation++;
            Volatile.Write(ref speechLevel, 0f);
            Volatile.Write(ref lastSpeechTicks, 0);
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
