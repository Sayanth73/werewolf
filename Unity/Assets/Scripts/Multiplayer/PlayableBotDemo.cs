using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using Werewolf.Game;

namespace Werewolf.Multiplayer
{
    // Opt-in, entirely local match. Each bot has only its own recipient projection.
    // Plugin reference: 01 §2/§4 (night order, captain and votes), 02 Sorcière,
    // 03 §2 (wolf ballot), 04 §5/§8 (private channels and recipient visibility).
    public sealed class PlayableBotDemo : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var args = Environment.GetCommandLineArgs();
#if WEREWOLF_BOT_DEMO
            var enabled = true;
#else
            var enabled = args.Contains("--bot-demo") || args.Contains("--bot-demo-smoke");
#endif
            if (!enabled) return;
            var bootstrap = FindFirstObjectByType<MultiplayerBootstrap>();
            if (bootstrap != null && bootstrap.GetComponent<PlayableBotDemo>() == null)
                bootstrap.gameObject.AddComponent<PlayableBotDemo>();
        }

        sealed class DemoClock : IGameClock
        {
            readonly double origin = Time.realtimeSinceStartupAsDouble;
            readonly double scale;
            public DemoClock(double scale) { this.scale = scale; }
            public double NowSeconds => (Time.realtimeSinceStartupAsDouble - origin) * scale;
        }

        // Fisher-Yates swaps the requested role into roster slot zero. The later
        // seat shuffle is independent; no role information is sent to the UI.
        sealed class CastRandom : IGameRandom
        {
            readonly int source;
            public CastRandom(string scenario) { source = scenario == "witch" ? 4 : scenario == "wolf" ? 1 : 0; }
            public int NextExclusive(int upperBound) => source > 0 && upperBound == source + 1 ? 0 : upperBound - 1;
        }

        sealed class Bot
        {
            public LobbySession Session;
            public long Turn = -1;
            public double Due;
            public double NextSocial;
            public bool Acted;
            public bool Chatted;
            public int SocialStep;
        }

        [Serializable] sealed class SmokeReport
        {
            public string state, scenario, phase, error;
            public bool expectedRole, captainElected, witchActed, wolfVoted, matchFinished;
            public int participants;
        }

        readonly List<Bot> bots = new List<Bot>();
        MultiplayerBootstrap bootstrap;
        CancellationTokenSource setup;
        int generation;
        string scenario = "wolf";
        bool smoke;
        double began;
        long localQaTurn = -1;
        bool localQaActed;
        bool captainElected, witchActed, wolfVoted;
        bool matchFinished;
        string setupError;
        public bool Busy { get; private set; }
        public string Scenario => scenario;

        void Awake()
        {
            var args = Environment.GetCommandLineArgs();
            smoke = args.Contains("--bot-demo-smoke");
            var roleAt = Array.IndexOf(args, "--bot-role");
            if (roleAt >= 0 && roleAt + 1 < args.Length) scenario = Normalize(args[roleAt + 1]);
        }

        void Start() { RestartScenario(scenario); }

        public void RestartScenario(string requested)
        {
            if (Busy) return;
            setup?.Cancel();
            setup?.Dispose();
            scenario = Normalize(requested);
            var serial = ++generation;
            wroteReport = false; capturedRole = false;
            setup = new CancellationTokenSource();
            _ = StartScenario(serial, setup.Token);
        }

        static string Normalize(string value) => value == "mayor" || value == "witch" ? value : "wolf";

        async Task StartScenario(int serial, CancellationToken token)
        {
            Busy = true;
            setupError = null;
            try
            {
                foreach (var bot in bots) bot.Session.Dispose();
                bots.Clear();
                bootstrap = GetComponent<MultiplayerBootstrap>();
                if (bootstrap == null) bootstrap = FindFirstObjectByType<MultiplayerBootstrap>();
                if (bootstrap == null) throw new InvalidOperationException("Multiplayer scene unavailable");
                if (bootstrap.Session == null) bootstrap.StartMultiplayer();
                var host = bootstrap.Session;
                if (host.State != LobbyState.Idle) await host.LeaveAsync();
                token.ThrowIfCancellationRequested();
                host.GameClockFactory = () => new DemoClock(smoke ? 25 : 1);
                host.GameRandomFactory = () => new CastRandom(scenario);
                await host.HostAsync(new HostOptions { Nickname = "Vous", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1", LoopbackOnly = true }, token);
                if (host.State != LobbyState.Joined || host.HostInvitation == null)
                    throw new InvalidOperationException("Local host unavailable: " + host.Error);
                var names = new[] { "Jules", "Lina", "Noé", "Éloïse", "Marc" };
                foreach (var name in names)
                {
                    token.ThrowIfCancellationRequested();
                    var peer = new LobbySession();
                    bots.Add(new Bot { Session = peer });
                    await peer.JoinAsync(host.HostInvitation, name, token);
                    if (peer.State != LobbyState.Joined)
                        throw new InvalidOperationException("Local participant could not join: " + peer.Error);
                    await WaitFor(() => host.PublicSnapshot?.Players.Count == bots.Count + 1, 8, token);
                }
                if (!host.TrySetComposition(GameComposition.Preset(6, CompositionMode.FiveRoles)))
                    throw new InvalidOperationException("Five-role composition rejected");
                await WaitFor(() => host.PublicSnapshot?.Composition?.Mode == CompositionMode.FiveRoles, 5, token);
                if (!host.TryStartGame(Guid.NewGuid()))
                    throw new InvalidOperationException("Game start rejected");
                await WaitFor(() => host.LocalGameView != null && bots.All(b => b.Session.LocalGameView != null), 8, token);
                var expected = scenario == "wolf" ? GameRole.Wolf :
                    scenario == "witch" ? GameRole.Witch : GameRole.Villager;
                if (host.LocalGameView.Role != expected)
                    throw new InvalidOperationException("Local role assignment failed");
                captainElected = witchActed = wolfVoted = matchFinished = false;
                localQaTurn = -1;
                began = Time.realtimeSinceStartupAsDouble;
            }
            catch (OperationCanceledException) { }
            catch (Exception error)
            {
                setupError = error.Message;
                Debug.LogError("Playable bot demo: " + error);
                if (smoke && serial == generation && !token.IsCancellationRequested)
                {
                    wroteReport = false; capturedRole = false;
                    WriteSmokeReport(bootstrap?.Session);
                }
                else if (serial == generation && !token.IsCancellationRequested)
                    _ = RetryAfterDelay(serial, token);
            }
            finally { if (serial == generation) Busy = false; }
        }

        async Task RetryAfterDelay(int serial, CancellationToken token)
        {
            try
            {
                await Task.Delay(2500, token);
                if (serial == generation) RestartScenario(scenario);
            }
            catch (OperationCanceledException) { }
        }

        static async Task WaitFor(Func<bool> ready, double seconds, CancellationToken token)
        {
            var until = Time.realtimeSinceStartupAsDouble + seconds;
            while (!ready())
            {
                token.ThrowIfCancellationRequested();
                if (Time.realtimeSinceStartupAsDouble > until) throw new TimeoutException("Local session timed out");
                await Task.Delay(30, token);
            }
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (!smoke && keyboard != null && bootstrap?.Menu?.ChatEditing != true)
            {
                if (keyboard.f6Key.wasPressedThisFrame) RestartScenario("mayor");
                else if (keyboard.f7Key.wasPressedThisFrame) RestartScenario("wolf");
                else if (keyboard.f8Key.wasPressedThisFrame) RestartScenario("witch");
            }
            // Admissions and initial views must be pumped even while setup awaits them.
            foreach (var peer in bots) peer.Session.Pump();
            if (Busy || bootstrap?.Session?.LocalGameView == null) return;
            var now = Time.realtimeSinceStartupAsDouble;
            var host = bootstrap.Session;
            if (host.LocalGameView.CaptainId == host.LocalPlayerId) captainElected = true;
            if (host.LocalGameView.Phase == GamePhase.Result) matchFinished = true;
            foreach (var bot in bots)
            {
                TickBot(bot, now, host.LocalPlayerId);
            }
            CaptureScenario(host);
            if (smoke) TickSmokePlayer(host, now);
            if (smoke && (matchFinished || now - began > 75)) WriteSmokeReport(host);
        }

        void TickBot(Bot bot, double now, Guid localId)
        {
            var session = bot.Session;
            var view = session.LocalGameView;
            if (view == null || view.Phase == GamePhase.Result) return;
            if (view.TurnId != bot.Turn)
            {
                bot.Turn = view.TurnId;
                bot.Due = now + (smoke ? .3 :
                    view.Phase == GamePhase.CaptainElection || view.Phase == GamePhase.VillageVote ? 6 + (view.SelfId.GetHashCode() & 3) : 2.2);
                bot.NextSocial = now + 2 + (view.SelfId.GetHashCode() & 3);
                bot.Acted = bot.Chatted = false;
            }
            if (now >= bot.NextSocial && view.CanSendGaze && !view.IsAsleep)
            {
                var yaw = ((bot.SocialStep++ * 71 + (view.SelfId.GetHashCode() & 255)) % 330) - 165;
                session.TrySendGaze(yaw, 0);
                if (bot.SocialStep % 3 == 0) session.TrySendGesture(GestureKind.Nod, yaw, 0);
                bot.NextSocial = now + (smoke ? .6 : 5);
            }
            if (!bot.Chatted && now >= bot.Due && view.Phase == GamePhase.Wolves &&
                session.LocalChatPermissions.CanWrite(ChatChannel.Wolves))
            {
                session.TrySendChat(ChatChannel.Wolves, "Je propose une cible cette nuit.", out _);
                bot.Chatted = true;
            }
            else if (!bot.Chatted && now >= bot.Due && view.Phase == GamePhase.VillageVote &&
                session.LocalChatPermissions.CanWrite(ChatChannel.Common))
            {
                session.TrySendChat(ChatChannel.Common, "Je vais voter selon mes soupçons.", out _);
                bot.Chatted = true;
            }
            if (bot.Acted || now < bot.Due) return;
            if (view.CanConsult)
            {
                var target = Pick(view, view.EligibleTargets, false, localId, 0);
                if (target.HasValue && session.TryConsultRole(target.Value, out _)) bot.Acted = true;
            }
            else if (view.Witch?.CanAct == true)
            {
                // The bot Witch uses only the victim supplied to her own private view.
                var kind = view.Witch.LifeAvailable && view.Witch.WolfVictimId.HasValue &&
                    view.Witch.WolfVictimId != localId ? GameCommandKind.HealWolfVictim : GameCommandKind.PassWitch;
                var target = kind == GameCommandKind.HealWolfVictim ? view.Witch.WolfVictimId : null;
                if (session.TryUseWitch(kind, target, out _)) bot.Acted = true;
            }
            else if (view.CanVote)
            {
                Guid? target;
                if (view.Phase == GamePhase.CaptainElection && scenario == "mayor" &&
                    view.EligibleTargets.Contains(localId)) target = localId;
                else target = Pick(view, view.EligibleTargets,
                    view.Phase == GamePhase.Wolves, localId, view.NightNumber + bot.SocialStep);
                if (target.HasValue && session.TryVote(target, out _)) bot.Acted = true;
            }
        }

        static Guid? Pick(GameView view, IReadOnlyList<Guid> eligible, bool wolfBallot,
            Guid localId, int offset)
        {
            var options = view.Seats.Where(s => s.Alive && s.Connected && eligible.Contains(s.PlayerId) &&
                s.PlayerId != view.SelfId &&
                (!wolfBallot || !view.WolfPartners.Any(p => p.PlayerId == s.PlayerId)))
                .OrderBy(s => s.SeatIndex).Select(s => s.PlayerId).ToArray();
            if (options.Length == 0) return null;
            // Bots prefer another player to the human during the first demonstration.
            var others = options.Where(id => id != localId).ToArray();
            if (others.Length > 0) options = others;
            return options[Math.Abs(offset % options.Length)];
        }

        void TickSmokePlayer(LobbySession host, double now)
        {
            var view = host.LocalGameView;
            if (view.TurnId != localQaTurn)
            { localQaTurn = view.TurnId; localQaActed = false; }
            if (localQaActed || now - began < .5) return;
            if (view.CanConsult)
            {
                var target = Pick(view, view.EligibleTargets, false, Guid.Empty, 0);
                if (target.HasValue) localQaActed = host.TryConsultRole(target.Value, out _);
            }
            else if (view.Witch?.CanAct == true)
            {
                var kind = view.Witch.LifeAvailable && view.Witch.WolfVictimId.HasValue ?
                    GameCommandKind.HealWolfVictim : GameCommandKind.PassWitch;
                localQaActed = host.TryUseWitch(kind,
                    kind == GameCommandKind.HealWolfVictim ? view.Witch.WolfVictimId : null, out _);
                witchActed |= localQaActed && kind == GameCommandKind.HealWolfVictim;
            }
            else if (view.CanVote)
            {
                var target = Pick(view, view.EligibleTargets, view.Phase == GamePhase.Wolves,
                    Guid.Empty, view.NightNumber);
                if (target.HasValue) localQaActed = host.TryVote(target, out _);
                wolfVoted |= localQaActed && view.Phase == GamePhase.Wolves;
            }
        }

        bool wroteReport, capturedRole;
        void CaptureScenario(LobbySession host)
        {
            if (!smoke || capturedRole) return;
            var v = host.LocalGameView;
            if (!(scenario == "witch" ? v.Witch?.CanAct == true : scenario == "mayor" ?
                v.CaptainId == host.LocalPlayerId : v.Phase == GamePhase.Wolves && v.CanVote)) return;
            var args = Environment.GetCommandLineArgs(); var index = Array.IndexOf(args, "--qa-report");
            if (index < 0 || index + 1 >= args.Length) return;
            var directory = Path.GetDirectoryName(Path.GetFullPath(args[index + 1]));
            Directory.CreateDirectory(directory);
            ScreenCapture.CaptureScreenshot(Path.Combine(directory, scenario + "-play.png"));
            capturedRole = true;
        }

        async void WriteSmokeReport(LobbySession host)
        {
            if (wroteReport) return;
            wroteReport = true;
            var args = Environment.GetCommandLineArgs();
            var at = Array.IndexOf(args, "--qa-report");
            if (at < 0 || at + 1 >= args.Length || !Path.IsPathRooted(args[at + 1])) return;
            var view = host?.LocalGameView;
            var expectedRole = view != null && view.Role == (scenario == "wolf" ? GameRole.Wolf :
                scenario == "witch" ? GameRole.Witch : GameRole.Villager);
            var milestone = scenario == "wolf" ? wolfVoted :
                scenario == "witch" ? witchActed : captainElected;
            var report = new SmokeReport {
                state = matchFinished && expectedRole && milestone ? "Passed" : "Failed", scenario = scenario,
                phase = view?.Phase.ToString() ?? "None", error = setupError ?? (matchFinished ? "" : "Timed out"),
                expectedRole = expectedRole,
                captainElected = captainElected, witchActed = witchActed,
                wolfVoted = wolfVoted, matchFinished = matchFinished,
                participants = host?.PublicSnapshot?.Players.Count ?? 0
            };
            Directory.CreateDirectory(Path.GetDirectoryName(args[at + 1]));
            File.WriteAllText(args[at + 1], JsonUtility.ToJson(report, true));
            ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(args[at + 1]), scenario + "-result.png"));
            await Task.Delay(700);
            Application.Quit(report.state == "Passed" ? 0 : 1);
        }

        void OnDestroy()
        {
            ++generation;
            setup?.Cancel(); setup?.Dispose();
            foreach (var bot in bots) bot.Session.Dispose();
            bots.Clear();
        }
    }
}
