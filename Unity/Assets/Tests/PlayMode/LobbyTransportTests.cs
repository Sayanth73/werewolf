using System;
using System.Collections;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine.TestTools;
using Werewolf.Multiplayer;

namespace Werewolf.Multiplayer.Tests
{
    public sealed class LobbyTransportTests
    {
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
