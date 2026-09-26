using System;
using System.Collections;
using System.Net;
using System.Net.Sockets;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine.TestTools;
using Werewolf.Multiplayer;
using System.Reflection;

namespace Werewolf.Multiplayer.Tests
{
    public sealed class LobbyTransportTests
    {
        [UnityTest]
        public IEnumerator SaturatedVoiceDropsWithoutConsumingReliableBudgetOrTlsSequence()
        {
            var host = new LobbySession(); var guest = new LobbySession();
            var opening = host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            try
            {
                var joining = guest.JoinAsync(host.HostInvitation, "Guest", CancellationToken.None);
                var until = DateTime.UtcNow.AddSeconds(10);
                while (!joining.IsCompleted && DateTime.UtcNow < until) { host.Pump(); yield return null; }
                Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                var peer = (TlsPeer)typeof(LobbySession).GetField("upstream", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(guest);
                var writer = (SemaphoreSlim)typeof(TlsPeer).GetField("writer", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(peer);
                var sequence = (int)typeof(TlsPeer).GetField("sendSequence", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(peer);
                writer.Wait();
                Task reliable;
                try
                {
                    for (int s = 0; s < 12; s++)
                    {
                        var author = Guid.NewGuid();
                        for (int i = 0; i < 10; i++)
                            Assert.That(peer.TryQueueVoice(FrameType.VoiceIntent,
                                VoiceWire.WriteIntent(1, (uint)(i + 1), new byte[VoiceWire.BlockBytes]),
                                () => false, author, 1), Is.True);
                    }
                    Assert.That(peer.PendingVoiceCount, Is.LessThanOrEqualTo(44));
                    reliable = peer.SendAsync(FrameType.Ping, Array.Empty<byte>(), CancellationToken.None);
                }
                finally { writer.Release(); }
                until = DateTime.UtcNow.AddSeconds(3);
                while ((!reliable.IsCompleted || peer.PendingVoiceCount != 0) && DateTime.UtcNow < until)
                { host.Pump(); guest.Pump(); yield return null; }
                if (reliable.IsFaulted) throw reliable.Exception;
                Assert.That(peer.PendingVoiceCount, Is.Zero);
                Assert.That((int)typeof(TlsPeer).GetField("sendSequence", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(peer),
                    Is.EqualTo(sequence + 1), "Discarded audio must not allocate TLS sequence numbers");
                Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
            }
            finally { guest.Dispose(); host.Dispose(); }
        }
        [UnityTest]
        public IEnumerator ReliableCommandPrecedesQueuedVoiceWithoutTlsSequenceHole()
        {
            var host = new LobbySession(); var guest = new LobbySession();
            var opening = host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            try
            {
                var joining = guest.JoinAsync(host.HostInvitation, "Guest", CancellationToken.None);
                var deadline = DateTime.UtcNow.AddSeconds(10);
                while (!joining.IsCompleted && DateTime.UtcNow < deadline) { host.Pump(); yield return null; }
                Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                var members = (System.Collections.IEnumerable)typeof(LobbySession).GetField("members",
                    BindingFlags.NonPublic | BindingFlags.Instance).GetValue(host);
                TlsPeer outbound = null;
                foreach (var member in members)
                    if ((Guid)member.GetType().GetField("Id").GetValue(member) == guest.LocalPlayerId)
                        outbound = (TlsPeer)member.GetType().GetField("Peer").GetValue(member);
                Assert.That(outbound, Is.Not.Null);
                var inbound = (TlsPeer)typeof(LobbySession).GetField("upstream",
                    BindingFlags.NonPublic | BindingFlags.Instance).GetValue(guest);
                var observed = new System.Collections.Generic.List<FrameType>();
                inbound.ReceivedPayload = (type, _) => { lock (observed) observed.Add(type); };
                var writer = (SemaphoreSlim)typeof(TlsPeer).GetField("writer",
                    BindingFlags.NonPublic | BindingFlags.Instance).GetValue(outbound);
                writer.Wait();
                Task command;
                try
                {
                    for (int i = 0; i < 10; i++)
                        Assert.That(outbound.TryQueueVoice(FrameType.VoiceFrame,
                            VoiceWire.WriteFrame(host.LocalPlayerId, 1, (uint)(i + 1), new byte[VoiceWire.BlockBytes]),
                            () => true, host.LocalPlayerId, 1), Is.True);
                    command = outbound.SendAsync(FrameType.Ping, Array.Empty<byte>(), CancellationToken.None);
                }
                finally { writer.Release(); }
                deadline = DateTime.UtcNow.AddSeconds(5);
                while ((!command.IsCompleted || outbound.PendingVoiceCount > 0) && DateTime.UtcNow < deadline)
                { host.Pump(); guest.Pump(); yield return null; }
                if (command.IsFaulted) throw command.Exception;
                lock (observed)
                {
                    var relevant = observed.FindAll(t => t == FrameType.Ping || t == FrameType.VoiceFrame);
                    Assert.That(relevant.Count, Is.GreaterThan(0));
                    Assert.That(relevant[0], Is.EqualTo(FrameType.Ping));
                }
                Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
            }
            finally { guest.Dispose(); host.Dispose(); }
        }
        [UnityTest]
        public IEnumerator ClientAuthorityFrameDisconnectsWithoutSnapshotMutation()
        {
            var task = RejectClientSnapshot();
            var deadline = DateTime.UtcNow.AddSeconds(15);
            while (!task.IsCompleted && DateTime.UtcNow < deadline) yield return null;
            Assert.IsTrue(task.IsCompleted);
            if (task.IsFaulted) throw task.Exception;
            Assert.IsTrue(task.Result);
        }

        private static async Task<bool> RejectClientSnapshot()
        {
            using (var host = new LobbySession())
            {
                await host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                LobbyInvitation.TryParse(host.HostInvitation, out var code);
                using (var peer = await TlsTransport.ConnectAsync(code.Endpoint, code.Port, code.Fingerprint, CancellationToken.None))
                {
                    byte[] hello;
                    using (var stream = new System.IO.MemoryStream())
                    using (var writer = new System.IO.BinaryWriter(stream))
                    {
                        writer.Write((byte)LobbyProtocol.Version); writer.Write(code.LobbyId.ToByteArray());
                        writer.Write(code.Secret); writer.Write((byte)5); writer.Write(System.Text.Encoding.UTF8.GetBytes("Guest"));
                        hello = stream.ToArray();
                    }
                    await peer.SendAsync(FrameType.Hello, hello, CancellationToken.None);
                    var welcome = peer.ReceiveAsync(CancellationToken.None);
                    for (var i = 0; i < 500 && !welcome.IsCompleted; i++) { host.Pump(); await Task.Delay(5); }
                    if (!welcome.IsCompleted) return false;
                    if ((await welcome).Type != FrameType.Welcome || host.PublicSnapshot.Players.Count != 2) return false;
                    await peer.SendAsync(FrameType.Snapshot, new byte[] { 1, 2, 3 }, CancellationToken.None);
                    for (var i = 0; i < 500 && host.PublicSnapshot.Players.Count != 1; i++)
                    { host.Pump(); await Task.Delay(5); }
                    return host.PublicSnapshot.Players.Count == 1 && host.PublicSnapshot.HostPlayerId == host.LocalPlayerId;
                }
            }
        }

        [UnityTest]
        public IEnumerator WrongPinMapsToCertificateMismatch()
        {
            var task = SessionRejectBadPin();
            var deadline = DateTime.UtcNow.AddSeconds(12);
            while (!task.IsCompleted && DateTime.UtcNow < deadline) yield return null;
            Assert.IsTrue(task.IsCompleted);
            if (task.IsFaulted) throw task.Exception;
            Assert.IsTrue(task.Result);
        }

        private static async Task<bool> SessionRejectBadPin()
        {
            using (var host = new LobbySession())
            using (var guest = new LobbySession())
            {
                await host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                LobbyInvitation.TryParse(host.HostInvitation, out var code);
                var bad = (byte[])code.Fingerprint.Clone(); bad[0] ^= 1;
                var wrong = new LobbyInvitation(code.Endpoint, code.Port, code.LobbyId, code.Secret, bad).Encode();
                await guest.JoinAsync(wrong, "Guest", CancellationToken.None);
                return guest.State == LobbyState.Failed && guest.Error == LobbyError.CertificateMismatch &&
                    host.PublicSnapshot.Players.Count == 1;
            }
        }

        [UnityTest]
        public IEnumerator ConcurrentAdmissionNeverExceedsTwelve()
        {
            var task = ConcurrentCapacity();
            var deadline = DateTime.UtcNow.AddSeconds(20);
            while (!task.IsCompleted && DateTime.UtcNow < deadline) yield return null;
            Assert.IsTrue(task.IsCompleted);
            if (task.IsFaulted) throw task.Exception;
            Assert.IsTrue(task.Result);
        }

        private static async Task<bool> ConcurrentCapacity()
        {
            using (var host = new LobbySession())
            {
                await host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                var guests = new System.Collections.Generic.List<LobbySession>();
                try
                {
                    var joining = new System.Collections.Generic.List<Task>();
                    for (var i = 0; i < 16; i++)
                    {
                        var guest = new LobbySession(); guests.Add(guest);
                        joining.Add(guest.JoinAsync(host.HostInvitation, "Guest", CancellationToken.None));
                    }
                    var all = Task.WhenAll(joining);
                    for (var i = 0; i < 1500 && !all.IsCompleted; i++)
                    { host.Pump(); await Task.Delay(5); }
                    await all;
                    host.Pump();
                    var count = host.PublicSnapshot.Players.Count;
                    var ids = new System.Collections.Generic.HashSet<Guid>();
                    foreach (var p in host.PublicSnapshot.Players) ids.Add(p.PlayerId);
                    return count <= 12 && count >= 2 && ids.Count == count &&
                        guests.FindAll(g => g.State == LobbyState.Joined).Count == count - 1;
                }
                finally { foreach (var guest in guests) guest.Dispose(); }
            }
        }

        [UnityTest]
        public IEnumerator TruncatedFrameAndCancellationReleasePort()
        {
            var task = TruncateCancelAndReuse();
            var deadline = DateTime.UtcNow.AddSeconds(20);
            while (!task.IsCompleted && DateTime.UtcNow < deadline) yield return null;
            Assert.IsTrue(task.IsCompleted);
            if (task.IsFaulted) throw task.Exception;
            Assert.IsTrue(task.Result);
        }

        private static async Task<bool> TruncateCancelAndReuse()
        {
            using (var cert = SessionCertificate.Create())
            {
                var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start();
                var port = ((IPEndPoint)listener.LocalEndpoint).Port;
                try
                {
                    var socket = new TcpClient();
                    var connecting = socket.ConnectAsync("127.0.0.1", port);
                    var accept = listener.AcceptTcpClientAsync(); await connecting;
                    using (var ssl = new SslStream(socket.GetStream(), false, (sender, certificate, chain, errors) =>
                    {
                        using (var sha = SHA256.Create())
                            return certificate != null && LobbyProtocol.FixedTimeEquals(
                                sha.ComputeHash(certificate.GetRawCertData()), cert.Fingerprint);
                    }))
                    {
                        var auth = ssl.AuthenticateAsClientAsync("127.0.0.1", null, SslProtocols.Tls12, false);
                        using (var server = await TlsTransport.AuthenticateServerAsync(await accept, cert, CancellationToken.None))
                        {
                            await auth;
                            await ssl.WriteAsync(new byte[] { 0, 0, 0, 10, 1 }, 0, 5);
                            socket.Close();
                            try { await server.ReceiveAsync(CancellationToken.None); return false; }
                            catch (System.IO.EndOfStreamException) { }
                            catch (System.IO.IOException) { }
                        }
                    }
                    var accept2 = listener.AcceptTcpClientAsync();
                    var client2 = TlsTransport.ConnectAsync("127.0.0.1", port, cert.Fingerprint, CancellationToken.None);
                    using (var server2 = await TlsTransport.AuthenticateServerAsync(await accept2, cert, CancellationToken.None))
                    using (var peer2 = await client2)
                    using (var cancellation = new CancellationTokenSource(100))
                    {
                        try { await server2.ReceiveAsync(cancellation.Token); return false; }
                        catch (OperationCanceledException) { }
                        catch (System.IO.IOException) { }
                        catch (ObjectDisposedException) { }
                    }
                }
                finally { listener.Stop(); }
                var replacement = new TcpListener(IPAddress.Loopback, port);
                replacement.Start(); replacement.Stop();
                return true;
            }
        }

        [UnityTest]
        public IEnumerator InvalidFrameLengthsAreRejectedBeforeAllocation()
        {
            var task = InvalidLengths();
            var deadline = DateTime.UtcNow.AddSeconds(15);
            while (!task.IsCompleted && DateTime.UtcNow < deadline) yield return null;
            Assert.IsTrue(task.IsCompleted);
            if (task.IsFaulted) throw task.Exception;
            Assert.IsTrue(task.Result);
        }

        private static async Task<bool> InvalidLengths()
        {
            using (var cert = SessionCertificate.Create())
            {
                foreach (var prefix in new[] { new byte[4], new byte[] { 255, 255, 255, 255 },
                    new byte[] { 0, 0, 128, 1 } })
                {
                    var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start();
                    try
                    {
                        var socket = new TcpClient();
                        var connecting = socket.ConnectAsync("127.0.0.1", ((IPEndPoint)listener.LocalEndpoint).Port);
                        var accept = listener.AcceptTcpClientAsync();
                        await connecting;
                        using (var ssl = new SslStream(socket.GetStream(), false, (sender, certificate, chain, errors) =>
                        {
                            using (var sha = SHA256.Create())
                                return certificate != null && LobbyProtocol.FixedTimeEquals(
                                    sha.ComputeHash(certificate.GetRawCertData()), cert.Fingerprint);
                        }))
                        {
                            var auth = ssl.AuthenticateAsClientAsync("127.0.0.1", null, SslProtocols.Tls12, false);
                            using (var server = await TlsTransport.AuthenticateServerAsync(await accept, cert, CancellationToken.None))
                            {
                                await auth;
                                await ssl.WriteAsync(prefix, 0, prefix.Length);
                                try { await server.ReceiveAsync(CancellationToken.None); return false; }
                                catch (System.IO.InvalidDataException) { }
                            }
                        }
                        socket.Close();
                    }
                    finally { listener.Stop(); }
                }
                return true;
            }
        }

        [UnityTest]
        public IEnumerator TwelveIncludesHostAndThirteenthIsRejected()
        {
            var task = CapacityAndDeparture();
            var deadline = DateTime.UtcNow.AddSeconds(30);
            while (!task.IsCompleted && DateTime.UtcNow < deadline) yield return null;
            Assert.IsTrue(task.IsCompleted);
            if (task.IsFaulted) throw task.Exception;
            Assert.IsTrue(task.Result);
        }

        private static async Task<bool> CapacityAndDeparture()
        {
            using (var host = new LobbySession())
            {
                await host.HostAsync(new HostOptions { Nickname = "Same", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                var guests = new System.Collections.Generic.List<LobbySession>();
                try
                {
                    for (var n = 0; n < 12; n++)
                    {
                        var guest = new LobbySession(); guests.Add(guest);
                        var joining = guest.JoinAsync(host.HostInvitation, "Same", CancellationToken.None);
                        for (var i = 0; i < 500 && !joining.IsCompleted; i++)
                        { host.Pump(); await Task.Delay(5); }
                        await joining;
                    }
                    host.Pump();
                    if (host.PublicSnapshot.Players.Count != 12 || guests[11].Error != LobbyError.Full ||
                        guests[10].State != LobbyState.Joined) return false;
                    var distinct = new System.Collections.Generic.HashSet<Guid>();
                    foreach (var p in host.PublicSnapshot.Players) distinct.Add(p.PlayerId);
                    if (distinct.Count != 12) return false;
                    await guests[0].LeaveAsync();
                    for (var i = 0; i < 500 && host.PublicSnapshot.Players.Count != 11; i++)
                    { host.Pump(); await Task.Delay(5); }
                    return host.PublicSnapshot.Players.Count == 11 && host.PublicSnapshot.Players[10].SeatIndex == 10;
                }
                finally { foreach (var guest in guests) guest.Dispose(); }
            }
        }

        [UnityTest]
        public IEnumerator HostLossAndRetryAreDeterministic()
        {
            var task = HostLossRetry();
            var deadline = DateTime.UtcNow.AddSeconds(20);
            while (!task.IsCompleted && DateTime.UtcNow < deadline) yield return null;
            Assert.IsTrue(task.IsCompleted);
            if (task.IsFaulted) throw task.Exception;
            Assert.IsTrue(task.Result);
        }

        private static async Task<bool> HostLossRetry()
        {
            using (var host = new LobbySession())
            using (var guest = new LobbySession())
            {
                await host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                var first = host.HostInvitation;
                var joining = guest.JoinAsync(first, "Guest", CancellationToken.None);
                for (var i = 0; i < 500 && !joining.IsCompleted; i++) { host.Pump(); await Task.Delay(5); }
                await joining;
                await host.LeaveAsync();
                for (var i = 0; i < 500 && guest.State != LobbyState.Failed; i++)
                { guest.Pump(); await Task.Delay(5); }
                if (guest.State != LobbyState.Failed || guest.Error != LobbyError.HostClosed) return false;
                await guest.LeaveAsync();
                await host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                if (host.HostInvitation == first) return false;
                var second = guest.JoinAsync(host.HostInvitation, "Guest", CancellationToken.None);
                for (var i = 0; i < 500 && !second.IsCompleted; i++) { host.Pump(); await Task.Delay(5); }
                await second;
                return guest.State == LobbyState.Joined && guest.PublicSnapshot.Players.Count == 2;
            }
        }

        [UnityTest]
        public IEnumerator WrongFingerprintRejectsBeforeHello()
        {
            var task = RejectBadPin();
            var deadline = DateTime.UtcNow.AddSeconds(12);
            while (!task.IsCompleted && DateTime.UtcNow < deadline) yield return null;
            Assert.IsTrue(task.IsCompleted);
            if (task.IsFaulted) throw task.Exception;
            Assert.IsTrue(task.Result);
        }

        private static async Task<bool> RejectBadPin()
        {
            using (var cert = SessionCertificate.Create())
            {
                var listener = new TcpListener(IPAddress.Loopback, 0);
                listener.Start();
                try
                {
                    var pin = (byte[])cert.Fingerprint.Clone(); pin[0] ^= 1;
                    var accept = listener.AcceptTcpClientAsync();
                    var connect = TlsTransport.ConnectAsync("127.0.0.1",
                        ((IPEndPoint)listener.LocalEndpoint).Port, pin, CancellationToken.None);
                    var socket = await accept;
                    try { using (var server = await TlsTransport.AuthenticateServerAsync(socket, cert, CancellationToken.None)) { } }
                    catch { }
                    try { using (var client = await connect) { return false; } }
                    catch (System.Security.Authentication.AuthenticationException) { return true; }
                    catch (System.IO.IOException) { return true; }
                }
                finally { listener.Stop(); }
            }
        }

        [UnityTest]
        public IEnumerator WrongSecretNeverCreatesPresence()
        {
            var task = RejectBadSecret();
            var deadline = DateTime.UtcNow.AddSeconds(15);
            while (!task.IsCompleted && DateTime.UtcNow < deadline) yield return null;
            Assert.IsTrue(task.IsCompleted);
            if (task.IsFaulted) throw task.Exception;
            Assert.IsTrue(task.Result);
        }

        private static async Task<bool> RejectBadSecret()
        {
            using (var host = new LobbySession())
            using (var guest = new LobbySession())
            {
                await host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                LobbyInvitation.TryParse(host.HostInvitation, out var code);
                var bad = (byte[])code.Secret.Clone(); bad[0] ^= 1;
                var altered = new LobbyInvitation(code.Endpoint, code.Port, code.LobbyId, bad, code.Fingerprint).Encode();
                var joining = guest.JoinAsync(altered, "Guest", CancellationToken.None);
                for (var i = 0; i < 500 && !joining.IsCompleted; i++)
                { host.Pump(); guest.Pump(); await Task.Delay(10); }
                await joining;
                return guest.Error == LobbyError.AccessDenied && host.PublicSnapshot.Players.Count == 1;
            }
        }

        [UnityTest]
        public IEnumerator TwoSessionsShareAuthoritativePresence()
        {
            var task = AdmissionRoundTrip();
            var deadline = DateTime.UtcNow.AddSeconds(15);
            while (!task.IsCompleted && DateTime.UtcNow < deadline) yield return null;
            Assert.IsTrue(task.IsCompleted, "Admission timed out");
            if (task.IsFaulted) throw task.Exception;
            Assert.IsTrue(task.Result);
        }

        private static async Task<bool> AdmissionRoundTrip()
        {
            using (var host = new LobbySession())
            using (var guest = new LobbySession())
            {
                await host.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                var joining = guest.JoinAsync(host.HostInvitation, "Guest", CancellationToken.None);
                for (var i = 0; i < 100 && (!joining.IsCompleted || host.PublicSnapshot?.Players.Count != 2); i++)
                {
                    host.Pump(); guest.Pump(); await Task.Delay(10);
                }
                await joining;
                return host.State == LobbyState.Joined && guest.State == LobbyState.Joined &&
                    host.PublicSnapshot.Players.Count == 2 && guest.PublicSnapshot.Players.Count == 2 &&
                    host.LocalPlayerId != guest.LocalPlayerId &&
                    host.PublicSnapshot.Players[1].PlayerId == guest.LocalPlayerId;
            }
        }

        [UnityTest]
        public IEnumerator CertificateAndPinnedTlsHandshake()
        {
            var task = RoundTrip();
            var deadline = DateTime.UtcNow.AddSeconds(15);
            while (!task.IsCompleted && DateTime.UtcNow < deadline) yield return null;
            Assert.IsTrue(task.IsCompleted, "TLS timed out");
            if (task.IsFaulted) throw task.Exception;
            Assert.IsTrue(task.Result);
        }

        private static async Task<bool> RoundTrip()
        {
            using (var cert = SessionCertificate.Create())
            {
                var listener = new TcpListener(IPAddress.Loopback, 0);
                listener.Start();
                try
                {
                    var port = ((IPEndPoint)listener.LocalEndpoint).Port;
                    var accept = listener.AcceptTcpClientAsync();
                    var connect = TlsTransport.ConnectAsync("127.0.0.1", port, cert.Fingerprint, CancellationToken.None);
                    var serverTask = TlsTransport.AuthenticateServerAsync(await accept, cert, CancellationToken.None);
                    using (var server = await serverTask)
                    using (var client = await connect)
                    {
                        await client.SendAsync(FrameType.Ping, new byte[] { 7 }, CancellationToken.None);
                        var frame = await server.ReceiveAsync(CancellationToken.None);
                        return cert.Certificate.HasPrivateKey && frame.Type == FrameType.Ping && frame.Payload.Length == 1 && frame.Payload[0] == 7;
                    }
                }
                finally { listener.Stop(); }
            }
        }
    }
}
