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
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.EventSystems;
using Werewolf.Game;
using Werewolf.Phase01;

namespace Werewolf.Multiplayer
{
    // Opt-in local QA driver. It invokes the same menu, TLS sessions and game commands
    // as a Player. No network control message or alternative game rules are added.
    public sealed partial class GameEvidence : MonoBehaviour
    {
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }
        sealed class FixedRandom : IGameRandom
        {
            readonly int count, wolves, firstWolf;
            public FixedRandom(int count, bool guestWolf = false)
            { this.count = count; wolves = count <= 8 ? 2 : 3; firstWolf = guestWolf ? 1 : 2; }
            public int NextExclusive(int upperBound) => upperBound > count - wolves
                ? count - upperBound + firstWolf : upperBound - 1;
        }
        // QA only. GameRules.Start shuffles roles, then seats, in separate passes.
        // Keep the existing role draw. On the second pass swap slots 2 and 0
        // so the sleeper and an awake partner observe the same remote subject.
        sealed class AlmaTwelveRandom : IGameRandom
        {
            readonly FixedRandom baseline = new FixedRandom(12, true);
            int triples;
            public int NextExclusive(int upperBound) =>
                upperBound == 3 && ++triples == 2 ? 0 : baseline.NextExclusive(upperBound);
        }
        sealed class SeerRandom : IGameRandom
        {
            readonly int target;
            public SeerRandom(bool guest) { target = guest ? 1 : 0; }
            public int NextExclusive(int upperBound) => upperBound == 6 ? target : upperBound - 1;
        }
        // With 3 villagers, 2 wolves and 1 witch, the final role starts at index 5.
        // Only the first Fisher-Yates draw moves it; later identity draws preserve it.
        sealed class WitchRandom : IGameRandom
        {
            readonly int target;
            public WitchRandom(bool guest) { target = guest ? 1 : 0; }
            public int NextExclusive(int upperBound) => upperBound == 6 ? target : upperBound - 1;
        }
        // The final Little Girl role is moved from index 5 to the guest's index 1.
        sealed class LittleGirlRandom : IGameRandom
        {
            public int NextExclusive(int upperBound) => upperBound == 6 ? 1 : upperBound - 1;
        }
        // Put the Seer on the graphical host and the Little Girl on the graphical
        // guest. Remaining draws are identity; every role still uses normal commands.
        sealed class FiveRolesRandom : IGameRandom
        {
            readonly int count;
            public FiveRolesRandom(int count) { this.count = count; }
            public int NextExclusive(int upperBound) => upperBound == count ? 1 :
                upperBound == count - 2 ? 0 : upperBound - 1;
        }
        const string WolfCanary = "QA_WOLF_ONLY_9a84b7c3";
        const string DeadCanary = "QA_WOLF_AFTER_DEATH_b52f13d7";
        [Serializable] sealed class Report
        {
            public string scenario, process, state, stage, error, clock, gameIdSha256,
                publicStateSha256, outcome;
            public int pid, participants, qaTlsSessions, refused, captureCount;
            public long revision, turnId;
            public bool tls, gameFinished, returnedToLobby, distinctGameId, hostClosedObserved;
            public bool privateBytesCorrect, privateBytesAbsent, deadBytesAbsent,
                successionObserved, chatReadOnlyObserved;
            public int scenePresses, sceneReleases, sceneResolvedTargets;
            public int sceneAimMissBounds, sceneAimMissOccluded, sceneAimMissNeighbor,
                sceneAimMissOther;
            public int sceneFirstLabel, sceneMovedLabel, sceneCancelledLabel;
            public bool sceneAuthoritativeVotes, sceneRemoteConverged, sceneSleepPrivate;
            // Report only predicates about the QA guest's own projection, not its role card.
            public bool sceneGuestIsWolf, sceneGuestCanVote, sceneGuestCanObserveVote;
            public bool keyboardAccess;
            public bool deadUiAudience, livingUiAudience;
            public bool seerConsulted, seerPrivate, seerResultPersisted, seerPanelStable,
                seerKeyboardAction, seerChronologyVisible;
            public bool witchMenu, witchChoiceNoSend, witchEscapeFree, witchHeldNoSend,
                witchFirstClick, witchAuthoritative, witchPrivate, witchWolfStable,
                witchDawnPublic;
            public bool murmurGuestRole, murmurGuestSleeping, murmurEmptyUi,
                murmurReadOnlyUi, murmurReceivedUi, murmurAliasStable,
                murmurNoWolfVotes, murmurHostAbsent, murmurRevoked,
                murmurKeyboard, murmurSmallViewport;
            public bool fiveComposition, fiveSeer, fiveWitch, fiveMurmurs,
                fivePermissions, fiveDawn, fiveVote, fiveConverged, fiveReset;
            public string buildArchiveSha256, voiceUnexercised;
            public int voiceSyntheticStarts, voiceCallbacks, voiceNonzeroSamples,
                voiceLastSequence, voiceReceiveCount, voicePeakQueue, voicePeakSources,
                voiceAuthorizedFrames, voiceForbiddenFrames, voiceDeadPeerFrames,
                voiceDeadToLivingFrames, voiceSyntheticStops;
            public bool voiceNoPhysicalCapture, voiceNightOpen, voiceNightSilent,
                voiceNightResumed, voiceDay, voiceDead, voiceResult, voiceReset,
                voiceHostClosed, voiceNoForbiddenBytes, voiceSilentSendRejected,
                voiceForbiddenIntentRejected, voiceResetEpochAdvanced,
                voiceResetQueuesClear, voiceResetMutePreserved,
                voiceResetOldPlaybackPurged, voiceRematchEpochAdvanced;
        }
        readonly List<LobbySession> qaSessions = new List<LobbySession>();
        Clock clock;
        string captureDirectory;
        string captureSubstage;
        int captureCount;
        volatile bool guestSawCanary;
        readonly Dictionary<Guid, List<byte[]>> qaRaw = new Dictionary<Guid, List<byte[]>>();
        readonly Dictionary<Guid, VoiceWireAudit> qaVoiceAudit = new Dictionary<Guid, VoiceWireAudit>();
        readonly VoiceWireAudit guestVoiceAudit = new VoiceWireAudit();
        Report voiceReport;
        MultiplayerBootstrap voiceBootstrap;
        Guid voiceRemote;
        long voiceStartEpoch;
        int voiceReceived;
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
        void Update()
        {
            foreach (var peer in qaSessions) peer.Pump();
            if (voiceReport == null || voiceBootstrap?.Session == null) return;
            var session = voiceBootstrap.Session;
            var playback = voiceBootstrap.VoicePlayback;
            voiceReport.voiceReceiveCount = voiceReceived;
            voiceReport.voicePeakQueue = Math.Max(voiceReport.voicePeakQueue, session.QueuedVoiceCount);
            if (playback == null) return;
            voiceReport.voicePeakSources = Math.Max(voiceReport.voicePeakSources, playback.SourceCount);
            voiceReport.voiceCallbacks = Math.Max(voiceReport.voiceCallbacks, playback.CallbackCount);
            voiceReport.voiceNonzeroSamples = Math.Max(voiceReport.voiceNonzeroSamples,
                playback.ObservedNonzeroSamples);
            if (voiceRemote != Guid.Empty && playback.TryGetLastPlayed(voiceRemote, out var sequence, out _))
                voiceReport.voiceLastSequence = Math.Max(voiceReport.voiceLastSequence, (int)sequence);
        }
        async void Start()
        {
            var args = Environment.GetCommandLineArgs();
            if (args.Contains("--qa-hud"))
            { await RunHudCapture(Arg(args, "--qa-hud-role"), Arg(args, "--qa-capture-dir")); return; }
            // A single graphical host and local TLS peers film a complete QA match.
            if (args.Contains("--qa-match-movie"))
            {
                await RunMatchMovie(Arg(args, "--qa-movie-dir"));
                return;
            }
            var path = Arg(args, "--qa-report");
            var invitationPath = Arg(args, "--qa-invitation-file");
            captureDirectory = Arg(args, "--qa-capture-dir");
            var report = new Report { scenario = Arg(args, "--qa-scenario") ?? "",
                process = Arg(args, "--qa-process") ?? "", state = "Failed", stage = "startup",
                error = "", clock = "injected-monotonic-offset", gameIdSha256 = "",
                publicStateSha256 = "", outcome = "",
                buildArchiveSha256 = Arg(args, "--qa-build-sha") ?? "",
                voiceUnexercised = "physical-microphone;windows-runtime;internet;human-listening",
                pid = System.Diagnostics.Process.GetCurrentProcess().Id };
            try
            {
                if (string.IsNullOrEmpty(path) || string.IsNullOrEmpty(invitationPath) ||
                    string.IsNullOrEmpty(captureDirectory)) throw new InvalidOperationException("Missing QA paths");
                report.stage = "viewport";
                var width = int.Parse(Arg(args, "-screen-width") ?? "1280");
                var height = int.Parse(Arg(args, "-screen-height") ?? "720");
                // Native macOS window restoration can supersede the command line
                // during startup. Establish the actual QA viewport before playing.
                Screen.SetResolution(width, height, FullScreenMode.Windowed);
                var viewportDeadline = Time.realtimeSinceStartup + 5;
                await Task.Delay(250);
                while (Screen.width != width || Screen.height != height || Screen.fullScreen)
                {
                    if (Time.realtimeSinceStartup >= viewportDeadline)
                        throw new InvalidOperationException("QA viewport unavailable");
                    await Task.Delay(50);
                }
                var bootstrap = FindFirstObjectByType<MultiplayerBootstrap>();
                if (bootstrap?.Session == null || bootstrap.Menu == null)
                    throw new InvalidOperationException("Player menu/session unavailable");
                if (report.scenario.StartsWith("voice-", StringComparison.Ordinal))
                {
                    voiceReport = report; voiceBootstrap = bootstrap;
                    if (VoiceEvidence.Current == null)
                        throw new InvalidOperationException("Synthetic voice source was not injected");
                    bootstrap.Session.VoiceReceived += (author, epoch, sequence, block) =>
                    {
                        if (author == voiceRemote && epoch == bootstrap.Session.VoiceEpoch &&
                            block?.Length == VoiceWire.BlockBytes)
                        {
                            voiceReceived++;
                        }
                    };
                }
                if (report.process == "host") await RunHost(bootstrap, invitationPath, report);
                else if (report.process == "guest") await RunGuest(bootstrap, invitationPath, report);
                else throw new InvalidOperationException("Unsupported QA process");
                report.state = "Passed";
            }
            catch (Exception ex)
            {
                // Do not include user values, invitation, role or chat text in logs.
                report.error = ex.GetType().Name + ":" + report.stage +
                    (report.stage.StartsWith("five-capture-", StringComparison.Ordinal) ?
                        ":" + captureSubstage : "");
            }
            finally
            {
                report.captureCount = captureCount;
                if (voiceReport != null)
                {
                    report.voiceSyntheticStarts = VoiceEvidence.Current?.SyntheticStarts ?? 0;
                    report.voiceSyntheticStops = VoiceEvidence.Current?.SyntheticStops ?? 0;
                    report.voiceNoPhysicalCapture = VoiceEvidence.Current != null;
                    var audits = report.process == "host" ? qaVoiceAudit.Values :
                        new[] { guestVoiceAudit }.AsEnumerable();
                    report.voiceAuthorizedFrames = audits.Sum(a => a.AllowedFrames);
                    report.voiceForbiddenFrames = audits.Sum(a => a.ForbiddenFrames);
                    report.voiceNoForbiddenBytes = report.voiceAuthorizedFrames > 0 &&
                        report.voiceForbiddenFrames == 0 && audits.All(a => a.AccessEpoch > 0);
                }
                foreach (var peer in qaSessions) peer.Dispose();
                if (!string.IsNullOrEmpty(path)) File.WriteAllText(path, JsonUtility.ToJson(report, true));
                Application.Quit(report.state == "Passed" ? 0 : 1);
            }
        }
        async Task VoiceInitial(MultiplayerBootstrap bootstrap, string invitationPath, Report report)
        {
            var session = bootstrap.Session;
            var helper = VoiceEvidence.Current;
            if (helper == null || bootstrap.VoiceController == null || bootstrap.VoicePlayback == null)
                throw new InvalidOperationException("Voice QA dependencies unavailable");
            report.participants = session.LocalGameView.Seats.Count;
            voiceRemote = session.LocalGameView.Seats.First(s => s.Name ==
                (report.process == "host" ? "Invite QA" : "Hote QA")).PlayerId;
            voiceStartEpoch = session.VoiceEpoch;
            report.stage = "voice-first-night";
            var silent = report.scenario == "voice-ui";
            await Wait(() => session.VoiceEpoch > 0 && session.LocalVoiceCanSend != silent, 10);
            bootstrap.VoiceController.SetMicrophoneEnabled(true);
            if (silent)
            {
                await Task.Delay(300);
                report.voiceSilentSendRejected = !session.TrySendVoice(new byte[VoiceWire.BlockBytes]);
                if (report.process == "host")
                {
                    var attacker = qaSessions[0];
                    await Wait(() => attacker.VoiceEpoch == session.VoiceEpoch &&
                        !attacker.LocalVoiceCanSend, 5);
                    var before = qaVoiceAudit.Values.Sum(a => a.FramesFrom(attacker.LocalPlayerId));
                    await Upstream(attacker).SendAsync(FrameType.VoiceIntent,
                        VoiceWire.WriteIntent(attacker.VoiceEpoch, 9999,
                            new byte[VoiceWire.BlockBytes]), CancellationToken.None);
                    await Task.Delay(500);
                    report.voiceForbiddenIntentRejected =
                        qaVoiceAudit.Values.Sum(a => a.FramesFrom(attacker.LocalPlayerId)) == before;
                    report.voiceSilentSendRejected &= report.voiceForbiddenIntentRejected;
                }
                report.voiceNightSilent = !session.LocalVoiceCanSend &&
                    helper.SyntheticStarts == 0 && !bootstrap.VoiceController.CaptureActive &&
                    report.voiceSilentSendRejected;
                if (!report.voiceNightSilent)
                    throw new InvalidOperationException("Night mute did not stop synthetic capture");
            }
            else
            {
                File.WriteAllText(invitationPath + ".voice-" + report.process + "-ready", "ready");
                await Wait(() => File.Exists(invitationPath + ".voice-" +
                    (report.process == "host" ? "guest" : "host") + "-ready"), 10);
                await Wait(() => voiceReceived >= 3 &&
                    bootstrap.VoicePlayback.ObservedNonzeroSamples > 0 &&
                    report.voiceLastSequence > 0, 12);
                report.voiceNightOpen = helper.SyntheticStarts > 0 &&
                    bootstrap.VoiceController.CaptureActive;
                if (!report.voiceNightOpen)
                    throw new InvalidOperationException("Synthetic first-night capture did not start");
            }
            report.voiceNoPhysicalCapture = true;
            if (report.process == "host")
            {
                if (silent) File.WriteAllText(invitationPath + ".voice-host-silent", "ready");
            }
            else if (silent)
                await Wait(() => File.Exists(invitationPath + ".voice-host-silent"), 10);
            await Capture(bootstrap.Menu, "voice-night-100.png");
            bootstrap.Menu.Preferences.SetTextScale(1.5f);
            await Capture(bootstrap.Menu, "voice-night-150.png");
            bootstrap.Menu.Preferences.SetTextScale(1f);
            if (report.process == "guest")
                File.WriteAllText(invitationPath + ".voice-guest-initial-done", "ready");
            else
                await Wait(() => File.Exists(invitationPath + ".voice-guest-initial-done"), 10);
            await CaptureVoiceSettings(bootstrap, report, "normal");
            if (report.process == "guest")
                File.WriteAllText(invitationPath + ".voice-guest-settings-done", "ready");
            else
                await Wait(() => File.Exists(invitationPath + ".voice-guest-settings-done"), 10);
        }
        async Task CaptureVoiceSettings(MultiplayerBootstrap bootstrap, Report report, string state)
        {
            var menu = bootstrap.Menu;
            var oldScale = menu.Preferences.TextScale;
            var oldContrast = menu.Preferences.HighContrast;
            var oldMotion = menu.Preferences.ReduceMotion;
            menu.ShowAccessibility();
            if (menu.ScreenName != "Accessibilité" || menu.SceneInputAllowed)
                throw new InvalidOperationException("Open audio settings did not block scene targeting");
            try
            {
                menu.Preferences.SetTextScale(1f);
                await FrameVoiceSetting(menu, "header");
                await Capture(menu, "voice-settings-" + state + "-100.png");
                await FrameVoiceSetting(menu, "status");
                await Capture(menu, "voice-status-" + state + "-100.png");
                menu.Preferences.SetTextScale(1.5f);
                await FrameVoiceSetting(menu, "header");
                await Capture(menu, "voice-settings-" + state + "-150.png");
                await FrameVoiceSetting(menu, "volume");
                await Capture(menu, "voice-volume-" + state + "-150.png");
                await FrameVoiceSetting(menu, "status");
                await Capture(menu, "voice-status-" + state + "-150.png");
                await FrameVoiceSetting(menu, "channel");
                await Capture(menu, "voice-channel-" + state + "-150.png");
                menu.Preferences.SetHighContrast(true);
                menu.Preferences.SetReduceMotion(true);
                await FrameVoiceSetting(menu, "volume");
                await Capture(menu, "voice-volume-" + state + "-150-contrast.png");
                if (state == "normal" && report.scenario.StartsWith("voice-", StringComparison.Ordinal))
                    report.keyboardAccess = await ProbeVoiceKeyboard(menu);
            }
            finally
            {
                menu.Preferences.SetTextScale(oldScale);
                menu.Preferences.SetHighContrast(oldContrast);
                menu.Preferences.SetReduceMotion(oldMotion);
                if (menu.ScreenName == "Accessibilité") menu.SendMessage("Escape");
            }
        }
        static async Task FrameVoiceSetting(LobbyMenu menu, string field)
        {
            await Task.Delay(60);
            Canvas.ForceUpdateCanvases();
            var target = field == "volume" ?
                menu.GetComponentsInChildren<UnityEngine.UI.Slider>()
                    .FirstOrDefault(s => s.gameObject.name == "Volume d’écoute")?.GetComponent<RectTransform>() :
                field == "header" ? menu.GetComponentsInChildren<UnityEngine.UI.Text>()
                    .FirstOrDefault(t => t.text == "Réglages audio")?.GetComponent<RectTransform>() :
                (typeof(LobbyMenu).GetField(field == "status" ? "voiceStatusLabel" :
                    "voiceChannelLabel", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.GetValue(menu) as UnityEngine.UI.Text)?.GetComponent<RectTransform>();
            var scroll = target?.GetComponentInParent<UnityEngine.UI.ScrollRect>();
            if (target == null || scroll?.content == null || scroll.viewport == null)
                throw new InvalidOperationException("Audio settings target unavailable");
            for (int attempt = 0; attempt < 3; attempt++)
            {
                Canvas.ForceUpdateCanvases();
                var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, target);
                var range = scroll.content.rect.height - scroll.viewport.rect.height;
                if (range > 0)
                {
                    scroll.StopMovement();
                    scroll.verticalNormalizedPosition = Mathf.Clamp01(
                        scroll.verticalNormalizedPosition -
                        (scroll.viewport.rect.center.y - bounds.center.y) / range);
                }
                await Task.Delay(40);
            }
            Canvas.ForceUpdateCanvases();
            var final = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, target);
            if (final.min.y < scroll.viewport.rect.yMin + 2 ||
                final.max.y > scroll.viewport.rect.yMax - 2)
                throw new InvalidOperationException("Audio settings target outside viewport");
        }
        static async Task<bool> ProbeVoiceKeyboard(LobbyMenu menu)
        {
            var slider = menu.GetComponentsInChildren<UnityEngine.UI.Slider>()
                .FirstOrDefault(s => s.gameObject.name == "Volume d’écoute");
            if (slider == null || EventSystem.current == null)
                throw new InvalidOperationException("Voice slider unavailable for keyboard QA");
            var native = Keyboard.current;
            if (native != null) InputSystem.DisableDevice(native);
            var keyboard = InputSystem.AddDevice<Keyboard>();
            async Task Tap(params Key[] keys)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Task.Delay(45);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                await Task.Delay(55);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Task.Delay(45);
            }
            try
            {
                EventSystem.current.SetSelectedGameObject(slider.gameObject);
                await Tap(Key.Tab);
                var moved = EventSystem.current.currentSelectedGameObject != slider.gameObject;
                await Tap(Key.LeftShift, Key.Tab);
                var returned = EventSystem.current.currentSelectedGameObject == slider.gameObject;
                var before = menu.Preferences.ListeningVolume;
                await Tap(Key.LeftArrow);
                var changed = menu.Preferences.ListeningVolume < before;
                await Tap(Key.RightArrow);
                var restored = menu.Preferences.ListeningVolume == before;
                await Tap(Key.Escape);
                return moved && returned && changed && restored && menu.ScreenName != "Accessibilité";
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                if (native != null) InputSystem.EnableDevice(native);
            }
        }
        async Task CaptureVoiceErrorStates(MultiplayerBootstrap bootstrap, Report report)
        {
            var helper = VoiceEvidence.Current;
            var controller = bootstrap.VoiceController;
            helper.PermissionStatus = VoicePermissionStatus.Denied;
            await Wait(() => controller.StatusText.Contains("refusé"), 3);
            await CaptureVoiceSettings(bootstrap, report, "denied");
            helper.PermissionStatus = VoicePermissionStatus.UnknownDesktop;
            await Wait(() => controller.StatusText.Contains("indisponible"), 3);
            await CaptureVoiceSettings(bootstrap, report, "unknown");
            helper.PermissionStatus = VoicePermissionStatus.Authorized;
            helper.DevicesAvailable = false;
            await Wait(() => controller.StatusText.Contains("plus disponible") ||
                controller.StatusText.Contains("Aucun microphone"), 3);
            await CaptureVoiceSettings(bootstrap, report, "absent");
            helper.DevicesAvailable = true;
            controller.SetMicrophoneEnabled(false);
            helper.FailNextStart();
            controller.SetMicrophoneEnabled(true);
            await Wait(() => controller.StatusText.Contains("échouée"), 3);
            await CaptureVoiceSettings(bootstrap, report, "start-failed");
            controller.SetMicrophoneEnabled(true);
            await Wait(() => controller.CaptureActive, 5);
        }
        async Task RunHost(MultiplayerBootstrap bootstrap, string invitationPath, Report report)
        {
            var session = bootstrap.Session; var menu = bootstrap.Menu;
            menu.Preferences.SetTextScale(1f);
            menu.Preferences.SetHighContrast(false);
            menu.Preferences.SetReduceMotion(false);
            clock = new Clock();
            var scene = report.scenario.StartsWith("vote-scene-", StringComparison.Ordinal);
            var seer = report.scenario.StartsWith("seer-", StringComparison.Ordinal);
            var witch = report.scenario.StartsWith("witch-", StringComparison.Ordinal);
            var murmurs = report.scenario == "murmurs-guest";
            var five = report.scenario.StartsWith("five-roles-", StringComparison.Ordinal);
            var voice = report.scenario.StartsWith("voice-", StringComparison.Ordinal);
            var visualAudit = scene || report.scenario == "ui" || voice;
            var count = report.scenario.EndsWith("twelve", StringComparison.Ordinal) ? 12 : 6;
            session.GameClockFactory = () => clock;
            bool auditTwelve = report.scenario == "vote-scene-twelve" &&
                Environment.GetCommandLineArgs().Contains("--qa-alma-audit");
            session.GameRandomFactory = () => auditTwelve ? new AlmaTwelveRandom() :
                five ? new FiveRolesRandom(count) :
                murmurs ? new LittleGirlRandom() :
                witch ? new WitchRandom(report.scenario == "witch-guest") :
                seer ? new SeerRandom(report.scenario == "seer-guest") :
                new FixedRandom(count, scene);
            menu.SetEvidenceRedaction(true);
            if (visualAudit)
            {
                await Capture(menu, "accueil-100.png");
                menu.Preferences.SetTextScale(1.5f);
                await Capture(menu, "accueil-150.png");
                menu.Preferences.SetTextScale(1f);
                menu.ShowAccessibility();
                await Capture(menu, "reglages-100.png");
                menu.Preferences.SetTextScale(1.5f);
                await Capture(menu, "reglages-150.png");
                menu.Preferences.SetTextScale(1f);
                menu.SendMessage("Escape");
            }
            if (!menu.TryOpenCreate()) throw new InvalidOperationException("Create screen unavailable");
            menu.SetNickname("Hote QA"); menu.SetAddress("127.0.0.1");
            if (visualAudit)
            {
                await Capture(menu, "creation-100.png");
                menu.Preferences.SetTextScale(1.5f);
                await Capture(menu, "creation-150.png");
                menu.Preferences.SetTextScale(1f);
            }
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
                if (report.scenario == "permissions" || voice)
                {
                    var payloads = new List<byte[]>(); qaRaw[peer.LocalPlayerId] = payloads;
                    var audit = new VoiceWireAudit();
                    if (voice) qaVoiceAudit[peer.LocalPlayerId] = audit;
                    Upstream(peer).ReceivedPayload = (type, payload) =>
                    {
                        if (voice) audit.Observe(type, payload);
                        if (type != FrameType.VoiceFrame) lock (payloads) payloads.Add(payload);
                    };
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
            if (visualAudit)
            {
                menu.Preferences.SetTextScale(1.5f);
                await Capture(menu, "salon-150.png");
                if (Screen.width <= 960)
                    report.keyboardAccess = await ProbeKeyboardAccess(menu, report);
                if (!menu.TryOpenDiscussion())
                    throw new InvalidOperationException("Lobby discussion unavailable");
                await Capture(menu, "discussion-salon-150.png");
                menu.SendMessage("Escape");
                menu.Preferences.SetTextScale(1f);
            }
            salonScrolls = menu.GetComponentsInChildren<UnityEngine.UI.ScrollRect>();
            if (count == 12 && salonScrolls.Length > 1)
            {
                salonScrolls[1].verticalNormalizedPosition = 0;
                await Capture(menu, "salon-12-bas-100.png");
            }
            report.stage = "start";
            if (report.scenario == "voice-ui" && !session.TrySetNightVoiceSilence(true))
                throw new InvalidOperationException("Night voice option unavailable");
            if (seer && !session.TrySetComposition(new GameComposition(3, 2, 1, 0, 0,
                CompositionMode.Custom))) throw new InvalidOperationException("Seer composition unavailable");
            if (witch && !session.TrySetComposition(new GameComposition(3, 2, 0, 1, 0,
                CompositionMode.Custom))) throw new InvalidOperationException("Witch composition unavailable");
            if (murmurs && !session.TrySetComposition(new GameComposition(3, 2, 0, 0, 1,
                CompositionMode.Custom))) throw new InvalidOperationException("Little Girl composition unavailable");
            if (five) report.stage = "five-set-composition";
            if (five && !session.TrySetComposition(GameComposition.Preset(count,
                CompositionMode.FiveRoles))) throw new InvalidOperationException("Five-role composition unavailable");
            if (five)
            {
                report.stage = "five-wait-composition";
                await Wait(() => session.PublicSnapshot?.Composition?.Mode ==
                    CompositionMode.FiveRoles, 5);
                report.stage = "five-capture-100";
                await CaptureFiveComposition(menu, "100");
                menu.Preferences.SetTextScale(1.5f);
                report.stage = "five-capture-150";
                await CaptureFiveComposition(menu, "150");
                menu.Preferences.SetTextScale(1f);
            }
            report.stage = "normal-start-command";
            if (!session.TryStartGame(Guid.NewGuid())) throw new InvalidOperationException("Normal start failed");
            var originalId = session.LocalGameView.GameId;
            report.gameIdSha256 = HashId(originalId);
            await Wait(() => qaSessions.All(s => s.LocalGameView != null), 10);
            await Capture(menu, "carte-masquee-100.png", true);
            menu.Preferences.SetTextScale(1.5f);
            await Capture(menu, "carte-masquee-150.png", true);
            menu.Preferences.SetTextScale(1f);
            menu.SendMessage("Escape");
            if (voice) await VoiceInitial(bootstrap, invitationPath, report);
            if (scene)
            { await RunHostScene(bootstrap, invitationPath, report); return; }
            if (seer)
            { await RunHostSeer(bootstrap, invitationPath, report); return; }
            if (witch)
            { await RunHostWitch(bootstrap, invitationPath, report); return; }
            if (murmurs)
            { await RunHostMurmurs(bootstrap, invitationPath, report); return; }
            if (five)
            { await RunHostFiveRoles(bootstrap, invitationPath, report, originalId); return; }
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
            bool sleepCaptured = false, voteCaptured = false, voiceErrorsCaptured = false;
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
                if ((report.scenario == "permissions" || voice) &&
                    view.Phase == GamePhase.Wolves && !privateChatSent)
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
                if ((report.scenario == "ui" || report.scenario == "voice-ui") &&
                    view.Phase == GamePhase.Wolves && view.NightNumber >= 2 &&
                    view.Seats.Any(p => p.PlayerId == session.LocalPlayerId && p.Alive))
                {
                    foreach (var wolf in qaSessions.Where(s => s.LocalGameView.Role == GameRole.Wolf && s.LocalGameView.CanVote))
                    { if (!wolf.TryVote(session.LocalPlayerId, out _)) throw new InvalidOperationException("Wolf vote failed");
                      await Task.Delay(50); }
                }
                if ((report.scenario == "ui" || report.scenario == "voice-ui") &&
                    view.Phase == GamePhase.CaptainSuccession)
                {
                    await Capture(menu, "succession-150.png");
                    var scroll = menu.GetComponentInChildren<UnityEngine.UI.ScrollRect>();
                    if (scroll != null) scroll.verticalNormalizedPosition = 0;
                    report.successionObserved = true;
                    report.chatReadOnlyObserved = !session.LocalChatPermissions.CanWrite(ChatChannel.Common);
                    if (voice && (!session.LocalVoiceCanSend ||
                        view.Seats.First(s => s.PlayerId == session.LocalPlayerId).Alive))
                        throw new InvalidOperationException("Dead host voice route unavailable");
                    report.stage = "dead-audience-ui";
                    if (view.Seats.First(s => s.PlayerId == session.LocalPlayerId).Alive ||
                        view.Role != GameRole.Villager ||
                        bootstrap.SceneVote.Labels.Values.Any(t => t != null && t.gameObject.activeInHierarchy))
                        throw new InvalidOperationException("Dead recipient retained a scene vote");
                    if (menu.ScreenName == "Vue") menu.SendMessage("Escape");
                    if (!menu.TryOpenDiscussion())
                        throw new InvalidOperationException("Dead recipient discussion unavailable");
                    report.deadUiAudience = menu.GetComponentsInChildren<UnityEngine.UI.Button>()
                        .Any(b => b.gameObject.name.StartsWith("Morts", StringComparison.Ordinal)) &&
                        !menu.GetComponentsInChildren<UnityEngine.UI.Button>()
                            .Any(b => b.gameObject.name.StartsWith("Loups", StringComparison.Ordinal));
                    if (!report.deadUiAudience)
                        throw new InvalidOperationException("Dead chat tabs mismatched projection");
                    await Capture(menu, "chat-lecture-seule-150.png");
                    menu.SendMessage("Escape");
                    if (voice) await CaptureVoiceSettings(bootstrap, report, "dead");
                    File.WriteAllText(invitationPath + ".dead-ui-ready", "ready");
                    if (voice)
                    {
                        await Wait(() => File.Exists(invitationPath + ".voice-dead-ready"), 10);
                        var deadPeer = qaSessions.First(s => s.LocalPlayerId == wolfIds[0]);
                        var deadAudit = qaVoiceAudit[deadPeer.LocalPlayerId];
                        var beforeDead = deadAudit.FramesFrom(session.LocalPlayerId);
                        var afterDeath = System.Diagnostics.Stopwatch.GetTimestamp();
                        await Wait(() => deadAudit.FramesFrom(session.LocalPlayerId) > beforeDead &&
                            bootstrap.VoicePlayback.TryGetLastPlayed(voiceRemote, out _, out var played) &&
                            played > afterDeath, 10);
                        report.voiceDeadPeerFrames = deadAudit.FramesFrom(session.LocalPlayerId) - beforeDead;
                        File.WriteAllText(invitationPath + ".voice-dead-done", "ready");
                        await Wait(() => File.Exists(invitationPath + ".voice-dead-clean"), 10);
                        report.voiceDead = report.voiceDeadPeerFrames > 0;
                    }
                    await Wait(() => File.Exists(invitationPath + ".living-ui-ready"), 10);
                    var successor = qaSessions.First(s => s.LocalGameView.Role == GameRole.Villager &&
                        view.Seats.Any(p => p.PlayerId == s.LocalPlayerId && p.Alive));
                    if (!session.TryVote(successor.LocalPlayerId, out _))
                        throw new InvalidOperationException("Succession command failed");
                    continue;
                }
                if (view.Phase == GamePhase.VillageVote)
                {
                    if (voice && !report.voiceDay)
                    {
                        var dayEpoch = session.VoiceEpoch;
                        var dayStart = System.Diagnostics.Stopwatch.GetTimestamp();
                        await Wait(() => session.LocalVoiceCanSend &&
                            bootstrap.VoicePlayback.TryGetLastPlayed(voiceRemote, out _, out var played) &&
                            played > dayStart && session.VoiceEpoch == dayEpoch, 10);
                        report.voiceDay = true;
                        if (report.scenario == "voice-ui")
                            report.voiceNightResumed = bootstrap.VoiceController.CaptureActive &&
                                VoiceEvidence.Current.SyntheticStarts > 0;
                    }
                    if (report.scenario == "voice-ui" && !voiceErrorsCaptured)
                    { await CaptureVoiceErrorStates(bootstrap, report); voiceErrorsCaptured = true; }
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
            if (voice)
            {
                var resultStart = System.Diagnostics.Stopwatch.GetTimestamp();
                await Wait(() => session.LocalVoiceCanSend && session.VoiceEpoch > voiceStartEpoch &&
                    bootstrap.VoicePlayback.TryGetLastPlayed(voiceRemote, out _, out var played) &&
                    played > resultStart, 10);
                report.voiceResult = bootstrap.VoiceController.CaptureActive;
                report.publicStateSha256 = HashPublicState(session.LocalGameView);
            }
            if (report.scenario == "permissions" && (!report.privateBytesCorrect || !report.deadBytesAbsent))
                throw new InvalidOperationException("Private bytes unproven");
            if (report.scenario == "ui" && (!report.successionObserved || !report.chatReadOnlyObserved))
                throw new InvalidOperationException("Succession/read-only UI unproven");
            report.turnId = session.LocalGameView.TurnId; report.revision = session.LocalGameView.Revision;
            menu.Preferences.SetTextScale(1f);
            await Capture(menu, "resultat-100.png");
            menu.Preferences.SetTextScale(1.5f);
            await Capture(menu, "resultat-150.png");
            if (report.scenario == "voice-ui")
                await CaptureVoiceSettings(bootstrap, report, "result");
            report.stage = "result-guest";
            await Wait(() => File.Exists(invitationPath + ".guest-result"), 20);
            var beforeResetEpoch = session.VoiceEpoch;
            if (voice)
            {
                bootstrap.VoiceController.SetMicrophoneEnabled(false);
                await Wait(() => !bootstrap.VoiceController.CaptureActive &&
                    !VoiceEvidence.Current.SyntheticRunning, 5);
                if (!bootstrap.VoicePlayback.TryGetLastPlayed(voiceRemote, out _, out _))
                    throw new InvalidOperationException("No played result sample before reset");
            }
            if (!session.TryReturnToLobby()) throw new InvalidOperationException("Return failed");
            report.returnedToLobby = session.LocalGameView == null;
            if (voice)
            {
                await Wait(() => session.VoiceEpoch > beforeResetEpoch &&
                    session.QueuedVoiceCount == 0 && bootstrap.VoicePlayback.SourceCount == 0 &&
                    !bootstrap.VoicePlayback.TryGetLastPlayed(voiceRemote, out _, out _), 5);
                report.voiceResetEpochAdvanced = session.VoiceEpoch > beforeResetEpoch;
                report.voiceResetQueuesClear = session.QueuedVoiceCount == 0 &&
                    bootstrap.VoicePlayback.SourceCount == 0;
                report.voiceResetOldPlaybackPurged =
                    !bootstrap.VoicePlayback.TryGetLastPlayed(voiceRemote, out _, out _);
                report.voiceResetMutePreserved = !bootstrap.VoiceController.LocalMicrophoneEnabled &&
                    !bootstrap.VoiceController.CaptureActive;
                await Wait(() => File.Exists(invitationPath + ".voice-guest-reset-checked"), 10);
            }
            await Wait(() => qaSessions.All(s => s.LocalGameView == null), 10);
            if (report.scenario != "host-loss")
            {
                var lobbyVoiceEpoch = session.VoiceEpoch;
                if (!session.TryStartGame(Guid.NewGuid())) throw new InvalidOperationException("Rematch failed");
                report.distinctGameId = session.LocalGameView.GameId != originalId;
                if (voice)
                {
                    report.voiceRematchEpochAdvanced = session.VoiceEpoch > lobbyVoiceEpoch;
                    report.voiceReset = report.returnedToLobby && report.voiceResetEpochAdvanced &&
                        report.voiceResetQueuesClear && report.voiceResetOldPlaybackPurged &&
                        report.voiceResetMutePreserved && report.voiceRematchEpochAdvanced &&
                        report.distinctGameId;
                    await Wait(() => File.Exists(invitationPath + ".voice-guest-rematch-checked"), 10);
                }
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
            if (report.scenario.StartsWith("vote-scene-", StringComparison.Ordinal) ||
                report.scenario == "ui" || report.scenario.StartsWith("voice-", StringComparison.Ordinal))
            {
                await Capture(menu, "rejoindre-100.png");
                menu.Preferences.SetTextScale(1.5f);
                await Capture(menu, "rejoindre-150.png");
                menu.Preferences.SetTextScale(1f);
            }
            if (!menu.BeginJoin()) throw new InvalidOperationException("Join control rejected");
            await Wait(() => menu.ScreenName == "Salon" && session.State == LobbyState.Joined, 20);
            report.tls = true;
            if (report.scenario == "permissions" ||
                report.scenario.StartsWith("voice-", StringComparison.Ordinal))
                Upstream(session).ReceivedPayload = (type, payload) =>
                { if (report.scenario.StartsWith("voice-", StringComparison.Ordinal))
                      guestVoiceAudit.Observe(type, payload);
                  if (type != FrameType.VoiceFrame &&
                      (ContainsBytes(payload, Encoding.UTF8.GetBytes(WolfCanary)) ||
                      ContainsBytes(payload, Encoding.UTF8.GetBytes(DeadCanary)))) guestSawCanary = true; };
            report.stage = "guest-game";
            await Wait(() => session.LocalGameView != null, 20);
            report.gameIdSha256 = HashId(session.LocalGameView.GameId);
            await Capture(menu, "invite-carte-masquee-100.png", true);
            menu.Preferences.SetTextScale(1.5f);
            await Capture(menu, "invite-carte-masquee-150.png", true);
            menu.Preferences.SetTextScale(1f);
            menu.SendMessage("Escape");
            if (report.scenario.StartsWith("voice-", StringComparison.Ordinal))
            {
                await VoiceInitial(bootstrap, invitationPath, report);
                var dayStart = System.Diagnostics.Stopwatch.GetTimestamp();
                await Wait(() => session.LocalGameView?.ScenePeriod == ScenePeriod.Day &&
                    session.LocalVoiceCanSend &&
                    bootstrap.VoicePlayback.TryGetLastPlayed(voiceRemote, out _, out var played) &&
                    played > dayStart, 20);
                report.voiceDay = true;
                if (report.scenario == "voice-ui")
                    report.voiceNightResumed = bootstrap.VoiceController.CaptureActive &&
                        VoiceEvidence.Current.SyntheticStarts > 0;
            }
            if (report.scenario.StartsWith("vote-scene-", StringComparison.Ordinal))
            { await RunGuestScene(bootstrap, invitationPath, report); return; }
            if (report.scenario.StartsWith("seer-", StringComparison.Ordinal))
            { await RunGuestSeer(bootstrap, invitationPath, report); return; }
            if (report.scenario.StartsWith("witch-", StringComparison.Ordinal))
            { await RunGuestWitch(bootstrap, invitationPath, report); return; }
            if (report.scenario == "murmurs-guest")
            { await RunGuestMurmurs(bootstrap, invitationPath, report); return; }
            if (report.scenario.StartsWith("five-roles-", StringComparison.Ordinal))
            { await RunGuestFiveRoles(bootstrap, invitationPath, report); return; }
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
            if (report.scenario == "ui" || report.scenario == "voice-ui")
            {
                report.stage = "living-audience-ui";
                await Wait(() => File.Exists(invitationPath + ".dead-ui-ready"), 40);
                await Wait(() => session.LocalGameView?.Phase == GamePhase.CaptainSuccession &&
                    session.LocalGameView.Seats.Any(s => s.Name == "Hote QA" && !s.Alive), 5);
                var projected = session.LocalGameView;
                var hostId = projected.Seats.First(s => s.Name == "Hote QA").PlayerId;
                if (report.scenario == "voice-ui")
                {
                    if (projected.Seats.First(s => s.PlayerId == hostId).Alive ||
                        !session.LocalVoiceCanSend)
                        throw new InvalidOperationException("Dead host route did not transition");
                    var beforeDead = guestVoiceAudit.FramesFrom(hostId);
                    File.WriteAllText(invitationPath + ".voice-dead-ready", "ready");
                    await Wait(() => File.Exists(invitationPath + ".voice-dead-done"), 10);
                    report.voiceDeadToLivingFrames = guestVoiceAudit.FramesFrom(hostId) - beforeDead;
                    report.voiceDead = report.voiceDeadToLivingFrames == 0 &&
                        guestVoiceAudit.AccessEpoch == session.VoiceEpoch;
                    if (!report.voiceDead)
                        throw new InvalidOperationException("Dead voice reached living recipient");
                    File.WriteAllText(invitationPath + ".voice-dead-clean", "ready");
                }
                if (!projected.Seats.First(s => s.PlayerId == session.LocalPlayerId).Alive ||
                    projected.Seats.First(s => s.PlayerId == hostId).Alive)
                    throw new InvalidOperationException("Living/dead comparison needs distinct recipients");
                if (menu.ScreenName == "Vue") menu.SendMessage("Escape");
                if (!menu.TryOpenDiscussion())
                    throw new InvalidOperationException("Living recipient discussion unavailable");
                var tabs = menu.GetComponentsInChildren<UnityEngine.UI.Button>();
                report.livingUiAudience = tabs.Any(b => b.gameObject.name.StartsWith("Commun",
                    StringComparison.Ordinal)) && !tabs.Any(b => b.gameObject.name.StartsWith("Morts",
                    StringComparison.Ordinal) || b.gameObject.name.StartsWith("Loups",
                    StringComparison.Ordinal));
                if (!report.livingUiAudience)
                    throw new InvalidOperationException("Living chat tabs mismatched projection");
                menu.SendMessage("Escape");
                File.WriteAllText(invitationPath + ".living-ui-ready", "ready");
            }
            await Wait(() => session.LocalGameView?.Phase == GamePhase.Result ||
                session.State == LobbyState.Failed, 40);
            if (session.LocalGameView?.Phase != GamePhase.Result)
                throw new InvalidOperationException("Guest missed verdict");
            report.gameFinished = true; report.outcome = session.LocalGameView.Outcome.ToString();
            if (report.scenario.StartsWith("voice-", StringComparison.Ordinal))
            {
                var resultStart = System.Diagnostics.Stopwatch.GetTimestamp();
                await Wait(() => session.LocalVoiceCanSend && session.VoiceEpoch > voiceStartEpoch &&
                    bootstrap.VoicePlayback.TryGetLastPlayed(voiceRemote, out _, out var played) &&
                    played > resultStart, 10);
                report.voiceResult = bootstrap.VoiceController.CaptureActive;
                report.publicStateSha256 = HashPublicState(session.LocalGameView);
            }
            report.privateBytesAbsent = !guestSawCanary;
            if (report.scenario == "permissions" && !report.privateBytesAbsent)
                throw new InvalidOperationException("Guest received private wolf bytes");
            report.turnId = session.LocalGameView.TurnId; report.revision = session.LocalGameView.Revision;
            await Capture(menu, "invite-resultat-100.png");
            var beforeResetEpoch = session.VoiceEpoch;
            var beforeResetGameId = session.LocalGameView.GameId;
            if (report.scenario.StartsWith("voice-", StringComparison.Ordinal))
            {
                bootstrap.VoiceController.SetMicrophoneEnabled(false);
                await Wait(() => !bootstrap.VoiceController.CaptureActive &&
                    !VoiceEvidence.Current.SyntheticRunning, 5);
                if (!bootstrap.VoicePlayback.TryGetLastPlayed(voiceRemote, out _, out _))
                    throw new InvalidOperationException("No played result sample before guest reset");
            }
            File.WriteAllText(invitationPath + ".guest-result", "ready");
            if (report.scenario.StartsWith("voice-", StringComparison.Ordinal))
            {
                await Wait(() => session.LocalGameView == null && session.VoiceEpoch > beforeResetEpoch &&
                    session.QueuedVoiceCount == 0 && bootstrap.VoicePlayback.SourceCount == 0 &&
                    !bootstrap.VoicePlayback.TryGetLastPlayed(voiceRemote, out _, out _), 10);
                report.voiceResetEpochAdvanced = session.VoiceEpoch > beforeResetEpoch;
                report.voiceResetQueuesClear = session.QueuedVoiceCount == 0 &&
                    bootstrap.VoicePlayback.SourceCount == 0;
                report.voiceResetOldPlaybackPurged =
                    !bootstrap.VoicePlayback.TryGetLastPlayed(voiceRemote, out _, out _);
                report.voiceResetMutePreserved = !bootstrap.VoiceController.LocalMicrophoneEnabled &&
                    !bootstrap.VoiceController.CaptureActive;
                File.WriteAllText(invitationPath + ".voice-guest-reset-checked", "ready");
                var lobbyVoiceEpoch = session.VoiceEpoch;
                await Wait(() => session.LocalGameView != null &&
                    session.LocalGameView.GameId != beforeResetGameId &&
                    session.VoiceEpoch > lobbyVoiceEpoch, 10);
                report.voiceRematchEpochAdvanced = !bootstrap.VoiceController.LocalMicrophoneEnabled &&
                    session.VoiceEpoch > lobbyVoiceEpoch;
                report.voiceReset = report.voiceResetEpochAdvanced && report.voiceResetQueuesClear &&
                    report.voiceResetOldPlaybackPurged && report.voiceResetMutePreserved &&
                    report.voiceRematchEpochAdvanced;
                File.WriteAllText(invitationPath + ".voice-guest-rematch-checked", "ready");
            }
            report.stage = "guest-closure";
            await Wait(() => session.State == LobbyState.Failed, 20);
            report.hostClosedObserved = session.Error == LobbyError.HostClosed;
            if (report.scenario.StartsWith("voice-", StringComparison.Ordinal))
            {
                await Wait(() => !bootstrap.VoiceController.CaptureActive &&
                    !VoiceEvidence.Current.SyntheticRunning &&
                    VoiceEvidence.Current.SyntheticStops > 0 &&
                    bootstrap.VoicePlayback.SourceCount == 0 &&
                    session.QueuedVoiceCount == 0, 5);
                report.voiceHostClosed = report.hostClosedObserved;
            }
            if (!report.hostClosedObserved || report.scenario == "host-loss" && session.WasGameInterrupted)
                throw new InvalidOperationException("Terminal verdict did not survive host closure");
            report.privateBytesAbsent = !guestSawCanary;
            if (report.scenario == "permissions" && !report.privateBytesAbsent)
                throw new InvalidOperationException("Late private bytes reached guest");
            await Capture(menu, "invite-hote-ferme-100.png");
        }
        async Task<bool> SceneCanFocus(MultiplayerBootstrap bootstrap, Guid target, Report report)
        {
            var session = bootstrap.Session;
            var menu = bootstrap.Menu;
            var interaction = bootstrap.SceneVote;
            var seated = FindFirstObjectByType<SeatedView>();
            var ring = FindFirstObjectByType<SeatRing>();
            if (menu.ScreenName == "Carte" || menu.ScreenName == "Partie") menu.SendMessage("Escape");
            // Two Player windows cannot both own native focus. QA replays a focus
            // notification, then uses the normal capture guard before input.
            seated.SendMessage("OnApplicationFocus", true);
            seated.TryRecapturePointer();
            await Wait(() => menu.SceneInputAllowed && ring?.LocalSeat != null, 5);
            if (target == session.LocalPlayerId) seated.SetOrientation(seated.Yaw, 75f);
            else
            {
                var seat = ring.Seats.First(s => s.PlayerId == target.ToString("N"));
                var renderer = seat.Avatar.GetComponentsInChildren<Renderer>()
                    .First(r => r.enabled && r.gameObject.activeInHierarchy);
                var direction = renderer.bounds.center - Camera.main.transform.position;
                var horizontal = Vector3.ProjectOnPlane(direction, Vector3.up);
                seated.SetOrientation(Vector3.SignedAngle(seated.SeatAnchor.forward, horizontal, Vector3.up),
                    -Mathf.Atan2(direction.y, horizontal.magnitude) * Mathf.Rad2Deg);
            }
            await Task.Delay(80);
            interaction.RefreshTarget();
            if (interaction.FocusedTargetId == target) return true;
            if (interaction.FocusedTargetId.HasValue) { report.sceneAimMissNeighbor++; return false; }
            if (target == session.LocalPlayerId) { report.sceneAimMissOther++; return false; }
            var targetSeat = ring.Seats.First(s => s.PlayerId == target.ToString("N"));
            var renderers = targetSeat.Avatar.GetComponentsInChildren<Renderer>()
                .Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
            if (renderers.Length == 0) { report.sceneAimMissOther++; return false; }
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            bounds.Expand(.24f);
            var ray = new Ray(Camera.main.transform.position, Camera.main.transform.forward);
            if (!bounds.IntersectRay(ray, out var distance) || distance < 0 || distance >= 50f)
            { report.sceneAimMissBounds++; return false; }
            var blocked = Physics.RaycastAll(ray, distance).Any(hit => !hit.collider.isTrigger &&
                !hit.collider.transform.IsChildOf(targetSeat.transform) &&
                (ring.LocalSeat == null || !hit.collider.transform.IsChildOf(ring.LocalSeat.transform)) &&
                hit.collider.gameObject.layer != 2);
            if (blocked) report.sceneAimMissOccluded++;
            else report.sceneAimMissOther++;
            return false;
        }
        async Task SceneClick(MultiplayerBootstrap bootstrap, Guid target, Guid? expected,
            Report report)
        {
            if (!await SceneCanFocus(bootstrap, target, report))
                throw new InvalidOperationException("Scene target was not resolved");
            var session = bootstrap.Session;
            var interaction = bootstrap.SceneVote;
            report.sceneResolvedTargets++;
            // QA inserts local InputSystem states. Unity's ordinary Update then
            // routes the click through LobbyMenu; no direct menu callback or vote.
            var nativeMouse = Mouse.current;
            if (nativeMouse != null) InputSystem.DisableDevice(nativeMouse);
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                InputSystem.QueueStateEvent(mouse, new MouseState());
                await Task.Delay(60);
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                report.scenePresses++;
                await Task.Delay(80);
                InputSystem.QueueStateEvent(mouse, new MouseState());
                report.sceneReleases++;
                await Task.Delay(60);
            }
            finally
            { InputSystem.RemoveDevice(mouse);
              if (nativeMouse != null) InputSystem.EnableDevice(nativeMouse); }
            await Wait(() => session.LocalGameView?.OwnVote == expected &&
                !interaction.HasPendingIntent, 10);
            if (session.LastGameResult?.Status != GameCommandStatus.Accepted)
                throw new InvalidOperationException("Scene vote was not authoritatively accepted");
            await Task.Delay(260); // Strict >200 ms interval between physical attempts.
        }
        static bool SceneLabel(WhatScene scene, Guid target, int votes, int denominator)
        {
            return scene.Interaction.Labels.TryGetValue(target, out var text) &&
                text != null && text.gameObject.activeInHierarchy &&
                text.text.Contains(votes + "/" + denominator);
        }
        readonly struct WhatScene
        {
            public readonly SceneVoteInteraction Interaction;
            public WhatScene(SceneVoteInteraction source) { Interaction = source; }
        }
        async Task<bool> ProbeKeyboardAccess(LobbyMenu menu, Report report)
        {
            if (menu.ScreenName != "Salon" || menu.Preferences.TextScale < 1.5f)
                throw new InvalidOperationException("Keyboard QA needs 150% salon");
            var native = Keyboard.current;
            if (native != null) InputSystem.DisableDevice(native);
            var keyboard = InputSystem.AddDevice<Keyboard>();
            async Task Tap(Key key)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Task.Delay(45);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                await Task.Delay(55);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Task.Delay(45);
            }
            async Task Visit(string name)
            {
                for (var attempt = 0; attempt < 80; attempt++)
                {
                    var selected = EventSystem.current?.currentSelectedGameObject;
                    if (selected != null && selected.name == name)
                    {
                        var scroll = selected.GetComponentInParent<UnityEngine.UI.ScrollRect>();
                        if (scroll != null && scroll.content != null &&
                            selected.transform.IsChildOf(scroll.content))
                        {
                            Canvas.ForceUpdateCanvases();
                            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(
                                scroll.viewport, selected.GetComponent<RectTransform>());
                            var area = scroll.viewport.rect;
                            if (bounds.min.y < area.yMin - 2 || bounds.max.y > area.yMax + 2 ||
                                bounds.min.x < area.xMin - 2 || bounds.max.x > area.xMax + 2)
                                throw new InvalidOperationException("Keyboard target outside scroll viewport");
                        }
                        return;
                    }
                    await Tap(Key.Tab);
                }
                throw new InvalidOperationException("Keyboard target unreachable");
            }
            try
            {
                report.stage = "keyboard-launch";
                await Visit("Lancer la partie");
                report.stage = "keyboard-composition";
                await Visit("Ajouter Villageois");
                report.stage = "keyboard-scroll";
                var salonScroll = menu.GetComponentInChildren<UnityEngine.UI.ScrollRect>();
                if (salonScroll == null || salonScroll.verticalNormalizedPosition >= .98f)
                    throw new InvalidOperationException("Keyboard did not scroll composition into view");
                report.stage = "keyboard-discussion";
                await Visit("Discussion");
                await Tap(Key.Space);
                await Wait(() => menu.ScreenName == "Discussion", 3);
                report.stage = "keyboard-send";
                await Visit("Envoyer");
                report.stage = "keyboard-settings";
                await Visit("Réglages");
                await Tap(Key.Space);
                await Wait(() => menu.ScreenName == "Accessibilité", 3);
                report.stage = "keyboard-return";
                await Visit("Retour");
                await Tap(Key.Space);
                await Wait(() => menu.ScreenName == "Discussion", 3);
                report.stage = "keyboard-salon";
                await Visit("Salon");
                await Tap(Key.Space);
                await Wait(() => menu.ScreenName == "Salon", 3);
                return true;
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                if (native != null) InputSystem.EnableDevice(native);
            }
        }
        static IEnumerable<Guid> SceneQaCandidates(GameView view) => view.Seats
            .Where(s => s.Name.StartsWith("QA ") && s.Alive && s.Connected &&
                view.EligibleTargets.Contains(s.PlayerId) &&
                view.VisiblePlayerIds.Contains(s.PlayerId))
            .OrderBy(s => s.SeatIndex).Select(s => s.PlayerId);
        async Task<Guid> HostChooseSharedSceneTarget(MultiplayerBootstrap bootstrap,
            string invitationPath, Report report)
        {
            var focusable = new List<Guid>();
            foreach (var candidate in SceneQaCandidates(bootstrap.Session.LocalGameView))
                if (await SceneCanFocus(bootstrap, candidate, report)) focusable.Add(candidate);
            if (focusable.Count == 0)
                throw new InvalidOperationException("No host-visible QA target");
            File.WriteAllLines(invitationPath + ".common-candidates.tmp",
                focusable.Select(id => id.ToString("N")));
            File.Move(invitationPath + ".common-candidates.tmp",
                invitationPath + ".common-candidates");
            await Wait(() => File.Exists(invitationPath + ".common-choice"), 15);
            if (!Guid.TryParse(File.ReadAllText(invitationPath + ".common-choice"), out var chosen) ||
                !focusable.Contains(chosen))
                throw new InvalidOperationException("No mutually visible QA target");
            return chosen;
        }
        async Task<Guid> GuestChooseSharedSceneTarget(MultiplayerBootstrap bootstrap,
            string invitationPath, Report report)
        {
            await Wait(() => File.Exists(invitationPath + ".common-candidates"), 15);
            var eligible = new HashSet<Guid>(SceneQaCandidates(bootstrap.Session.LocalGameView));
            foreach (var line in File.ReadAllLines(invitationPath + ".common-candidates"))
                if (Guid.TryParse(line, out var candidate) && eligible.Contains(candidate) &&
                    await SceneCanFocus(bootstrap, candidate, report))
                {
                    File.WriteAllText(invitationPath + ".common-choice.tmp", candidate.ToString("N"));
                    File.Move(invitationPath + ".common-choice.tmp",
                        invitationPath + ".common-choice");
                    return candidate;
                }
            throw new InvalidOperationException("No mutually visible QA target");
        }
        async Task RunHostScene(MultiplayerBootstrap bootstrap, string invitationPath, Report report)
        {
            var session = bootstrap.Session;
            var menu = bootstrap.Menu;
            var scene = bootstrap.SceneVote;
            var auditAlma = Environment.GetCommandLineArgs().Contains("--qa-alma-audit");
            report.stage = "scene-wolves";
            if (session.LocalGameView.Role != GameRole.Villager)
                throw new InvalidOperationException("QA host is not sleeper");
            clock.NowSeconds = 113; session.Pump();
            await Wait(() => session.LocalGameView?.Phase == GamePhase.Wolves, 5);
            if (auditAlma)
            {
                report.stage = "alma-night";
                await AuditAlma(bootstrap, true);
                report.stage = "scene-wolves";
            }
            await Wait(() => File.Exists(invitationPath + ".wolf-voted"), 15);
            if (session.LocalGameView.CanVote || session.LocalGameView.CanObserveVote ||
                session.LocalGameView.Ballots.Count != 0 || scene.Labels.Count != 0)
                throw new InvalidOperationException("Sleeper saw private wolf vote");
            report.sceneSleepPrivate = true;
            await Capture(menu, "scene-sommeil-100.png");
            menu.Preferences.SetTextScale(1.5f);
            await Capture(menu, "scene-sommeil-150.png");
            menu.Preferences.SetTextScale(1f);
            clock.NowSeconds = 143; session.Pump();
            clock.NowSeconds = 148; session.Pump();
            await Wait(() => session.LocalGameView?.Phase == GamePhase.CaptainElection, 5);
            var guest = session.LocalGameView.Seats.First(s => s.Name == "Invite QA").PlayerId;
            if (auditAlma)
            {
                report.stage = "alma-day";
                await AuditAlma(bootstrap, false);
            }
            report.stage = "scene-common-target";
            var common = await HostChooseSharedSceneTarget(bootstrap, invitationPath, report);
            var denominator = session.LocalGameView.Seats.Count(s => s.Alive && s.Connected);
            report.stage = "scene-first";
            await SceneClick(bootstrap, guest, guest, report);
            File.WriteAllText(invitationPath + ".host-first", "ready");
            await Wait(() => File.Exists(invitationPath + ".guest-first") &&
                session.LocalGameView.Ballots.Count == 2, 15);
            await Wait(() => SceneLabel(new WhatScene(scene), session.LocalPlayerId, 1, denominator), 5);
            report.sceneFirstLabel = 1;
            await Capture(menu, "vote-scene-first-100.png");
            menu.Preferences.SetTextScale(1.5f);
            await Capture(menu, "vote-scene-first-150.png");
            menu.Preferences.SetTextScale(1f);
            report.stage = "scene-change";
            await SceneClick(bootstrap, common, common, report);
            File.WriteAllText(invitationPath + ".host-moved", "ready");
            await Wait(() => File.Exists(invitationPath + ".guest-moved") &&
                session.LocalGameView.Ballots.Count == 2 &&
                session.LocalGameView.Ballots.All(b => b.TargetId == common), 15);
            await Wait(() => SceneLabel(new WhatScene(scene), common, 2, denominator), 5);
            report.sceneMovedLabel = 2;
            await Capture(menu, "vote-scene-change-100.png");
            report.stage = "scene-cancel";
            await SceneClick(bootstrap, common, null, report);
            File.WriteAllText(invitationPath + ".host-cancelled", "ready");
            await Wait(() => File.Exists(invitationPath + ".guest-cancelled") &&
                session.LocalGameView.Ballots.Count == 0, 15);
            scene.RefreshTarget();
            await Wait(() => SceneLabel(new WhatScene(scene), common, 0, denominator), 5);
            report.sceneCancelledLabel = 0;
            report.sceneAuthoritativeVotes = true;
            report.sceneRemoteConverged = true;
            await Capture(menu, "vote-scene-cancel-100.png");
            File.WriteAllText(invitationPath + ".host-complete", "ready");
            report.turnId = session.LocalGameView.TurnId;
            report.revision = session.LocalGameView.Revision;
            await session.LeaveAsync();
        }
        async Task RunGuestScene(MultiplayerBootstrap bootstrap, string invitationPath, Report report)
        {
            var session = bootstrap.Session;
            var menu = bootstrap.Menu;
            var scene = bootstrap.SceneVote;
            var auditAlma = Environment.GetCommandLineArgs().Contains("--qa-alma-audit");
            report.participants = session.LocalGameView.Seats.Count;
            report.stage = "scene-wolf";
            await Wait(() => session.LocalGameView?.Phase == GamePhase.Wolves, 15);
            report.sceneGuestIsWolf = session.LocalGameView.Role == GameRole.Wolf;
            report.sceneGuestCanVote = session.LocalGameView.CanVote;
            report.sceneGuestCanObserveVote = session.LocalGameView.CanObserveVote;
            if (!report.sceneGuestIsWolf || !report.sceneGuestCanVote ||
                !report.sceneGuestCanObserveVote)
                throw new InvalidOperationException("QA guest is not awake wolf");
            if (auditAlma)
            {
                report.stage = "alma-night";
                await AuditAlma(bootstrap, true);
            }
            // Seat placement is independently shuffled from roles. A fixed QA
            // nickname can be hidden behind the fire or another avatar at 12
            // seats, so aim at each eligible projected villager until the
            // normal scene resolver identifies one. No vote is sent on a miss.
            report.stage = "scene-wolf-target";
            Guid? victim = null;
            var candidates = session.LocalGameView.Seats.Where(s => s.Name.StartsWith("QA ") &&
                s.Alive && session.LocalGameView.EligibleTargets.Contains(s.PlayerId) &&
                session.LocalGameView.VisiblePlayerIds.Contains(s.PlayerId) &&
                !session.LocalGameView.WolfPartners.Any(w => w.PlayerId == s.PlayerId))
                .OrderBy(s => s.SeatIndex).ToArray();
            foreach (var candidate in candidates)
            {
                try
                {
                    await SceneClick(bootstrap, candidate.PlayerId, candidate.PlayerId, report);
                    victim = candidate.PlayerId;
                    break;
                }
                catch (InvalidOperationException ex) when (ex.Message == "Scene target was not resolved")
                { /* Camera miss: try another valid seat without sending a command. */ }
            }
            if (!victim.HasValue)
                throw new InvalidOperationException("No scene-visible eligible QA villager");
            report.stage = "scene-wolf-voted";
            report.sceneSleepPrivate = true;
            await Capture(menu, "scene-loup-100.png");
            File.WriteAllText(invitationPath + ".wolf-voted", "ready");
            await Wait(() => session.LocalGameView?.Phase == GamePhase.CaptainElection, 15);
            var host = session.LocalGameView.Seats.First(s => s.Name == "Hote QA").PlayerId;
            if (auditAlma)
            {
                report.stage = "alma-day";
                await AuditAlma(bootstrap, false);
            }
            report.stage = "scene-common-target";
            var common = await GuestChooseSharedSceneTarget(bootstrap, invitationPath, report);
            var denominator = session.LocalGameView.Seats.Count(s => s.Alive && s.Connected);
            report.stage = "scene-observe-host";
            await Wait(() => File.Exists(invitationPath + ".host-first") &&
                session.LocalGameView.Ballots.Any(b => b.VoterId == host &&
                    b.TargetId == session.LocalPlayerId), 15);
            await Wait(() => SceneLabel(new WhatScene(scene), session.LocalPlayerId, 1, denominator), 5);
            await SceneClick(bootstrap, host, host, report);
            await Wait(() => SceneLabel(new WhatScene(scene), host, 1, denominator), 5);
            report.sceneFirstLabel = 1;
            await Capture(menu, "vote-scene-first-100.png");
            File.WriteAllText(invitationPath + ".guest-first", "ready");
            report.stage = "scene-change";
            await Wait(() => File.Exists(invitationPath + ".host-moved") &&
                session.LocalGameView.Ballots.Any(b => b.VoterId == host && b.TargetId == common), 15);
            await SceneClick(bootstrap, common, common, report);
            await Wait(() => SceneLabel(new WhatScene(scene), common, 2, denominator), 5);
            report.sceneMovedLabel = 2;
            menu.Preferences.SetTextScale(1.5f);
            await Capture(menu, "vote-scene-change-150.png");
            menu.Preferences.SetTextScale(1f);
            File.WriteAllText(invitationPath + ".guest-moved", "ready");
            report.stage = "scene-cancel";
            await Wait(() => File.Exists(invitationPath + ".host-cancelled") &&
                session.LocalGameView.Ballots.Count == 1, 15);
            await SceneClick(bootstrap, common, null, report);
            await Wait(() => session.LocalGameView.Ballots.Count == 0, 10);
            scene.RefreshTarget();
            await Wait(() => SceneLabel(new WhatScene(scene), common, 0, denominator), 5);
            report.sceneCancelledLabel = 0;
            report.sceneAuthoritativeVotes = true;
            report.sceneRemoteConverged = true;
            await Capture(menu, "vote-scene-cancel-100.png");
            report.turnId = session.LocalGameView.TurnId;
            report.revision = session.LocalGameView.Revision;
            File.WriteAllText(invitationPath + ".guest-cancelled", "ready");
            await Wait(() => File.Exists(invitationPath + ".host-complete"), 15);
        }
        static string HashId(Guid id)
        { using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(id.ToByteArray()))
                .Replace("-", "").ToLowerInvariant(); }
        static string HashPublicState(GameView view)
        {
            // Only public result fields are included; no player identity, vote or secret text.
            var summary = view.Outcome + "|" + string.Join("|", view.Seats.OrderBy(s => s.SeatIndex)
                .Select(s => s.SeatIndex + ":" + s.Alive + ":" + s.Connected + ":" +
                    s.RevealedRole + ":" + (s.DeathReason ?? "")));
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(summary)))
                    .Replace("-", "").ToLowerInvariant();
        }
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
        async Task SeerAct(MultiplayerBootstrap bootstrap, Report report, Key submit)
        {
            var session = bootstrap.Session; var menu = bootstrap.Menu;
            report.stage = "seer-discussion";
            if (menu.ScreenName == "Vue") menu.SendMessage("Escape");
            if (!menu.TryOpenDiscussion()) throw new InvalidOperationException("Seer discussion unavailable");
            menu.Preferences.SetTextScale(1.5f);
            await Capture(menu, "seer-discussion-150.png");
            report.seerChronologyVisible = menu.GetComponentsInChildren<UnityEngine.UI.Text>()
                .Any(t => t.gameObject.activeInHierarchy &&
                    System.Text.RegularExpressions.Regex.IsMatch(t.text,
                        @"^La Voyante se réveille\s*·\s*00:\d{2}$"));
            if (!report.seerChronologyVisible) throw new InvalidOperationException("Night chronology absent in discussion");
            menu.Preferences.SetTextScale(1f);
            menu.SendMessage("Escape");
            report.stage = "seer-aim";
            menu.SetEvidenceRedaction(false);
            Guid? focused = null;
            foreach (var target in session.LocalGameView.EligibleTargets)
                if (await SceneCanFocus(bootstrap, target, report)) { focused = target; break; }
            if (!focused.HasValue) throw new InvalidOperationException("No visible Seer target");
            report.sceneResolvedTargets++;
            var native = Keyboard.current;
            if (native != null) InputSystem.DisableDevice(native);
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                report.stage = "seer-keyboard";
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Task.Delay(55);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(submit));
                await Wait(() => session.LocalGameView?.SeerLastResult != null, 10);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Task.Delay(90);
                if (menu.ScreenName != "Partie" || session.LocalGameView.SeerLastResult.TargetId != focused ||
                    session.LocalGameView.SeerLastResult.NightNumber != 1)
                    throw new InvalidOperationException("Seer result panel closed by opening gesture");
                bool HasText(string value) => menu.GetComponentsInChildren<UnityEngine.UI.Text>()
                    .Any(t => t.gameObject.activeInHierarchy && t.text == value);
                var result = session.LocalGameView.SeerLastResult;
                var targetName = session.LocalGameView.Seats.First(s => s.PlayerId == result.TargetId).Name;
                var roleName = result.Role == GameRole.Wolf ? "Loup-Garou" :
                    result.Role == GameRole.Seer ? "Voyante" :
                    result.Role == GameRole.Witch ? "Sorcière" :
                    result.Role == GameRole.LittleGirl ? "Petite Fille" : "Villageois";
                if (!HasText("Dernière consultation — Nuit 1") ||
                    !HasText("Rôle de " + targetName + " : " + roleName))
                    throw new InvalidOperationException("Seer result content is not visible");
                report.seerConsulted = session.LastGameResult?.Status == GameCommandStatus.Accepted;
                report.seerPanelStable = true;
                report.seerKeyboardAction = true;
                if (!report.seerConsulted) throw new InvalidOperationException("Seer consultation not accepted");
                report.stage = "seer-result";
                menu.SetEvidenceRedaction(true);
                await Capture(menu, "seer-result-100.png");
                menu.Preferences.SetTextScale(1.5f);
                await Capture(menu, "seer-result-150.png");
                menu.Preferences.SetTextScale(
                    Environment.GetCommandLineArgs().Contains("--qa-presentation-audit") ? 1.25f : 1f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
                await Wait(() => HasText("Voir le résultat") &&
                    !HasText("Dernière consultation — Nuit 1"), 5);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Task.Delay(60);
                var commandId = session.LastGameResult?.CommandId;
                bool FocusedReopen()
                {
                    var selected = EventSystem.current?.currentSelectedGameObject;
                    return selected != null && selected.GetComponentInChildren<UnityEngine.UI.Text>()?.text ==
                        "Voir le résultat";
                }
                for (var attempt = 0; !FocusedReopen() && attempt < 20; attempt++)
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Tab));
                    await Task.Delay(55);
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    await Task.Delay(55);
                }
                if (!FocusedReopen()) throw new InvalidOperationException("Reopen button unreachable by keyboard");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter));
                await Wait(() => HasText("Dernière consultation — Nuit 1"), 5);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Task.Delay(55);
                if (session.LastGameResult?.CommandId != commandId ||
                    session.LocalGameView.SeerLastResult.TargetId != focused)
                    throw new InvalidOperationException("Reopening sent another consultation");
                report.seerPrivate = true;
            }
            finally
            { InputSystem.RemoveDevice(keyboard); if (native != null) InputSystem.EnableDevice(native); }
        }
        async Task RunHostSeer(MultiplayerBootstrap bootstrap, string invitationPath, Report report)
        {
            var session = bootstrap.Session; var menu = bootstrap.Menu;
            clock.NowSeconds = 113; session.Pump();
            await Wait(() => session.LocalGameView?.Phase == GamePhase.Seer, 6);
            var acting = report.scenario == "seer-host";
            if (acting)
            {
                if (session.LocalGameView.Role != GameRole.Seer) throw new InvalidOperationException("Host is not Seer");
                await SeerAct(bootstrap, report, Key.Space);
                File.WriteAllText(invitationPath + ".consulted", "ready");
            }
            else
            {
                if (session.LocalGameView.Role == GameRole.Seer) throw new InvalidOperationException("Host privacy role wrong");
                await Wait(() => File.Exists(invitationPath + ".consulted"), 20);
                if (session.LocalGameView.SeerLastResult != null || session.LocalGameView.CanConsult)
                    throw new InvalidOperationException("Sleeper received private Seer result");
                report.seerPrivate = report.seerPanelStable = true;
                await Capture(menu, "seer-sleeper-100.png");
                menu.Preferences.SetTextScale(1.5f);
                await Capture(menu, "seer-sleeper-150.png");
                menu.Preferences.SetTextScale(1f);
            }
            clock.NowSeconds = 116; session.Pump();
            await Wait(() => session.LocalGameView?.Phase == GamePhase.Wolves, 6);
            report.seerResultPersisted = acting ? session.LocalGameView.SeerLastResult?.NightNumber == 1 :
                session.LocalGameView.SeerLastResult == null;
            if (!report.seerResultPersisted) throw new InvalidOperationException("Seer result persistence/privacy failed");
            File.WriteAllText(invitationPath + ".continued", "ready");
            await Wait(() => File.Exists(invitationPath + ".ready"), 15);
            report.turnId = session.LocalGameView.TurnId; report.revision = session.LocalGameView.Revision;
            await session.LeaveAsync();
        }
        async Task RunGuestSeer(MultiplayerBootstrap bootstrap, string invitationPath, Report report)
        {
            var session = bootstrap.Session; var menu = bootstrap.Menu;
            report.participants = session.LocalGameView.Seats.Count;
            await Wait(() => session.LocalGameView?.Phase == GamePhase.Seer, 15);
            var acting = report.scenario == "seer-guest";
            if (acting)
            {
                if (session.LocalGameView.Role != GameRole.Seer || !session.LocalGameView.CanConsult)
                    throw new InvalidOperationException("Guest Seer permission absent");
                await SeerAct(bootstrap, report, Key.Enter);
                File.WriteAllText(invitationPath + ".consulted", "ready");
            }
            else
            {
                if (session.LocalGameView.Role == GameRole.Seer) throw new InvalidOperationException("Guest privacy role wrong");
                await Wait(() => File.Exists(invitationPath + ".consulted"), 15);
                if (session.LocalGameView.SeerLastResult != null || session.LocalGameView.CanConsult)
                    throw new InvalidOperationException("Guest sleeper received private Seer result");
                report.seerPrivate = report.seerPanelStable = true;
                await Capture(menu, "seer-sleeper-100.png");
                menu.Preferences.SetTextScale(1.5f);
                await Capture(menu, "seer-sleeper-150.png");
                menu.Preferences.SetTextScale(1f);
            }
            await Wait(() => File.Exists(invitationPath + ".continued") &&
                session.LocalGameView?.Phase == GamePhase.Wolves, 15);
            report.seerResultPersisted = acting ? session.LocalGameView.SeerLastResult?.NightNumber == 1 :
                session.LocalGameView.SeerLastResult == null;
            if (!report.seerResultPersisted) throw new InvalidOperationException("Guest Seer persistence/privacy failed");
            report.turnId = session.LocalGameView.TurnId; report.revision = session.LocalGameView.Revision;
            File.WriteAllText(invitationPath + ".ready", "ready");
        }
        static bool HasVisibleText(LobbyMenu menu, string value) =>
            menu.GetComponentsInChildren<UnityEngine.UI.Text>()
                .Any(t => t.gameObject.activeInHierarchy && t.text == value);

        static bool FocusedButton(string value)
        {
            var selected = EventSystem.current?.currentSelectedGameObject;
            return selected != null && selected.GetComponent<UnityEngine.UI.Button>() != null &&
                selected.GetComponentInChildren<UnityEngine.UI.Text>()?.text == value;
        }

        async Task WitchAct(MultiplayerBootstrap bootstrap, Report report, bool life)
        {
            var session = bootstrap.Session; var menu = bootstrap.Menu;
            var inputScale = Screen.width <= 960 ? 1.5f : 1f;
            var interaction = bootstrap.SceneVote;
            var kind = life ? GameCommandKind.HealWolfVictim : GameCommandKind.PoisonTarget;
            var label = life ? "Potion de vie" : "Potion de mort";
            report.stage = "witch-menu";
            await Wait(() => menu.ScreenName == "Partie" && session.LocalGameView?.Witch?.CanAct == true, 8);
            if (!HasVisibleText(menu, "Potion de vie") || !HasVisibleText(menu, "Potion de mort") ||
                !HasVisibleText(menu, "Passer ce tour"))
                throw new InvalidOperationException("Witch choice controls unavailable");
            report.witchMenu = true;
            void ScrollChoice(float position)
            {
                var scroll = menu.GetComponentInChildren<UnityEngine.UI.ScrollRect>();
                if (scroll != null) scroll.verticalNormalizedPosition = position;
            }
            ScrollChoice(1f);
            await Capture(menu, "witch-choice-100.png");
            menu.Preferences.SetTextScale(1.5f);
            await Task.Delay(70); // Let the layout restore finish before positioning the capture.
            ScrollChoice(1f);
            await Capture(menu, "witch-choice-150-top.png");
            ScrollChoice(0f);
            await Capture(menu, "witch-choice-150-bottom.png");
            menu.Preferences.SetTextScale(inputScale);
            var initialRevision = session.LocalGameView.Revision;
            var initialCommand = session.LastGameResult?.CommandId;
            var native = Keyboard.current;
            if (native != null) InputSystem.DisableDevice(native);
            var keyboard = InputSystem.AddDevice<Keyboard>();
            async Task KeyState(params Key[] keys)
            { InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys)); await Task.Delay(70); }
            async Task FocusChoice()
            {
                for (var i = 0; i < 28 && !FocusedButton(label); i++)
                { await KeyState(Key.Tab); await KeyState(); }
                if (!FocusedButton(label)) throw new InvalidOperationException("Witch choice keyboard unreachable");
            }
            try
            {
                await KeyState();
                await FocusChoice();
                var submit = life ? Key.Space : Key.Enter;
                await KeyState(submit);
                await Wait(() => menu.ScreenName == "Vue" && interaction.SelectedPotion == kind, 5);
                // The choice key stays down across natural Player frames. It must
                // never become a scene action or consume a potion.
                await Task.Delay(180);
                if (session.LocalGameView.Revision != initialRevision ||
                    session.LastGameResult?.CommandId != initialCommand ||
                    session.LocalGameView.Witch?.CanAct != true || interaction.HasPendingIntent)
                    throw new InvalidOperationException("Held choice sent a Witch command");
                report.witchHeldNoSend = report.witchChoiceNoSend = true;
                await KeyState();
                report.stage = "witch-escape";
                await KeyState(Key.Escape);
                await Wait(() => menu.ScreenName == "Partie" && interaction.SelectedPotion == null, 5);
                await KeyState();
                if (session.LocalGameView.Revision != initialRevision ||
                    session.LastGameResult?.CommandId != initialCommand ||
                    session.LocalGameView.Witch?.CanAct != true)
                    throw new InvalidOperationException("Witch Escape consumed a resource");
                report.witchEscapeFree = true;
                report.stage = "witch-rechoose-menu";
                await Wait(() => menu.GetComponentInChildren<UnityEngine.CanvasGroup>(true)?.interactable == true, 5);
                ScrollChoice(1f);
            await Capture(menu, "witch-return-100.png");
            menu.Preferences.SetTextScale(1.5f);
            await Task.Delay(70);
                ScrollChoice(1f);
                await Capture(menu, "witch-return-150-top.png");
                ScrollChoice(0f);
                await Capture(menu, "witch-return-150-bottom.png");
                menu.Preferences.SetTextScale(
                    Environment.GetCommandLineArgs().Contains("--qa-presentation-audit") ? 1.25f : inputScale);
                report.stage = "witch-rechoose-focus";
                await FocusChoice();
                report.stage = "witch-rechoose-submit";
                await KeyState(submit);
                await Wait(() => menu.ScreenName == "Vue" && interaction.SelectedPotion == kind, 5);
                await KeyState();
            }
            finally
            { InputSystem.RemoveDevice(keyboard); if (native != null) InputSystem.EnableDevice(native); }
            report.stage = "witch-aim";
            Guid? target = null;
            if (life)
            {
                var self = session.LocalPlayerId;
                if (session.LocalGameView.Witch.WolfVictimId != self ||
                    !await SceneCanFocus(bootstrap, self, report))
                    throw new InvalidOperationException("Witch self rescue target unavailable");
                target = self;
            }
            else
            {
                var view = session.LocalGameView;
                foreach (var candidate in view.Seats.Where(s => s.Alive &&
                    s.PlayerId != view.Witch.WolfVictimId &&
                    view.EligibleTargets.Contains(s.PlayerId) &&
                    view.VisiblePlayerIds.Contains(s.PlayerId)).OrderBy(s => s.SeatIndex))
                    if (await SceneCanFocus(bootstrap, candidate.PlayerId, report))
                    { target = candidate.PlayerId; break; }
                if (!target.HasValue) throw new InvalidOperationException("No visible poison target");
            }
            report.sceneResolvedTargets++;
            if (interaction.SelectedPotion != kind || interaction.FocusedTargetId != target ||
                session.LocalGameView.Revision != initialRevision || interaction.HasPendingIntent)
                throw new InvalidOperationException("Witch aim changed before scene click");
            await Capture(menu, "witch-target-100.png");
            menu.Preferences.SetTextScale(1.5f);
            await Capture(menu, "witch-target-150.png");
            menu.Preferences.SetTextScale(inputScale);
            if (!await SceneCanFocus(bootstrap, target.Value, report) ||
                interaction.FocusedTargetId != target)
                throw new InvalidOperationException("Witch target lost after capture");
            report.stage = "witch-click";
            var nativeMouse = Mouse.current;
            if (nativeMouse != null) InputSystem.DisableDevice(nativeMouse);
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                InputSystem.QueueStateEvent(mouse, new MouseState());
                await Task.Delay(70);
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                report.scenePresses++;
                await Task.Delay(90);
                InputSystem.QueueStateEvent(mouse, new MouseState());
                report.sceneReleases++;
                await Task.Delay(80);
            }
            finally
            { InputSystem.RemoveDevice(mouse); if (nativeMouse != null) InputSystem.EnableDevice(nativeMouse); }
            await Wait(() => session.LocalGameView?.Witch?.CanAct == false &&
                session.LastGameResult?.Status == GameCommandStatus.Accepted &&
                session.LastGameResult?.CommandId != initialCommand && !interaction.HasPendingIntent, 10);
            var projected = session.LocalGameView.Witch;
            report.witchAuthoritative = life ? !projected.LifeAvailable && projected.DeathAvailable :
                projected.LifeAvailable && !projected.DeathAvailable;
            report.witchFirstClick = report.scenePresses == 1 && report.sceneReleases == 1 &&
                report.witchAuthoritative && interaction.SelectedPotion == null &&
                menu.ScreenName == "Partie";
            if (!report.witchFirstClick) throw new InvalidOperationException("Witch first click not projected");
        }

        async Task RunHostWitch(MultiplayerBootstrap bootstrap, string invitationPath, Report report)
        {
            var session = bootstrap.Session; var menu = bootstrap.Menu;
            var hostId = session.LocalPlayerId;
            report.stage = "witch-wolves";
            clock.NowSeconds = 113; session.Pump();
            await Wait(() => session.LocalGameView?.Phase == GamePhase.Wolves, 5);
            await Wait(() => File.Exists(invitationPath + ".guest-wolves"), 15);
            var wolves = qaSessions.Where(s => s.LocalGameView?.Role == GameRole.Wolf).ToArray();
            if (wolves.Length != 2) throw new InvalidOperationException("QA wolf roster unavailable");
            foreach (var wolf in wolves)
            {
                if (!wolf.TryVote(hostId, out var command) || command == Guid.Empty)
                    throw new InvalidOperationException("QA wolf vote failed");
                await Wait(() => wolf.LocalGameView?.OwnVote == hostId &&
                    wolf.LastGameResult?.Status == GameCommandStatus.Accepted, 5);
            }
            await Wait(() => session.LocalGameView?.Deadline <= clock.NowSeconds + 11, 5);
            var wolfDeadline = session.LocalGameView.Deadline;
            if (wolfDeadline < clock.NowSeconds + 9 || wolfDeadline > clock.NowSeconds + 11)
                throw new InvalidOperationException("Unanimous wolf window is not ten seconds");
            clock.NowSeconds = wolfDeadline; session.Pump();
            await Wait(() => session.LocalGameView?.Phase == GamePhase.RoleTransition, 5);
            clock.NowSeconds = session.LocalGameView.Deadline; session.Pump();
            await Wait(() => session.LocalGameView?.Phase == GamePhase.Witch, 5);
            await Wait(() => wolves.All(s => s.LocalGameView?.WolfResult == hostId), 5);
            report.witchWolfStable = wolves.All(s => s.LocalGameView?.WolfResult == hostId);
            if (!report.witchWolfStable) throw new InvalidOperationException("Wolf result not stable for wolves");
            File.WriteAllText(invitationPath + ".witch-ready", "ready");
            var acting = report.scenario == "witch-host";
            if (acting)
            {
                if (session.LocalGameView.Role != GameRole.Witch ||
                    session.LocalGameView.Witch?.WolfVictimId != hostId)
                    throw new InvalidOperationException("Host Witch victim projection wrong");
                await Wait(() => File.Exists(invitationPath + ".private-checked"), 15);
                await WitchAct(bootstrap, report, true);
                File.WriteAllText(invitationPath + ".acted", "ready");
            }
            else
            {
                report.witchPrivate = session.LocalGameView.Witch == null &&
                    session.LocalGameView.Phase == GamePhase.Witch &&
                    session.LocalGameView.WolfResult == null &&
                    session.LocalGameView.Ballots.Count == 0 &&
                    session.LocalGameView.EligibleTargets.Count == 0 &&
                    bootstrap.SceneVote.Labels.Count == 0;
                if (!report.witchPrivate) throw new InvalidOperationException("Host sleeper saw Witch private data");
                await Capture(menu, "witch-sleeper-100.png");
                menu.Preferences.SetTextScale(1.5f);
                await Capture(menu, "witch-sleeper-150.png");
                menu.Preferences.SetTextScale(1f);
                File.WriteAllText(invitationPath + ".private-checked", "ready");
                await Wait(() => File.Exists(invitationPath + ".acted"), 20);
            }
            await Wait(() => wolves.All(s => s.LocalGameView?.Phase == GamePhase.NightEndTransition &&
                s.LocalGameView.WolfResult == hostId), 5);
            report.witchWolfStable &= wolves.All(s => s.LocalGameView?.WolfResult == hostId);
            if (!report.witchWolfStable) throw new InvalidOperationException("Wolf result changed before dawn");
            clock.NowSeconds = session.LocalGameView.Deadline + 3; session.Pump();
            await Wait(() => session.LocalGameView?.ScenePeriod == ScenePeriod.Day, 6);
            report.witchDawnPublic = WitchDawnIsPublic(session.LocalGameView, hostId, acting);
            if (!report.witchDawnPublic) throw new InvalidOperationException("Host dawn projection wrong");
            await Wait(() => File.Exists(invitationPath + ".dawn-checked"), 15);
            report.witchPrivate = true;
            report.turnId = session.LocalGameView.TurnId; report.revision = session.LocalGameView.Revision;
            await session.LeaveAsync();
        }

        async Task RunGuestWitch(MultiplayerBootstrap bootstrap, string invitationPath, Report report)
        {
            var session = bootstrap.Session; var menu = bootstrap.Menu;
            report.participants = session.LocalGameView.Seats.Count;
            report.stage = "witch-guest-wolves";
            await Wait(() => session.LocalGameView?.Phase == GamePhase.Wolves, 15);
            File.WriteAllText(invitationPath + ".guest-wolves", "ready");
            await Wait(() => File.Exists(invitationPath + ".witch-ready") &&
                session.LocalGameView?.Phase == GamePhase.Witch, 15);
            var acting = report.scenario == "witch-guest";
            var hostId = session.LocalGameView.Seats.First(s => s.Name == "Hote QA").PlayerId;
            if (acting)
            {
                if (session.LocalGameView.Role != GameRole.Witch ||
                    session.LocalGameView.Witch?.WolfVictimId != hostId)
                    throw new InvalidOperationException("Guest Witch victim projection wrong");
                await Wait(() => File.Exists(invitationPath + ".private-checked"), 15);
                await WitchAct(bootstrap, report, false);
                File.WriteAllText(invitationPath + ".acted", "ready");
                report.witchPrivate = true;
            }
            else
            {
                report.witchPrivate = session.LocalGameView.Witch == null &&
                    session.LocalGameView.Phase == GamePhase.Witch &&
                    session.LocalGameView.WolfResult == null &&
                    session.LocalGameView.Ballots.Count == 0 &&
                    session.LocalGameView.EligibleTargets.Count == 0 &&
                    bootstrap.SceneVote.Labels.Count == 0;
                if (!report.witchPrivate) throw new InvalidOperationException("Guest sleeper saw Witch private data");
                await Capture(menu, "witch-sleeper-100.png");
                menu.Preferences.SetTextScale(1.5f);
                await Capture(menu, "witch-sleeper-150.png");
                menu.Preferences.SetTextScale(1f);
                File.WriteAllText(invitationPath + ".private-checked", "ready");
                await Wait(() => File.Exists(invitationPath + ".acted"), 20);
            }
            await Wait(() => session.LocalGameView?.ScenePeriod == ScenePeriod.Day, 15);
            report.witchDawnPublic = WitchDawnIsPublic(session.LocalGameView, hostId, !acting);
            if (!report.witchDawnPublic) throw new InvalidOperationException("Guest dawn projection wrong");
            File.WriteAllText(invitationPath + ".dawn-checked", "ready");
            report.turnId = session.LocalGameView.TurnId; report.revision = session.LocalGameView.Revision;
        }

        static bool WitchDawnIsPublic(GameView view, Guid hostId, bool life)
        {
            var host = view.Seats.First(s => s.PlayerId == hostId);
            var deaths = view.Seats.Where(s => !s.Alive).ToArray();
            return view.ScenePeriod == ScenePeriod.Day && view.WolfResult == null &&
                (life ? host.Alive && deaths.Length == 0 :
                    !host.Alive && host.DeathReason == "Night" && deaths.Length == 2 &&
                    deaths.All(s => s.DeathReason == "Night"));
        }
        static UnityEngine.UI.Button VisibleButton(LobbyMenu menu, string name) =>
            menu.GetComponentsInChildren<UnityEngine.UI.Button>()
                .FirstOrDefault(button => button.gameObject.activeInHierarchy &&
                    button.gameObject.name.StartsWith(name, StringComparison.Ordinal));

        static bool MurmurViewIsPrivate(GameView view) => view != null &&
            view.Phase == GamePhase.Wolves && view.IsAsleep &&
            !view.CanSeeGaze && !view.CanSendGaze && !view.CanVote &&
            !view.CanObserveVote && view.VisiblePlayerIds.Count == 0 &&
            view.EligibleTargets.Count == 0 && view.Ballots.Count == 0 &&
            view.OwnVote == null && view.WolfResult == null &&
            view.WolfPartners.Count == 0;

        static bool MurmurComposerAbsent(LobbyMenu menu) =>
            menu.ScreenName == "Discussion" &&
            menu.GetComponentsInChildren<UnityEngine.UI.InputField>().Length == 0 &&
            VisibleButton(menu, "Envoyer") == null &&
            HasVisibleText(menu, "Murmures · Lecture seule");

        async Task<bool> ProbeMurmurKeyboard(LobbyMenu menu)
        {
            var focus = VisibleButton(menu, "Murmures");
            if (focus == null || EventSystem.current == null) return false;
            var native = Keyboard.current;
            if (native != null) InputSystem.DisableDevice(native);
            var keyboard = InputSystem.AddDevice<Keyboard>();
            async Task Tap(params Key[] keys)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Task.Delay(45);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                await Task.Delay(55);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Task.Delay(45);
            }
            try
            {
                EventSystem.current.SetSelectedGameObject(focus.gameObject);
                await Tap(Key.Tab);
                var moved = EventSystem.current.currentSelectedGameObject != focus.gameObject;
                await Tap(Key.LeftShift, Key.Tab);
                var returned = EventSystem.current.currentSelectedGameObject == focus.gameObject;
                await Tap(Key.Space);
                var activated = menu.ScreenName == "Discussion" && MurmurComposerAbsent(menu);
                await Tap(Key.Escape);
                return moved && returned && activated && menu.ScreenName != "Discussion";
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                if (native != null) InputSystem.EnableDevice(native);
            }
        }

        async Task RunHostMurmurs(MultiplayerBootstrap bootstrap, string invitationPath, Report report)
        {
            var session = bootstrap.Session; var menu = bootstrap.Menu;
            report.stage = "murmurs-wolves";
            if (session.LocalGameView?.Role != GameRole.Villager)
                throw new InvalidOperationException("Murmurs QA host is not Villager");
            clock.NowSeconds = 113; session.Pump();
            await Wait(() => session.LocalGameView?.Phase == GamePhase.Wolves, 6);
            report.murmurHostAbsent = MurmurViewIsPrivate(session.LocalGameView) &&
                !session.LocalChatPermissions.CanRead(ChatChannel.Murmurs) &&
                session.LocalMurmurs.Count == 0 &&
                bootstrap.SceneVote.Labels.Count == 0;
            if (!report.murmurHostAbsent) throw new InvalidOperationException("Host Murmurs isolation failed");
            await Capture(menu, "murmurs-host-asleep-100.png");
            menu.Preferences.SetTextScale(1.5f);
            await Capture(menu, "murmurs-host-asleep-150.png");
            menu.Preferences.SetTextScale(1f);
            await Wait(() => File.Exists(invitationPath + ".murmurs-empty"), 20);
            var wolves = qaSessions.Where(s => s.LocalGameView?.Role == GameRole.Wolf).ToArray();
            if (wolves.Length != 2) throw new InvalidOperationException("Murmurs QA wolf roster unavailable");
            var lines = new[] { (wolf: wolves[0], text: "Le feu baisse."),
                (wolf: wolves[1], text: "Restons discrets."),
                (wolf: wolves[0], text: "Attendons l'aube.") };
            foreach (var line in lines)
            {
                if (!line.wolf.TrySendChat(ChatChannel.Wolves, line.text, out var command) ||
                    command == Guid.Empty)
                    throw new InvalidOperationException("Murmurs QA wolf message rejected");
                await Wait(() => line.wolf.LastChatAck?.CommandId == command &&
                    line.wolf.LastChatAck.Status == ChatStatus.Accepted, 6);
            }
            await Wait(() => File.Exists(invitationPath + ".murmurs-received"), 20);
            report.murmurHostAbsent &= session.LocalMurmurs.Count == 0 &&
                !session.LocalChatPermissions.CanRead(ChatChannel.Murmurs);
            if (!report.murmurHostAbsent) throw new InvalidOperationException("Murmurs leaked to host");
            foreach (var wolf in wolves)
            {
                if (!wolf.TryVote(session.LocalPlayerId, out var command) || command == Guid.Empty)
                    throw new InvalidOperationException("Murmurs QA wolf vote rejected");
                await Wait(() => wolf.LocalGameView?.OwnVote == session.LocalPlayerId &&
                    wolf.LastGameResult?.Status == GameCommandStatus.Accepted, 6);
            }
            File.WriteAllText(invitationPath + ".murmurs-voted", "ready");
            await Wait(() => File.Exists(invitationPath + ".murmurs-vote-private"), 20);
            clock.NowSeconds = session.LocalGameView.Deadline; session.Pump();
            await Wait(() => session.LocalGameView?.Phase != GamePhase.Wolves, 6);
            report.murmurRevoked = session.LocalMurmurs.Count == 0 &&
                !session.LocalChatPermissions.CanRead(ChatChannel.Murmurs);
            if (!report.murmurRevoked) throw new InvalidOperationException("Host Murmurs revocation failed");
            File.WriteAllText(invitationPath + ".murmurs-ended", "ready");
            await Wait(() => File.Exists(invitationPath + ".murmurs-revoked"), 20);
            report.turnId = session.LocalGameView.TurnId; report.revision = session.LocalGameView.Revision;
            await session.LeaveAsync();
        }

        async Task RunGuestMurmurs(MultiplayerBootstrap bootstrap, string invitationPath, Report report)
        {
            var session = bootstrap.Session; var menu = bootstrap.Menu;
            report.stage = "murmurs-guest-empty";
            report.participants = session.LocalGameView.Seats.Count;
            await Wait(() => session.LocalGameView?.Phase == GamePhase.Wolves &&
                session.LocalChatPermissions.CanRead(ChatChannel.Murmurs), 15);
            report.murmurGuestRole = session.LocalGameView.Role == GameRole.LittleGirl;
            report.murmurGuestSleeping = MurmurViewIsPrivate(session.LocalGameView) &&
                bootstrap.SceneVote.Labels.Count == 0;
            if (!report.murmurGuestRole || !report.murmurGuestSleeping)
                throw new InvalidOperationException("Little Girl sleeping projection wrong");
            if (menu.ScreenName == "Vue") menu.SendMessage("Escape");
            if (!menu.TryOpenDiscussion()) throw new InvalidOperationException("Murmurs discussion unavailable");
            var tab = VisibleButton(menu, "Murmures");
            if (tab == null) throw new InvalidOperationException("Murmurs tab missing");
            tab.onClick.Invoke();
            report.murmurEmptyUi = session.LocalMurmurs.Count == 0 &&
                HasVisibleText(menu, "Aucun murmure reçu pendant ce tour.");
            report.murmurReadOnlyUi = MurmurComposerAbsent(menu) &&
                !session.LocalChatPermissions.CanWrite(ChatChannel.Murmurs) &&
                !session.TrySendChat(ChatChannel.Murmurs, "QA interdite", out _);
            if (!report.murmurEmptyUi || !report.murmurReadOnlyUi)
                throw new InvalidOperationException("Empty read-only Murmurs UI wrong");
            await Capture(menu, "murmurs-empty-100.png");
            menu.Preferences.SetTextScale(1.5f);
            await Capture(menu, "murmurs-empty-150.png");
            report.murmurKeyboard = await ProbeMurmurKeyboard(menu);
            if (!report.murmurKeyboard) throw new InvalidOperationException("Murmurs keyboard return failed");
            if (Environment.GetCommandLineArgs().Contains("--qa-presentation-audit"))
            {
                menu.Preferences.SetTextScale(1.25f);
                if (!menu.TryOpenDiscussion()) throw new InvalidOperationException("Murmurs 125% reopen unavailable");
                VisibleButton(menu, "Murmures")?.onClick.Invoke();
                report.murmurKeyboard &= await ProbeMurmurKeyboard(menu);
                if (!report.murmurKeyboard) throw new InvalidOperationException("Murmurs 125% keyboard failed");
            }
            menu.Preferences.SetTextScale(1f);
            File.WriteAllText(invitationPath + ".murmurs-empty", "ready");
            await Wait(() => session.LocalMurmurs.Count == 3, 20);
            report.stage = "murmurs-guest-received";
            var entries = session.LocalMurmurs.ToArray();
            report.murmurAliasStable = entries.Length == 3 && entries[0].Alias >= 1 &&
                entries[0].Alias <= 11 && entries[1].Alias >= 1 && entries[1].Alias <= 11 &&
                entries[0].Alias == entries[2].Alias && entries[0].Alias != entries[1].Alias &&
                entries.Select(e => e.Order).SequenceEqual(new long[] { 1, 2, 3 });
            if (!report.murmurAliasStable) throw new InvalidOperationException("Murmur alias sequence wrong");
            if (menu.ScreenName == "Vue") menu.SendMessage("Escape");
            if (!menu.TryOpenDiscussion()) throw new InvalidOperationException("Murmurs reopen unavailable");
            tab = VisibleButton(menu, "Murmures");
            if (tab == null) throw new InvalidOperationException("Murmurs tab lost");
            tab.onClick.Invoke();
            report.murmurReceivedUi = MurmurComposerAbsent(menu) &&
                menu.GetComponentsInChildren<UnityEngine.UI.Text>()
                    .Count(t => t.gameObject.activeInHierarchy && t.text.StartsWith("Murmure ",
                        StringComparison.Ordinal)) == 3;
            report.murmurHostAbsent = !menu.GetComponentsInChildren<UnityEngine.UI.Text>()
                .Any(t => t.gameObject.activeInHierarchy &&
                    t.text.StartsWith("Murmure ", StringComparison.Ordinal) &&
                    t.text.Contains("Hote QA"));
            if (!report.murmurReceivedUi || !report.murmurHostAbsent)
                throw new InvalidOperationException("Murmurs rendered audience wrong");
            await Capture(menu, "murmurs-received-100.png");
            menu.Preferences.SetTextScale(1.5f);
            await Capture(menu, "murmurs-received-150.png");
            if (Screen.width <= 960)
            {
                await Capture(menu, "murmurs-received-960x540.png");
                report.murmurSmallViewport = Screen.width <= 960 && Screen.height <= 540 &&
                    MurmurComposerAbsent(menu) && VisibleButton(menu, "Murmures") != null;
            }
            menu.Preferences.SetTextScale(1f);
            File.WriteAllText(invitationPath + ".murmurs-received", "ready");
            await Wait(() => File.Exists(invitationPath + ".murmurs-voted"), 20);
            report.murmurNoWolfVotes = MurmurViewIsPrivate(session.LocalGameView) &&
                bootstrap.SceneVote.Labels.Count == 0 && session.LocalMurmurs.Count == 3;
            if (!report.murmurNoWolfVotes)
                throw new InvalidOperationException("Little Girl received private wolf voting state");
            File.WriteAllText(invitationPath + ".murmurs-vote-private", "ready");
            await Wait(() => File.Exists(invitationPath + ".murmurs-ended") &&
                session.LocalGameView?.Phase != GamePhase.Wolves &&
                session.LocalChatPermissions.CanRead(ChatChannel.Common) &&
                !session.LocalChatPermissions.CanRead(ChatChannel.Murmurs) &&
                session.LocalMurmurs.Count == 0, 15);
            report.stage = "murmurs-revoked";
            report.murmurRevoked = session.LocalMurmurs.Count == 0 &&
                !session.LocalChatPermissions.CanRead(ChatChannel.Murmurs) &&
                VisibleButton(menu, "Murmures") == null &&
                HasVisibleText(menu, "Ce canal n'est plus disponible. Vous lisez maintenant le Commun.");
            if (!report.murmurRevoked) throw new InvalidOperationException("Guest Murmurs revocation failed");
            await Capture(menu, "murmurs-after-tour-100.png");
            menu.Preferences.SetTextScale(1.5f);
            await Capture(menu, "murmurs-after-tour-150.png");
            report.turnId = session.LocalGameView.TurnId; report.revision = session.LocalGameView.Revision;
            File.WriteAllText(invitationPath + ".murmurs-revoked", "ready");
        }

        async Task RunHostFiveRoles(MultiplayerBootstrap bootstrap, string invitationPath,
            Report report, Guid originalId)
        {
            var session = bootstrap.Session; var menu = bootstrap.Menu;
            var all = new[] { session }.Concat(qaSessions).ToArray();
            var count = report.participants;
            var composition = session.PublicSnapshot.Composition;
            report.fiveComposition = composition != null &&
                composition.Mode == CompositionMode.FiveRoles && composition.Total == count &&
                composition.Seers == 1 && composition.Witches == 1 && composition.LittleGirls == 1 &&
                all.Count(s => s.LocalGameView?.Role == GameRole.Wolf) == (count <= 8 ? 2 : 3) &&
                all.Count(s => s.LocalGameView?.Role == GameRole.Seer) == 1 &&
                all.Count(s => s.LocalGameView?.Role == GameRole.Witch) == 1 &&
                all.Count(s => s.LocalGameView?.Role == GameRole.LittleGirl) == 0 &&
                session.LocalGameView.Role == GameRole.Seer;
            if (!report.fiveComposition) throw new InvalidOperationException("Five-role roster mismatch");
            var wolves = qaSessions.Where(s => s.LocalGameView.Role == GameRole.Wolf).ToArray();
            var witch = qaSessions.Single(s => s.LocalGameView.Role == GameRole.Witch);
            var sacrifice = qaSessions.First(s => s.LocalGameView.Role == GameRole.Villager);
            var firstWolf = wolves[0].LocalPlayerId;
            var poisonWolf = wolves[1].LocalPlayerId;
            var checkedFirstDawn = false;
            for (var step = 0; step < 110 && session.LocalGameView.Phase != GamePhase.Result; step++)
            {
                var view = session.LocalGameView;
                report.stage = "five-" + view.Phase;
                if (view.Phase == GamePhase.Seer && view.NightNumber == 1)
                {
                    if (!view.CanConsult || !view.EligibleTargets.Contains(firstWolf) ||
                        !session.TryConsultRole(firstWolf, out var command) || command == Guid.Empty)
                        throw new InvalidOperationException("Five-role Seer command missing");
                    await Wait(() => session.LocalGameView?.SeerLastResult?.Role == GameRole.Wolf &&
                        session.LastGameResult?.CommandId == command &&
                        session.LastGameResult.Status == GameCommandStatus.Accepted, 5);
                    report.fiveSeer = true;
                    File.WriteAllText(invitationPath + ".five-seer", "ready");
                }
                if (view.Phase == GamePhase.Wolves && view.NightNumber == 1)
                {
                    report.fivePermissions = view.IsAsleep && !view.CanVote &&
                        view.Ballots.Count == 0 && view.WolfPartners.Count == 0 &&
                        !session.LocalChatPermissions.CanRead(ChatChannel.Murmurs);
                    if (!report.fivePermissions) throw new InvalidOperationException("Five-role Seer sleeper leaked wolf rights");
                    // ChatAccess is a distinct projected frame from GameView. Wait for
                    // its actual arrival before driving the ordinary chat command.
                    await Wait(() => wolves.All(w =>
                        w.LocalChatPermissions.CanWrite(ChatChannel.Wolves)), 5);
                    if (!wolves[0].TrySendChat(ChatChannel.Wolves, "Essai prive QA", out _))
                        throw new InvalidOperationException("Five-role wolf chat rejected");
                    await Wait(() => File.Exists(invitationPath + ".five-murmurs"), 15);
                    report.fiveMurmurs = true;
                    foreach (var wolf in wolves)
                    {
                        if (!wolf.TryVote(sacrifice.LocalPlayerId, out var command) || command == Guid.Empty)
                            throw new InvalidOperationException("Five-role wolf vote rejected");
                        await Wait(() => wolf.LocalGameView?.OwnVote == sacrifice.LocalPlayerId, 5);
                    }
                }
                if (view.Phase == GamePhase.Witch)
                {
                    var w = witch.LocalGameView?.Witch;
                    if (w?.CanAct != true) throw new InvalidOperationException("Five-role Witch cannot act");
                    var action = view.NightNumber == 1 ? GameCommandKind.HealWolfVictim :
                        view.NightNumber == 2 ? GameCommandKind.PoisonTarget : GameCommandKind.PassWitch;
                    Guid? target = action == GameCommandKind.HealWolfVictim ? sacrifice.LocalPlayerId :
                        action == GameCommandKind.PoisonTarget ? poisonWolf : (Guid?)null;
                    if (action == GameCommandKind.HealWolfVictim && w.WolfVictimId != target ||
                        !witch.TryUseWitch(action, target, out var command) || command == Guid.Empty)
                        throw new InvalidOperationException("Five-role Witch command rejected");
                    await Wait(() => witch.LocalGameView?.Witch?.CanAct == false &&
                        witch.LastGameResult?.CommandId == command &&
                        witch.LastGameResult.Status == GameCommandStatus.Accepted, 5);
                    report.fiveWitch = report.fiveWitch || view.NightNumber == 2;
                }
                if (view.Phase == GamePhase.PreDay && view.NightNumber == 1 && !checkedFirstDawn)
                {
                    report.fiveDawn = view.Seats.First(s => s.PlayerId == sacrifice.LocalPlayerId).Alive &&
                        view.WolfResult == null && view.SeerLastResult?.NightNumber == 1 &&
                        witch.LocalGameView?.Witch?.LifeAvailable == false;
                    if (!report.fiveDawn) throw new InvalidOperationException("Five-role rescued dawn mismatch");
                    checkedFirstDawn = true;
                    await Capture(menu, "five-dawn-100.png");
                    menu.Preferences.SetTextScale(1.5f);
                    await Capture(menu, "five-dawn-150.png");
                    menu.Preferences.SetTextScale(1f);
                    File.WriteAllText(invitationPath + ".five-dawn", "ready");
                }
                if (view.Phase == GamePhase.CaptainElection)
                    foreach (var actor in all.Where(s => s.LocalGameView?.CanVote == true))
                    {
                        if (!actor.TryVote(session.LocalPlayerId, out _))
                            throw new InvalidOperationException("Five-role election rejected");
                        await Wait(() => actor.LocalGameView?.OwnVote == session.LocalPlayerId, 5);
                    }
                if (view.Phase == GamePhase.VillageVote)
                {
                    var target = wolves.FirstOrDefault(w => view.Seats.Any(s =>
                        s.PlayerId == w.LocalPlayerId && s.Alive));
                    if (target != null)
                    {
                        foreach (var actor in all.Where(s => s.LocalGameView?.CanVote == true))
                        {
                            if (!actor.TryVote(target.LocalPlayerId, out _))
                                throw new InvalidOperationException("Five-role village vote rejected");
                            await Wait(() => actor.LocalGameView?.OwnVote == target.LocalPlayerId, 5);
                        }
                        report.fiveVote = true;
                    }
                }
                clock.NowSeconds = session.LocalGameView.Deadline + .01;
                session.Pump();
                await Wait(() => qaSessions.All(s => s.LocalGameView?.TurnId ==
                    session.LocalGameView.TurnId && s.LocalGameView?.Phase ==
                    session.LocalGameView.Phase), 10);
            }
            var final = session.LocalGameView;
            if (final?.Phase != GamePhase.Result || final.Outcome != GameOutcome.Village ||
                !report.fiveSeer || !report.fiveWitch || !report.fiveMurmurs ||
                !report.fiveDawn || !report.fiveVote)
                throw new InvalidOperationException("Five-role complete game missing");
            report.fiveConverged = all.All(s => s.LocalGameView?.GameId == final.GameId &&
                s.LocalGameView.Phase == GamePhase.Result && s.LocalGameView.Outcome == final.Outcome &&
                s.LocalGameView.Seats.Select(p => p.Alive).SequenceEqual(final.Seats.Select(p => p.Alive)));
            if (!report.fiveConverged) throw new InvalidOperationException("Five-role TLS verdict diverged");
            report.gameFinished = true; report.outcome = final.Outcome.ToString();
            report.publicStateSha256 = HashPublicState(final);
            report.turnId = final.TurnId; report.revision = final.Revision;
            await Capture(menu, "five-result-100.png");
            menu.Preferences.SetTextScale(1.5f);
            await Capture(menu, "five-result-150.png");
            File.WriteAllText(invitationPath + ".guest-result", "ready");
            await Wait(() => File.Exists(invitationPath + ".five-guest-result"), 15);
            if (!session.TryReturnToLobby()) throw new InvalidOperationException("Five-role return rejected");
            await Wait(() => qaSessions.All(s => s.LocalGameView == null), 10);
            report.returnedToLobby = session.LocalGameView == null;
            report.fiveReset = report.returnedToLobby && session.TryStartGame(Guid.NewGuid()) &&
                session.LocalGameView?.GameId != originalId &&
                session.LocalGameView?.SeerLastResult == null;
            await Wait(() => qaSessions.All(s => s.LocalGameView?.GameId ==
                session.LocalGameView?.GameId), 10);
            report.fiveReset &= witch.LocalGameView?.Witch?.LifeAvailable == true &&
                witch.LocalGameView?.Witch?.DeathAvailable == true &&
                witch.LocalGameView?.Witch?.WolfVictimId == null;
            report.distinctGameId = report.fiveReset;
            if (!report.fiveReset) throw new InvalidOperationException("Five-role rematch leaked state");
            await Wait(() => File.Exists(invitationPath + ".five-rematch"), 15);
            await session.LeaveAsync();
        }

        async Task RunGuestFiveRoles(MultiplayerBootstrap bootstrap, string invitationPath,
            Report report)
        {
            var session = bootstrap.Session; var menu = bootstrap.Menu;
            report.participants = session.LocalGameView.Seats.Count;
            report.fiveComposition = session.LocalGameView.Role == GameRole.LittleGirl &&
                session.PublicSnapshot?.Composition?.Mode == CompositionMode.FiveRoles;
            if (!report.fiveComposition) throw new InvalidOperationException("Five-role guest assignment mismatch");
            await Wait(() => File.Exists(invitationPath + ".five-seer") &&
                session.LocalGameView?.Phase == GamePhase.Wolves, 20);
            report.fiveSeer = session.LocalGameView.SeerLastResult == null &&
                !session.LocalGameView.CanConsult;
            await Wait(() => session.LocalMurmurs.Count > 0, 20);
            report.fivePermissions = MurmurViewIsPrivate(session.LocalGameView) &&
                session.LocalChatPermissions.CanRead(ChatChannel.Murmurs) &&
                !session.LocalChatPermissions.CanWrite(ChatChannel.Murmurs);
            report.fiveMurmurs = report.fivePermissions && session.LocalMurmurs.Count > 0;
            if (!report.fiveSeer || !report.fiveMurmurs)
                throw new InvalidOperationException("Five-role Little Girl projection mismatch");
            await Capture(menu, "five-sleeper-100.png");
            menu.Preferences.SetTextScale(1.5f);
            await Capture(menu, "five-sleeper-150.png");
            menu.Preferences.SetTextScale(1f);
            File.WriteAllText(invitationPath + ".five-murmurs", "ready");
            await Wait(() => session.LocalGameView?.Phase == GamePhase.Result, 100);
            var final = session.LocalGameView;
            report.fiveWitch = final.Seats.Any(s => !s.Alive && s.DeathReason == "Night");
            report.fiveDawn = File.Exists(invitationPath + ".five-dawn");
            report.fiveVote = final.Seats.Any(s => !s.Alive && s.DeathReason == "Village");
            report.fiveConverged = final.Outcome == GameOutcome.Village;
            report.gameFinished = true; report.outcome = final.Outcome.ToString();
            report.publicStateSha256 = HashPublicState(final);
            report.turnId = final.TurnId; report.revision = final.Revision;
            await Capture(menu, "five-guest-result-100.png");
            var resetSeen = false; var newGameSeen = false;
            Action<GameView> onView = next =>
            {
                if (next == null) resetSeen = true;
                else if (resetSeen && next.GameId != final.GameId &&
                    next.SeerLastResult == null && next.Witch == null)
                    newGameSeen = true;
            };
            session.GameViewChanged += onView;
            File.WriteAllText(invitationPath + ".five-guest-result", "ready");
            try
            {
                await Wait(() => newGameSeen && session.LocalGameView?.GameId != final.GameId &&
                    session.LocalMurmurs.Count == 0, 20);
                report.fiveReset = resetSeen && newGameSeen;
                File.WriteAllText(invitationPath + ".five-rematch", "ready");
                await Wait(() => session.State == LobbyState.Failed, 20);
            }
            finally { session.GameViewChanged -= onView; }
            report.hostClosedObserved = session.Error == LobbyError.HostClosed;
            if (!report.fiveWitch || !report.fiveVote || !report.fiveConverged ||
                !report.fiveReset) throw new InvalidOperationException("Five-role guest finale mismatch");
        }

        async Task CaptureFiveComposition(LobbyMenu menu, string scale)
        {
            await Capture(menu, "five-composition-" + scale + ".png");
            var names = new[] { "Villageois", "Loups-Garous", "Voyante", "Sorcière", "Petite Fille" };
            var slugs = new[] { "villageois", "loups", "voyante", "sorciere", "petite-fille" };
            for (var i = 0; i < names.Length; i++)
                await Capture(menu, "five-composition-bas-" + slugs[i] + "-" + scale + ".png");
        }

        async Task FrameFiveComposition(LobbyMenu menu, string name)
        {
            captureSubstage = "screen-redaction";
            if (menu.ScreenName != "Salon" || !HasVisibleText(menu, "Composition") ||
                !HasVisibleText(menu, "[invitation masquée]"))
                throw new InvalidOperationException("Five-role composition or invitation redaction absent");
            // Refresh and TextScale rebuild the content and may restore the old scroll
            // position in LateUpdate. Position each rendered frame after that pass.
            await Task.Delay(60);
            Canvas.ForceUpdateCanvases();
            var heading = menu.GetComponentsInChildren<UnityEngine.UI.Text>()
                .FirstOrDefault(t => t.text == "Composition");
            var scroll = heading?.GetComponentInParent<UnityEngine.UI.ScrollRect>();
            captureSubstage = "scroll";
            if (scroll?.content == null || scroll.viewport == null)
                throw new InvalidOperationException("Composition scroll unavailable");
            var suffix = name.Substring("five-composition-".Length);
            string role = null;
            if (suffix.StartsWith("bas-", StringComparison.Ordinal))
            {
                var slug = suffix.Substring(4).Split('-');
                role = slug[0] == "villageois" ? "Villageois" :
                    slug[0] == "loups" ? "Loups-Garous" :
                    slug[0] == "voyante" ? "Voyante" :
                    slug[0] == "sorciere" ? "Sorcière" : "Petite Fille";
            }
            var target = role == null ? heading.GetComponent<RectTransform>() :
                menu.GetComponentsInChildren<RectTransform>()
                    .FirstOrDefault(r => r.gameObject.name == "Nombre de " + role);
            captureSubstage = "counter";
            if (target == null || !target.IsChildOf(scroll.content))
                throw new InvalidOperationException("Composition counter unavailable");
            for (var attempt = 0; attempt < 3; attempt++)
            {
                Canvas.ForceUpdateCanvases();
                var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, target);
                var viewport = scroll.viewport.rect;
                var range = scroll.content.rect.height - viewport.height;
                if (range > 0)
                {
                    var desired = viewport.center.y - bounds.center.y;
                    scroll.StopMovement();
                    scroll.verticalNormalizedPosition = Mathf.Clamp01(
                        scroll.verticalNormalizedPosition - desired / range);
                }
                await Task.Delay(40);
            }
            Canvas.ForceUpdateCanvases();
            captureSubstage = "visibility";
            bool Visible(RectTransform rect, float horizontalMargin = 1)
            {
                var b = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, rect);
                var v = scroll.viewport.rect;
                return b.min.x >= v.xMin - horizontalMargin &&
                    b.max.x <= v.xMax + horizontalMargin &&
                    b.min.y >= v.yMin + 2 && b.max.y <= v.yMax - 2;
            }
            // Only the row background may extend beneath the scrollbar. Text
            // and actionable steppers must still fit inside the viewport.
            if (!Visible(target, role == null ? 1 : 14))
                throw new InvalidOperationException("Composition target outside viewport");
            if (role != null)
            {
                captureSubstage = "stepper";
                var buttons = target.GetComponentsInChildren<UnityEngine.UI.Button>();
                if (buttons.Length != 2 || buttons.Any(b => !Visible(b.GetComponent<RectTransform>())))
                    throw new InvalidOperationException("Composition stepper outside viewport");
                captureSubstage = "text";
                if (target.GetComponentsInChildren<UnityEngine.UI.Text>()
                    .Any(t => !Visible(t.GetComponent<RectTransform>())))
                    throw new InvalidOperationException("Composition text outside viewport");
            }
        }

        async Task Capture(LobbyMenu menu, string name, bool privateCard = false)
        {
            await CaptureFrame(menu, name, privateCard);
            // Opt-in review only. Keep the normal two-Player scenario unchanged,
            // and inspect the actual intermediate text scale, not an image resize.
            if (!Environment.GetCommandLineArgs().Contains("--qa-presentation-audit") ||
                !(name == "salon-100.png" || name == "carte-masquee-100.png" ||
                  name == "invite-carte-masquee-100.png" || name == "seer-result-100.png" ||
                  name == "witch-choice-100.png" || name == "murmurs-received-100.png" ||
                  name == "five-dawn-100.png" || name == "five-sleeper-100.png" ||
                  name == "voice-night-100.png" ||
                  name.StartsWith("five-composition-", StringComparison.Ordinal) &&
                    name.EndsWith("-100.png", StringComparison.Ordinal))) return;
            var scale = menu.Preferences.TextScale;
            var contrast = menu.Preferences.HighContrast;
            var reduced = menu.Preferences.ReduceMotion;
            try
            {
                menu.Preferences.SetTextScale(1.25f);
                await Task.Delay(100);
                await CaptureFrame(menu, name.Replace("-100.png", "-125.png"), privateCard);
                menu.Preferences.SetHighContrast(true);
                menu.Preferences.SetReduceMotion(true);
                await Task.Delay(100);
                await CaptureFrame(menu, name.Replace("-100.png", "-125-contrast.png"), privateCard);
            }
            finally
            {
                menu.Preferences.SetTextScale(scale);
                menu.Preferences.SetHighContrast(contrast);
                menu.Preferences.SetReduceMotion(reduced);
            }
            await Task.Delay(100);
        }

        async Task CaptureFrame(LobbyMenu menu, string name, bool privateCard = false)
        {
            Directory.CreateDirectory(captureDirectory);
            menu.SetEvidenceRedaction(true);
            if (name.StartsWith("vote") && menu.ScreenName != "Vue")
                throw new InvalidOperationException("Scene vote is not visible");
            privateCard |= menu.ScreenName == "Carte";
            var concealed = new List<(UnityEngine.UI.Text label, string original)>();
            try
            {
                if (privateCard)
                {
                    if (menu.ScreenName != "Carte")
                        throw new InvalidOperationException("Private QA capture needs the role card");
                    // Replace only private fields in memory before the frame is
                    // written. The actual card layout remains inspectable even
                    // if the panel moves or changes width in this UI revision.
                    foreach (var label in menu.GetComponentsInChildren<UnityEngine.UI.Text>(true))
                    {
                        if (!label.text.StartsWith("Votre rôle", StringComparison.Ordinal) &&
                            !label.text.StartsWith("Votre camp", StringComparison.Ordinal) &&
                            !label.text.StartsWith("Autres loups", StringComparison.Ordinal)) continue;
                        concealed.Add((label, label.text));
                        label.text = label.text.StartsWith("Autres loups", StringComparison.Ordinal) ?
                            "Autres loups · [masqués pour capture QA]" :
                            label.text.StartsWith("Votre camp", StringComparison.Ordinal) ?
                            "Votre camp · [masqué pour capture QA]" :
                            "Votre rôle · [masqué pour capture QA]";
                    }
                }
                if (name.StartsWith("seer-result", StringComparison.Ordinal))
                {
                    if (menu.ScreenName != "Partie")
                        throw new InvalidOperationException("Seer result panel is not visible");
                    if (!menu.GetComponentsInChildren<UnityEngine.UI.Text>()
                        .Any(t => t.gameObject.activeInHierarchy &&
                            t.text == "Rôle de [cible] : [masqué]"))
                        throw new InvalidOperationException("Private Seer result was not masked in presentation");
                }
                if (name.StartsWith("five-composition-", StringComparison.Ordinal))
                    await FrameFiveComposition(menu, name);
                var path = Path.Combine(captureDirectory, name);
                var fade = menu.GetComponentInChildren<UnityEngine.CanvasGroup>(true);
                if (fade == null) throw new InvalidOperationException("QA menu canvas missing");
                if (menu.ScreenName == "Vue")
                    await Wait(() => !fade.gameObject.activeSelf || fade.alpha <= .01f, 3);
                else
                    await Wait(() => fade.gameObject.activeSelf && fade.alpha >= .99f, 3);
                // Screenshot is queued for the following rendered frame.
                await Task.Delay(40);
                ScreenCapture.CaptureScreenshot(path);
                await Wait(() => File.Exists(path) && new FileInfo(path).Length > 0, 5);
                captureCount++;
            }
            finally
            { foreach (var item in concealed) if (item.label != null) item.label.text = item.original; }
        }
    }
}
