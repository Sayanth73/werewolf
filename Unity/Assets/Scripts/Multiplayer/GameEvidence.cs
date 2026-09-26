using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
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
        const string WolfCanary = "QA_WOLF_ONLY_9a84b7c3";
        const string DeadCanary = "QA_WOLF_AFTER_DEATH_b52f13d7";
        [Serializable] sealed class Report
        {
            public string scenario, process, state, stage, error, clock, gameIdSha256, outcome;
            public int pid, participants, qaTlsSessions, refused, captureCount;
            public long revision, turnId;
            public bool tls, gameFinished, returnedToLobby, distinctGameId, hostClosedObserved;
            public bool privateBytesCorrect, privateBytesAbsent, deadBytesAbsent,
                successionObserved, chatReadOnlyObserved;
        }
        readonly List<LobbySession> qaSessions = new List<LobbySession>();
        Clock clock;
        string captureDirectory;
        int captureCount;
        volatile bool guestSawCanary;
        readonly Dictionary<Guid, List<byte[]>> qaRaw = new Dictionary<Guid, List<byte[]>>();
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
                if (report.scenario == "permissions")
                {
                    var payloads = new List<byte[]>(); qaRaw[peer.LocalPlayerId] = payloads;
                    Upstream(peer).ReceivedPayload = (type, payload) =>
                    { lock (payloads) payloads.Add(payload); };
                }
            }
            report.qaTlsSessions = qaSessions.Count;
            await Wait(() => session.PublicSnapshot?.Players.Count == count, 10);
            report.participants = session.PublicSnapshot.Players.Count;
            report.tls = report.participants == count;
            if (!report.tls) throw new InvalidOperationException("Wrong connected count");
            if (count == 12)
            {
                using (var extra = new LobbySession())
                {
                    var refused = extra.JoinAsync(session.HostInvitation, "Treizieme QA", CancellationToken.None);
                    await Wait(() => refused.IsCompleted, 10);
                    if (extra.State == LobbyState.Joined) throw new InvalidOperationException("Thirteenth peer admitted");
                    report.refused = 1;
                }
            }
            var salonScrolls = menu.GetComponentsInChildren<UnityEngine.UI.ScrollRect>();
            foreach (var scroll in salonScrolls) scroll.verticalNormalizedPosition = 1;
            await Capture(menu, "salon-100.png");
            if (count == 12 && salonScrolls.Length > 1)
            {
                salonScrolls[1].verticalNormalizedPosition = 0;
                await Capture(menu, "salon-12-bas-100.png");
            }
            report.stage = "start";
            if (!session.TryStartGame(Guid.NewGuid())) throw new InvalidOperationException("Normal start failed");
            var originalId = session.LocalGameView.GameId;
            report.gameIdSha256 = HashId(originalId);
            await Wait(() => qaSessions.All(s => s.LocalGameView != null), 10);
            await Capture(menu, "carte-masquee-100.png", true);
            menu.Preferences.SetTextScale(1.5f);
            await Capture(menu, "carte-masquee-150.png", true);
            menu.Preferences.SetTextScale(1f);
            menu.SendMessage("Escape");
            if (report.scenario == "host-loss")
            {
                report.stage = "host-loss-before-verdict";
                await Wait(() => File.Exists(invitationPath + ".guest-ready"), 20);
                await session.LeaveAsync();
                return;
            }
            var all = new[] { session }.Concat(qaSessions).ToArray();
            var wolfIds = qaSessions.Where(s => s.LocalGameView.Role == GameRole.Wolf)
                .Select(s => s.LocalPlayerId).ToArray();
            if (wolfIds.Length != (count <= 8 ? 2 : 3))
                throw new InvalidOperationException("Deterministic QA composition invalid");
            bool sleepCaptured = false, voteCaptured = false;
            bool privateChatSent = false;
            bool deadChatSent = false;
            for (var cycle = 0; cycle < 90 && session.LocalGameView.Phase != GamePhase.Result; cycle++)
            {
                var view = session.LocalGameView;
                report.stage = view.Phase.ToString();
                if (view.Phase == GamePhase.Wolves && !sleepCaptured)
                {
                    await Capture(menu, "sommeil-100.png");
                    menu.Preferences.SetTextScale(1.5f);
                    await Capture(menu, "sommeil-150.png");
                    menu.Preferences.SetTextScale(1f);
                    sleepCaptured = true;
                }
                if (report.scenario == "permissions" && view.Phase == GamePhase.Wolves && !privateChatSent)
                {
                    var wolves = qaSessions.Where(s => s.LocalGameView.Role == GameRole.Wolf).ToArray();
                    if (!wolves[0].TrySendChat(ChatChannel.Wolves, WolfCanary, out _))
                        throw new InvalidOperationException("Private message rejected");
                    await Wait(() => wolves[1].LocalChatEntries.Any(e => e.Text == WolfCanary), 10);
                    var allowed = qaRaw[wolves[1].LocalPlayerId];
                    var blocked = qaRaw[qaSessions.First(s => s.LocalGameView.Role == GameRole.Villager).LocalPlayerId];
                    report.privateBytesCorrect = Contains(allowed, WolfCanary) && !Contains(blocked, WolfCanary);
                    if (!report.privateBytesCorrect) throw new InvalidOperationException("TLS private audience mismatch");
                    privateChatSent = true;
                }
                if (report.scenario == "permissions" && view.Phase == GamePhase.Wolves &&
                    privateChatSent && !deadChatSent &&
                    view.Seats.Any(p => p.PlayerId == wolfIds[0] && !p.Alive))
                {
                    var livingWolf = qaSessions.First(s => s.LocalGameView.Role == GameRole.Wolf &&
                        s.LocalGameView.Seats.Any(p => p.PlayerId == s.LocalPlayerId && p.Alive));
                    if (!livingWolf.TrySendChat(ChatChannel.Wolves, DeadCanary, out _))
                        throw new InvalidOperationException("Private post-death message rejected");
                    await Wait(() => livingWolf.LocalChatEntries.Any(e => e.Text == DeadCanary), 10);
                    var dead = qaRaw[wolfIds[0]];
                    var villager = qaRaw[qaSessions.First(s => s.LocalGameView.Role == GameRole.Villager).LocalPlayerId];
                    report.deadBytesAbsent = !Contains(dead, DeadCanary) && !Contains(villager, DeadCanary) &&
                        Contains(qaRaw[livingWolf.LocalPlayerId], DeadCanary);
                    if (!report.deadBytesAbsent) throw new InvalidOperationException("Dead audience received private bytes");
                    deadChatSent = true;
                }
                if (report.scenario == "ui" && view.Phase == GamePhase.Wolves && view.NightNumber >= 2 &&
                    view.Seats.Any(p => p.PlayerId == session.LocalPlayerId && p.Alive))
                {
                    foreach (var wolf in qaSessions.Where(s => s.LocalGameView.Role == GameRole.Wolf && s.LocalGameView.CanVote))
                    { if (!wolf.TryVote(session.LocalPlayerId, out _)) throw new InvalidOperationException("Wolf vote failed");
                      await Task.Delay(50); }
                }
                if (report.scenario == "ui" && view.Phase == GamePhase.CaptainSuccession)
                {
                    await Capture(menu, "succession-150.png");
                    var scroll = menu.GetComponentInChildren<UnityEngine.UI.ScrollRect>();
                    if (scroll != null) scroll.verticalNormalizedPosition = 0;
                    await Capture(menu, "chat-lecture-seule-150.png");
                    report.successionObserved = true;
                    report.chatReadOnlyObserved = !session.LocalChatPermissions.CanWrite(ChatChannel.Common);
                    var successor = qaSessions.First(s => s.LocalGameView.Role == GameRole.Villager &&
                        view.Seats.Any(p => p.PlayerId == s.LocalPlayerId && p.Alive));
                    if (!session.TryVote(successor.LocalPlayerId, out _))
                        throw new InvalidOperationException("Succession command failed");
                    continue;
                }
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
                clock.NowSeconds = session.LocalGameView.Deadline + 0.01;
                session.Pump();
                await Wait(() => qaSessions.All(s => s.LocalGameView?.TurnId == session.LocalGameView.TurnId &&
                    s.LocalGameView?.Phase == session.LocalGameView.Phase), 10);
            }
            if (session.LocalGameView.Phase != GamePhase.Result) throw new TimeoutException("No normal verdict");
            report.gameFinished = true; report.outcome = session.LocalGameView.Outcome.ToString();
            if (report.scenario == "permissions" && (!report.privateBytesCorrect || !report.deadBytesAbsent))
                throw new InvalidOperationException("Private bytes unproven");
            if (report.scenario == "ui" && (!report.successionObserved || !report.chatReadOnlyObserved))
                throw new InvalidOperationException("Succession/read-only UI unproven");
            report.turnId = session.LocalGameView.TurnId; report.revision = session.LocalGameView.Revision;
            menu.Preferences.SetTextScale(1f);
            await Capture(menu, "resultat-100.png");
            menu.Preferences.SetTextScale(1.5f);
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
            if (report.scenario == "permissions")
            {
                // The first wolf is the normal village-vote casualty. Scan every
                // payload accumulated through verdict, reset, rematch and closure.
                var blocked = qaRaw.Where(pair => !wolfIds.Contains(pair.Key)).Select(pair => pair.Value).ToArray();
                report.privateBytesCorrect = report.privateBytesCorrect &&
                    qaRaw.ContainsKey(wolfIds[1]) && Contains(qaRaw[wolfIds[1]], WolfCanary) &&
                    blocked.All(bytes => !Contains(bytes, WolfCanary) && !Contains(bytes, DeadCanary));
                report.deadBytesAbsent = report.deadBytesAbsent &&
                    !Contains(qaRaw[wolfIds[0]], DeadCanary) &&
                    Contains(qaRaw[wolfIds[1]], DeadCanary);
                if (!report.privateBytesCorrect || !report.deadBytesAbsent)
                    throw new InvalidOperationException("Private bytes leaked after verdict or reset");
            }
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
            if (report.scenario == "permissions")
                Upstream(session).ReceivedPayload = (type, payload) =>
                { if (ContainsBytes(payload, Encoding.UTF8.GetBytes(WolfCanary)) ||
                      ContainsBytes(payload, Encoding.UTF8.GetBytes(DeadCanary))) guestSawCanary = true; };
            report.stage = "guest-game";
            await Wait(() => session.LocalGameView != null, 20);
            report.gameIdSha256 = HashId(session.LocalGameView.GameId);
            await Capture(menu, "invite-carte-masquee-100.png", true);
            menu.Preferences.SetTextScale(1.5f);
            await Capture(menu, "invite-carte-masquee-150.png", true);
            menu.Preferences.SetTextScale(1f);
            menu.SendMessage("Escape");
            if (report.scenario == "host-loss")
            {
                File.WriteAllText(invitationPath + ".guest-ready", "ready");
                report.stage = "interruption-before-verdict";
                await Wait(() => session.State == LobbyState.Failed, 20);
                report.hostClosedObserved = session.Error == LobbyError.HostClosed;
                if (!report.hostClosedObserved || !session.WasGameInterrupted || session.LocalGameView != null)
                    throw new InvalidOperationException("Host loss invented a result");
                await Capture(menu, "interruption-100.png");
                menu.Preferences.SetTextScale(1.5f);
                await Capture(menu, "interruption-150.png");
                return;
            }
            await Wait(() => session.LocalGameView?.Phase == GamePhase.Result ||
                session.State == LobbyState.Failed, 40);
            if (session.LocalGameView?.Phase != GamePhase.Result)
                throw new InvalidOperationException("Guest missed verdict");
            report.gameFinished = true; report.outcome = session.LocalGameView.Outcome.ToString();
            report.privateBytesAbsent = !guestSawCanary;
            if (report.scenario == "permissions" && !report.privateBytesAbsent)
                throw new InvalidOperationException("Guest received private wolf bytes");
            report.turnId = session.LocalGameView.TurnId; report.revision = session.LocalGameView.Revision;
            await Capture(menu, "invite-resultat-100.png");
            File.WriteAllText(invitationPath + ".guest-result", "ready");
            report.stage = "guest-closure";
            await Wait(() => session.State == LobbyState.Failed, 20);
            report.hostClosedObserved = session.Error == LobbyError.HostClosed;
            if (!report.hostClosedObserved || report.scenario == "host-loss" && session.WasGameInterrupted)
                throw new InvalidOperationException("Terminal verdict did not survive host closure");
            report.privateBytesAbsent = !guestSawCanary;
            if (report.scenario == "permissions" && !report.privateBytesAbsent)
                throw new InvalidOperationException("Late private bytes reached guest");
            await Capture(menu, "invite-hote-ferme-100.png");
        }
        static string HashId(Guid id)
        { using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(id.ToByteArray()))
                .Replace("-", "").ToLowerInvariant(); }
        static TlsPeer Upstream(LobbySession session) => (TlsPeer)typeof(LobbySession)
            .GetField("upstream", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(session);
        static bool Contains(List<byte[]> pages, string value)
        { lock (pages) return pages.Any(page => ContainsBytes(page, Encoding.UTF8.GetBytes(value))); }
        static bool ContainsBytes(byte[] payload, byte[] value)
        { for (var i = 0; i <= payload.Length - value.Length; i++)
          { var same = true; for (var j = 0; j < value.Length; j++) if (payload[i + j] != value[j]) { same = false; break; }
            if (same) return true; } return false; }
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
