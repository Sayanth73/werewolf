using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using UnityEngine.TestTools;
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
    }
}
