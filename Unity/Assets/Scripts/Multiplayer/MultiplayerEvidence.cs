using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Werewolf.Multiplayer
{
    public sealed class MultiplayerEvidence : MonoBehaviour
    {
        [Serializable]
        private sealed class Report
        {
            public string mode;
            public string state;
            public string error;
            public string backend;
            public string build;
            public int pid;
            public int playerCount;
            public string localPlayerId;
            public string hostPlayerId;
            public string orderedPlayerIds;
            public long revision;
            public bool tls;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (!Environment.GetCommandLineArgs().Contains("--qa-multiplayer")) return;
            var obj = new GameObject("MultiplayerEvidence");
            DontDestroyOnLoad(obj);
            obj.AddComponent<MultiplayerEvidence>();
        }

        private async void Start()
        {
            var args = Environment.GetCommandLineArgs();
            var reportPath = Arg(args, "--qa-report");
            var invitationPath = Arg(args, "--qa-invitation-file");
            var mode = Arg(args, "--qa-mode");
            var report = new Report { mode = mode ?? "", state = "Failed", error = "", backend = "Mono", build = Application.version,
                localPlayerId = "", hostPlayerId = "", orderedPlayerIds = "",
                pid = System.Diagnostics.Process.GetCurrentProcess().Id };
            try
            {
                if (string.IsNullOrEmpty(reportPath) || string.IsNullOrEmpty(invitationPath)) throw new InvalidOperationException("QA paths missing");
                if (mode == "tls-host") await HostTls(invitationPath, report);
                else if (mode == "tls-client") await ClientTls(invitationPath, report);
                else throw new InvalidOperationException("Unsupported QA mode");
            }
            catch (Exception ex) { report.error = ex.GetType().Name; }
            finally
            {
                if (!string.IsNullOrEmpty(reportPath)) File.WriteAllText(reportPath, JsonUtility.ToJson(report, true));
                Application.Quit(report.state == "Joined" ? 0 : 1);
            }
        }

        private static async Task HostTls(string path, Report report)
        {
            using (var certificate = SessionCertificate.Create())
            {
                var listener = new TcpListener(IPAddress.Loopback, 0);
                listener.Start();
                try
                {
                    report.backend = certificate.Backend;
                    var secret = new byte[32];
                    using (var rng = System.Security.Cryptography.RandomNumberGenerator.Create()) rng.GetBytes(secret);
                    var invitation = new LobbyInvitation("127.0.0.1", ((IPEndPoint)listener.LocalEndpoint).Port,
                        Guid.NewGuid(), secret, certificate.Fingerprint);
                    File.WriteAllText(path, invitation.Encode());
                    var socket = await listener.AcceptTcpClientAsync();
                    using (var peer = await TlsTransport.AuthenticateServerAsync(socket, certificate, CancellationToken.None))
                    {
                        var frame = await peer.ReceiveAsync(CancellationToken.None);
                        if (frame.Type != FrameType.Ping) throw new InvalidDataException("Missing ping");
                        await peer.SendAsync(FrameType.Pong, Array.Empty<byte>(), CancellationToken.None);
                        report.tls = true; report.state = "Joined";
                    }
                }
                finally { listener.Stop(); }
            }
        }

        private static async Task ClientTls(string path, Report report)
        {
            if (!LobbyInvitation.TryParse(File.ReadAllText(path), out var invitation)) throw new InvalidDataException("Invalid invitation");
            using (var peer = await TlsTransport.ConnectAsync(invitation.Endpoint, invitation.Port,
                invitation.Fingerprint, CancellationToken.None))
            {
                await peer.SendAsync(FrameType.Ping, Array.Empty<byte>(), CancellationToken.None);
                var response = await peer.ReceiveAsync(CancellationToken.None);
                if (response.Type != FrameType.Pong) throw new InvalidDataException("Missing pong");
                report.tls = true; report.state = "Joined";
            }
        }

        private static string Arg(string[] args, string key)
        {
            var index = Array.IndexOf(args, key);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }
    }
}
