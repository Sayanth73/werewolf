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

namespace Werewolf.Multiplayer.Tests
{
    public sealed class VoiceUiTests
    {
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
