using System;
using System.Collections;
using System.Reflection;
using System.Threading;
using NUnit.Framework;
using UnityEngine.TestTools;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class VoiceSpeechCaptureTests
    {
        sealed class Permission : IVoicePermission
        {
            public VoicePermissionStatus Status = VoicePermissionStatus.Authorized;
            public VoicePermissionStatus GetStatus() => Status;
            public VoicePermissionStatus RequestAtUserGesture() => Status;
            public void CancelPending() { }
        }

        sealed class Clip : IVoiceClip
        {
            public int Frequency => 48000;
            public int Channels => 1;
            public int Frames => 48000;
            public bool GetData(float[] data, int offsetFrames)
            {
                for (var i = 0; i < data.Length; i++)
                    data[i] = (float)(0.4 * Math.Sin(2 * Math.PI * 440 * (offsetFrames + i) / Frequency));
                return true;
            }
        }

        sealed class Input : IVoiceInput
        {
            public int Position;
            public string[] Devices => new[] { "synthetic" };
            public void GetDeviceCaps(string device, out int minimum, out int maximum)
            { minimum = 0; maximum = 0; }
            public IVoiceClip Start(string device, int frequency)
            { Position = 0; return new Clip(); }
            public int GetPosition(string device) => Position;
            public void Stop(string device) { }
        }

        [UnityTest]
        public IEnumerator AcceptedCaptureClosesOnPermissionMuteAndEpochChange()
        {
            var session = new LobbySession(); var permission = new Permission(); var input = new Input();
            var controller = new VoiceController(permission, input);
            try
            {
                var opened = session.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                while (!opened.IsCompleted) yield return null;
                if (opened.IsFaulted) throw opened.Exception;
                var preferences = new LobbyUiPreferences(true);
                preferences.SetInputDevice("synthetic");
                controller.Initialize(session, preferences);
                Assert.That(controller.SpeechLevel, Is.Zero);
                controller.SetMicrophoneEnabled(true);
                controller.Tick();
                input.Position = 4800;
                controller.Tick();
                Assert.That(controller.SpeechLevel, Is.GreaterThan(0f),
                    "capture=" + controller.CaptureActive + " canSend=" + session.LocalVoiceCanSend +
                    " status=" + controller.StatusText);
                permission.Status = VoicePermissionStatus.Denied;
                Assert.That(controller.SpeechLevel, Is.Zero, "revocation must close before the next Tick");
                controller.Tick();
                permission.Status = VoicePermissionStatus.Authorized;
                controller.SetMicrophoneEnabled(true);
                controller.Tick();
                input.Position = 9600;
                controller.Tick();
                Assert.That(controller.SpeechLevel, Is.GreaterThan(0f));
                controller.SetMicrophoneEnabled(false);
                Assert.That(controller.SpeechLevel, Is.Zero);
                controller.SetMicrophoneEnabled(true);
                input.Position = 0;
                controller.Tick();
                input.Position = 4800;
                controller.Tick();
                Assert.That(controller.SpeechLevel, Is.GreaterThan(0f));
                typeof(LobbySession).GetMethod("ResetVoice", BindingFlags.NonPublic |
                    BindingFlags.Instance).Invoke(session, new object[] { true });
                Assert.That(controller.SpeechLevel, Is.Zero, "old-epoch audio cannot animate");
                controller.Tick();
                Assert.That(controller.SpeechLevel, Is.Zero);
                controller.Stop();
                Assert.That(controller.SpeechLevel, Is.Zero);
            }
            finally { controller.Stop(); session.Dispose(); }
        }
    }
}
