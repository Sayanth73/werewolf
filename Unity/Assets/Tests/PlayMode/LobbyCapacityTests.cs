using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.IO;
using System.Text;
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

        [UnityTest]
        public IEnumerator SharedAddressFailuresRecoverWithoutBlockingTwelveAdmissions()
        {
            var task = FailuresAndRecovery();
            var until = DateTime.UtcNow.AddSeconds(35);
            while (!task.IsCompleted && DateTime.UtcNow < until) yield return null;
            Assert.IsTrue(task.IsCompleted);
            if (task.IsFaulted) throw task.Exception;
            Assert.IsTrue(task.Result);
        }
        private static async Task<bool> FailuresAndRecovery()
        {
            using (var host = new LobbySession())
            {
                var clock = DateTime.UtcNow;
                host.BudgetClock = () => clock;
                await host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                LobbyInvitation.TryParse(host.HostInvitation, out var invitation);
                var wrong = (byte[])invitation.Secret.Clone(); wrong[0] ^= 1;
                var wrongCode = new LobbyInvitation(invitation.Endpoint, invitation.Port,
                    invitation.LobbyId, wrong, invitation.Fingerprint).Encode();
                for (var i = 0; i < 5; i++)
                {
                    using (var guest = new LobbySession())
                    {
                        var join = guest.JoinAsync(wrongCode, "Intrus", CancellationToken.None);
                        for (var n = 0; !join.IsCompleted && n < 300; n++) { host.Pump(); await Task.Delay(5); }
                        await join;
                        if (guest.Error != LobbyError.AccessDenied) return false;
                    }
                }
                using (var blocked = new LobbySession())
                {
                    var join = blocked.JoinAsync(host.HostInvitation, "Friend", CancellationToken.None);
                    for (var n = 0; !join.IsCompleted && n < 300; n++) { host.Pump(); await Task.Delay(5); }
                    await join;
                    if (blocked.Error != LobbyError.AccessDenied) return false;
                }
                clock = clock.AddSeconds(31);
                using (var recovered = new LobbySession())
                {
                    var join = recovered.JoinAsync(host.HostInvitation, "Friend", CancellationToken.None);
                    for (var n = 0; !join.IsCompleted && n < 300; n++) { host.Pump(); await Task.Delay(5); }
                    await join;
                    return recovered.State == LobbyState.Joined && host.PublicSnapshot.Players.Count == 2;
                }
            }
        }

        [UnityTest]
        public IEnumerator IPv4AndIPv6LoopbackReachTheSameHost()
        {
            if (!System.Net.Sockets.Socket.OSSupportsIPv6) Assert.Ignore("Host has no IPv6 stack");
            var task = DualStack();
            var until = DateTime.UtcNow.AddSeconds(20);
            while (!task.IsCompleted && DateTime.UtcNow < until) yield return null;
            Assert.IsTrue(task.IsCompleted);
            if (task.IsFaulted) throw task.Exception;
            Assert.IsTrue(task.Result);
        }
        private static async Task<bool> DualStack()
        {
            using (var host = new LobbySession()) using (var v4 = new LobbySession()) using (var v6 = new LobbySession())
            {
                await host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                    AdvertisedEndpoint = "::1" }, CancellationToken.None);
                LobbyInvitation.TryParse(host.HostInvitation, out var code);
                var ipv4 = new LobbyInvitation("127.0.0.1", code.Port, code.LobbyId,
                    code.Secret, code.Fingerprint).Encode();
                var one = v4.JoinAsync(ipv4, "V4", CancellationToken.None);
                for (var n = 0; !one.IsCompleted && n < 300; n++) { host.Pump(); await Task.Delay(5); }
                await one;
                var two = v6.JoinAsync(host.HostInvitation, "V6", CancellationToken.None);
                for (var n = 0; !two.IsCompleted && n < 300; n++) { host.Pump(); await Task.Delay(5); }
                await two;
                return v4.State == LobbyState.Joined && v6.State == LobbyState.Joined &&
                    host.PublicSnapshot.Players.Count == 3;
            }
        }

        [UnityTest]
        public IEnumerator ShortHelloTimeoutFreesCapacityForAnHonestGuest()
        {
            var task = HelloDeadline();
            var until = DateTime.UtcNow.AddSeconds(15);
            while (!task.IsCompleted && DateTime.UtcNow < until) yield return null;
            Assert.IsTrue(task.IsCompleted);
            if (task.IsFaulted) throw task.Exception;
            Assert.IsTrue(task.Result);
        }
        private static async Task<bool> HelloDeadline()
        {
            using (var host = new LobbySession()) using (var honest = new LobbySession())
            {
                host.HelloTimeoutMilliseconds = 100;
                await host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                LobbyInvitation.TryParse(host.HostInvitation, out var code);
                using (var idle = await TlsTransport.ConnectAsync(code.Endpoint, code.Port, code.Fingerprint, CancellationToken.None))
                {
                    using (var deadline = new CancellationTokenSource(1000))
                    {
                        try { await idle.ReceiveAsync(deadline.Token); return false; }
                        catch (EndOfStreamException) { }
                        catch (IOException) { }
                    }
                }
                var join = honest.JoinAsync(host.HostInvitation, "Honest", CancellationToken.None);
                for (var n = 0; !join.IsCompleted && n < 300; n++) { host.Pump(); await Task.Delay(5); }
                await join;
                return honest.State == LobbyState.Joined && host.PublicSnapshot.Players.Count == 2;
            }
        }

        [UnityTest]
        public IEnumerator FloodingPeerIsRemovedWhileHonestPeerKeepsItsSeat()
        {
            var task = FloodAndRecover();
            var until = DateTime.UtcNow.AddSeconds(20);
            while (!task.IsCompleted && DateTime.UtcNow < until) yield return null;
            Assert.IsTrue(task.IsCompleted);
            if (task.IsFaulted) throw task.Exception;
            Assert.IsTrue(task.Result);
        }
        private static async Task<bool> FloodAndRecover()
        {
            using (var host = new LobbySession()) using (var honest = new LobbySession())
            {
                var frozen = DateTime.UtcNow; host.BudgetClock = () => frozen;
                await host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                var join = honest.JoinAsync(host.HostInvitation, "Honest", CancellationToken.None);
                for (var n = 0; !join.IsCompleted && n < 300; n++) { host.Pump(); await Task.Delay(5); }
                await join;
                LobbyInvitation.TryParse(host.HostInvitation, out var code);
                using (var attacker = await TlsTransport.ConnectAsync(code.Endpoint, code.Port, code.Fingerprint, CancellationToken.None))
                {
                    byte[] hello;
                    using (var stream = new MemoryStream()) using (var writer = new BinaryWriter(stream))
                    {
                        writer.Write((byte)LobbyProtocol.Version); writer.Write(code.LobbyId.ToByteArray());
                        writer.Write(code.Secret); writer.Write((byte)8); writer.Write(Encoding.UTF8.GetBytes("Attacker"));
                        hello = stream.ToArray();
                    }
                    await attacker.SendAsync(FrameType.Hello, hello, CancellationToken.None);
                    var welcome = attacker.ReceiveAsync(CancellationToken.None);
                    for (var n = 0; !welcome.IsCompleted && n < 300; n++) { host.Pump(); await Task.Delay(5); }
                    if (!welcome.IsCompleted) return false;
                    var response = await welcome;
                    if (response.Type != FrameType.Welcome || Contains(response.Payload, code.Secret)) return false;
                    for (var i = 0; i < 50; i++)
                    {
                        try { await attacker.SendAsync(FrameType.Pong, Array.Empty<byte>(), CancellationToken.None); }
                        catch (IOException) { break; }
                        catch (ObjectDisposedException) { break; }
                    }
                    for (var n = 0; n < 300 && host.PublicSnapshot.Players.Count != 2; n++)
                    { host.Pump(); honest.Pump(); await Task.Delay(5); }
                    return host.PublicSnapshot.Players.Count == 2 && honest.State == LobbyState.Joined &&
                        host.QueuedEventCount <= 64;
                }
            }
        }
        private static bool Contains(byte[] data, byte[] secret)
        {
            for (var i = 0; i <= data.Length - secret.Length; i++)
            {
                var equal = true;
                for (var j = 0; j < secret.Length; j++) if (data[i + j] != secret[j]) { equal = false; break; }
                if (equal) return true;
            }
            return false;
        }
    }
}
