using System;
using System.Collections;
using System.Threading;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class VoiceCaptureLifecycleTests
    {
        sealed class Permission : IVoicePermission
        {
            public VoicePermissionStatus Status = VoicePermissionStatus.Authorized;
            public int Requests;
            public VoicePermissionStatus GetStatus() => Status;
            public VoicePermissionStatus RequestAtUserGesture() { Requests++; return Status; }
            public void CancelPending() { }
        }
        sealed class Clip : IVoiceClip
        {
            public int Frequency => 48000;
            public int Channels => 2;
            public int Frames => 48000;
            public bool GetData(float[] data, int offsetFrames)
            {
                for (int i = 0; i < data.Length; i++)
                    data[i] = (float)(.3 * Math.Sin(2 * Math.PI * 440 * (offsetFrames + i / 2) / Frequency));
                return true;
            }
        }
        sealed class Input : IVoiceInput
        {
            public int Position, Starts, Stops;
            public string[] Devices => new[] { "synthetic" };
            public void GetDeviceCaps(string device, out int minimum, out int maximum)
            { minimum = 0; maximum = 0; }
            public IVoiceClip Start(string device, int frequency) { Starts++; return new Clip(); }
            public int GetPosition(string device) => Position;
            public void Stop(string device) { Stops++; }
        }

        [UnityTest]
        public IEnumerator RealLobbyMenuButtonActivatesInjectedInputOnlyOnClick()
        {
            SceneManager.LoadScene("Campfire"); yield return null;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<MultiplayerBootstrap>();
            var input = new Input(); var permission = new Permission();
            bootstrap.VoiceControllerFactory = () => new VoiceController(permission, input);
            bootstrap.StartMultiplayer(); yield return null;
            var menu = bootstrap.Menu;
            Assert.That(menu.TryOpenCreate(), Is.True);
            menu.SetNickname("Host"); menu.SetAddress("127.0.0.1");
            Assert.That(menu.BeginHost(), Is.True);
            var until = DateTime.UtcNow.AddSeconds(10);
            while (menu.ScreenName == "Attente" && DateTime.UtcNow < until) yield return null;
            try
            {
                Assert.That(menu.ScreenName, Is.EqualTo("Salon"));
                Assert.That(input.Starts, Is.Zero);
                Assert.That(permission.Requests, Is.Zero);
                var button = Array.Find(menu.GetComponentsInChildren<Button>(), b =>
                    b.gameObject.name == "Contrôle du microphone");
                Assert.That(button, Is.Not.Null, "The real menu must own the activation gesture");
                Assert.That(button.GetComponent<LayoutElement>().preferredHeight, Is.GreaterThanOrEqualTo(44));
                button.onClick.Invoke();
                yield return null;
                Assert.That(bootstrap.VoiceController.LocalMicrophoneEnabled, Is.True);
                Assert.That(input.Starts, Is.EqualTo(1));
                button.onClick.Invoke();
                Assert.That(bootstrap.VoiceController.LocalMicrophoneEnabled, Is.False);
                Assert.That(input.Stops, Is.GreaterThan(0));
            }
            finally { bootstrap.Session.Dispose(); }
        }

        [UnityTest]
        public IEnumerator FakeInputCrossesCodecTlsAndRealAudioCallbackOnlyAfterGesture()
        {
            var host = new LobbySession(); var sender = new LobbySession();
            var opened = host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opened.IsCompleted) yield return null;
            if (opened.IsFaulted) throw opened.Exception;
            var joined = sender.JoinAsync(host.HostInvitation, "Sender", CancellationToken.None);
            var deadline = Time.realtimeSinceStartup + 10;
            while ((!joined.IsCompleted || sender.VoiceEpoch != host.VoiceEpoch) &&
                Time.realtimeSinceStartup < deadline)
            { host.Pump(); sender.Pump(); yield return null; }
            Assert.That(sender.State, Is.EqualTo(LobbyState.Joined));
            var owner = new GameObject("voice-capture-lifecycle");
            owner.AddComponent<AudioListener>();
            var playback = owner.AddComponent<VoicePlayback>();
            var input = new Input(); var permission = new Permission();
            var controller = new VoiceController(permission, input);
            var prefs = new LobbyUiPreferences(true);
            try
            {
                playback.Initialize(host.LocalPlayerId);
                playback.Reset(host.VoiceEpoch);
                host.VoiceReceived += (author, epoch, sequence, block) =>
                    playback.Enqueue(author, epoch, sequence, VoiceCodec.DecodeBlock(block));
                controller.Initialize(sender, prefs);
                for (int i = 0; i < 3; i++) { sender.Pump(); host.Pump(); controller.Tick(); yield return null; }
                Assert.That(input.Starts, Is.Zero, "Startup must not touch the microphone");
                controller.SetMicrophoneEnabled(true);
                deadline = Time.realtimeSinceStartup + 3;
                while (playback.ObservedNonzeroSamples == 0 && Time.realtimeSinceStartup < deadline)
                {
                    input.Position = (input.Position + 2400) % 48000;
                    sender.Pump(); host.Pump(); controller.Tick();
                    yield return null;
                }
                Assert.That(controller.CaptureActive, Is.True);
                Assert.That(playback.ObservedNonzeroSamples, Is.GreaterThan(0));
                permission.Status = VoicePermissionStatus.Denied;
                controller.Tick();
                Assert.That(controller.CaptureActive, Is.False);
                Assert.That(controller.StatusText, Does.Contain("refusé"));
                permission.Status = VoicePermissionStatus.Authorized;
                controller.SetMicrophoneEnabled(false);
                Assert.That(input.Stops, Is.GreaterThan(0));
                Assert.That(controller.CaptureActive, Is.False);
                Assert.That(controller.StatusText, Is.EqualTo("Micro coupé"));
            }
            finally
            { controller.Stop(); playback.Stop(); sender.Dispose(); host.Dispose(); UnityEngine.Object.Destroy(owner); }
        }

        [UnityTest]
        public IEnumerator MutePurgesLocalQueuedVoiceEvenWhenWriterWasHeld()
        {
            var host = new LobbySession(); var sender = new LobbySession();
            var opened = host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opened.IsCompleted) yield return null;
            if (opened.IsFaulted) throw opened.Exception;
            SemaphoreSlim held = null;
            try
            {
                var joined = sender.JoinAsync(host.HostInvitation, "Sender", CancellationToken.None);
                var deadline = DateTime.UtcNow.AddSeconds(10);
                while ((!joined.IsCompleted || sender.VoiceEpoch != host.VoiceEpoch) && DateTime.UtcNow < deadline)
                { host.Pump(); sender.Pump(); yield return null; }
                Assert.That(sender.State, Is.EqualTo(LobbyState.Joined));
                var peer = (TlsPeer)typeof(LobbySession).GetField("upstream",
                    BindingFlags.NonPublic | BindingFlags.Instance).GetValue(sender);
                held = (SemaphoreSlim)typeof(TlsPeer).GetField("writer",
                    BindingFlags.NonPublic | BindingFlags.Instance).GetValue(peer);
                Assert.That(held.Wait(0), Is.True);
                var heard = 0;
                host.VoiceReceived += (author, _, __, ___) => { if (author == sender.LocalPlayerId) heard++; };
                Assert.That(sender.TrySendVoice(new byte[VoiceWire.BlockBytes]), Is.True);
                Assert.That(peer.PendingVoiceCount, Is.EqualTo(1));
                sender.PurgeLocalVoiceSend();
                Assert.That(peer.PendingVoiceCount, Is.Zero);
                held.Release(); held = null;
                deadline = DateTime.UtcNow.AddMilliseconds(350);
                while (DateTime.UtcNow < deadline) { host.Pump(); sender.Pump(); yield return null; }
                Assert.That(heard, Is.Zero);
                Assert.That(sender.TrySendVoice(new byte[VoiceWire.BlockBytes]), Is.True);
                deadline = DateTime.UtcNow.AddSeconds(3);
                while (heard == 0 && DateTime.UtcNow < deadline)
                { host.Pump(); sender.Pump(); yield return null; }
                Assert.That(heard, Is.EqualTo(1));
            }
            finally { held?.Release(); sender.Dispose(); host.Dispose(); }
        }
    }
}
