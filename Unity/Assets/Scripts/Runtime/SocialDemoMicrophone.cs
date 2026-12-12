using UnityEngine;
using UnityEngine.InputSystem;
using Werewolf.Multiplayer;

namespace Werewolf.Phase01
{
    // Offline art demo only. Ref04 §§1–2,5,8: visual speech does not grant
    // in-game visibility or voice rights; the Minecraft plugin has no microphone.
    public sealed class SocialDemoMicrophone : MonoBehaviour
    {
        AvatarExpression avatar;
        AvatarExpression localBody;
        readonly IVoicePermission permission = new VoicePermission();
        VoiceCapture capture;
        float speechLevel;
        float lastBlockAt;
        bool muted, wantsCapture, captureReadyLogged;

        public bool IsMuted => muted;
        public bool Capturing => capture != null && capture.Active;
        public bool PermissionDenied { get; private set; }

        public void Configure(AvatarExpression avatar, AvatarExpression localBody)
        {
            StopCapture();
            this.avatar = avatar;
            this.localBody = localBody;
            PermissionDenied = false;
            if (isActiveAndEnabled && avatar != null && !muted) BeginCapture();
        }

        void OnEnable()
        {
            if (avatar != null && !muted) BeginCapture();
        }

        void Update()
        {
            if (Keyboard.current?.mKey.wasPressedThisFrame == true)
            {
                muted = !muted;
                Debug.Log(muted ? "SOCIAL_DEMO_MIC_MUTED" : "SOCIAL_DEMO_MIC_UNMUTED");
                if (muted) StopCapture();
                else BeginCapture();
            }

            if (muted || avatar == null || !wantsCapture) return;
            if (capture == null)
            {
                PollPermission();
                return;
            }
            capture.Tick(OnVoiceBlock);
            if (capture.Failed)
            {
                Debug.LogWarning("SOCIAL_DEMO_MIC_CAPTURE_FAILED");
                StopCapture();
                return;
            }
            if (capture.Active && !captureReadyLogged)
            {
                captureReadyLogged = true;
                Debug.Log("SOCIAL_DEMO_MIC_READY");
            }

            // Capture stalls and silences must close the mouth without replaying audio.
            if (Time.unscaledTime - lastBlockAt > 0.1f)
                speechLevel = VoiceSpeechEnvelope.Follow(speechLevel, 0);
            ApplySpeech(speechLevel);
        }

        void BeginCapture()
        {
            if (avatar == null || muted || !isActiveAndEnabled || wantsCapture) return;
            PermissionDenied = false;
            wantsCapture = true;
            var status = permission.GetStatus();
            if (status == VoicePermissionStatus.NotDetermined)
                permission.RequestAtUserGesture();
            PollPermission();
        }

        void PollPermission()
        {
            var status = permission.GetStatus();
            if (status == VoicePermissionStatus.Pending) return;
            // The native macOS backend must explicitly authorize capture. The
            // editor and Windows use the same UnknownDesktop fallback as VoiceController.
            if (status != VoicePermissionStatus.Authorized &&
                !(status == VoicePermissionStatus.UnknownDesktop &&
                    Application.platform != RuntimePlatform.OSXPlayer))
            {
                PermissionDenied = status == VoicePermissionStatus.Denied ||
                    status == VoicePermissionStatus.Restricted;
                Debug.LogWarning("SOCIAL_DEMO_MIC_PERMISSION_" + status);
                wantsCapture = false;
                return;
            }
            capture = new VoiceCapture(new UnityVoiceInput());
            if (!capture.Start(null))
            {
                Debug.LogWarning(capture.NoDevice ?
                    "SOCIAL_DEMO_MIC_NO_DEVICE" : "SOCIAL_DEMO_MIC_START_FAILED");
                capture.Stop();
                capture = null;
                wantsCapture = false;
                return;
            }
            captureReadyLogged = false;
            lastBlockAt = Time.unscaledTime;
        }

        void OnVoiceBlock(byte[] block)
        {
            // Decode only to measure the local mouth envelope; never play or send it.
            var pcm = VoiceCodec.DecodeBlock(block);
            speechLevel = VoiceSpeechEnvelope.Follow(speechLevel,
                VoiceSpeechEnvelope.FromPcm(pcm));
            lastBlockAt = Time.unscaledTime;
        }

        void ApplySpeech(float level)
        {
            if (avatar != null) avatar.SetSpeech(level);
            if (localBody != null && localBody != avatar) localBody.SetSpeech(level);
        }

        void StopCapture()
        {
            wantsCapture = false;
            permission.CancelPending();
            capture?.Stop();
            capture = null;
            captureReadyLogged = false;
            speechLevel = 0;
            ApplySpeech(0);
        }

        void OnDisable() => StopCapture();
        void OnDestroy() => StopCapture();
    }
}
