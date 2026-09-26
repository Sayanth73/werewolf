using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Werewolf.Game;

namespace Werewolf.Multiplayer
{
    // Opt-in local QA driver. It invokes the same menu, TLS sessions and game commands
    // as a Player. No network control message or alternative game rules are added.
    public sealed class GameEvidence : MonoBehaviour
    {
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }
        sealed class FixedRandom : IGameRandom
        {
            readonly int count, wolves;
            public FixedRandom(int count)
            { this.count = count; wolves = count <= 8 ? 2 : 3; }
            public int NextExclusive(int upperBound) => upperBound > count - wolves
                ? count - upperBound : upperBound - 1;
        }
        [Serializable] sealed class Report
        {
            public string scenario, process, state, stage, error, clock, gameIdSha256, outcome;
            public int pid, participants, qaTlsSessions, captureCount;
            public long revision, turnId;
            public bool tls, gameFinished, returnedToLobby, distinctGameId, hostClosedObserved;
        }
        readonly List<LobbySession> qaSessions = new List<LobbySession>();
        Clock clock;
        string captureDirectory;
        int captureCount;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (!Environment.GetCommandLineArgs().Contains("--qa-game")) return;
            var obj = new GameObject("GameEvidence");
            DontDestroyOnLoad(obj);
            obj.AddComponent<GameEvidence>();
        }
        static string Arg(string[] args, string key)
        { var i = Array.IndexOf(args, key); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
        void Update() { foreach (var peer in qaSessions) peer.Pump(); }
        async void Start()
        {
            var args = Environment.GetCommandLineArgs();
            var path = Arg(args, "--qa-report");
            var invitationPath = Arg(args, "--qa-invitation-file");
            captureDirectory = Arg(args, "--qa-capture-dir");
            var report = new Report { scenario = Arg(args, "--qa-scenario") ?? "",
                process = Arg(args, "--qa-process") ?? "", state = "Failed", stage = "startup",
                error = "", clock = "injected-monotonic-offset", gameIdSha256 = "", outcome = "",
                pid = System.Diagnostics.Process.GetCurrentProcess().Id };
            try
            {
                if (string.IsNullOrEmpty(path) || string.IsNullOrEmpty(invitationPath) ||
                    string.IsNullOrEmpty(captureDirectory)) throw new InvalidOperationException("Missing QA paths");
                var bootstrap = FindFirstObjectByType<MultiplayerBootstrap>();
                if (bootstrap?.Session == null || bootstrap.Menu == null)
                    throw new InvalidOperationException("Player menu/session unavailable");
                if (report.process == "host") await RunHost(bootstrap, invitationPath, report);
                else if (report.process == "guest") await RunGuest(bootstrap, invitationPath, report);
                else throw new InvalidOperationException("Unsupported QA process");
                report.state = "Passed";
            }
            catch (Exception ex)
            {
                // Do not include user values, invitation, role or chat text in logs.
                report.error = ex.GetType().Name + ":" + report.stage;
            }
            finally
            {
                report.captureCount = captureCount;
                foreach (var peer in qaSessions) peer.Dispose();
                if (!string.IsNullOrEmpty(path)) File.WriteAllText(path, JsonUtility.ToJson(report, true));
                Application.Quit(report.state == "Passed" ? 0 : 1);
            }
        }
        async Task RunHost(MultiplayerBootstrap bootstrap, string invitationPath, Report report)
        {
            var session = bootstrap.Session; var menu = bootstrap.Menu;
            menu.Preferences.SetTextScale(1f);
            menu.Preferences.SetHighContrast(false);
            menu.Preferences.SetReduceMotion(false);
            clock = new Clock();
            var count = report.scenario == "twelve" ? 12 : 6;
            session.GameClockFactory = () => clock;
            session.GameRandomFactory = () => new FixedRandom(count);
            menu.SetEvidenceRedaction(true);
            if (!menu.TryOpenCreate()) throw new InvalidOperationException("Create screen unavailable");
            menu.SetNickname("Hote QA"); menu.SetAddress("127.0.0.1");
            var reservation = new TcpListener(IPAddress.Loopback, 0); reservation.Start();
            var port = ((IPEndPoint)reservation.LocalEndpoint).Port; reservation.Stop();
            menu.SetPort(port.ToString());
            if (!menu.BeginHost()) throw new InvalidOperationException("Create control rejected");
            report.stage = "host-join";
            await Wait(() => menu.ScreenName == "Salon" && session.State == LobbyState.Joined, 20);
            File.WriteAllText(invitationPath, session.HostInvitation);
            await Wait(() => session.PublicSnapshot?.Players.Count == 2, 20);
            report.stage = "qa-admission";
            for (var i = 2; i < count; i++)
            {
                var peer = new LobbySession(); qaSessions.Add(peer);
                var joining = peer.JoinAsync(session.HostInvitation, "QA " + i, CancellationToken.None);
                await Wait(() => joining.IsCompleted, 10);
                if (peer.State != LobbyState.Joined) throw new InvalidOperationException("QA TLS admission failed");
            }
            report.qaTlsSessions = qaSessions.Count;
            report.participants = session.PublicSnapshot.Players.Count;
            report.tls = report.participants == count;
            if (!report.tls) throw new InvalidOperationException("Wrong connected count");
            await Capture(menu, "salon-100.png");
            report.stage = "start";
            if (!session.TryStartGame(Guid.NewGuid())) throw new InvalidOperationException("Normal start failed");
            var originalId = session.LocalGameView.GameId;
            report.gameIdSha256 = HashId(originalId);
            await Wait(() => qaSessions.All(s => s.LocalGameView != null), 10);
            await Capture(menu, "carte-masquee-100.png", true);
            menu.SendMessage("Escape");
            var all = new[] { session }.Concat(qaSessions).ToArray();
            var wolfIds = qaSessions.Where(s => s.LocalGameView.Role == GameRole.Wolf)
                .Select(s => s.LocalPlayerId).ToArray();
            if (wolfIds.Length != (count <= 8 ? 2 : 3))
                throw new InvalidOperationException("Deterministic QA composition invalid");
            bool sleepCaptured = false, voteCaptured = false;
            for (var cycle = 0; cycle < 90 && session.LocalGameView.Phase != GamePhase.Result; cycle++)
            {
                var view = session.LocalGameView;
                report.stage = view.Phase.ToString();
                if (view.Phase == GamePhase.Wolves && !sleepCaptured)
                { await Capture(menu, "sommeil-100.png"); sleepCaptured = true; }
                if (view.Phase == GamePhase.VillageVote)
                {
                    if (!voteCaptured)
                    {
                        await Capture(menu, "vote-100.png");
                        menu.Preferences.SetTextScale(1.5f);
                        menu.Preferences.SetHighContrast(true);
                        menu.Preferences.SetReduceMotion(true);
                        await Capture(menu, "vote-150-contraste-mouvement-reduit.png");
                        voteCaptured = true;
                    }
                    var target = wolfIds.FirstOrDefault(id => view.Seats.Any(p => p.PlayerId == id && p.Alive));
                    if (target != Guid.Empty)
                        foreach (var actor in all.Where(s => s.LocalGameView?.CanVote == true))
                        {
                            if (!actor.TryVote(target, out _)) throw new InvalidOperationException("Normal vote failed");
                            for (var settle = 0; settle < 3; settle++) await Task.Delay(20);
                        }
                }
                if (view.Phase == GamePhase.CaptainElection)
                    foreach (var actor in all.Where(s => s.LocalGameView?.CanVote == true))
                    {
                        if (!actor.TryVote(session.LocalPlayerId, out _)) throw new InvalidOperationException("Election failed");
                        await Task.Delay(20);
                    }
                clock.NowSeconds = view.Deadline + 0.01;
                session.Pump();
                await Wait(() => qaSessions.All(s => s.LocalGameView?.TurnId == session.LocalGameView.TurnId), 10);
            }
            if (session.LocalGameView.Phase != GamePhase.Result) throw new TimeoutException("No normal verdict");
            report.gameFinished = true; report.outcome = session.LocalGameView.Outcome.ToString();
            report.turnId = session.LocalGameView.TurnId; report.revision = session.LocalGameView.Revision;
            await Capture(menu, "resultat-100.png");
            await Capture(menu, "resultat-150.png");
            report.stage = "result-guest";
            await Wait(() => File.Exists(invitationPath + ".guest-result"), 20);
            if (!session.TryReturnToLobby()) throw new InvalidOperationException("Return failed");
            report.returnedToLobby = session.LocalGameView == null;
            await Wait(() => qaSessions.All(s => s.LocalGameView == null), 10);
            if (report.scenario != "host-loss")
            {
                if (!session.TryStartGame(Guid.NewGuid())) throw new InvalidOperationException("Rematch failed");
                report.distinctGameId = session.LocalGameView.GameId != originalId;
            }
            await session.LeaveAsync();
        }
        async Task RunGuest(MultiplayerBootstrap bootstrap, string invitationPath, Report report)
        {
            var session = bootstrap.Session; var menu = bootstrap.Menu;
            menu.Preferences.SetTextScale(1f);
            menu.Preferences.SetHighContrast(false);
            menu.Preferences.SetReduceMotion(false);
            report.stage = "guest-invitation";
            await Wait(() => File.Exists(invitationPath) && new FileInfo(invitationPath).Length > 0, 20);
            if (!menu.TryOpenJoin()) throw new InvalidOperationException("Join screen unavailable");
            menu.SetNickname("Invite QA"); menu.SetInvitation(File.ReadAllText(invitationPath));
            menu.SetEvidenceRedaction(true);
            if (!menu.BeginJoin()) throw new InvalidOperationException("Join control rejected");
            await Wait(() => menu.ScreenName == "Salon" && session.State == LobbyState.Joined, 20);
            report.tls = true;
            report.stage = "guest-game";
            await Wait(() => session.LocalGameView != null, 20);
            report.gameIdSha256 = HashId(session.LocalGameView.GameId);
            await Capture(menu, "invite-carte-masquee-100.png", true);
            menu.SendMessage("Escape");
            await Wait(() => session.LocalGameView?.Phase == GamePhase.Result ||
                session.State == LobbyState.Failed, 40);
            if (session.LocalGameView?.Phase != GamePhase.Result)
                throw new InvalidOperationException("Guest missed verdict");
            report.gameFinished = true; report.outcome = session.LocalGameView.Outcome.ToString();
            report.turnId = session.LocalGameView.TurnId; report.revision = session.LocalGameView.Revision;
            await Capture(menu, "invite-resultat-100.png");
            File.WriteAllText(invitationPath + ".guest-result", "ready");
            report.stage = "guest-closure";
            await Wait(() => session.State == LobbyState.Failed, 20);
            report.hostClosedObserved = session.Error == LobbyError.HostClosed;
            if (!report.hostClosedObserved || report.scenario == "host-loss" && session.WasGameInterrupted)
                throw new InvalidOperationException("Terminal verdict did not survive host closure");
            await Capture(menu, "invite-hote-ferme-100.png");
        }
        static string HashId(Guid id)
        { using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(id.ToByteArray()))
                .Replace("-", "").ToLowerInvariant(); }
        static async Task Wait(Func<bool> ready, int seconds)
        {
            var deadline = DateTime.UtcNow.AddSeconds(seconds);
            while (!ready() && DateTime.UtcNow < deadline) await Task.Delay(20);
            if (!ready()) throw new TimeoutException("QA state deadline");
        }
        async Task Capture(LobbyMenu menu, string name, bool privateCard = false)
        {
            Directory.CreateDirectory(captureDirectory);
            menu.SetEvidenceRedaction(true);
            if (name.StartsWith("vote") && menu.ScreenName != "Partie")
                throw new InvalidOperationException("Vote panel is not visible");
            privateCard |= menu.ScreenName == "Carte";
            GameObject mask = null;
            try
            {
                if (privateCard)
                {
                    mask = new GameObject("QA carte masquee", typeof(UnityEngine.UI.Image));
                    var canvas = menu.GetComponentInChildren<Canvas>();
                    mask.transform.SetParent(canvas.transform, false);
                    var image = mask.GetComponent<UnityEngine.UI.Image>();
                    image.color = new Color(0.07f, 0.08f, 0.10f, 1f);
                    var rect = image.rectTransform;
                    // The card occupies the left menu column. Cover its whole
                    // pixel footprint before ScreenCapture writes any pixels.
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = new Vector2(0.55f, 1f);
                    rect.offsetMin = rect.offsetMax = Vector2.zero;
                }
                var path = Path.Combine(captureDirectory, name);
                await Task.Delay(250);
                ScreenCapture.CaptureScreenshot(path);
                await Wait(() => File.Exists(path) && new FileInfo(path).Length > 0, 5);
                captureCount++;
            }
            finally { if (mask != null) Destroy(mask); }
        }
    }
}
