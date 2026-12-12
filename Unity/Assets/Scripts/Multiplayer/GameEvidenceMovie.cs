using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using Werewolf.Game;

namespace Werewolf.Multiplayer
{
    // A rendered, opt-in QA replay. Only the host's ordinary projected view is filmed.
    public sealed partial class GameEvidence
    {
        [Serializable] sealed class MovieResult
        {
            public string state = "Failed", error = "", outcome = "", stage = "startup";
            public string clock = "injected-monotonic-offset; accelerated QA presentation";
            public int participants, frameCount, qaTlsSessions;
            public float durationSeconds;
            public bool seerConsulted, firstNightHealed, captainElected, wolfVotedOut,
                secondNightPoisoned, hostPrivateView, peersConverged, wolfChatExchanged;
            public string role;
        }

        StreamWriter movieFrames;
        string movieDirectory;
        string movieCaptureError;
        double movieStarted, movieNextFrame;
        bool movieRecording;
        int movieFrameCount;

        async Task RunMatchMovie(string directory)
        {
            var result = new MovieResult();
            LobbySession host = null;
            try
            {
                var requestedRole = Arg(Environment.GetCommandLineArgs(), "--qa-movie-role");
                if (string.IsNullOrEmpty(requestedRole)) requestedRole = "seer";
                if (requestedRole != "seer" && requestedRole != "wolf" && requestedRole != "witch")
                    throw new ArgumentException("--qa-movie-role must be seer, wolf, or witch");
                result.role = requestedRole;
                if (string.IsNullOrWhiteSpace(directory) || !Path.IsPathRooted(directory))
                    throw new InvalidOperationException("An absolute --qa-movie-dir is required");
                movieDirectory = directory;
                Directory.CreateDirectory(Path.Combine(directory, "frames"));
                Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
                await Wait(() => Screen.width == 1280 && Screen.height == 720 &&
                    !Screen.fullScreen, 8);
                var bootstrap = FindFirstObjectByType<MultiplayerBootstrap>();
                host = bootstrap?.Session;
                var menu = bootstrap?.Menu;
                if (host == null || menu == null)
                    throw new InvalidOperationException("Graphical host menu/session unavailable");
                menu.Preferences.SetTextScale(1f);
                clock = new Clock();
                host.GameClockFactory = () => clock;
                host.GameRandomFactory = () => requestedRole == "seer" ?
                    (IGameRandom)new FiveRolesRandom(6) : new HudRandom(requestedRole == "wolf" ? 2 : 4);
                // Redact only the lobby invitation. The host's own role and Seer result
                // remain visible in this controlled fictional match.
                menu.SetEvidenceRedaction(true);
                movieFrames = new StreamWriter(Path.Combine(directory, "frames.csv"), false);
                movieFrames.WriteLine("frame,time,phase");
                movieStarted = Time.realtimeSinceStartup;
                movieNextFrame = movieStarted;
                movieRecording = true;
                StartCoroutine(RecordMatchFrames(() => host.LocalGameView?.Phase.ToString() ??
                    (host.State == LobbyState.Joined ? "Lobby" : "Home")));

                result.stage = "create-lobby";
                await MovieHold(3);
                if (!menu.TryOpenCreate()) throw new InvalidOperationException("Create screen unavailable");
                menu.SetNickname("Hôte démo"); menu.SetAddress("127.0.0.1");
                var reservation = new TcpListener(IPAddress.Loopback, 0);
                reservation.Start();
                var port = ((IPEndPoint)reservation.LocalEndpoint).Port;
                reservation.Stop();
                menu.SetPort(port.ToString());
                await MovieHold(2);
                if (!menu.BeginHost()) throw new InvalidOperationException("Host creation rejected");
                await Wait(() => menu.ScreenName == "Salon" && host.State == LobbyState.Joined, 15);
                result.stage = "admit-local-peers";
                for (var i = 1; i < 6; i++)
                {
                    var peer = new LobbySession(); qaSessions.Add(peer);
                    var joining = peer.JoinAsync(host.HostInvitation, "Joueur démo " + i,
                        CancellationToken.None);
                    await Wait(() => joining.IsCompleted, 10);
                    if (peer.State != LobbyState.Joined)
                        throw new InvalidOperationException("Local TLS peer admission failed");
                    await MovieHold(.3);
                }
                result.qaTlsSessions = qaSessions.Count;
                await Wait(() => host.PublicSnapshot?.Players.Count == 6, 10);
                result.participants = 6;
                if (!host.TrySetComposition(GameComposition.Preset(6, CompositionMode.FiveRoles)))
                    throw new InvalidOperationException("Five-role composition rejected");
                await Wait(() => host.PublicSnapshot?.Composition?.Mode == CompositionMode.FiveRoles, 5);
                await MovieHold(4);

                result.stage = "start-game";
                // No rendered lobby frame occurs between this change and Start.
                // Build the host's own role card without QA redaction.
                menu.SetEvidenceRedaction(false);
                if (!host.TryStartGame(Guid.NewGuid()))
                    throw new InvalidOperationException("Game start rejected");
                await Wait(() => qaSessions.All(p => p.LocalGameView != null), 8);
                var all = new[] { host }.Concat(qaSessions).ToArray();
                var wolves = all.Where(p => p.LocalGameView.Role == GameRole.Wolf).ToArray();
                var witch = all.SingleOrDefault(p => p.LocalGameView.Role == GameRole.Witch);
                var seer = all.SingleOrDefault(p => p.LocalGameView.Role == GameRole.Seer);
                var sacrifice = all.SingleOrDefault(p => p.LocalGameView.Role == GameRole.Villager);
                var expectedRole = requestedRole == "wolf" ? GameRole.Wolf :
                    requestedRole == "witch" ? GameRole.Witch : GameRole.Seer;
                if (host.LocalGameView.Role != expectedRole || wolves.Length != 2 ||
                    witch == null || seer == null || sacrifice == null ||
                    all.Count(p => p.LocalGameView.Role == GameRole.LittleGirl) != 1)
                    throw new InvalidOperationException("Deterministic five-role roster mismatch");
                // The graphical wolf must remain alive for the second night and result.
                var firstWolf = requestedRole == "wolf" ?
                    wolves.Single(p => p != host).LocalPlayerId : wolves[0].LocalPlayerId;
                var finalWolf = wolves.Single(p => p.LocalPlayerId != firstWolf).LocalPlayerId;
                // The standing avatar's view pivot already supplies the eye height.
                // Correct this QA camera after SeatRing has assigned the local seat.
                var seated = FindFirstObjectByType<Werewolf.Phase01.SeatedView>();
                if (seated == null || Camera.main == null)
                    throw new InvalidOperationException("Graphical seat camera unavailable");
                seated.transform.localPosition = new Vector3(0, 1.63f, .10f);
                Camera.main.transform.localPosition = Vector3.zero;
                // The normal role card opens on start. Keep it readable before closing.
                await MovieHold(5);
                if (menu.ScreenName == "Carte") menu.SendMessage("Escape");

                for (var step = 0; step < 50 && host.LocalGameView.Phase != GamePhase.Result; step++)
                {
                    if (!string.IsNullOrEmpty(movieCaptureError))
                        throw new IOException(movieCaptureError);
                    if (Time.realtimeSinceStartup - movieStarted > 230)
                        throw new TimeoutException("Movie exceeded 230 seconds");
                    var view = host.LocalGameView;
                    result.stage = view.Phase.ToString() + "-night-" + view.NightNumber;
                    await MovieHold(2);
                    if (view.Phase == GamePhase.Seer && view.NightNumber == 1)
                    {
                        if (seer == host)
                        {
                            if (!await SceneCanFocus(bootstrap, firstWolf, new Report()))
                                throw new InvalidOperationException("Seer target not visible in scene");
                            await MovieHold(1);
                        }
                        if (!seer.TryConsultRole(firstWolf, out var command) || command == Guid.Empty)
                            throw new InvalidOperationException("Seer consultation rejected");
                        await Wait(() => seer.LocalGameView?.SeerLastResult?.Role == GameRole.Wolf &&
                            seer.LastGameResult?.CommandId == command &&
                            seer.LastGameResult.Status == GameCommandStatus.Accepted, 6);
                        result.seerConsulted = true;
                        // Only the real Seer's projected client receives this result.
                        if (seer == host && menu.ScreenName != "Vue")
                            throw new InvalidOperationException("A modal interrupted the Seer result");
                        await MovieHold(4);
                    }
                    else if (view.Phase == GamePhase.Wolves && view.NightNumber == 1)
                    {
                        result.hostPrivateView = requestedRole == "wolf" ?
                            !view.IsAsleep && view.CanVote && view.WolfPartners.Count == 1 &&
                            host.LocalChatPermissions.CanWrite(ChatChannel.Wolves) :
                            view.IsAsleep && !view.CanVote && view.Ballots.Count == 0 &&
                            view.WolfPartners.Count == 0 &&
                            !host.LocalChatPermissions.CanRead(ChatChannel.Wolves);
                        if (!result.hostPrivateView)
                            throw new InvalidOperationException("Host wolf visibility rights mismatch");
                        if (requestedRole == "wolf")
                        {
                            if (!host.TrySendChat(ChatChannel.Wolves, "Je vise le Villageois.", out _) ||
                                !wolves.Single(p => p != host).TrySendChat(ChatChannel.Wolves,
                                    "Je te suis.", out _))
                                throw new InvalidOperationException("Private wolf exchange rejected");
                            result.wolfChatExchanged = true;
                            await MovieHold(2);
                        }
                        foreach (var wolf in wolves)
                        {
                            if (wolf == host)
                            {
                                if (!await SceneCanFocus(bootstrap, sacrifice.LocalPlayerId, new Report()))
                                    throw new InvalidOperationException("Host wolf target not visible in scene");
                                await MovieHold(1);
                                if (!bootstrap.SceneVote.ActivateFocusedTarget())
                                    throw new InvalidOperationException("Host wolf scene ballot rejected");
                            }
                            else if (!wolf.TryVote(sacrifice.LocalPlayerId, out _))
                                throw new InvalidOperationException("Wolf ballot rejected");
                            await Wait(() => wolf.LocalGameView?.OwnVote == sacrifice.LocalPlayerId, 5);
                        }
                    }
                    else if (view.Phase == GamePhase.Witch)
                    {
                        var firstNight = view.NightNumber == 1;
                        var action = firstNight ? GameCommandKind.HealWolfVictim :
                            GameCommandKind.PoisonTarget;
                        var target = firstNight ? sacrifice.LocalPlayerId : finalWolf;
                        if (firstNight && witch.LocalGameView?.Witch?.WolfVictimId != target)
                            throw new InvalidOperationException("Witch received wrong wolf victim");
                        if (witch == host)
                        {
                            result.hostPrivateView = view.Witch?.CanAct == true &&
                                !view.IsAsleep && !host.LocalChatPermissions.CanRead(ChatChannel.Wolves);
                            if (!result.hostPrivateView)
                                throw new InvalidOperationException("Host witch visibility rights mismatch");
                            menu.ChoosePotion(action);
                            await MovieHold(1);
                            if (!await SceneCanFocus(bootstrap, target, new Report()))
                                throw new InvalidOperationException("Witch target not visible in scene");
                            await MovieHold(1);
                            if (!bootstrap.SceneVote.ActivateFocusedTarget())
                                throw new InvalidOperationException("Witch direct scene click rejected");
                            await Wait(() => witch.LocalGameView?.Witch?.CanAct == false &&
                                witch.LastGameResult?.Status == GameCommandStatus.Accepted, 6);
                        }
                        else
                        {
                            if (!witch.TryUseWitch(action, target, out var command) || command == Guid.Empty)
                                throw new InvalidOperationException("Witch action rejected");
                            await Wait(() => witch.LocalGameView?.Witch?.CanAct == false &&
                                witch.LastGameResult?.CommandId == command &&
                                witch.LastGameResult.Status == GameCommandStatus.Accepted, 6);
                        }
                        if (firstNight) result.firstNightHealed = true;
                        else result.secondNightPoisoned = true;
                    }
                    else if (view.Phase == GamePhase.CaptainElection)
                    {
                        foreach (var actor in all.Where(p => p.LocalGameView?.CanVote == true))
                        {
                            if (!actor.TryVote(host.LocalPlayerId, out _))
                                throw new InvalidOperationException("Captain ballot rejected");
                            await Wait(() => actor.LocalGameView?.OwnVote == host.LocalPlayerId, 5);
                        }
                        result.captainElected = true;
                    }
                    else if (view.Phase == GamePhase.VillageVote)
                    {
                        var target = wolves.FirstOrDefault(p => p.LocalPlayerId == firstWolf &&
                            view.Seats.Any(s => s.PlayerId == p.LocalPlayerId && s.Alive));
                        if (target != null)
                        {
                            if (!await SceneCanFocus(bootstrap, target.LocalPlayerId, new Report()))
                                throw new InvalidOperationException("Day-one wolf target not visible in scene");
                            await MovieHold(1);
                            foreach (var actor in all.Where(p => p.LocalGameView?.CanVote == true))
                            {
                                if (!actor.TryVote(target.LocalPlayerId, out _))
                                    throw new InvalidOperationException("Village ballot rejected");
                                await Wait(() => actor.LocalGameView?.OwnVote == target.LocalPlayerId, 5);
                            }
                            result.wolfVotedOut = true;
                        }
                    }
                    await MovieHold(3);
                    var previousTurn = host.LocalGameView.TurnId;
                    var previousPhase = host.LocalGameView.Phase;
                    clock.NowSeconds = host.LocalGameView.Deadline + .01;
                    host.Pump();
                    await Wait(() => host.LocalGameView?.Phase == GamePhase.Result ||
                        host.LocalGameView?.Phase != previousPhase ||
                        host.LocalGameView?.TurnId != previousTurn, 8);
                    await Wait(() => qaSessions.All(p => p.LocalGameView?.TurnId ==
                        host.LocalGameView.TurnId && p.LocalGameView.Phase ==
                        host.LocalGameView.Phase), 8);
                }
                var final = host.LocalGameView;
                if (final?.Phase != GamePhase.Result || final.Outcome != GameOutcome.Village ||
                    !result.seerConsulted || !result.firstNightHealed ||
                    !result.captainElected || !result.wolfVotedOut ||
                    !result.secondNightPoisoned || !result.hostPrivateView ||
                    (requestedRole == "wolf" && !result.wolfChatExchanged))
                    throw new InvalidOperationException("Complete five-role match did not reach Village victory");
                result.peersConverged = all.All(p => p.LocalGameView?.GameId == final.GameId &&
                    p.LocalGameView.Phase == GamePhase.Result &&
                    p.LocalGameView.Outcome == final.Outcome);
                if (!result.peersConverged)
                    throw new InvalidOperationException("TLS peers did not converge on result");
                result.outcome = final.Outcome.ToString();
                result.stage = "result";
                await MovieHold(9);
                result.state = "Passed";
                Debug.Log("MATCH_MOVIE_COMPLETE");
            }
            catch (Exception ex)
            {
                result.error = ex.GetType().Name + ":" + result.stage + ":" + ex.Message;
                Debug.LogError("MATCH_MOVIE_FAILED " + result.error);
            }
            finally
            {
                movieRecording = false;
                movieFrames?.Flush();
                movieFrames?.Dispose();
                result.frameCount = movieFrameCount;
                result.durationSeconds = (float)Math.Max(0, Time.realtimeSinceStartup - movieStarted);
                foreach (var peer in qaSessions) peer.Dispose();
                if (!string.IsNullOrEmpty(movieDirectory))
                    File.WriteAllText(Path.Combine(movieDirectory, "result.json"),
                        JsonUtility.ToJson(result, true));
                Application.Quit(result.state == "Passed" ? 0 : 1);
            }
        }

        async Task MovieHold(double seconds)
        {
            var until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until)
            {
                if (!string.IsNullOrEmpty(movieCaptureError))
                    throw new IOException(movieCaptureError);
                await Task.Delay(50);
            }
        }

        IEnumerator RecordMatchFrames(Func<string> phase)
        {
            while (movieRecording)
            {
                yield return new WaitForEndOfFrame();
                if (!movieRecording) yield break;
                var now = Time.realtimeSinceStartup;
                if (now < movieNextFrame) continue;
                if (movieFrameCount >= 5000)
                {
                    movieCaptureError = "Frame limit exceeded";
                    yield break;
                }
                try
                {
                    var texture = ScreenCapture.CaptureScreenshotAsTexture();
                    try
                    {
                        var frame = movieFrameCount++;
                        var file = "frame-" + frame.ToString("D6", CultureInfo.InvariantCulture) + ".jpg";
                        File.WriteAllBytes(Path.Combine(movieDirectory, "frames", file),
                            texture.EncodeToJPG(85));
                        movieFrames.WriteLine(frame.ToString(CultureInfo.InvariantCulture) + "," +
                            (now - movieStarted).ToString("F3", CultureInfo.InvariantCulture) + "," + phase());
                        movieFrames.Flush();
                    }
                    finally { Destroy(texture); }
                }
                catch (Exception ex)
                {
                    movieCaptureError = ex.GetType().Name + " while recording frame";
                    yield break;
                }
                movieNextFrame = now + 1.0 / 15.0;
            }
        }
    }
}
