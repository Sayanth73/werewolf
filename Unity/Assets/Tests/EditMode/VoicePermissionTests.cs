using System;
using NUnit.Framework;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class VoicePermissionTests
    {
        sealed class Backend : IVoicePermissionBackend
        {
            public VoicePermissionStatus Status = VoicePermissionStatus.NotDetermined;
            public int Requests;
            public long RequestedToken;
            public long PolledToken;
            public VoicePermissionStatus PolledStatus;
            public bool HasResult;
            public int Cancels;
            public VoicePermissionStatus GetStatus() => Status;
            public void Request(long token) { Requests++; RequestedToken = token; }
            public bool TryPoll(out long token, out VoicePermissionStatus status)
            {
                token = PolledToken; status = PolledStatus;
                if (!HasResult) return false;
                HasResult = false; return true;
            }
            public void Cancel(long token) { Cancels++; }
            public void Complete(long token, VoicePermissionStatus status)
            { PolledToken = token; PolledStatus = status; HasResult = true; Status = status; }
        }

        [Test]
        public void ConstructionAndStatusNeverRequestAccess()
        {
            var backend = new Backend();
            var permission = new VoicePermission(backend);
            Assert.That(permission.GetStatus(), Is.EqualTo(VoicePermissionStatus.NotDetermined));
            Assert.That(backend.Requests, Is.Zero);
        }

        [Test]
        public void ExplicitGestureCoalescesRequestsAndPublishesResultOnPoll()
        {
            var backend = new Backend();
            var permission = new VoicePermission(backend);
            Assert.That(permission.RequestAtUserGesture(), Is.EqualTo(VoicePermissionStatus.Pending));
            Assert.That(permission.RequestAtUserGesture(), Is.EqualTo(VoicePermissionStatus.Pending));
            Assert.That(backend.Requests, Is.EqualTo(1));
            backend.Complete(backend.RequestedToken, VoicePermissionStatus.Authorized);
            Assert.That(permission.GetStatus(), Is.EqualTo(VoicePermissionStatus.Authorized));
        }

        [Test]
        public void CancelledCallbackCannotAuthorizeNewRequest()
        {
            var backend = new Backend();
            var permission = new VoicePermission(backend);
            permission.RequestAtUserGesture();
            var oldToken = backend.RequestedToken;
            permission.CancelPending();
            Assert.That(backend.Cancels, Is.EqualTo(1));
            permission.RequestAtUserGesture();
            Assert.That(backend.RequestedToken, Is.Not.EqualTo(oldToken));
            backend.Complete(oldToken, VoicePermissionStatus.Authorized);
            Assert.That(permission.GetStatus(), Is.EqualTo(VoicePermissionStatus.Pending));
        }

        [Test]
        public void PendingRequestTimesOutWithoutInventingDenial()
        {
            var backend = new Backend(); double now = 0;
            var permission = new VoicePermission(backend, () => now);
            permission.RequestAtUserGesture(); now = 2.1;
            Assert.That(permission.GetStatus(), Is.EqualTo(VoicePermissionStatus.UnknownDesktop));
            Assert.That(backend.Cancels, Is.EqualTo(1));
        }

        [Test]
        public void UnknownDesktopNeverReportsDeniedOrRequestsNativePopup()
        {
            var backend = new Backend { Status = VoicePermissionStatus.UnknownDesktop };
            var permission = new VoicePermission(backend);
            Assert.That(permission.RequestAtUserGesture(), Is.EqualTo(VoicePermissionStatus.UnknownDesktop));
            Assert.That(backend.Requests, Is.Zero);
        }
    }
}
