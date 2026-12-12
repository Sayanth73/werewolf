using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using System.Globalization;
using Werewolf.Phase01;
using UnityEngine;
using UnityEngine.UI;

namespace Werewolf.Multiplayer
{
    public sealed class MultiplayerEvidence : MonoBehaviour
    {
        static bool installed;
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
            public bool staleInvitationRejected;
            public int captureCount;
            public string stage;
            public string seatMapping;
            public string seatPositions;
            public int localSeatIndex;
            public string localAnchor;
            public float appliedYaw;
            public float appliedPitch;
            public float appliedRightYaw;
            public float receivedYaw;
            public int receivedSequence;
            public int observedFrames;
            public float observedTimeScale;
            public bool gazeActive;
            public int visibleRenderers;
            public string targetViewport;
            public string rendererBounds;
            public int rendererLayer;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (!Environment.GetCommandLineArgs().Contains("--qa-multiplayer")) return;
            if (installed) return;
            installed = true;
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
                else if (mode == "scene-host") await HostScene(invitationPath, report, Arg(args, "--qa-capture-dir"));
                else if (mode == "scene-client") await ClientScene(invitationPath, report, Arg(args, "--qa-capture-dir"));
                else if (mode == "capacity-host") await CapacityHost(invitationPath, report);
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
            using (var stale = new LobbySession())
            {
                await stale.JoinAsync(File.ReadAllText(path), "Ancien invité", CancellationToken.None);
                report.staleInvitationRejected = stale.State != LobbyState.Joined;
                if (!report.staleInvitationRejected) throw new InvalidOperationException("Old invitation still admitted");
            }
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
            var originalScale = menu.Preferences.TextScale;
            menu.Preferences.SetTextScale(1.5f);
            menu.SendMessage("FocusNamed", "Code ou invitation");
            await Capture(captures, "client-erreur-code-150.png", report);
            menu.Preferences.SetTextScale(originalScale);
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

        private static void FillScene(MultiplayerBootstrap bootstrap, Report report)
        {
            FillFrom(bootstrap.Session, report);
            var ring = FindFirstObjectByType<SeatRing>();
            if (ring == null || ring.Count != report.playerCount || ring.LocalSeat == null)
                throw new InvalidOperationException("Scene roster not projected");
            report.seatMapping = string.Join(",", ring.Seats.Select(s => s.PlayerId + ":" + s.Id));
            report.seatPositions = string.Join(",", ring.Seats.Select(s => s.PlayerId + ":" +
                s.transform.position.x.ToString("F3", CultureInfo.InvariantCulture) + ":" +
                s.transform.position.z.ToString("F3", CultureInfo.InvariantCulture)));
            report.localSeatIndex = ring.LocalSeat.Id;
            report.localAnchor = ring.LocalSeat.PlayerId + ":" + report.localSeatIndex;
            var view = FindFirstObjectByType<SeatedView>();
            if (view == null || view.SeatAnchor != ring.LocalSeat.transform)
                throw new InvalidOperationException("Local eye not on assigned seat");
        }

        private static Camera CreateQaCamera(Camera normal, Transform avatar)
        {
            var go = Instantiate(normal.gameObject);
            go.name = "QA exterior camera";
            go.tag = "Untagged";
            go.transform.SetParent(null, true);
            var audio = go.GetComponent<AudioListener>();
            if (audio != null) audio.enabled = false;
            var camera = go.GetComponent<Camera>();
            camera.fieldOfView = 45f;
            camera.cullingMask = normal.cullingMask;
            var focus = avatar.position + Vector3.up * 1.35f;
            camera.transform.position = avatar.position + avatar.forward * 2.2f + Vector3.up * 1.65f;
            camera.transform.LookAt(focus);
            camera.depth = normal.depth + 1;
            normal.enabled = false;
            return camera;
        }

        private async Task HostScene(string path, Report report, string captures)
        {
            var bootstrap = FindFirstObjectByType<MultiplayerBootstrap>();
            if (bootstrap == null) throw new InvalidOperationException("Bootstrap missing");
            bootstrap.Menu.Stop();
            await bootstrap.Session.HostAsync(new HostOptions { Nickname = "Hôte", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            if (bootstrap.Session.State != LobbyState.Joined) throw new InvalidOperationException("Host failed");
            report.backend = bootstrap.Session.CertificateBackend;
            File.WriteAllText(path, bootstrap.Session.HostInvitation);
            report.stage = "scene-await-guest";
            await WaitUntil(() => bootstrap.Session.PublicSnapshot?.Players.Count == 2, 20);
            await WaitUntil(() => FindFirstObjectByType<SeatRing>()?.Count == 2, 5);
            FillScene(bootstrap, report);
            var ring = FindFirstObjectByType<SeatRing>();
            var view = FindFirstObjectByType<SeatedView>();
            view.SetOrientation(-60f, 15f);
            report.stage = "scene-left";
            await WaitUntil(() => File.Exists(path + ".left-captured"), 30);
            view.SetOrientation(60f, 15f);
            report.stage = "scene-right";
            await WaitUntil(() => File.Exists(path + ".right-captured"), 30);
            report.stage = "scene-guest-leave";
            await WaitUntil(() => bootstrap.Session.PublicSnapshot?.Players.Count == 1, 10);
            if (ring.Count != 1) await WaitUntil(() => ring.Count == 1, 5);
            report.stage = "scene-guest-rejoin";
            await WaitUntil(() => File.Exists(path + ".rejoined") && bootstrap.Session.PublicSnapshot?.Players.Count == 2, 12);
            await WaitUntil(() => ring.Count == 2, 5);
            report.reopened = true;
            report.stage = "scene-host-close";
            await bootstrap.Session.LeaveAsync();
        }

        private async Task ClientScene(string path, Report report, string captures)
        {
            var bootstrap = FindFirstObjectByType<MultiplayerBootstrap>();
            if (bootstrap == null) throw new InvalidOperationException("Bootstrap missing");
            bootstrap.Menu.Stop();
            var invitation = File.ReadAllText(path);
            await bootstrap.Session.JoinAsync(invitation, "Invité", CancellationToken.None);
            if (bootstrap.Session.State != LobbyState.Joined) throw new InvalidOperationException("Join failed");
            report.stage = "scene-projection";
            await WaitUntil(() => FindFirstObjectByType<SeatRing>()?.Count == 2, 5);
            FillScene(bootstrap, report);
            if (report.localSeatIndex == 0) throw new InvalidOperationException("Guest assigned host seat");
            var ring = FindFirstObjectByType<SeatRing>();
            var target = ring.Seats.First(s => s.PlayerId != report.localPlayerId);
            var gaze = target.Avatar.GetComponent<ExternalGaze>();
            var standing = target.Avatar.GetComponent<StandingMotion>();
            if (gaze == null && standing == null)
                throw new InvalidOperationException("Remote avatar has no gaze pilot");
            if (standing != null && !standing.IsReady)
                await WaitUntil(() => standing.IsReady, 5);
            var alma = target.Avatar.GetComponentInChildren<AlmaAppearance>(true);
            var almaHead = alma == null ? null : alma.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name == "Alma:Head");
            if (standing != null && target.Id == 0 && (alma == null || !alma.IsReady || almaHead == null))
                throw new InvalidOperationException("First network seat has no active Alma head");
            float AppliedYaw() => gaze != null ? gaze.AppliedYaw : Mathf.DeltaAngle(0f, standing.LookYaw);
            float AppliedPitch() => gaze != null ? gaze.AppliedPitch : standing.LookPitch;
            bool GazeActive() => gaze != null ? gaze.isActiveAndEnabled :
                standing.isActiveAndEnabled && standing.IsReady;
            await Capture(captures, "scene-vue-assise.png", report);
            var localView = FindFirstObjectByType<SeatedView>();
            var towardHost = Quaternion.Inverse(ring.LocalSeat.transform.rotation) *
                (target.transform.position - ring.LocalSeat.transform.position).normalized;
            localView.SetOrientation(Mathf.Atan2(towardHost.x, towardHost.z) * Mathf.Rad2Deg, 0f);
            await Capture(captures, "scene-vue-hote.png", report);
            bootstrap.Session.GazeReceived += sample =>
            {
                if (sample.PlayerId.ToString("N") == target.PlayerId)
                { report.receivedYaw = sample.Yaw; report.receivedSequence = sample.Sequence; }
            };
            var normalCamera = Camera.main;
            var qaCamera = CreateQaCamera(normalCamera, target.Avatar.transform);
            var viewport = qaCamera.WorldToViewportPoint(target.Avatar.transform.position + Vector3.up * 1.35f);
            report.targetViewport = viewport.x.ToString("F2", CultureInfo.InvariantCulture) + ":" +
                viewport.y.ToString("F2", CultureInfo.InvariantCulture) + ":" +
                viewport.z.ToString("F2", CultureInfo.InvariantCulture);
            report.visibleRenderers = target.Avatar.GetComponentsInChildren<Renderer>()
                .Count(r => r.enabled && r.gameObject.activeInHierarchy &&
                    (qaCamera.cullingMask & (1 << r.gameObject.layer)) != 0);
            var renderer = target.Avatar.GetComponentsInChildren<Renderer>()
                .FirstOrDefault(r => r.enabled && r.gameObject.activeInHierarchy);
            if (renderer != null)
            {
                report.rendererLayer = renderer.gameObject.layer;
                report.rendererBounds = renderer.bounds.center.ToString("F2") + " / " + renderer.bounds.size.ToString("F2");
            }
            var firstFrame = Time.frameCount;
            var almaHeadLeft = Quaternion.identity;
            try
            {
                report.stage = "scene-left";
                await WaitUntil(() => { report.appliedYaw = AppliedYaw();
                    report.observedFrames = Time.frameCount - firstFrame;
                    report.observedTimeScale = Time.timeScale;
                    report.gazeActive = GazeActive();
                    return report.appliedYaw < -50f; }, 30);
                await Task.Delay(250);
                report.appliedYaw = AppliedYaw(); report.appliedPitch = AppliedPitch();
                report.gazeActive = GazeActive();
                if (!report.gazeActive) throw new InvalidOperationException("Remote gaze pilot inactive");
                if (almaHead != null) almaHeadLeft = almaHead.rotation;
                await Capture(captures, "scene-regard-gauche.png", report);
                File.WriteAllText(path + ".left-captured", "ok");
                report.stage = "scene-right";
                await WaitUntil(() => AppliedYaw() > 50f, 30);
                await Task.Delay(250);
                report.appliedRightYaw = AppliedYaw();
                if (!GazeActive()) throw new InvalidOperationException("Remote gaze pilot inactive after turn");
                if (almaHead != null && Quaternion.Angle(almaHeadLeft, almaHead.rotation) < 5f)
                    throw new InvalidOperationException("Alma head did not follow network gaze");
                await Capture(captures, "scene-regard-droite.png", report);
                File.WriteAllText(path + ".right-captured", "ok");
            }
            finally { normalCamera.enabled = true; Destroy(qaCamera.gameObject); }
            await bootstrap.Session.LeaveAsync();
            await bootstrap.Session.JoinAsync(invitation, "Invité", CancellationToken.None);
            if (bootstrap.Session.State != LobbyState.Joined) throw new InvalidOperationException("Rejoin failed");
            await WaitUntil(() => FindFirstObjectByType<SeatRing>()?.LocalSeat?.PlayerId ==
                bootstrap.Session.LocalPlayerId.ToString("N"), 5);
            report.reopened = true;
            File.WriteAllText(path + ".rejoined", "ok");
            await WaitUntil(() => bootstrap.Session.Error == LobbyError.HostClosed, 20);
            report.hostClosedObserved = true;
            report.state = "Joined";
        }

        private async Task CapacityHost(string path, Report report)
        {
            session = new LobbySession();
            try
            {
                await session.HostAsync(new HostOptions { Nickname = "Hôte", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                if (session.State != LobbyState.Joined) throw new InvalidOperationException("Capacity host failed");
                report.backend = session.CertificateBackend;
                File.WriteAllText(path, session.HostInvitation);
                await WaitUntil(() => session.PublicSnapshot?.Players.Count == 6, 20);
                report.stage = "six-admitted";
                File.WriteAllText(path + ".six", "ok");
                await WaitUntil(() => session.PublicSnapshot?.Players.Count == 12, 20);
                report.stage = "twelve-admitted";
                FillSessionReport(report);
                File.WriteAllText(path + ".twelve", "ok");
                await WaitUntil(() => File.Exists(path + ".capacity-done"), 15);
            }
            finally { await session.LeaveAsync(); session.Dispose(); session = null; }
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
