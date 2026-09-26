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
    }
}
