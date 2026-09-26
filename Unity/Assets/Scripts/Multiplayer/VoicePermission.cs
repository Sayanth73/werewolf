using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Werewolf.Multiplayer
{
    public enum VoicePermissionStatus { NotDetermined, Pending, Authorized, Denied, Restricted, UnknownDesktop }

    public interface IVoicePermission
    {
        VoicePermissionStatus GetStatus();
        VoicePermissionStatus RequestAtUserGesture();
        void CancelPending();
    }

    public interface IVoicePermissionBackend
    {
        VoicePermissionStatus GetStatus();
        void Request(long token);
        bool TryPoll(out long token, out VoicePermissionStatus status);
        void Cancel(long token);
    }

    public sealed class VoicePermission : IVoicePermission
    {
        readonly IVoicePermissionBackend backend;
        readonly Func<double> seconds;
        long nextToken;
        long pendingToken;
        double requestedAt;
        VoicePermissionStatus status;

        public VoicePermission(IVoicePermissionBackend backend = null, Func<double> seconds = null)
        {
            this.backend = backend ?? new DesktopVoicePermissionBackend();
            this.seconds = seconds ?? (() => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency);
            status = this.backend.GetStatus();
        }

        // Called from Unity's main thread. Native completion never calls into managed code.
        public VoicePermissionStatus GetStatus()
        {
            if (pendingToken == 0)
                return status = backend.GetStatus();
            long token;
            VoicePermissionStatus result;
            if (backend.TryPoll(out token, out result) && token == pendingToken)
            {
                pendingToken = 0;
                status = result;
            }
            if (pendingToken != 0 && seconds() - requestedAt >= 2.0)
            {
                backend.Cancel(pendingToken);
                pendingToken = 0;
                status = VoicePermissionStatus.UnknownDesktop;
            }
            return status;
        }

        public VoicePermissionStatus RequestAtUserGesture()
        {
            var current = GetStatus();
            if (pendingToken != 0 || current != VoicePermissionStatus.NotDetermined)
                return current;
            pendingToken = ++nextToken;
            requestedAt = seconds();
            status = VoicePermissionStatus.Pending;
            backend.Request(pendingToken);
            return status;
        }

        public void CancelPending()
        {
            if (pendingToken == 0) return;
            backend.Cancel(pendingToken);
            pendingToken = 0;
            status = backend.GetStatus();
        }
    }

    internal sealed class DesktopVoicePermissionBackend : IVoicePermissionBackend
    {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        const string Library = "WerewolfVoicePermission";
        [DllImport(Library, EntryPoint = "ww_voice_authorization_status")]
        static extern int NativeStatus();
        [DllImport(Library, EntryPoint = "ww_voice_request")]
        static extern void NativeRequest(ulong token);
        [DllImport(Library, EntryPoint = "ww_voice_poll")]
        static extern int NativePoll(out ulong token, out int status);
        [DllImport(Library, EntryPoint = "ww_voice_cancel")]
        static extern void NativeCancel(ulong token);
#endif

        static VoicePermissionStatus FromMac(int value)
        {
            switch (value)
            {
                case 0: return VoicePermissionStatus.NotDetermined;
                case 1: return VoicePermissionStatus.Restricted;
                case 2: return VoicePermissionStatus.Denied;
                case 3: return VoicePermissionStatus.Authorized;
                default: return VoicePermissionStatus.UnknownDesktop;
            }
        }

        public VoicePermissionStatus GetStatus()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            return FromMac(NativeStatus());
#else
            return VoicePermissionStatus.UnknownDesktop;
#endif
        }
        public void Request(long token)
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            NativeRequest((ulong)token);
#endif
        }
        public bool TryPoll(out long token, out VoicePermissionStatus status)
        {
            token = 0; status = VoicePermissionStatus.UnknownDesktop;
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            ulong nativeToken; int nativeStatus;
            if (NativePoll(out nativeToken, out nativeStatus) == 0) return false;
            token = (long)nativeToken;
            status = FromMac(nativeStatus);
            return true;
#else
            return false;
#endif
        }
        public void Cancel(long token)
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            NativeCancel((ulong)token);
#endif
        }
    }
}
