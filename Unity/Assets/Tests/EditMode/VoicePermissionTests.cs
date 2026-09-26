using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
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
        public void PendingRequestWaitsForHumanDecisionBeyondThirtySeconds()
        {
            var backend = new Backend(); double now = 0;
            var permission = new VoicePermission(backend, () => now);
            permission.RequestAtUserGesture(); now = 31;
            Assert.That(permission.GetStatus(), Is.EqualTo(VoicePermissionStatus.Pending));
            Assert.That(permission.PendingSeconds, Is.GreaterThan(30));
            Assert.That(backend.Cancels, Is.Zero);
            backend.Complete(backend.RequestedToken, VoicePermissionStatus.Authorized);
            Assert.That(permission.GetStatus(), Is.EqualTo(VoicePermissionStatus.Authorized));
        }

        [Test]
        public void SeparateInstancesUseDistinctTokensOnSharedBackend()
        {
            var backend = new Backend();
            var first = new VoicePermission(backend);
            var second = new VoicePermission(backend);
            first.RequestAtUserGesture(); var old = backend.RequestedToken;
            second.RequestAtUserGesture(); var current = backend.RequestedToken;
            Assert.That(current, Is.Not.EqualTo(old));
            first.CancelPending();
            backend.Complete(old, VoicePermissionStatus.Authorized);
            Assert.That(second.GetStatus(), Is.EqualTo(VoicePermissionStatus.Pending));
            backend.Complete(current, VoicePermissionStatus.Authorized);
            Assert.That(second.GetStatus(), Is.EqualTo(VoicePermissionStatus.Authorized));
        }

        [Test]
        public void UnknownDesktopNeverReportsDeniedOrRequestsNativePopup()
        {
            var backend = new Backend { Status = VoicePermissionStatus.UnknownDesktop };
            var permission = new VoicePermission(backend);
            Assert.That(permission.RequestAtUserGesture(), Is.EqualTo(VoicePermissionStatus.UnknownDesktop));
            Assert.That(backend.Requests, Is.Zero);
        }

        [Test]
        public void ConsentBundleImportsOnMacButNotWindows()
        {
            var importer = AssetImporter.GetAtPath("Assets/Plugins/macOS/WerewolfVoicePermission.bundle") as PluginImporter;
            Assert.That(importer, Is.Not.Null);
            Assert.That(importer.GetCompatibleWithAnyPlatform(), Is.False);
            Assert.That(importer.GetCompatibleWithPlatform(BuildTarget.StandaloneOSX), Is.True);
            Assert.That(importer.GetCompatibleWithPlatform(BuildTarget.StandaloneWindows64), Is.False);
        }

        [Test]
        public void MacBuildHookWritesNonemptyMicrophoneUsageDescription()
        {
            var type = AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType("Werewolf.Phase01.Editor.Phase01Build"))
                .FirstOrDefault(candidate => candidate != null);
            Assert.That(type, Is.Not.Null);
            var hook = type.GetMethod("EnsureMacMicrophoneUsageDescription",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.That(hook, Is.Not.Null, "Mac packaging must explicitly write the usage key");
            var app = Path.Combine(Application.temporaryCachePath, "VoicePermissionPackagingTests.app");
            try
            {
                var contents = Path.Combine(app, "Contents");
                Directory.CreateDirectory(contents);
                File.WriteAllText(Path.Combine(contents, "Info.plist"),
                    "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                    "<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" " +
                    "\"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">" +
                    "<plist version=\"1.0\"><dict></dict></plist>");
                hook.Invoke(null, new object[] { app });
                var plist = File.ReadAllText(Path.Combine(contents, "Info.plist"));
                Assert.That(plist, Does.Contain("NSMicrophoneUsageDescription"));
                Assert.That(plist, Does.Contain("microphone"));
                using (var check = Process.Start(new ProcessStartInfo("/usr/bin/plutil",
                    "-lint \"" + Path.Combine(contents, "Info.plist") + "\"")
                { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true }))
                {
                    check.WaitForExit();
                    Assert.That(check.ExitCode, Is.Zero, check.StandardError.ReadToEnd());
                }
            }
            finally
            {
                if (Directory.Exists(app)) Directory.Delete(app, true);
            }
        }
    }
}
