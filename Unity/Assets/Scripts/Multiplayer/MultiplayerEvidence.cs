using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace Werewolf.Multiplayer
{
    public sealed class MultiplayerEvidence : MonoBehaviour
    {
        private LobbySession session;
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
            public bool reopened;
            public bool hostClosedObserved;
            public int captureCount;
            public string stage;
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
                localPlayerId = "", hostPlayerId = "", orderedPlayerIds = "", stage = "",
                pid = System.Diagnostics.Process.GetCurrentProcess().Id };
            try
            {
                if (string.IsNullOrEmpty(reportPath) || string.IsNullOrEmpty(invitationPath)) throw new InvalidOperationException("QA paths missing");
                if (mode == "tls-host") await HostTls(invitationPath, report);
                else if (mode == "tls-client") await ClientTls(invitationPath, report);
                else if (mode == "admission-host") await HostAdmission(invitationPath, report);
                else if (mode == "admission-client") await ClientAdmission(invitationPath, report);
                else if (mode == "menu-host") await HostMenu(invitationPath, report, Arg(args, "--qa-capture-dir"));
                else if (mode == "menu-client") await ClientMenu(invitationPath, report, Arg(args, "--qa-capture-dir"));
                else throw new InvalidOperationException("Unsupported QA mode");
            }
            catch (Exception ex)
            {
                var active = FindFirstObjectByType<MultiplayerBootstrap>();
                report.error = ex.GetType().Name + ":" + report.stage + ":" +
                    (active?.Menu?.ScreenName ?? "none") + ":" +
                    (active?.Session?.State.ToString() ?? "none") + ":" +
                    (active?.Session?.Error.ToString() ?? "none");
            }
            finally
            {
                if (!string.IsNullOrEmpty(reportPath)) File.WriteAllText(reportPath, JsonUtility.ToJson(report, true));
                Application.Quit(report.state == "Joined" ? 0 : 1);
            }
        }

        private void Update() { session?.Pump(); }

        private async Task HostAdmission(string path, Report report)
        {
            session = new LobbySession();
            try
            {
                await session.HostAsync(new HostOptions { Nickname = "Host", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                if (session.State != LobbyState.Joined) throw new InvalidOperationException("Host failed");
                report.backend = session.CertificateBackend;
                File.WriteAllText(path, session.HostInvitation);
                var deadline = DateTime.UtcNow.AddSeconds(15);
                while (session.PublicSnapshot.Players.Count != 2 && DateTime.UtcNow < deadline)
                    await Task.Delay(20);
                if (session.PublicSnapshot.Players.Count != 2) throw new TimeoutException("Admission timed out");
                FillSessionReport(report);
            }
            finally { await session.LeaveAsync(); session.Dispose(); session = null; }
        }

        private async Task ClientAdmission(string path, Report report)
        {
            session = new LobbySession();
            try
            {
                await session.JoinAsync(File.ReadAllText(path), "Guest", CancellationToken.None);
                if (session.State != LobbyState.Joined) throw new InvalidOperationException(session.Error.ToString());
                FillSessionReport(report);
                await Task.Delay(500);
            }
            finally { await session.LeaveAsync(); session.Dispose(); session = null; }
        }

        private void FillSessionReport(Report report)
        {
            var snapshot = session.PublicSnapshot;
            report.state = session.State.ToString(); report.error = session.Error.ToString();
            report.tls = true; report.playerCount = snapshot.Players.Count;
            report.localPlayerId = session.LocalPlayerId.ToString("N");
            report.hostPlayerId = snapshot.HostPlayerId.ToString("N");
            report.orderedPlayerIds = string.Join(",", snapshot.Players.Select(p => p.PlayerId.ToString("N")));
            report.revision = snapshot.Revision;
        }

        private async Task HostMenu(string path, Report report, string captures)
        {
            report.stage = "host-start";
            var bootstrap = FindFirstObjectByType<MultiplayerBootstrap>();
            if (bootstrap == null) throw new InvalidOperationException("Menu bootstrap missing");
            var menu = bootstrap.Menu;
            if (menu == null) throw new InvalidOperationException("Menu missing");
            await Capture(captures, "host-accueil.png", report);
            if (!menu.TryOpenCreate()) throw new InvalidOperationException("Create screen unavailable");
            menu.SetNickname("Hôte"); menu.SetAddress("127.0.0.1");
            var reserved = new TcpListener(IPAddress.Loopback, 0); reserved.Start();
            var port = ((IPEndPoint)reserved.LocalEndpoint).Port; reserved.Stop();
            menu.SetPort(port.ToString());
            if (!menu.BeginHost()) throw new InvalidOperationException("Menu refused create");
            await Capture(captures, "host-attente.png", report);
            report.stage = "host-opening";
            await WaitUntil(() => menu.ScreenName == "Salon", 15);
            report.backend = bootstrap.Session.CertificateBackend;
            menu.SetEvidenceRedaction(true);
            await Capture(captures, "host-salon.png", report);
            var copy = menu.GetComponentsInChildren<Button>(true).FirstOrDefault(button =>
                button.GetComponentInChildren<Text>()?.text == "Copier l'invitation");
            if (copy == null) throw new InvalidOperationException("Copy invitation control missing");
            var previousClipboard = GUIUtility.systemCopyBuffer;
            try
            {
                copy.onClick.Invoke();
                if (GUIUtility.systemCopyBuffer != bootstrap.Session.HostInvitation)
                    throw new InvalidOperationException("Explicit copy failed");
            }
            finally { GUIUtility.systemCopyBuffer = previousClipboard; }
            menu.SendMessage("Escape");
            await Capture(captures, "host-vue-feu.png", report);
            menu.SendMessage("Escape");
            var originalScale = menu.Preferences.TextScale;
            var originalContrast = menu.Preferences.HighContrast;
            var originalMotion = menu.Preferences.ReduceMotion;
            menu.ShowAccessibility(); menu.Preferences.SetTextScale(1.5f);
            menu.Preferences.SetHighContrast(true); menu.Preferences.SetReduceMotion(true);
            await Capture(captures, "host-accessibilite-150.png", report);
            var accessibilityScroll = menu.GetComponentInChildren<UnityEngine.UI.ScrollRect>(true);
            if (accessibilityScroll != null) accessibilityScroll.verticalNormalizedPosition = 0;
            await Capture(captures, "host-accessibilite-150-bas.png", report);
            menu.Preferences.SetTextScale(originalScale);
            menu.Preferences.SetHighContrast(originalContrast);
            menu.Preferences.SetReduceMotion(originalMotion);
            menu.SendMessage("Escape");
            File.WriteAllText(path, bootstrap.Session.HostInvitation);
            report.stage = "host-await-guest";
            await WaitUntil(() => bootstrap.Session.PublicSnapshot?.Players.Count == 2, 20);
            FillFrom(bootstrap.Session, report);
            menu.SetEvidenceRedaction(true);
            await Capture(captures, "host-deux-presences.png", report);
            report.stage = "host-await-guest-capture";
            await WaitUntil(() => File.Exists(path + ".client-captured"), 20);
            menu.LeaveLobby(); menu.LeaveLobby();
            report.stage = "host-closing";
            await WaitUntil(() => menu.ScreenName == "Accueil", 10);
            menu.TryOpenCreate();
            if (!menu.BeginHost()) throw new InvalidOperationException("Host reopen rejected");
            report.stage = "host-reopening";
            await WaitUntil(() => menu.ScreenName == "Salon", 15);
            report.reopened = bootstrap.Session.State == LobbyState.Joined;
            menu.SetEvidenceRedaction(true);
            await Capture(captures, "host-reouvert.png", report);
            await bootstrap.Session.LeaveAsync();
        }

        private async Task ClientMenu(string path, Report report, string captures)
        {
            report.stage = "client-start";
            var bootstrap = FindFirstObjectByType<MultiplayerBootstrap>();
            if (bootstrap == null) throw new InvalidOperationException("Menu bootstrap missing");
            var menu = bootstrap.Menu;
            menu.TryOpenJoin(); menu.SetNickname("Invité"); menu.SetInvitation("code erroné");
            if (menu.BeginJoin()) throw new InvalidOperationException("Malformed code accepted");
            menu.SetEvidenceRedaction(true);
            await Capture(captures, "client-erreur-code.png", report);
            var real = File.ReadAllText(path);
            if (!LobbyInvitation.TryParse(real, out var parsed)) throw new InvalidDataException("Host invitation invalid");
            var unreachable = new LobbyInvitation(parsed.Endpoint, 1, parsed.LobbyId,
                parsed.Secret, parsed.Fingerprint).Encode();
            menu.SetInvitation(unreachable);
            if (!menu.BeginJoin()) throw new InvalidOperationException("Valid invitation rejected locally");
            menu.CancelPending();
            report.stage = "client-cancel";
            await WaitUntil(() => menu.ScreenName == "Rejoindre", 10);
            menu.SetEvidenceRedaction(true);
            await Capture(captures, "client-apres-annulation.png", report);
            menu.SetInvitation(real);
            if (!menu.BeginJoin()) throw new InvalidOperationException("Retry rejected");
            report.stage = "client-retry-" + bootstrap.Session.State + "-" + bootstrap.Session.Error;
            await WaitUntil(() => menu.ScreenName == "Salon", 20);
            await WaitUntil(() => bootstrap.Session.PublicSnapshot?.Players.Count == 2, 15);
            FillFrom(bootstrap.Session, report);
            menu.SetEvidenceRedaction(true);
            await Capture(captures, "client-salon.png", report);
            var compactScroll = menu.GetComponentInChildren<UnityEngine.UI.ScrollRect>(true);
            if (compactScroll != null) compactScroll.verticalNormalizedPosition = 0;
            await Capture(captures, "client-salon-bas.png", report);
            File.WriteAllText(path + ".client-captured", "ok");
            report.stage = "client-host-loss";
            await WaitUntil(() => menu.ScreenName == "Perte", 20);
            report.hostClosedObserved = bootstrap.Session.Error == LobbyError.HostClosed;
            report.error = bootstrap.Session.Error.ToString();
            await Capture(captures, "client-hote-ferme.png", report);
            await bootstrap.Session.LeaveAsync();
        }

        private static void FillFrom(LobbySession target, Report report)
        {
            var snapshot = target.PublicSnapshot;
            report.state = target.State.ToString(); report.error = target.Error.ToString();
            report.tls = true; report.playerCount = snapshot.Players.Count;
            report.localPlayerId = target.LocalPlayerId.ToString("N");
            report.hostPlayerId = snapshot.HostPlayerId.ToString("N");
            report.orderedPlayerIds = string.Join(",", snapshot.Players.Select(p => p.PlayerId.ToString("N")));
            report.revision = snapshot.Revision;
        }

        private static async Task WaitUntil(Func<bool> condition, int seconds)
        {
            var deadline = DateTime.UtcNow.AddSeconds(seconds);
            while (!condition() && DateTime.UtcNow < deadline) await Task.Delay(25);
            if (!condition()) throw new TimeoutException("Menu scenario state deadline");
        }
        private static async Task Capture(string directory, string name, Report report)
        {
            if (string.IsNullOrEmpty(directory)) return;
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, name);
            await Task.Delay(220); // let the interruptible panel fade reach its visible state
            ScreenCapture.CaptureScreenshot(path);
            var deadline = DateTime.UtcNow.AddSeconds(4);
            while (!File.Exists(path) && DateTime.UtcNow < deadline) await Task.Delay(50);
            if (!File.Exists(path) || new FileInfo(path).Length == 0)
                throw new IOException("Player screenshot failed: " + name);
            report.captureCount++;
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
