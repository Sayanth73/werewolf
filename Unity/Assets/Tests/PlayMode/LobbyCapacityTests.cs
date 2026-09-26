using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Werewolf.Multiplayer.Tests
{
    public sealed class LobbyCapacityTests
    {
        [UnityTest]
        public IEnumerator SixAndTwelveShareSnapshotsAndThirteenthFails()
        {
            var task = RunCapacity();
            var until = DateTime.UtcNow.AddSeconds(50);
            while (!task.IsCompleted && DateTime.UtcNow < until) yield return null;
            Assert.IsTrue(task.IsCompleted, "Real sockets did not settle");
            if (task.IsFaulted) throw task.Exception;
            Assert.IsTrue(task.Result);
        }

        private static async Task<bool> RunCapacity()
        {
            using (var host = new LobbySession())
            {
                await host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                var guests = new List<LobbySession>();
                try
                {
                    for (var i = 1; i <= 11; i++)
                    {
                        var guest = new LobbySession(); guests.Add(guest);
                        var join = guest.JoinAsync(host.HostInvitation, "Friend", CancellationToken.None);
                        for (var n = 0; !join.IsCompleted && n < 400; n++) { host.Pump(); await Task.Delay(5); }
                        await join;
                        if (guest.State != LobbyState.Joined) return false;
                        foreach (var prior in guests) prior.Pump();
                        if (i == 5 || i == 11)
                        {
                            var count = i + 1;
                            for (var n = 0; n < 400 && guests.Any(g => g.PublicSnapshot.Players.Count != count); n++)
                            { host.Pump(); foreach (var g in guests) g.Pump(); await Task.Delay(5); }
                            var expected = string.Join(",", host.PublicSnapshot.Players.Select(p => p.PlayerId.ToString("N")));
                            if (host.PublicSnapshot.Players.Count != count ||
                                guests.Any(g => g.PublicSnapshot.Revision != host.PublicSnapshot.Revision ||
                                    string.Join(",", g.PublicSnapshot.Players.Select(p => p.PlayerId.ToString("N"))) != expected)) return false;
                        }
                    }
                    using (var rejected = new LobbySession())
                    {
                        var join = rejected.JoinAsync(host.HostInvitation, "Extra", CancellationToken.None);
                        for (var n = 0; !join.IsCompleted && n < 400; n++) { host.Pump(); await Task.Delay(5); }
                        await join;
                        if (rejected.Error != LobbyError.Full || host.PublicSnapshot.Players.Count != 12) return false;
                    }
                    await guests[4].LeaveAsync();
                    for (var n = 0; n < 400 && host.PublicSnapshot.Players.Count != 11; n++)
                    { host.Pump(); await Task.Delay(5); }
                    return host.PublicSnapshot.Players.Count == 11 &&
                        host.PublicSnapshot.Players.Select(p => p.SeatIndex).SequenceEqual(Enumerable.Range(0, 11));
                }
                finally { foreach (var guest in guests) guest.Dispose(); }
            }
        }
    }
}
