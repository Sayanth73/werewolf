using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Net.Security;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Werewolf.Multiplayer;
using Werewolf.Phase01;

namespace Werewolf.Game.Tests
{
    public sealed class GameStartNetworkTests
    {
        [UnityTest]
        public IEnumerator SixRealConnectionsReceiveOneGame() => RunRoster(6);
        [UnityTest]
        public IEnumerator TwelveRealConnectionsReceiveOneGame() => RunRoster(12);

        private IEnumerator RunRoster(int count)
        {
            using (var host = new LobbySession())
            {
                var opening = host.HostAsync(new HostOptions { Nickname = "Hote", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                while (!opening.IsCompleted) yield return null;
                if (opening.IsFaulted) throw opening.Exception;
                var guests = new List<LobbySession>();
                try
                {
                    for (var i = 0; i < count - 1; i++)
                    {
                        var guest = new LobbySession(); guests.Add(guest);
                        var joining = guest.JoinAsync(host.HostInvitation, "Invité" + i, CancellationToken.None);
                        var until = DateTime.UtcNow.AddSeconds(10);
                        while (!joining.IsCompleted && DateTime.UtcNow < until) { host.Pump(); yield return null; }
                        Assert.That(joining.IsCompleted, Is.True, "TLS admission timed out");
                        if (joining.IsFaulted) throw joining.Exception;
                        Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                    }
                    Assert.That(host.PublicSnapshot.Players.Count, Is.EqualTo(count));
                    Assert.That(guests[0].TryStartGame(Guid.NewGuid()), Is.False);
                    var forged = new GameCommand(host.SessionId, Guid.Empty, 0, Guid.NewGuid(), 1, GameCommandKind.Start);
                    Assert.That(guests[0].TryGameCommand(forged), Is.True, "Guest may send a command, never gain authority");
                    var forgedDeadline = DateTime.UtcNow.AddSeconds(10);
                    while (guests[0].LastGameResult == null && DateTime.UtcNow < forgedDeadline)
                    { host.Pump(); guests[0].Pump(); yield return null; }
                    Assert.That(guests[0].LastGameResult, Is.Not.Null);
                    Assert.That(guests[0].LastGameResult.Status, Is.EqualTo(GameCommandStatus.Rejected));
                    Assert.That(host.LocalGameView, Is.Null);
                    var startId = Guid.NewGuid();
                    Assert.That(host.TryStartGame(startId), Is.True, "Host should launch through public API");
                    Assert.That(host.TryStartGame(startId), Is.True, "Same command must be idempotent");
                    Assert.That(host.TryStartGame(Guid.NewGuid()), Is.False, "New start must not redistribute");
                    var deadline = DateTime.UtcNow.AddSeconds(10);
                    while (guests.Any(g => g.LocalGameView == null) && DateTime.UtcNow < deadline)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(guests.All(g => g.LocalGameView != null), Is.True, "Game attribution not received");
                    var views = guests.Select(g => g.LocalGameView).ToArray();
                    Assert.That(views.Select(v => v.GameId).Distinct().Count(), Is.EqualTo(1));
                    Assert.That(views[0].Seats.Select(s => s.SeatIndex).Distinct().Count(), Is.EqualTo(count));
                    Assert.That(views.Count(v => v.Role == GameRole.Wolf) +
                        (host.LocalGameView.Role == GameRole.Wolf ? 1 : 0), Is.EqualTo(count <= 8 ? 2 : 3));
                    Assert.That(views.Where(v => v.Role == GameRole.Villager).All(v => v.WolfPartners.Count == 0), Is.True);
                    Assert.That(guests.All(g => g.LocalGameView.GameId == host.LocalGameView.GameId), Is.True);
                    var beforeBytes = GameWire.WriteView(guests[0].LocalGameView);
                    var guestViewEvents = 0;
                    guests[0].GameViewChanged += _ => guestViewEvents++;
                    var rules = typeof(LobbySession).GetField("gameRules", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host);
                    rules.GetType().GetMethod("AdvancePrivateRevision", BindingFlags.Instance | BindingFlags.NonPublic)
                        .Invoke(rules, null);
                    typeof(LobbySession).GetMethod("BroadcastGameViews", BindingFlags.Instance | BindingFlags.NonPublic)
                        .Invoke(host, null);
                    for (var i = 0; i < 10; i++) { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(guestViewEvents, Is.EqualTo(0), "Private revision must not emit a third-party view");
                    Assert.That(GameWire.WriteView(guests[0].LocalGameView), Is.EqualTo(beforeBytes));
                    Assert.That(guests[0].LocalGameView.Revision, Is.EqualTo(views[0].Revision));
                    using (var late = new LobbySession())
                    {
                        var joining = late.JoinAsync(host.HostInvitation, "Tardif", CancellationToken.None);
                        deadline = DateTime.UtcNow.AddSeconds(10);
                        while (!joining.IsCompleted && DateTime.UtcNow < deadline) { host.Pump(); yield return null; }
                        Assert.That(joining.IsCompleted, Is.True);
                        Assert.That(late.State, Is.EqualTo(LobbyState.Failed));
                        Assert.That(late.Error, Is.EqualTo(LobbyError.AccessDenied));
                        Assert.That(host.LocalGameView.GameId, Is.EqualTo(views[0].GameId));
                    }
                }
                finally { foreach (var guest in guests) guest.Dispose(); }
            }
        }

        [UnityTest]
        public IEnumerator QueuedGazeIsDroppedAtWriterAfterNightStarts()
        {
            using (var host = new LobbySession())
            {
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
                        var joining = guest.JoinAsync(host.HostInvitation, "Invité" + i, CancellationToken.None);
                        var deadline = DateTime.UtcNow.AddSeconds(10);
                        while (!joining.IsCompleted && DateTime.UtcNow < deadline) { host.Pump(); yield return null; }
                        Assert.That(joining.IsCompleted, Is.True);
                        Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                    }
                    var memberList = (System.Collections.IEnumerable)typeof(LobbySession)
                        .GetField("members", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host);
                    TlsPeer targetPeer = null;
                    foreach (var member in memberList)
                        if ((Guid)member.GetType().GetField("Id").GetValue(member) == guests[1].LocalPlayerId)
                            targetPeer = (TlsPeer)member.GetType().GetField("Peer").GetValue(member);
                    Assert.That(targetPeer, Is.Not.Null);
                    var writer = (SemaphoreSlim)typeof(TlsPeer)
                        .GetField("writer", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(targetPeer);
                    var hostSawGaze = 0; var targetSawGaze = 0;
                    writer.Wait();
                    try
                    {
                        host.GazeReceived += _ => hostSawGaze++;
                        guests[1].GazeReceived += _ => targetSawGaze++;
                        Assert.That(guests[0].TrySendGaze(35, 0), Is.True);
                        var deadline = DateTime.UtcNow.AddSeconds(10);
                        while (hostSawGaze == 0 && DateTime.UtcNow < deadline)
                        { host.Pump(); yield return null; }
                        Assert.That(hostSawGaze, Is.EqualTo(1), "Gaze must enter the held writer queue");
                        Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                    }
                    finally { writer.Release(); }
                    var until = DateTime.UtcNow.AddSeconds(10);
                    while (guests[1].LocalGameView == null && DateTime.UtcNow < until)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(guests[1].LocalGameView, Is.Not.Null, "No frame sequence hole after dropping gaze");
                    Assert.That(guests[1].LocalGameView.CanSeeGaze, Is.False);
                    Assert.That(guests[1].State, Is.EqualTo(LobbyState.Joined));
                    var stale = targetPeer.SendAsync(FrameType.GazeView,
                        LobbyProtocol.GazeView(guests[0].LocalPlayerId, 999, 35, 0), CancellationToken.None);
                    while (!stale.IsCompleted) yield return null;
                    if (stale.IsFaulted) throw stale.Exception;
                    for (var i = 0; i < 30; i++) { guests[1].Pump(); yield return null; }
                    Assert.That(guests[1].State, Is.EqualTo(LobbyState.Joined));
                    Assert.That(guests[1].LocalGameView.CanSeeGaze, Is.False);
                    Assert.That(targetSawGaze, Is.EqualTo(0), "Old-epoch gaze must not reach sleeping recipient");
                }
                finally { foreach (var guest in guests) guest.Dispose(); }
            }
        }

        [UnityTest]
        public IEnumerator RealMenuButtonOpensPrivateCardAndFreezesSceneSeats()
        {
            yield return SceneManager.LoadSceneAsync("Campfire"); yield return null;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<MultiplayerBootstrap>();
            bootstrap.StartMultiplayer(); yield return null;
            var menu = bootstrap.Menu;
            Assert.That(menu.TryOpenCreate(), Is.True);
            menu.SetNickname("Hote"); menu.SetAddress("127.0.0.1");
            var reserved = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
            reserved.Start(); var port = ((System.Net.IPEndPoint)reserved.LocalEndpoint).Port; reserved.Stop();
            menu.SetPort(port.ToString()); Assert.That(menu.BeginHost(), Is.True);
            var deadline = DateTime.UtcNow.AddSeconds(15);
            while (menu.ScreenName != "Salon" && DateTime.UtcNow < deadline) yield return null;
            Assert.That(menu.ScreenName, Is.EqualTo("Salon"));
            var guests = new List<LobbySession>();
            try
            {
                for (var i = 0; i < 5; i++)
                {
                    var guest = new LobbySession(); guests.Add(guest);
                    var joining = guest.JoinAsync(bootstrap.Session.HostInvitation, "Invité" + i, CancellationToken.None);
                    deadline = DateTime.UtcNow.AddSeconds(10);
                    while (!joining.IsCompleted && DateTime.UtcNow < deadline) yield return null;
                    Assert.That(joining.IsCompleted, Is.True);
                    if (joining.IsFaulted) throw joining.Exception;
                }
                deadline = DateTime.UtcNow.AddSeconds(10);
                while (menu.VisiblePlayerCount != 6 && DateTime.UtcNow < deadline) yield return null;
                Assert.That(menu.VisiblePlayerCount, Is.EqualTo(6));
                var button = Array.Find(menu.GetComponentsInChildren<Button>(), b => b.gameObject.name == "Lancer la partie");
                Assert.That(button, Is.Not.Null); Assert.That(button.interactable, Is.True);
                button.onClick.Invoke();
                deadline = DateTime.UtcNow.AddSeconds(10);
                while ((bootstrap.Session.LocalGameView == null || menu.ScreenName != "Vue") && DateTime.UtcNow < deadline) yield return null;
                Assert.That(menu.ScreenName, Is.EqualTo("Vue"));
                Assert.That(bootstrap.Session.LocalGameView, Is.Not.Null);
                Assert.That(bootstrap.GamePresenter.Current, Is.SameAs(bootstrap.Session.LocalGameView));
                var roleText = Array.Find(bootstrap.GetComponent<CompactRoleHud>().GetComponentsInChildren<Text>(), t => t.gameObject.name == "Rôle personnel");
                Assert.That(roleText, Is.Not.Null);
                var game = bootstrap.Session.LocalGameView;
                Assert.That(roleText.text.Contains(game.Role == GameRole.Wolf ? "Loup-Garou" : "Villageois"), Is.True);
                menu.Preferences.SetTextScale(1.25f);
                yield return null;
                roleText = Array.Find(bootstrap.GetComponent<CompactRoleHud>().GetComponentsInChildren<Text>(), t => t.gameObject.name == "Rôle personnel");
                Assert.That(roleText.fontSize, Is.EqualTo(Mathf.RoundToInt(16 * 1.25f)));
                var ring = UnityEngine.Object.FindFirstObjectByType<SeatRing>();
                deadline = DateTime.UtcNow.AddSeconds(10);
                while ((ring.LocalSeat == null || ring.LocalSeat.Id != game.Seats.First(s => s.PlayerId == game.SelfId).SeatIndex) &&
                    DateTime.UtcNow < deadline) yield return null;
                Assert.That(ring.LocalSeat.Id, Is.EqualTo(game.Seats.First(s => s.PlayerId == game.SelfId).SeatIndex));
                Assert.That(ring.Seats.Where(s => s.PlayerId != game.SelfId.ToString("N"))
                    .All(s => !s.Avatar.activeSelf), Is.True);
                Assert.That(UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
                Assert.That(menu.ScreenName, Is.EqualTo("Vue"));
                menu.SendMessage("Escape");
                Assert.That(menu.ScreenName, Is.EqualTo("Partie"));
            }
            finally
            {
                menu.Preferences.SetTextScale(1f);
                foreach (var guest in guests) guest.Dispose();
                bootstrap.Session.Dispose();
            }
        }

        [UnityTest]
        public IEnumerator DepartureQueuedBeforePumpBlocksSixPlayerStart()
        {
            using (var host = new LobbySession())
            {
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
                        var joining = guest.JoinAsync(host.HostInvitation, "Invité" + i, CancellationToken.None);
                        var deadline = DateTime.UtcNow.AddSeconds(10);
                        while (!joining.IsCompleted && DateTime.UtcNow < deadline) { host.Pump(); yield return null; }
                        Assert.That(joining.IsCompleted, Is.True);
                    }
                    Assert.That(host.PublicSnapshot.Players.Count, Is.EqualTo(6));
                    var departing = guests[4].LeaveAsync();
                    while (!departing.IsCompleted) yield return null;
                    var until = DateTime.UtcNow.AddSeconds(10);
                    while (host.QueuedEventCount == 0 && DateTime.UtcNow < until) yield return null;
                    Assert.That(host.QueuedEventCount, Is.GreaterThan(0), "Remove must already be queued");
                    Assert.That(host.PublicSnapshot.Players.Count, Is.EqualTo(6), "Snapshot is intentionally stale");
                    Assert.That(host.TryStartGame(Guid.NewGuid()), Is.False,
                        "Host click must drain the received departure before validating six players");
                    host.Pump();
                    Assert.That(host.PublicSnapshot.Players.Count, Is.EqualTo(5));
                    Assert.That(host.LocalGameView, Is.Null);
                }
                finally { foreach (var guest in guests) guest.Dispose(); }
            }
        }

        [UnityTest]
        public IEnumerator LegacyInvitationAndMalformedCodeHaveDifferentLocalErrors()
        {
            using (var host = new LobbySession())
            using (var guest = new LobbySession())
            {
                var opening = host.HostAsync(new HostOptions { Nickname = "Hote", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                while (!opening.IsCompleted) yield return null;
                if (opening.IsFaulted) throw opening.Exception;
                Assert.That(host.HostInvitation, Does.StartWith("WW2"));
                var legacy = ToLegacy(host.HostInvitation);
                var joining = guest.JoinAsync(legacy, "Invité", CancellationToken.None);
                var deadline = DateTime.UtcNow.AddSeconds(10);
                while (!joining.IsCompleted && DateTime.UtcNow < deadline) { host.Pump(); yield return null; }
                Assert.That(joining.IsCompleted, Is.True);
                Assert.That(guest.State, Is.EqualTo(LobbyState.Failed));
                Assert.That(guest.Error, Is.EqualTo(LobbyError.VersionMismatch));
                Assert.That(host.PublicSnapshot.Players.Count, Is.EqualTo(1), "Mismatch must stop before TLS admission");
                using (var other = new LobbySession())
                {
                    var newer = WithProtocolVersion(host.HostInvitation, 99);
                    var wrongProtocol = other.JoinAsync(newer, "Invité", CancellationToken.None);
                    while (!wrongProtocol.IsCompleted) yield return null;
                    Assert.That(other.Error, Is.EqualTo(LobbyError.VersionMismatch),
                        "A well-formed WW2 with a different wire protocol is incompatible");
                }
            }
            using (var malformed = new LobbySession())
            {
                // Valid-looking legacy prefix but invalid checksum remains CodeInvalid.
                var raw = new LobbyInvitation("127.0.0.1", 7777, Guid.NewGuid(), new byte[32], new byte[32]).Encode();
                var old = ToLegacy(raw);
                var broken = CorruptChecksum(old);
                var joining = malformed.JoinAsync(broken, "Invité", CancellationToken.None);
                while (!joining.IsCompleted) yield return null;
                Assert.That(malformed.Error, Is.EqualTo(LobbyError.CodeInvalid));
            }
            using (var malformed = new LobbySession())
            {
                var current = new LobbyInvitation("127.0.0.1", 7777, Guid.NewGuid(),
                    new byte[32], new byte[32]).Encode();
                var joining = malformed.JoinAsync(CorruptChecksum(current), "Invité", CancellationToken.None);
                while (!joining.IsCompleted) yield return null;
                Assert.That(malformed.Error, Is.EqualTo(LobbyError.CodeInvalid));
            }
        }

        static string ToLegacy(string current)
        {
            var encoded = current.Substring(3).Replace('-', '+').Replace('_', '/');
            var bytes = Convert.FromBase64String(encoded.PadRight((encoded.Length + 3) / 4 * 4, '='));
            if (current.StartsWith("WW2", StringComparison.Ordinal))
            {
                var old = new byte[bytes.Length - 1];
                old[0] = 1;
                Array.Copy(bytes, 2, old, 1, bytes.Length - 2);
                bytes = old;
            }
            else bytes[0] = 1;
            using (var sha = SHA256.Create())
            {
                var digest = sha.ComputeHash(bytes, 0, bytes.Length - 8);
                Array.Copy(digest, 0, bytes, bytes.Length - 8, 8);
            }
            return "WW1" + Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }
        static string WithProtocolVersion(string current, byte version)
        {
            var encoded = current.Substring(3).Replace('-', '+').Replace('_', '/');
            var bytes = Convert.FromBase64String(encoded.PadRight((encoded.Length + 3) / 4 * 4, '='));
            bytes[1] = version;
            using (var sha = SHA256.Create())
            {
                var digest = sha.ComputeHash(bytes, 0, bytes.Length - 8);
                Array.Copy(digest, 0, bytes, bytes.Length - 8, 8);
            }
            return "WW2" + Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }
        static string CorruptChecksum(string code)
        {
            var encoded = code.Substring(3).Replace('-', '+').Replace('_', '/');
            var bytes = Convert.FromBase64String(encoded.PadRight((encoded.Length + 3) / 4 * 4, '='));
            bytes[bytes.Length - 1] ^= 0x40;
            return code.Substring(0, 3) + Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        [UnityTest]
        public IEnumerator LegacyWireEnvelopeIsClosedWithoutFalseVersionRejection()
        {
            using (var host = new LobbySession())
            {
                var opening = host.HostAsync(new HostOptions { Nickname = "Hote", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                while (!opening.IsCompleted) yield return null;
                if (opening.IsFaulted) throw opening.Exception;
                Assert.That(LobbyInvitation.TryParse(host.HostInvitation, out var invite), Is.True);
                var connecting = TlsTransport.ConnectAsync(invite.Endpoint, invite.Port, invite.Fingerprint, CancellationToken.None);
                while (!connecting.IsCompleted) yield return null;
                if (connecting.IsFaulted) throw connecting.Exception;
                using (var peer = connecting.Result)
                {
                    var stream = (SslStream)typeof(TlsPeer).GetField("stream", BindingFlags.Instance | BindingFlags.NonPublic)
                        .GetValue(peer);
                    var oldHello = new byte[] { 0, 0, 0, 6, 1, (byte)FrameType.Hello, 0, 0, 0, 1 };
                    var writing = stream.WriteAsync(oldHello, 0, oldHello.Length);
                    while (!writing.IsCompleted) yield return null;
                    if (writing.IsFaulted) throw writing.Exception;
                    using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5)))
                    {
                        var receiving = peer.ReceiveAsync(timeout.Token);
                        while (!receiving.IsCompleted) yield return null;
                        Assert.That(receiving.IsFaulted, Is.True,
                            "A protocol-1 frame cannot be given a protocol-2 Reject envelope");
                        Assert.That(host.PublicSnapshot.Players.Count, Is.EqualTo(1));
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator JoinMenuNamesValidLegacyVersionAndMalformedCodeSeparately()
        {
            yield return SceneManager.LoadSceneAsync("Campfire"); yield return null;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<MultiplayerBootstrap>();
            bootstrap.StartMultiplayer(); yield return null;
            var menu = bootstrap.Menu;
            Assert.That(menu.TryOpenJoin(), Is.True);
            menu.SetNickname("Invité");
            var current = new LobbyInvitation("127.0.0.1", 7777, Guid.NewGuid(),
                new byte[32], new byte[32]).Encode();
            menu.SetInvitation(ToLegacy(current));
            Assert.That(menu.BeginJoin(), Is.False, "Version mismatch should be local and immediate");
            Assert.That(menu.GetComponentsInChildren<Text>().Any(t => t.text.Contains("autre version")), Is.True);
            menu.SetInvitation(WithProtocolVersion(current, 99));
            Assert.That(menu.BeginJoin(), Is.False);
            Assert.That(menu.GetComponentsInChildren<Text>().Any(t => t.text.Contains("autre version")), Is.True);
            menu.SetInvitation("WW1invalid!");
            Assert.That(menu.BeginJoin(), Is.False);
            Assert.That(menu.GetComponentsInChildren<Text>().Any(t => t.text.Contains("incomplet")), Is.True);
            menu.SetInvitation(CorruptChecksum(current));
            Assert.That(menu.BeginJoin(), Is.False);
            Assert.That(menu.GetComponentsInChildren<Text>().Any(t => t.text.Contains("incomplet")), Is.True);
        }
    }
}
