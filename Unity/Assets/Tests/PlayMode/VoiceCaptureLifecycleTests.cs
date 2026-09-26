using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
        static LobbyUiPreferences SyntheticPreferences()
        { var preferences = new LobbyUiPreferences(true); preferences.SetInputDevice("synthetic"); return preferences; }
        sealed class Permission : IVoicePermission
        {
            public VoicePermissionStatus Status = VoicePermissionStatus.Authorized;
            public int Requests, Cancels;
            public VoicePermissionStatus GetStatus() => Status;
            public VoicePermissionStatus RequestAtUserGesture() { Requests++; return Status; }
            public void CancelPending()
            { Cancels++; if (Status == VoicePermissionStatus.Pending) Status = VoicePermissionStatus.NotDetermined; }
        }
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }
        sealed class Random : IGameRandom { public int NextExclusive(int upperBound) => 0; }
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
                bootstrap.VoiceController.SelectDevice("synthetic");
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
            var prefs = SyntheticPreferences();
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
                controller.Tick();
                Assert.That(controller.RequiresActivationGesture, Is.True);
                Assert.That(input.Starts, Is.EqualTo(1),
                    "Changing desktop privacy settings alone cannot restart a denied microphone");
                controller.SetMicrophoneEnabled(true); controller.Tick();
                Assert.That(input.Starts, Is.EqualTo(2));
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

        [UnityTest]
        public IEnumerator PendingPermissionAfterMuteCannotRestartCapture()
        {
            var host = new LobbySession();
            var opening = host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            var input = new Input(); var permission = new Permission { Status = VoicePermissionStatus.Pending };
            var controller = new VoiceController(permission, input);
            try
            {
                controller.Initialize(host, SyntheticPreferences());
                controller.Tick();
                controller.SetMicrophoneEnabled(true);
                controller.Tick();
                Assert.That(input.Starts, Is.Zero);
                controller.SetMicrophoneEnabled(false);
                Assert.That(permission.Cancels, Is.GreaterThan(0));
                permission.Status = VoicePermissionStatus.Authorized; // stale native completion
                for (var i = 0; i < 3; i++) { controller.Tick(); yield return null; }
                Assert.That(controller.LocalMicrophoneEnabled, Is.False);
                Assert.That(input.Starts, Is.Zero);
            }
            finally { controller.Stop(); host.Dispose(); }
        }

        [UnityTest]
        public IEnumerator DeviceOrEpochChangeInvalidatesPendingActivation()
        {
            var host = new LobbySession();
            var opening = host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            var input = new Input(); var permission = new Permission { Status = VoicePermissionStatus.Pending };
            var controller = new VoiceController(permission, input);
            try
            {
                var preferences = SyntheticPreferences(); preferences.SetInputDevice("");
                controller.Initialize(host, preferences); controller.Tick();
                controller.SetMicrophoneEnabled(true); controller.Tick();
                controller.SelectDevice("synthetic");
                Assert.That(controller.RequiresActivationGesture, Is.True);
                permission.Status = VoicePermissionStatus.Authorized; // cancelled completion
                controller.Tick();
                Assert.That(input.Starts, Is.Zero);
                controller.SetMicrophoneEnabled(true); input.Position = 2400; controller.Tick();
                Assert.That(controller.CaptureActive, Is.True);
                controller.SetMicrophoneEnabled(false);
                var priorStarts = input.Starts;
                permission.Status = VoicePermissionStatus.Pending;
                controller.SetMicrophoneEnabled(true); controller.Tick();
                Assert.That(host.TrySetNightVoiceSilence(true), Is.True); // public epoch changes
                permission.Status = VoicePermissionStatus.Authorized;
                _ = controller.StatusText; // UI may observe completion before the lifecycle Tick
                controller.Tick();
                Assert.That(controller.RequiresActivationGesture, Is.True);
                controller.Tick(); yield return null;
                Assert.That(input.Starts, Is.EqualTo(priorStarts));
                Assert.That(controller.LocalMicrophoneEnabled, Is.True,
                    "The preference may survive, but stale permission cannot start capture");
            }
            finally { controller.Stop(); host.Dispose(); }
        }

        [UnityTest]
        public IEnumerator NewSessionIdRequiresNewGesture()
        {
            var session = new LobbySession();
            var input = new Input(); var controller = new VoiceController(new Permission(), input);
            try
            {
                var first = session.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                while (!first.IsCompleted) yield return null;
                if (first.IsFaulted) throw first.Exception;
                var oldId = session.SessionId;
                controller.Initialize(session, SyntheticPreferences());
                controller.Tick(); controller.SetMicrophoneEnabled(true);
                input.Position = 2400; controller.Tick();
                Assert.That(controller.CaptureActive, Is.True);
                var leaving = session.LeaveAsync();
                while (!leaving.IsCompleted) yield return null;
                controller.Tick();
                Assert.That(controller.LocalMicrophoneEnabled, Is.False);
                var starts = input.Starts;
                var second = session.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                while (!second.IsCompleted) yield return null;
                if (second.IsFaulted) throw second.Exception;
                Assert.That(session.SessionId, Is.Not.EqualTo(oldId));
                controller.Tick();
                Assert.That(controller.LocalMicrophoneEnabled, Is.False);
                Assert.That(input.Starts, Is.EqualTo(starts));
            }
            finally { controller.Stop(); session.Dispose(); }
        }

        [UnityTest]
        public IEnumerator SilentNightKeepsPreferenceAndRetainedResultHostClosureStopsCapture()
        {
            var host = new LobbySession(); var guests = new List<LobbySession>();
            var clock = new Clock(); host.GameClockFactory = () => clock;
            host.GameRandomFactory = () => new Random();
            var opening = host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            VoiceController controller = null;
            try
            {
                for (var i = 0; i < 5; i++)
                {
                    var guest = new LobbySession(); guests.Add(guest);
                    var joining = guest.JoinAsync(host.HostInvitation, "Guest" + i, CancellationToken.None);
                    var deadline = DateTime.UtcNow.AddSeconds(10);
                    while (!joining.IsCompleted && DateTime.UtcNow < deadline)
                    { host.Pump(); foreach (var peer in guests) peer.Pump(); yield return null; }
                    Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                }
                Assert.That(host.TrySetNightVoiceSilence(true), Is.True);
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                var all = new[] { host }.Concat(guests).ToArray();
                var ready = DateTime.UtcNow.AddSeconds(8);
                while (all.Any(s => s.LocalGameView == null || s.VoiceEpoch != host.VoiceEpoch) &&
                    DateTime.UtcNow < ready)
                { foreach (var peer in all) peer.Pump(); yield return null; }
                var observer = guests.First(g => g.LocalGameView.Camp == host.LocalGameView.Camp);
                var input = new Input(); controller = new VoiceController(new Permission(), input);
                controller.Initialize(observer, SyntheticPreferences());
                controller.Tick(); controller.SetMicrophoneEnabled(true); controller.Tick();
                Assert.That(controller.LocalMicrophoneEnabled, Is.True);
                Assert.That(input.Starts, Is.Zero, "The first silent night cannot capture living voice");
                clock.NowSeconds = 110; host.Pump(); clock.NowSeconds = 113; host.Pump();
                clock.NowSeconds = 143; host.Pump(); clock.NowSeconds = 146; host.Pump();
                ready = DateTime.UtcNow.AddSeconds(8);
                while ((observer.LocalGameView?.Phase != GamePhase.PreDay ||
                    observer.VoiceEpoch != host.VoiceEpoch) && DateTime.UtcNow < ready)
                { foreach (var peer in all) peer.Pump(); controller.Tick(); yield return null; }
                Assert.That(observer.LocalGameView?.Phase, Is.EqualTo(GamePhase.PreDay));
                controller.Tick(); input.Position = 2400; controller.Tick();
                Assert.That(controller.LocalMicrophoneEnabled, Is.True);
                Assert.That(controller.CaptureActive, Is.True);
                Assert.That(input.Starts, Is.EqualTo(1), "Daytime starts fresh after authority opens the channel");
                foreach (var loser in guests.Where(g => g.LocalGameView.Camp != host.LocalGameView.Camp))
                {
                    var leaving = loser.LeaveAsync();
                    while (!leaving.IsCompleted) { host.Pump(); yield return null; }
                }
                ready = DateTime.UtcNow.AddSeconds(8);
                while (observer.LocalGameView?.Phase != GamePhase.Result && DateTime.UtcNow < ready)
                { host.Pump(); observer.Pump(); controller.Tick(); yield return null; }
                Assert.That(observer.LocalGameView?.Phase, Is.EqualTo(GamePhase.Result));
                host.Dispose();
                ready = DateTime.UtcNow.AddSeconds(8);
                while (observer.State != LobbyState.Failed && DateTime.UtcNow < ready)
                { observer.Pump(); controller.Tick(); yield return null; }
                Assert.That(observer.Error, Is.EqualTo(LobbyError.HostClosed));
                Assert.That(observer.LocalGameView?.Phase, Is.EqualTo(GamePhase.Result));
                controller.Tick();
                Assert.That(controller.LocalMicrophoneEnabled, Is.False);
                Assert.That(controller.CaptureActive, Is.False);
                Assert.That(input.Stops, Is.GreaterThan(0));
            }
            finally { controller?.Stop(); foreach (var guest in guests) guest.Dispose(); host.Dispose(); }
        }
    }
}
