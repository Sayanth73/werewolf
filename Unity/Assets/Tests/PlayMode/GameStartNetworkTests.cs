using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine.TestTools;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class GameStartNetworkTests
    {
        [UnityTest]
        public IEnumerator SixRealConnectionsReceiveOneGame()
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
                        var until = DateTime.UtcNow.AddSeconds(10);
                        while (!joining.IsCompleted && DateTime.UtcNow < until) { host.Pump(); yield return null; }
                        Assert.That(joining.IsCompleted, Is.True, "TLS admission timed out");
                        if (joining.IsFaulted) throw joining.Exception;
                        Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                    }
                    Assert.That(host.PublicSnapshot.Players.Count, Is.EqualTo(6));
                    Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True, "Host should launch through public API");
                    var deadline = DateTime.UtcNow.AddSeconds(10);
                    while (guests.Any(g => g.LocalGameView == null) && DateTime.UtcNow < deadline)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(guests.All(g => g.LocalGameView != null), Is.True, "Game attribution not received");
                    var views = guests.Select(g => g.LocalGameView).ToArray();
                    Assert.That(views.Select(v => v.GameId).Distinct().Count(), Is.EqualTo(1));
                    Assert.That(views[0].Seats.Select(s => s.SeatIndex).Distinct().Count(), Is.EqualTo(6));
                }
                finally { foreach (var guest in guests) guest.Dispose(); }
            }
        }
    }
}
