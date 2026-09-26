using System;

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
        public VoicePermission(IVoicePermissionBackend backend = null, Func<double> seconds = null) { }
        public VoicePermissionStatus GetStatus() => VoicePermissionStatus.UnknownDesktop;
        public VoicePermissionStatus RequestAtUserGesture() => VoicePermissionStatus.UnknownDesktop;
        public void CancelPending() { }
    }
}
