using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Werewolf.Multiplayer;
using System.Threading;

namespace Werewolf.Game.Tests
{
    public sealed class GameChatNetworkTests
    {
        static System.Collections.IEnumerable Members(LobbySession session) =>
            (System.Collections.IEnumerable)typeof(LobbySession).GetField("members",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(session);
        static TlsPeer PeerFor(LobbySession host, Guid id)
        {
            foreach (var member in Members(host))
                if ((Guid)member.GetType().GetField("Id", BindingFlags.Instance | BindingFlags.Public).GetValue(member) == id)
                    return (TlsPeer)member.GetType().GetField("Peer", BindingFlags.Instance | BindingFlags.Public).GetValue(member);
            return null;
        }
        static System.Threading.SemaphoreSlim Writer(TlsPeer peer) =>
            (System.Threading.SemaphoreSlim)typeof(TlsPeer).GetField("writer",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(peer);
        static int SentFrames(TlsPeer peer) =>
            (int)typeof(TlsPeer).GetField("sendSequence",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(peer);
        static GameChat Authority(LobbySession host) =>
            (GameChat)typeof(LobbySession).GetField("chat",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host);
        static IEnumerator WaitJoined(LobbySession host, LobbySession guest, string invitation, string name)
        {
            var joining = guest.JoinAsync(invitation, name, CancellationToken.None);
            var until = DateTime.UtcNow.AddSeconds(10);
            while (!joining.IsCompleted && DateTime.UtcNow < until) { host.Pump(); yield return null; }
            Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
        }
        [UnityTest]
        public IEnumerator CommonLobbyMessageReachesFiveTlsGuests()
        {
            var host = new LobbySession();
            var opening = host.HostAsync(new HostOptions { Nickname = "Hote", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            var guests = new List<LobbySession>();
            try
            {
                for (var i = 0; i < 5; i++)
                {
                    var guest = new LobbySession(); guests.Add(guest);
                    var joining = guest.JoinAsync(host.HostInvitation, "Invite" + i, CancellationToken.None);
                    var deadline = DateTime.UtcNow.AddSeconds(10);
                    while (!joining.IsCompleted && DateTime.UtcNow < deadline)
                    { host.Pump(); yield return null; }
                    Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                }
                Assert.That(host.TrySendChat(ChatChannel.Common, "Bonjour depuis TLS", out _), Is.True);
                var until = DateTime.UtcNow.AddSeconds(10);
                while (guests.Exists(g => g.LocalChatEntries.Count == 0) && DateTime.UtcNow < until)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                foreach (var guest in guests)
                    Assert.That(guest.LocalChatEntries[0].Text, Is.EqualTo("Bonjour depuis TLS"));
            }
            finally { foreach (var guest in guests) guest.Dispose(); host.Dispose(); }
        }
        [UnityTest]
        public IEnumerator DecomposedUnicodeStaysConnectedAndArrivesNormalized()
        {
            var host = new LobbySession(); var guest = new LobbySession();
            var opening = host.HostAsync(new HostOptions { Nickname = "Hote", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            try
            {
                yield return WaitJoined(host, guest, host.HostInvitation, "Invite");
                var until = DateTime.UtcNow.AddSeconds(10);
                while (!guest.LocalChatPermissions.CanWrite(ChatChannel.Common) && DateTime.UtcNow < until)
                { host.Pump(); guest.Pump(); yield return null; }
                Assert.That(guest.TrySendChat(ChatChannel.Common, "e\u0301", out _), Is.True);
                until = DateTime.UtcNow.AddSeconds(10);
                while (host.LocalChatEntries.Count == 0 && DateTime.UtcNow < until)
                { host.Pump(); guest.Pump(); yield return null; }
                Assert.That(host.LocalChatEntries.Single().Text, Is.EqualTo("é"));
                Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
            }
            finally { guest.Dispose(); host.Dispose(); }
        }
        [UnityTest]
        public IEnumerator ReusedGuestAdoptsNewHostsChatContext()
        {
            var guest = new LobbySession();
            for (var attempt = 0; attempt < 3; attempt++)
            {
                var host = new LobbySession();
                var opening = host.HostAsync(new HostOptions { Nickname = "Hote", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                while (!opening.IsCompleted) yield return null;
                if (opening.IsFaulted) throw opening.Exception;
                try
                {
                    yield return WaitJoined(host, guest, host.HostInvitation, "Invite");
                    Assert.That(host.TrySendChat(ChatChannel.Common, "Salon" + attempt, out _), Is.True);
                    var until = DateTime.UtcNow.AddSeconds(10);
                    while (guest.LocalChatEntries.Count == 0 && DateTime.UtcNow < until)
                    { host.Pump(); guest.Pump(); yield return null; }
                    Assert.That(guest.LocalChatEntries.Last().Text, Is.EqualTo("Salon" + attempt));
                    var leaving = guest.LeaveAsync();
                    while (!leaving.IsCompleted) { host.Pump(); yield return null; }
                }
                finally { host.Dispose(); }
            }
            guest.Dispose();
        }
        [UnityTest]
        public IEnumerator HeldWriterCoalescesHistoryAndAdmissionWithoutClosingGuest()
        {
            var host = new LobbySession(); var first = new LobbySession(); var second = new LobbySession();
            var opening = host.HostAsync(new HostOptions { Nickname = "Hote", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            System.Threading.SemaphoreSlim writer = null;
            try
            {
                yield return WaitJoined(host, first, host.HostInvitation, "Premier");
                var until = DateTime.UtcNow.AddSeconds(10);
                while (!first.LocalChatPermissions.CanRead(ChatChannel.Common) && DateTime.UtcNow < until)
                { host.Pump(); first.Pump(); yield return null; }
                var chat = Authority(host);
                for (var i = 0; i < 100; i++)
                    Assert.That(chat.TrySend(Guid.NewGuid(), "Charge", host.SessionId, null, true,
                        new ChatCommand(host.SessionId, Guid.Empty, 0, Guid.NewGuid(), 1,
                            ChatChannel.Common, "Historique" + i), i).Status, Is.EqualTo(ChatStatus.Accepted));
                writer = Writer(PeerFor(host, first.LocalPlayerId));
                writer.Wait();
                for (var i = 0; i < 5; i++)
                    Assert.That(host.TrySendChat(ChatChannel.Common, "Actuel" + i, out _), Is.True);
                yield return WaitJoined(host, second, host.HostInvitation, "Second");
                writer.Release(); writer = null;
                until = DateTime.UtcNow.AddSeconds(10);
                while ((first.LocalChatEntries.Count == 0 || first.LocalChatEntries.Last().Text != "Actuel4") &&
                    DateTime.UtcNow < until)
                { host.Pump(); first.Pump(); second.Pump(); yield return null; }
                Assert.That(first.State, Is.EqualTo(LobbyState.Joined));
                Assert.That(first.LocalChatEntries.Count, Is.EqualTo(100));
                Assert.That(first.LocalChatEntries.Last().Text, Is.EqualTo("Actuel4"));
            }
            finally { writer?.Release(); second.Dispose(); first.Dispose(); host.Dispose(); }
        }
        [UnityTest]
        public IEnumerator WolfTextHasNoFrameOrMetadataAtVillagerSocket()
        {
            var host = new LobbySession();
            var opening = host.HostAsync(new HostOptions { Nickname = "Hote", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            var guests = new List<LobbySession>();
            try
            {
                for (var i = 0; i < 5; i++)
                {
                    var guest = new LobbySession(); guests.Add(guest);
                    yield return WaitJoined(host, guest, host.HostInvitation, "Invite" + i);
                }
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                var until = DateTime.UtcNow.AddSeconds(25);
                while (guests.Any(g => g.LocalGameView?.Phase != GamePhase.Wolves) && DateTime.UtcNow < until)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                Assert.That(guests.All(g => g.LocalGameView?.Phase == GamePhase.Wolves), Is.True);
                var wolf = guests.First(g => g.LocalGameView.Role == GameRole.Wolf);
                var village = guests.First(g => g.LocalGameView.Role == GameRole.Villager);
                until = DateTime.UtcNow.AddSeconds(10);
                while (!wolf.LocalChatPermissions.CanWrite(ChatChannel.Wolves) && DateTime.UtcNow < until)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                Assert.That(wolf.LocalChatPermissions.CanWrite(ChatChannel.Wolves), Is.True);
                Assert.That(village.LocalChatPermissions.CanRead(ChatChannel.Wolves), Is.False);
                var villagePeer = PeerFor(host, village.LocalPlayerId);
                var before = SentFrames(villagePeer);
                const string secret = "Rendez-vous au vieux puits";
                Assert.That(wolf.TrySendChat(ChatChannel.Wolves, secret, out _), Is.True);
                until = DateTime.UtcNow.AddSeconds(1);
                while (!wolf.LocalChatEntries.Any(e => e.Text == secret) && DateTime.UtcNow < until)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                Assert.That(wolf.LocalChatEntries.Any(e => e.Text == secret), Is.True);
                Assert.That(village.LocalChatEntries.Any(e => e.Text == secret), Is.False);
                Assert.That(SentFrames(villagePeer), Is.EqualTo(before),
                    "A secret chat must not emit any TLS frame or activity marker to the villager");
            }
            finally { foreach (var guest in guests) guest.Dispose(); host.Dispose(); }
        }
        [UnityTest]
        public IEnumerator DeadChannelIsWritableAtNightAndInvisibleToLivingSockets()
        {
            var host = new LobbySession();
            var opening = host.HostAsync(new HostOptions { Nickname = "Hote", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            var guests = new List<LobbySession>();
            try
            {
                for (var i = 0; i < 5; i++)
                {
                    var guest = new LobbySession(); guests.Add(guest);
                    yield return WaitJoined(host, guest, host.HostInvitation, "Invite" + i);
                }
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                var until = DateTime.UtcNow.AddSeconds(10);
                while (guests.Any(g => g.LocalGameView == null) && DateTime.UtcNow < until)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                var dead = guests.First(g => g.LocalGameView.Role == GameRole.Villager);
                var living = guests.First(g => g != dead);
                var rules = (GameRules)typeof(LobbySession).GetField("gameRules",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host);
                var state = rules.State;
                var epochProperty = typeof(GameState).GetProperty("PermissionEpoch",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                var revisionProperty = typeof(GameState).GetProperty("Revision",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                var epoch = (long)epochProperty.GetValue(state);
                typeof(LobbySession).GetMethod("RevokeChatBeforeTransition",
                    BindingFlags.Instance | BindingFlags.NonPublic).Invoke(host, new object[] { epoch + 1 });
                var players = (System.Collections.IEnumerable)typeof(GameState).GetProperty("Participants",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(state);
                foreach (var player in players)
                    if ((Guid)player.GetType().GetField("Id").GetValue(player) == dead.LocalPlayerId)
                        player.GetType().GetField("Alive").SetValue(player, false);
                revisionProperty.SetValue(state, (long)revisionProperty.GetValue(state) + 1);
                epochProperty.SetValue(state, epoch + 1);
                typeof(LobbySession).GetMethod("BroadcastGameViews",
                    BindingFlags.Instance | BindingFlags.NonPublic).Invoke(host, null);
                until = DateTime.UtcNow.AddSeconds(10);
                while (!dead.LocalChatPermissions.CanWrite(ChatChannel.Dead) && DateTime.UtcNow < until)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                Assert.That(dead.LocalChatPermissions.CanRead(ChatChannel.Common), Is.True);
                Assert.That(dead.LocalChatPermissions.CanWrite(ChatChannel.Common), Is.False);
                Assert.That(dead.LocalChatPermissions.CanWrite(ChatChannel.Dead), Is.True);
                Assert.That(living.LocalChatPermissions.CanRead(ChatChannel.Dead), Is.False);
                var livingPeer = PeerFor(host, living.LocalPlayerId); var before = SentFrames(livingPeer);
                const string secret = "Le feu écoute les morts";
                Assert.That(dead.TrySendChat(ChatChannel.Dead, secret, out _), Is.True);
                until = DateTime.UtcNow.AddSeconds(1);
                while (!dead.LocalChatEntries.Any(e => e.Text == secret) && DateTime.UtcNow < until)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                Assert.That(dead.LocalChatEntries.Any(e => e.Text == secret), Is.True);
                Assert.That(living.LocalChatEntries.Any(e => e.Text == secret), Is.False);
                Assert.That(SentFrames(livingPeer), Is.EqualTo(before));
                var deadWriter = Writer(PeerFor(host, dead.LocalPlayerId));
                deadWriter.Wait();
                try
                {
                    Assert.That(dead.TrySendChat(ChatChannel.Dead, "Retenu derrière le writer", out _), Is.True);
                    until = DateTime.UtcNow.AddSeconds(2);
                    while (Authority(host).GetChannel(ChatChannel.Dead,
                        new ChatPermissions(ChatChannel.Dead, ChatChannel.Dead)).Count < 2 && DateTime.UtcNow < until)
                    { host.Pump(); dead.Pump(); yield return null; }
                    Assert.That(Authority(host).GetChannel(ChatChannel.Dead,
                        new ChatPermissions(ChatChannel.Dead, ChatChannel.Dead)).Count, Is.EqualTo(2));
                    typeof(LobbySession).GetMethod("RevokeChatBeforeTransition",
                        BindingFlags.Instance | BindingFlags.NonPublic).Invoke(host, new object[] { epoch + 2 });
                    foreach (var player in players)
                        if ((Guid)player.GetType().GetField("Id").GetValue(player) == dead.LocalPlayerId)
                            player.GetType().GetField("Alive").SetValue(player, true);
                    revisionProperty.SetValue(state, (long)revisionProperty.GetValue(state) + 1);
                    epochProperty.SetValue(state, epoch + 2);
                    typeof(LobbySession).GetMethod("BroadcastGameViews",
                        BindingFlags.Instance | BindingFlags.NonPublic).Invoke(host, null);
                }
                finally { deadWriter.Release(); }
                until = DateTime.UtcNow.AddSeconds(10);
                while (dead.LocalChatPermissions.CanRead(ChatChannel.Dead) && DateTime.UtcNow < until)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                Assert.That(dead.LocalChatPermissions.CanRead(ChatChannel.Dead), Is.False);
                Assert.That(dead.LocalChatEntries.Any(e => e.Channel == ChatChannel.Dead), Is.False);
                Assert.That(dead.State, Is.EqualTo(LobbyState.Joined));
            }
            finally { foreach (var guest in guests) guest.Dispose(); host.Dispose(); }
        }
        [UnityTest]
        public IEnumerator PanelWaitsForAuthorityAndKeepsDraftAfterRateRefusal()
        {
            var host = new LobbySession(); var guest = new LobbySession();
            var opening = host.HostAsync(new HostOptions { Nickname = "Hote", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            try
            {
                yield return WaitJoined(host, guest, host.HostInvitation, "Invite");
                var until = DateTime.UtcNow.AddSeconds(10);
                while (!guest.LocalChatPermissions.CanWrite(ChatChannel.Common) && DateTime.UtcNow < until)
                { host.Pump(); guest.Pump(); yield return null; }
                using (var panel = new GameChatPanel(guest, () => { }))
                {
                    for (var i = 0; i < 6; i++)
                    {
                        panel.SetDraft("Texte" + i);
                        Assert.That(panel.Send(), Is.True);
                        Assert.That(panel.IsPending, Is.True);
                        Assert.That(panel.Entries.Count, Is.EqualTo(i), "No optimistic append before host ack");
                        until = DateTime.UtcNow.AddSeconds(10);
                        while (panel.IsPending && DateTime.UtcNow < until)
                        { host.Pump(); guest.Pump(); yield return null; }
                        Assert.That(panel.IsPending, Is.False);
                        if (i < 5)
                        {
                            while (panel.Entries.Count < i + 1 && DateTime.UtcNow < until)
                            { host.Pump(); guest.Pump(); yield return null; }
                            Assert.That(panel.Draft, Is.Empty);
                        }
                        else
                        {
                            Assert.That(panel.Draft, Is.EqualTo("Texte5"));
                            Assert.That(panel.Feedback, Does.Contain("Trop de messages"));
                            Assert.That(panel.Entries.Count, Is.EqualTo(5));
                        }
                    }
                }
            }
            finally { guest.Dispose(); host.Dispose(); }
        }
        [UnityTest]
        public IEnumerator CampfireChatMenuUsesAccessibleControlsAtHundredFiftyPercent()
        {
            SceneManager.LoadScene("Campfire"); yield return null;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<MultiplayerBootstrap>();
            bootstrap.StartMultiplayer(); yield return null;
            var host = bootstrap.Session; var menu = bootstrap.Menu;
            var opening = host.HostAsync(new HostOptions { Nickname = "Hote", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            var screenType = typeof(LobbyMenu).GetNestedType("Screen", BindingFlags.NonPublic);
            typeof(LobbyMenu).GetMethod("Show", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(menu, new[] { Enum.Parse(screenType, "Salon"), null });
            menu.Preferences.SetTextScale(1.5f);
            yield return null;
            Assert.That(menu.ScreenName, Is.EqualTo("Salon"));
            Assert.That(menu.IsCameraSuspended, Is.True);
            var field = menu.GetComponentsInChildren<InputField>().Single(f => f.gameObject.name == "Votre message");
            Assert.That(field.GetComponent<LayoutElement>().preferredHeight, Is.GreaterThanOrEqualTo(78));
            field.text = "Bienvenue autour du feu";
            Assert.That(field.textComponent.supportRichText, Is.False);
            var send = menu.GetComponentsInChildren<Button>().Single(b => b.gameObject.name == "Envoyer le message");
            Assert.That(send.GetComponent<LayoutElement>().preferredHeight, Is.GreaterThanOrEqualTo(78));
            send.onClick.Invoke(); yield return null;
            Assert.That(menu.GetComponentsInChildren<Text>().Any(t => t.text.Contains("Bienvenue autour du feu")), Is.True);
            Assert.That(host.LocalChatEntries.Last().Text, Is.EqualTo("Bienvenue autour du feu"));
            host.Dispose();
        }
    }
}
