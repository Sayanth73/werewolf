using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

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
        static long nextToken;
        long pendingToken;
        double requestedAt;
        VoicePermissionStatus status;

        public VoicePermission(IVoicePermissionBackend backend = null, Func<double> seconds = null)
        {
            this.backend = backend ?? new DesktopVoicePermissionBackend();
            this.seconds = seconds ?? (() => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency);
            status = this.backend.GetStatus();
        }

        public double PendingSeconds => pendingToken == 0 ? 0 : Math.Max(0, seconds() - requestedAt);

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
            return status;
        }

        public VoicePermissionStatus RequestAtUserGesture()
        {
            var current = GetStatus();
            if (pendingToken != 0 || current != VoicePermissionStatus.NotDetermined)
                return current;
            pendingToken = Interlocked.Increment(ref nextToken);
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
        long activeRequestToken, failedRequestToken;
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
            try { return FromMac(NativeStatus()); }
            catch (Exception) { return VoicePermissionStatus.UnknownDesktop; }
#else
            return VoicePermissionStatus.UnknownDesktop;
#endif
        }
        public void Request(long token)
        {
            activeRequestToken = token;
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            try { NativeRequest((ulong)token); } catch (Exception) { failedRequestToken = token; }
#endif
        }
        public bool TryPoll(out long token, out VoicePermissionStatus status)
        {
            token = 0; status = VoicePermissionStatus.UnknownDesktop;
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if (failedRequestToken != 0)
            { token = failedRequestToken; failedRequestToken = activeRequestToken = 0; return true; }
            ulong nativeToken; int nativeStatus;
            try { if (NativePoll(out nativeToken, out nativeStatus) == 0) return false; }
            catch (Exception)
            { token = activeRequestToken; activeRequestToken = 0;
              status = VoicePermissionStatus.UnknownDesktop; return token != 0; }
            token = (long)nativeToken;
            if (token == activeRequestToken) activeRequestToken = 0;
            status = FromMac(nativeStatus);
            return true;
#else
            return false;
#endif
        }
        public void Cancel(long token)
        {
            if (activeRequestToken == token) activeRequestToken = 0;
            if (failedRequestToken == token) failedRequestToken = 0;
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            try { NativeCancel((ulong)token); } catch (Exception) { }
#endif
        }
    }
}
