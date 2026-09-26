using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class GameCompositionNetworkTests
    {
        [UnityTest]
        public IEnumerator HostChoiceReachesEveryGuestAndDrivesPrivateAttribution()
        {
            using (var host = new LobbySession())
            {
                var opening = host.HostAsync(new HostOptions { Nickname = "Hôte", BindPort = 0,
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
                        var until = DateTime.UtcNow.AddSeconds(10);
                        while (!joining.IsCompleted && DateTime.UtcNow < until) { host.Pump(); yield return null; }
                        Assert.That(joining.IsCompleted, Is.True);
                        if (joining.IsFaulted) throw joining.Exception;
                        Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                    }
                    var chosen = new GameComposition(5, 1, 0, 0, 0, CompositionMode.Custom);
                    Assert.That(guests[0].TrySetComposition(chosen), Is.False);
                    Assert.That(guests[0].TryStartGame(Guid.NewGuid()), Is.False);
                    Assert.That(host.TrySetComposition(chosen), Is.True, "Host must be able to edit public counts");
                    var deadline = DateTime.UtcNow.AddSeconds(10);
                    while (guests.Any(g => g.PublicSnapshot.Composition.Wolves != 1) && DateTime.UtcNow < deadline)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(guests.All(g => g.PublicSnapshot.Composition.Villagers == 5 &&
                        g.PublicSnapshot.Composition.Wolves == 1), Is.True);
                    Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                    deadline = DateTime.UtcNow.AddSeconds(10);
                    while (guests.Any(g => g.LocalGameView == null) && DateTime.UtcNow < deadline)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(guests.All(g => g.LocalGameView != null), Is.True);
                    Assert.That(guests.Count(g => g.LocalGameView.Role == GameRole.Wolf) +
                        (host.LocalGameView.Role == GameRole.Wolf ? 1 : 0), Is.EqualTo(1));
                }
                finally { foreach (var guest in guests) guest.Dispose(); }
            }
        }

        [UnityTest]
        public IEnumerator FiveWolvesReceiveFourPartnersOverTlsWithoutRevealingThemToVillage()
        {
            using (var host = new LobbySession())
            {
                var opening = host.HostAsync(new HostOptions { Nickname = "Hôte", BindPort = 0,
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
                        var until = DateTime.UtcNow.AddSeconds(10);
                        while (!joining.IsCompleted && DateTime.UtcNow < until) { host.Pump(); yield return null; }
                        Assert.That(joining.IsCompleted, Is.True);
                        if (joining.IsFaulted) throw joining.Exception;
                        Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                    }
                    Assert.That(host.TrySetComposition(new GameComposition(1, 5, 0, 0, 0,
                        CompositionMode.Custom)), Is.True);
                    var deadline = DateTime.UtcNow.AddSeconds(10);
                    while (guests.Any(g => g.PublicSnapshot.Composition.Wolves != 5) && DateTime.UtcNow < deadline)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(guests.All(g => g.PublicSnapshot.Composition.Wolves == 5), Is.True);
                    Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                    deadline = DateTime.UtcNow.AddSeconds(10);
                    while (guests.Any(g => g.LocalGameView == null) && DateTime.UtcNow < deadline)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(guests.All(g => g.LocalGameView != null), Is.True);
                    var views = guests.Select(g => g.LocalGameView).Append(host.LocalGameView).ToArray();
                    Assert.That(views.Count(v => v.Role == GameRole.Wolf), Is.EqualTo(5));
                    Assert.That(views.Count(v => v.Role == GameRole.Villager), Is.EqualTo(1));
                    foreach (var view in views)
                    {
                        var expected = view.Role == GameRole.Wolf ? 4 : 0;
                        Assert.That(view.WolfPartners.Count, Is.EqualTo(expected));
                        Assert.That(view.WolfPartners.Select(p => p.PlayerId).Distinct().Count(), Is.EqualTo(expected));
                        Assert.That(view.WolfPartners.All(p => p.PlayerId != view.SelfId), Is.True);
                    }
                }
                finally { foreach (var guest in guests) guest.Dispose(); }
            }
        }

        [UnityTest]
        public IEnumerator PresetTracksRosterButCustomStaysVisibleAndBlocksInvalidLaunch()
        {
            using (var host = new LobbySession())
            {
                var opening = host.HostAsync(new HostOptions { Nickname = "Hôte", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                while (!opening.IsCompleted) yield return null;
                if (opening.IsFaulted) throw opening.Exception;
                var guests = new List<LobbySession>();
                try
                {
                    for (var i = 0; i < 6; i++)
                    {
                        var guest = new LobbySession(); guests.Add(guest);
                        var joining = guest.JoinAsync(host.HostInvitation, "Invité" + i, CancellationToken.None);
                        var until = DateTime.UtcNow.AddSeconds(10);
                        while (!joining.IsCompleted && DateTime.UtcNow < until) { host.Pump(); yield return null; }
                        Assert.That(joining.IsCompleted, Is.True);
                        if (joining.IsFaulted) throw joining.Exception;
                    }
                    Assert.That(host.PublicSnapshot.Composition.Mode, Is.EqualTo(CompositionMode.VillageAndWolves));
                    Assert.That(host.PublicSnapshot.Composition.Total, Is.EqualTo(7));
                    Assert.That(host.PublicSnapshot.Composition.Wolves, Is.EqualTo(2));
                    Assert.That(host.TrySetComposition(new GameComposition(6, 1, 0, 0, 0,
                        CompositionMode.Custom)), Is.True);
                    var departure = guests[5].LeaveAsync();
                    while (!departure.IsCompleted) yield return null;
                    var deadline = DateTime.UtcNow.AddSeconds(10);
                    while (host.PublicSnapshot.Players.Count != 6 && DateTime.UtcNow < deadline)
                    { host.Pump(); foreach (var guest in guests.Take(5)) guest.Pump(); yield return null; }
                    Assert.That(host.PublicSnapshot.Composition.Mode, Is.EqualTo(CompositionMode.Custom));
                    Assert.That(host.PublicSnapshot.Composition.Total, Is.EqualTo(7));
                    Assert.That(host.PublicSnapshot.CompositionIssue, Does.Contain("Total 7 / 6"));
                    while (guests[0].PublicSnapshot.Revision < host.PublicSnapshot.Revision &&
                        DateTime.UtcNow < deadline) { host.Pump(); guests[0].Pump(); yield return null; }
                    Assert.That(guests[0].PublicSnapshot.CompositionIssue, Is.EqualTo(host.PublicSnapshot.CompositionIssue));
                    Assert.That(host.TryStartGame(Guid.NewGuid()), Is.False);
                    Assert.That(host.TrySetComposition(new GameComposition(5, 1, 0, 0, 0,
                        CompositionMode.Custom)), Is.True);
                    Assert.That(host.PublicSnapshot.CompositionIssue, Is.Empty);
                    Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                    Assert.That(host.TrySetComposition(GameComposition.Preset(6,
                        CompositionMode.VillageAndWolves)), Is.False);
                }
                finally { foreach (var guest in guests) guest.Dispose(); }
            }
        }

        [UnityTest]
        public IEnumerator SalonKeepsCompositionStatusAndLaunchOutsideScrollingListAtLargeText()
        {
            yield return SceneManager.LoadSceneAsync("Campfire"); yield return null;
            var bootstrap = UnityEngine.Object.FindFirstObjectByType<MultiplayerBootstrap>();
            bootstrap.StartMultiplayer(); yield return null;
            var menu = bootstrap.Menu;
            var originalScale = menu.Preferences.TextScale;
            menu.Preferences.SetTextScale(1.5f);
            Assert.That(menu.TryOpenCreate(), Is.True);
            menu.SetNickname("Hôte"); menu.SetAddress("127.0.0.1");
            var reserved = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
            reserved.Start(); var port = ((System.Net.IPEndPoint)reserved.LocalEndpoint).Port; reserved.Stop();
            menu.SetPort(port.ToString()); Assert.That(menu.BeginHost(), Is.True);
            var deadline = DateTime.UtcNow.AddSeconds(15);
            while (menu.ScreenName != "Salon" && DateTime.UtcNow < deadline) yield return null;
            Assert.That(menu.ScreenName, Is.EqualTo("Salon"));
            try
            {
                var header = menu.GetComponentsInChildren<Transform>().FirstOrDefault(t =>
                    t.name == "Composition fixe");
                Assert.That(header, Is.Not.Null);
                var listScroll = menu.GetComponentInChildren<ScrollRect>();
                Assert.That(header.IsChildOf(listScroll.viewport), Is.False,
                    "Status must remain outside the scrolling viewport");
                var launch = header.GetComponentInChildren<Button>();
                Assert.That(launch, Is.Not.Null);
                Assert.That(launch.gameObject.name, Is.EqualTo("Lancer la partie"));
                Assert.That(launch.interactable, Is.False);
                Assert.That(header.GetComponentsInChildren<Text>().Any(t => t.text.Contains("6 à 12")), Is.True);
                listScroll.verticalNormalizedPosition = 0;
                yield return null;
                Canvas.ForceUpdateCanvases();
                Assert.That(header.gameObject.activeInHierarchy, Is.True);
                var panel = header.parent.GetComponent<RectTransform>();
                var panelRect = panel.rect;
                var status = header.GetComponentsInChildren<Text>().First(t => t.text.Contains("6 à 12"));
                foreach (var control in new[] { header.GetComponent<RectTransform>(),
                    launch.GetComponent<RectTransform>(), status.rectTransform })
                {
                    var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(panel, control);
                    Assert.That(bounds.min.y, Is.GreaterThanOrEqualTo(panelRect.yMin),
                        "Fixed status and launch must stay inside the panel at 150% text");
                    Assert.That(bounds.max.y, Is.LessThanOrEqualTo(panelRect.yMax));
                    Assert.That(bounds.min.x, Is.GreaterThanOrEqualTo(panelRect.xMin));
                    Assert.That(bounds.max.x, Is.LessThanOrEqualTo(panelRect.xMax));
                }
            }
            finally { menu.Preferences.SetTextScale(originalScale); bootstrap.Session.Dispose(); }
        }
    }
}
