using System;
using System.Collections;
using System.Linq;
using System.Threading;
using System.Reflection;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Werewolf.Phase01;
using Werewolf.Game;

namespace Werewolf.Multiplayer.Tests
{
    public sealed class VoiceUiTests
    {
        sealed class TestClock : IGameClock { public double NowSeconds { get; set; } = 100; }
        [UnityTest]
        public IEnumerator OpenAudioSettingsUpdatesChannelAcrossSilentNightAndDay()
        {
            SceneManager.LoadScene("Campfire"); yield return null;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<MultiplayerBootstrap>();
            bootstrap.StartMultiplayer(); yield return null;
            var host = bootstrap.Session;
            var clock = new TestClock(); host.GameClockFactory = () => clock;
            var menu = bootstrap.Menu;
            var guests = new System.Collections.Generic.List<LobbySession>();
            Assert.That(menu.TryOpenCreate(), Is.True);
            menu.SetNickname("Host"); menu.SetAddress("127.0.0.1");
            Assert.That(menu.BeginHost(), Is.True);
            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (host.State != LobbyState.Joined && DateTime.UtcNow < deadline) yield return null;
            try
            {
                for (int i = 0; i < 5; i++)
                {
                    var peer = new LobbySession(); guests.Add(peer);
                    var joining = peer.JoinAsync(host.HostInvitation, "Guest" + i, CancellationToken.None);
                    deadline = DateTime.UtcNow.AddSeconds(10);
                    while (!joining.IsCompleted && DateTime.UtcNow < deadline)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(peer.State, Is.EqualTo(LobbyState.Joined));
                }
                Assert.That(host.TrySetNightVoiceSilence(true), Is.True);
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                yield return null;
                menu.ShowAccessibility();
                var field = typeof(LobbyMenu).GetField("voiceChannelLabel",
                    BindingFlags.NonPublic | BindingFlags.Instance);
                var label = (Text)field?.GetValue(menu);
                Assert.That(label, Is.Not.Null);
                Assert.That(label.text, Does.Contain("vocal coupé pendant la nuit"));
                var slider = menu.GetComponentsInChildren<Slider>().First(s =>
                    s.gameObject.name == "Volume d’écoute");
                EventSystem.current.SetSelectedGameObject(slider.gameObject);
                Assert.That(menu.ScreenName, Is.EqualTo("Accessibilité"));
                Assert.That(menu.GetComponentsInChildren<Slider>().Single(s =>
                    s.gameObject.name == "Volume d’écoute"), Is.SameAs(slider));
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(slider.gameObject));
                for (int i = 0; i < 20 && host.LocalGameView.ScenePeriod != ScenePeriod.Day; i++)
                { clock.NowSeconds = host.LocalGameView.Deadline + .01;
                  host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                Assert.That(host.LocalGameView.ScenePeriod, Is.EqualTo(ScenePeriod.Day));
                Assert.That(label.text, Does.Contain("Canal des vivants"));
                Assert.That(label.text, Does.Not.Contain("vocal coupé"));
                Assert.That(menu.GetComponentsInChildren<Slider>().Single(s =>
                    s.gameObject.name == "Volume d’écoute"), Is.SameAs(slider));
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(slider.gameObject));
            }
            finally { foreach (var guest in guests) guest.Dispose(); host.Dispose(); }
        }
        [Test]
        public void SharedTypographyUsesInstalledSystemFontAndLogicalTextRoles()
        {
            var installed = Font.GetOSInstalledFontNames();
            TestContext.WriteLine("Resolved UI font: " + UiStyle.FontFamily);
            if (Application.platform == RuntimePlatform.OSXEditor || Application.platform == RuntimePlatform.OSXPlayer)
                Assert.That(UiStyle.FontFamily, Is.Not.EqualTo("LegacyRuntime.ttf"),
                    "A macOS Player with installed system fonts should not render every screen in Unity's legacy font");
            Assert.That(Array.Exists(installed, name =>
                string.Equals(name, UiStyle.FontFamily, StringComparison.OrdinalIgnoreCase)), Is.True);
            var owner = new GameObject("typography-check");
            try
            {
                var title = owner.AddComponent<Text>();
                var body = new GameObject("body", typeof(Text)).GetComponent<Text>();
                body.transform.SetParent(owner.transform, false);
                var caption = new GameObject("caption", typeof(Text)).GetComponent<Text>();
                caption.transform.SetParent(owner.transform, false);
                UiStyle.Text(title, 28, role: UiTextRole.Title);
                UiStyle.Text(body, 16, role: UiTextRole.Body);
                UiStyle.Text(caption, 14, role: UiTextRole.Caption);
                Assert.That(title.font, Is.SameAs(body.font));
                Assert.That(title.lineSpacing, Is.LessThan(body.lineSpacing));
                Assert.That(body.lineSpacing, Is.LessThan(caption.lineSpacing));
                Assert.That(title.fontStyle, Is.EqualTo(FontStyle.Bold));
                var bodyLeading = body.lineSpacing;
                UiStyle.Text(body, 24, role: UiTextRole.Body); // 150% of a 16px body
                Assert.That(body.lineSpacing, Is.EqualTo(bodyLeading));
                UiStyle.Font.RequestCharactersInTexture("éèàùçœÉÀ’…", 16);
                foreach (var glyph in "éèàùçœÉÀ’…")
                    Assert.That(UiStyle.Font.HasCharacter(glyph), Is.True, "Missing French glyph: " + glyph);
                var previewLabel = (Text)typeof(PreviewControls).GetMethod("Label",
                    BindingFlags.NonPublic | BindingFlags.Static).Invoke(null,
                    new object[] { owner.transform, "Réglages de test", 28, Vector2.zero });
                Assert.That(previewLabel.font, Is.SameAs(UiStyle.Font));
                Assert.That(previewLabel.lineSpacing, Is.EqualTo(title.lineSpacing));
            }
            finally { UnityEngine.Object.DestroyImmediate(owner); }
        }

        sealed class Permission : IVoicePermission
        {
            public VoicePermissionStatus Status = VoicePermissionStatus.Authorized;
            public VoicePermissionStatus GetStatus() => Status;
            public VoicePermissionStatus RequestAtUserGesture() => Status;
            public void CancelPending() { }
        }
        sealed class Input : IVoiceInput
        {
            public string[] Names = { "micro A", "micro B" };
            public bool ReturnNullOnStart;
            public int Starts, Stops, Position;
            public string LastDevice;
            public string[] Devices => Names;
            public void GetDeviceCaps(string device, out int minimum, out int maximum)
            { minimum = 0; maximum = 0; }
            public IVoiceClip Start(string device, int frequency)
            { Starts++; LastDevice = device; return ReturnNullOnStart ? null : new Clip(); }
            public int GetPosition(string device) => Position;
            public void Stop(string device) { Stops++; }
        }
        sealed class Clip : IVoiceClip
        {
            public int Frequency => 48000;
            public int Channels => 1;
            public int Frames => 48000;
            public bool GetData(float[] data, int offsetFrames) => true;
        }
        [UnityTest]
        public IEnumerator LongPermissionErrorGrowsStatusRowAtOneHundredFiftyPercent()
        {
            SceneManager.LoadScene("Campfire"); yield return null;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<MultiplayerBootstrap>();
            var permission = new Permission { Status = VoicePermissionStatus.Denied };
            bootstrap.VoiceControllerFactory = () => new VoiceController(permission, new Input());
            bootstrap.StartMultiplayer(); yield return null;
            var menu = bootstrap.Menu;
            menu.Preferences.SetTextScale(1.5f);
            Assert.That(menu.TryOpenCreate(), Is.True);
            menu.SetNickname("Host"); menu.SetAddress("127.0.0.1");
            Assert.That(menu.BeginHost(), Is.True);
            var until = DateTime.UtcNow.AddSeconds(10);
            while (menu.ScreenName == "Attente" && DateTime.UtcNow < until) yield return null;
            try
            {
                var label = (Text)typeof(LobbyMenu).GetField("voiceStatusLabel",
                    BindingFlags.NonPublic | BindingFlags.Instance).GetValue(menu);
                Assert.That(label.text, Does.Contain("Micro coupé"));
                var button = Array.Find(menu.GetComponentsInChildren<Button>(), b =>
                    b.gameObject.name == "Contrôle du microphone");
                button.onClick.Invoke();
                Canvas.ForceUpdateCanvases();
                Assert.That(label.text, Does.Contain("refusé"));
                var row = label.transform.parent.GetComponent<LayoutElement>();
                Assert.That(row.preferredHeight, Is.GreaterThanOrEqualTo(label.preferredHeight + 8),
                    "The error row must grow with wrapped text instead of covering the next button");
                var speaker = (Text)typeof(LobbyMenu).GetField("voiceSpeakerLabel",
                    BindingFlags.NonPublic | BindingFlags.Instance).GetValue(menu);
                var elevenNames = "Parle : " + string.Join(", ",
                    Enumerable.Range(1, 11).Select(index => "Joueur " + index));
                typeof(LobbyMenu).GetMethod("UpdateVoiceLabel", BindingFlags.NonPublic | BindingFlags.Instance)
                    .Invoke(menu, new object[] { speaker, elevenNames });
                Canvas.ForceUpdateCanvases();
                Assert.That(speaker.transform.parent.GetComponent<LayoutElement>().preferredHeight,
                    Is.GreaterThanOrEqualTo(speaker.preferredHeight + 8));
                var statusBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(
                    menu.transform, label.transform.parent);
                var speakerBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(
                    menu.transform, speaker.transform.parent);
                Assert.That(statusBounds.min.y, Is.GreaterThanOrEqualTo(speakerBounds.max.y - 2));
            }
            finally { bootstrap.Session.Dispose(); }
        }

        [UnityTest]
        public IEnumerator OneRetryGestureRecoversAfterNullClipStart()
        {
            SceneManager.LoadScene("Campfire"); yield return null;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<MultiplayerBootstrap>();
            var input = new Input { ReturnNullOnStart = true };
            bootstrap.VoiceControllerFactory = () => new VoiceController(new Permission(), input);
            bootstrap.StartMultiplayer(); yield return null;
            var menu = bootstrap.Menu;
            Assert.That(menu.TryOpenCreate(), Is.True);
            menu.SetNickname("Host"); menu.SetAddress("127.0.0.1");
            Assert.That(menu.BeginHost(), Is.True);
            var until = DateTime.UtcNow.AddSeconds(10);
            while (menu.ScreenName == "Attente" && DateTime.UtcNow < until) yield return null;
            try
            {
                bootstrap.VoiceController.SelectDevice("micro A");
                var button = Array.Find(menu.GetComponentsInChildren<Button>(), b =>
                    b.gameObject.name == "Contrôle du microphone");
                button.onClick.Invoke(); bootstrap.VoiceController.Tick(); yield return null;
                Assert.That(input.Starts, Is.EqualTo(1));
                Assert.That(bootstrap.VoiceController.StatusText, Does.Contain("Activation échouée"));
                input.ReturnNullOnStart = false; input.Position = 2400;
                button = Array.Find(menu.GetComponentsInChildren<Button>(), b =>
                    b.gameObject.name == "Contrôle du microphone");
                Assert.That(button.GetComponentInChildren<Text>().text, Does.Contain("Réessayer"));
                button.onClick.Invoke(); bootstrap.VoiceController.Tick();
                Assert.That(input.Starts, Is.EqualTo(2), "One explicit retry must restart capture");
                Assert.That(bootstrap.VoiceController.CaptureActive, Is.True);
            }
            finally { bootstrap.Session.Dispose(); }
        }

        [UnityTest]
        public IEnumerator PendingDeviceChangeOffersRealRetryGestureInMenu()
        {
            SceneManager.LoadScene("Campfire"); yield return null;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<MultiplayerBootstrap>();
            var input = new Input(); var permission = new Permission { Status = VoicePermissionStatus.Pending };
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
                bootstrap.VoiceController.SelectDevice("micro A");
                var button = Array.Find(menu.GetComponentsInChildren<Button>(), b =>
                    b.gameObject.name == "Contrôle du microphone");
                button.onClick.Invoke();
                Assert.That(bootstrap.VoiceController.LocalMicrophoneEnabled, Is.True);
                Assert.That(input.Starts, Is.Zero);
                bootstrap.VoiceController.SelectDevice("micro B");
                Assert.That(bootstrap.VoiceController.RequiresActivationGesture, Is.True);
                permission.Status = VoicePermissionStatus.Authorized;
                bootstrap.VoiceController.Tick();
                Assert.That(input.Starts, Is.Zero);
                button = Array.Find(menu.GetComponentsInChildren<Button>(), b =>
                    b.gameObject.name == "Contrôle du microphone");
                Assert.That(button.GetComponentInChildren<Text>().text, Does.Contain("Réessayer"));
                button.onClick.Invoke(); bootstrap.VoiceController.Tick();
                Assert.That(input.Starts, Is.EqualTo(1));
                Assert.That(input.LastDevice, Is.EqualTo("micro B"));
            }
            finally { bootstrap.Session.Dispose(); }
        }

        [UnityTest]
        public IEnumerator DeviceLossStopsCaptureAndSelectionRestartsOnlyWhenEnabled()
        {
            var host = new LobbySession();
            var opening = host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            var input = new Input { Position = 2400 };
            var prefs = new LobbyUiPreferences(true); prefs.SetInputDevice("micro A");
            var controller = new VoiceController(new Permission(), input);
            try
            {
                controller.Initialize(host, prefs); controller.Tick();
                Assert.That(controller.LocalMicrophoneEnabled, Is.False);
                Assert.That(input.Starts, Is.Zero);
                controller.SetMicrophoneEnabled(true); controller.Tick();
                Assert.That(input.Starts, Is.EqualTo(1));
                controller.SelectDevice("micro B"); controller.Tick();
                Assert.That(input.Stops, Is.GreaterThan(0));
                Assert.That(input.LastDevice, Is.EqualTo("micro B"));
                input.Names = new[] { "micro A" }; controller.Tick();
                Assert.That(controller.CaptureActive, Is.False);
                Assert.That(controller.StatusText, Does.Contain("plus disponible"));
                Assert.That(input.Starts, Is.EqualTo(2));
                controller.SetMicrophoneEnabled(false);
                controller.SelectDevice("micro A"); controller.Tick();
                Assert.That(input.Starts, Is.EqualTo(2));
            }
            finally { controller.Stop(); host.Dispose(); }
        }
        [UnityTest]
        public IEnumerator SpeakingIndicatorRequiresConsumedAudibleSamplesAndResetsWithEpoch()
        {
            var owner = new GameObject("voice-indicator-test");
            var playback = owner.AddComponent<VoicePlayback>();
            var author = Guid.NewGuid();
            var fill = typeof(VoicePlayback).GetMethod("FillAudio", BindingFlags.NonPublic | BindingFlags.Instance);
            var pcm = Enumerable.Repeat((short)14000, VoiceCodec.SamplesPerBlock).ToArray();
            try
            {
                playback.Initialize(Guid.NewGuid()); playback.Reset(5);
                for (uint sequence = 1; sequence <= 3; sequence++) playback.Enqueue(author, 5, sequence, pcm);
                Assert.That(playback.HeardRecently(author), Is.False);
                playback.SetVolume(0);
                fill.Invoke(playback, new object[] { new float[VoiceCodec.SamplesPerBlock] });
                Assert.That(playback.HeardRecently(author), Is.False);
                playback.Reset(6);
                Assert.That(playback.HeardRecently(author), Is.False);
                playback.SetVolume(1);
                for (uint sequence = 1; sequence <= 3; sequence++) playback.Enqueue(author, 6, sequence, pcm);
                fill.Invoke(playback, new object[] { new float[VoiceCodec.SamplesPerBlock] });
                Assert.That(playback.HeardRecently(author), Is.True);
                playback.Reset(7);
                Assert.That(playback.HeardRecently(author), Is.False);
            }
            finally { playback.Stop(); UnityEngine.Object.Destroy(owner); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator AudioPanelSelectsDeviceAndVolumeWithoutCaptureUntilGesture()
        {
            SceneManager.LoadScene("Campfire"); yield return null;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<MultiplayerBootstrap>();
            var input = new Input();
            bootstrap.VoiceControllerFactory = () => new VoiceController(new Permission(), input);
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
                menu.ShowAccessibility();
                var option = Array.Find(menu.GetComponentsInChildren<Button>(), b =>
                    b.gameObject.name == "Microphone : micro B");
                Assert.That(option, Is.Not.Null);
                Assert.That(option.GetComponent<LayoutElement>().preferredHeight, Is.GreaterThanOrEqualTo(44));
                option.onClick.Invoke();
                Assert.That(bootstrap.VoiceController.SelectedDevice, Is.EqualTo("micro B"));
                Assert.That(input.Starts, Is.Zero);
                var slider = Array.Find(menu.GetComponentsInChildren<Slider>(), s =>
                    s.gameObject.name == "Volume d’écoute");
                Assert.That(slider, Is.Not.Null);
                slider.value = 37;
                Assert.That(menu.Preferences.ListeningVolume, Is.EqualTo(37));
                Assert.That(bootstrap.VoicePlayback.ListeningVolume, Is.EqualTo(.37f).Within(.001f));
                Assert.That(bootstrap.VoiceController.LocalMicrophoneEnabled, Is.False);
                Assert.That(EventSystem.current, Is.Not.Null);
                Assert.That(menu.SceneInputAllowed, Is.False,
                    "An open audio panel must keep scene vote and potion input disabled");
                menu.Preferences.SetTextScale(1.5f);
                slider = Array.Find(menu.GetComponentsInChildren<Slider>(), s =>
                    s.gameObject.name == "Volume d’écoute");
                Assert.That(slider.GetComponent<LayoutElement>().preferredHeight, Is.GreaterThanOrEqualTo(66));
                EventSystem.current.SetSelectedGameObject(slider.gameObject);
                typeof(LobbyMenu).GetMethod("MoveFocus", BindingFlags.NonPublic | BindingFlags.Instance)
                    .Invoke(menu, new object[] { 1 });
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.Not.EqualTo(slider.gameObject));
                Assert.That(menu.GetComponentInChildren<ScrollRect>(), Is.Not.Null);
            }
            finally { bootstrap.Session.Dispose(); }
        }
        [Test]
        public void AudioPreferencesPersistWithoutEnablingTheMicrophone()
        {
            var settings = new LobbyUiPreferences(true);
            settings.SetInputDevice("synthetic microphone");
            settings.SetListeningVolume(37);
            var restored = new LobbyUiPreferences(true);
            Assert.That(restored.InputDeviceId, Is.EqualTo("synthetic microphone"));
            Assert.That(restored.ListeningVolume, Is.EqualTo(37));
            Assert.That(new VoiceController().LocalMicrophoneEnabled, Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => settings.SetListeningVolume(101));
        }

        [UnityTest]
        public IEnumerator SalonControlShowsImmediateFeedbackAndKeepsKeyboardTarget()
        {
            SceneManager.LoadScene("Campfire"); yield return null;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<MultiplayerBootstrap>();
            bootstrap.StartMultiplayer(); yield return null;
            var menu = bootstrap.Menu;
            Assert.That(menu.TryOpenCreate(), Is.True);
            menu.SetNickname("Host"); menu.SetAddress("127.0.0.1");
            Assert.That(menu.BeginHost(), Is.True);
            var until = DateTime.UtcNow.AddSeconds(15);
            while (menu.ScreenName == "Attente" && DateTime.UtcNow < until) yield return null;
            try
            {
                Assert.That(menu.ScreenName, Is.EqualTo("Salon"));
                var control = Array.Find(menu.GetComponentsInChildren<Button>(), b =>
                    b.gameObject.name == "Couper le vocal pendant la nuit");
                Assert.That(control, Is.Not.Null);
                Assert.That(control.interactable, Is.True);
                Assert.That(control.GetComponent<LayoutElement>().preferredHeight, Is.GreaterThanOrEqualTo(44));
                Assert.That(control.GetComponentInChildren<Text>().text, Does.Contain("Désactivé"));
                control.onClick.Invoke();
                Assert.That(bootstrap.Session.PublicSnapshot.SilenceVoiceAtNight, Is.True);
                control = Array.Find(menu.GetComponentsInChildren<Button>(), b =>
                    b.gameObject.name == "Couper le vocal pendant la nuit");
                Assert.That(control.GetComponentInChildren<Text>().text, Does.Contain("Activé"));
                menu.Preferences.SetTextScale(1.5f);
                control = Array.Find(menu.GetComponentsInChildren<Button>(), b =>
                    b.gameObject.name == "Couper le vocal pendant la nuit");
                Assert.That(control.GetComponent<LayoutElement>().preferredHeight, Is.GreaterThanOrEqualTo(66));
            }
            finally { bootstrap.Session.Dispose(); }
        }
        [UnityTest]
        public IEnumerator OnlyHostCanSetVisibleNightSilenceBeforeLaunch()
        {
            var host = new LobbySession(); var guest = new LobbySession();
            var opening = host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            try
            {
                Assert.That(host.PublicSnapshot.SilenceVoiceAtNight, Is.False);
                var joining = guest.JoinAsync(host.HostInvitation, "Guest", CancellationToken.None);
                var until = DateTime.UtcNow.AddSeconds(8);
                while ((!joining.IsCompleted || guest.PublicSnapshot == null) && DateTime.UtcNow < until)
                { host.Pump(); guest.Pump(); yield return null; }
                Assert.That(guest.TrySetNightVoiceSilence(true), Is.False);
                Assert.That(host.TrySetNightVoiceSilence(true), Is.True);
                until = DateTime.UtcNow.AddSeconds(4);
                while (guest.PublicSnapshot?.SilenceVoiceAtNight != true && DateTime.UtcNow < until)
                { host.Pump(); guest.Pump(); yield return null; }
                Assert.That(guest.PublicSnapshot.SilenceVoiceAtNight, Is.True);
                Assert.That(host.TrySetNightVoiceSilence(false), Is.True);
            }
            finally { guest.Dispose(); host.Dispose(); }
        }
        [Test]
        public void SnapshotRejectsMalformedNightSilence()
        {
            var host = Guid.NewGuid();
            var players = Array.AsReadOnly(new[] { new PlayerPresence(host, "Host", 0) });
            var composition = Werewolf.Game.GameComposition.Preset(1,
                Werewolf.Game.CompositionMode.VillageAndWolves);
            var snapshot = new LobbySnapshot(1, host, players, composition,
                composition.Issue(1, Werewolf.Game.GameRules.SupportedRoles), true);
            var wire = typeof(LobbySession).Assembly.GetType("Werewolf.Multiplayer.LobbyWire");
            var write = wire.GetMethod("Snapshot", BindingFlags.Static | BindingFlags.Public);
            var read = wire.GetMethod("ReadSnapshot", BindingFlags.Static | BindingFlags.Public);
            var bytes = (byte[])write.Invoke(null, new object[] { snapshot });
            Assert.That(((LobbySnapshot)read.Invoke(null, new object[] { bytes })).SilenceVoiceAtNight, Is.True);
            bytes[bytes.Length - 1] = 2;
            var failure = Assert.Throws<TargetInvocationException>(() => read.Invoke(null, new object[] { bytes }));
            Assert.That(failure.InnerException, Is.TypeOf<System.IO.InvalidDataException>());
        }
    }
}
