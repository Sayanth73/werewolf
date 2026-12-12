using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Werewolf.Game;

namespace Werewolf.Multiplayer
{
    public sealed partial class GameEvidence
    {
        sealed class HudRandom : IGameRandom
        {
            readonly int roleIndex;
            public HudRandom(int index) { roleIndex=index; }
            public int NextExclusive(int max) => max==roleIndex+1?0:max-1;
        }
        async Task HudShot(LobbyMenu menu, string name)
        {
            if(menu.ScreenName!="Vue")throw new Exception("Unexpected modal in HUD: "+menu.ScreenName);
            await Task.Delay(250);
            var path=Path.Combine(captureDirectory,name);
            ScreenCapture.CaptureScreenshot(path);
            await Wait(()=>File.Exists(path)&&new FileInfo(path).Length>0,8);
        }
        async Task RunHudCapture(string role, string directory)
        {
            var ok=false; var stage="setup";var sawVillage=false;
            try
            {
                captureDirectory=directory;Directory.CreateDirectory(directory);
                Screen.SetResolution(1280,720,FullScreenMode.Windowed);
                var boot=FindFirstObjectByType<MultiplayerBootstrap>();var menu=boot.Menu;var host=boot.Session;
                menu.Preferences.SetTextScale(1f);
                clock=new Clock();host.GameClockFactory=()=>clock;
                host.GameRandomFactory=()=>new HudRandom(role=="wolf"?2:role=="witch"?4:3);
                menu.TryOpenCreate();menu.SetNickname("Alice");menu.SetAddress("127.0.0.1");
                var reservation=new TcpListener(IPAddress.Loopback,0);reservation.Start();
                menu.SetPort(((IPEndPoint)reservation.LocalEndpoint).Port.ToString());reservation.Stop();
                if(!menu.BeginHost())throw new Exception("host rejected");
                await Wait(()=>host.State==LobbyState.Joined,10);
                var names=new[]{"Jules","Marc","Lina","Éloïse","Noé"};
                foreach(var name in names)
                {
                    var peer=new LobbySession();qaSessions.Add(peer);
                    var task=peer.JoinAsync(host.HostInvitation,name,CancellationToken.None);
                    await Wait(()=>task.IsCompleted,10);
                }
                await Wait(()=>host.PublicSnapshot.Players.Count==6,10);
                host.TrySetComposition(GameComposition.Preset(6,CompositionMode.FiveRoles));
                host.TryStartGame(Guid.NewGuid());
                await Wait(()=>qaSessions.All(p=>p.LocalGameView!=null),8);
                var expected=role=="wolf"?GameRole.Wolf:role=="witch"?GameRole.Witch:GameRole.Seer;
                if(host.LocalGameView.Role!=expected)throw new Exception("unexpected role");
                await HudShot(menu,"attribution-100.png");
                await Task.Delay(4200); // Let the brief assignment announcement finish.
                var all=new[]{host}.Concat(qaSessions).ToArray();
                var victim=all.First(p=>p.LocalGameView.Role==GameRole.Villager);
                for(var i=0;i<30;i++)
                {
                    var v=host.LocalGameView;stage=v.Phase.ToString();
                    if(v.Phase==GamePhase.Seer && expected==GameRole.Seer && v.CanConsult)
                    {
                        var target=qaSessions.First(p=>p.LocalGameView.Role==GameRole.Wolf);
                        await SceneCanFocus(boot,target.LocalPlayerId,new Report());
                        if(!boot.SceneVote.ActivateFocusedTarget())throw new Exception("seer scene click failed");
                        await Wait(()=>host.LocalGameView.SeerLastResult!=null,5);
                        await HudShot(menu,"seer-result-100.png");
                    }
                    if(v.Phase==GamePhase.Wolves)
                    {
                        await Task.Delay(3000);
                        foreach(var actor in all.Where(p=>p.LocalGameView.Role==GameRole.Wolf))
                            actor.TryVote(victim.LocalPlayerId,out _);
                        await Task.Delay(350);
                        if(expected==GameRole.Wolf)
                        {
                            var ally=host.LocalGameView.WolfPartners.First();
                            await SceneCanFocus(boot,ally.PlayerId,new Report());
                            var chat=boot.GetComponent<CompactGameChat>();
                            chat.OpenInput("/loup on choisit Marc");await Task.Delay(200);chat.HandleInput();
                            await Task.Delay(500);chat.CloseInput();
                            await HudShot(menu,"wolves-100.png");
                            menu.Preferences.SetTextScale(1.5f);await HudShot(menu,"wolves-150.png");menu.Preferences.SetTextScale(1);
                        }
                    }
                    if(v.Phase==GamePhase.Witch && expected==GameRole.Witch)
                    {
                        await HudShot(menu,"witch-choice-100.png");
                        menu.Preferences.SetTextScale(1.5f);await HudShot(menu,"witch-choice-150.png");menu.Preferences.SetTextScale(1);
                        menu.ChoosePotion(GameCommandKind.HealWolfVictim);
                        await Task.Delay(250);
                        await SceneCanFocus(boot,victim.LocalPlayerId,new Report());
                        await HudShot(menu,"witch-target-100.png");
                        if(!boot.SceneVote.ActivateFocusedTarget())throw new Exception("witch distinct scene click failed");
                        await Wait(()=>host.LocalGameView.Witch.CanAct==false,5);
                        await HudShot(menu,"witch-used-100.png");
                    }
                    if(v.Phase==GamePhase.CaptainElection)
                    {
                        var mayor=v.Seats.First(s=>s.Alive && s.Connected && s.PlayerId!=v.SelfId).PlayerId;
                        foreach(var actor in all.Where(p=>p.LocalGameView.CanVote))
                            if(!actor.TryVote(mayor,out _))throw new Exception("captain vote rejected");
                    }
                    if(v.Phase==GamePhase.VillageVote)
                    {
                        await Task.Delay(5500); // Public dawn lighting must reach its day target.
                        if(Environment.GetCommandLineArgs().Contains("--qa-wolf-appearance"))
                        {
                            if(FindObjectsByType<Werewolf.Phase01.WolfMotionRetarget>(FindObjectsSortMode.None).Any())
                                throw new Exception("Wolf appearance remained active after dawn");
                            await HudShot(menu,"day-restored.png");sawVillage=true;break;
                        }
                        var target=host.LocalGameView.CaptainId??v.Seats.First(s=>s.Alive && s.Connected && s.PlayerId!=v.SelfId).PlayerId;
                        foreach(var actor in all.Where(p=>p.LocalGameView.CanVote))
                            if(!actor.TryVote(target,out _))throw new Exception("village vote rejected");
                        await Task.Delay(300);
                        host.TryVote(null,out _);await Task.Delay(250);host.TryVote(target,out _);
                        await SceneCanFocus(boot,target,new Report());
                        await HudShot(menu,"village-votes-100.png");
                        menu.Preferences.SetTextScale(1.5f);await HudShot(menu,"village-votes-150.png");
                        Screen.SetResolution(960,540,FullScreenMode.Windowed);await Task.Delay(700);
                        await HudShot(menu,"village-votes-150-small.png");
                        sawVillage=true;
                        break;
                    }
                    var oldPhase=host.LocalGameView.Phase;var oldTurn=host.LocalGameView.TurnId;
                    clock.NowSeconds=host.LocalGameView.Deadline+.01;host.Pump();
                    await Wait(()=>host.LocalGameView.Phase!=oldPhase||host.LocalGameView.TurnId!=oldTurn,8);
                    await Wait(()=>qaSessions.All(p=>p.LocalGameView.Phase==host.LocalGameView.Phase),5);
                    await Task.Delay(250);
                }
                if(!sawVillage)throw new Exception("Village vote was not reached");
                ok=true;
                File.WriteAllText(Path.Combine(directory,"result.txt"),"Passed: actual Player HUD; "+role+"; six TLS sessions; projected role, votes, powers.\n");
            }
            catch(Exception e)
            { Debug.LogError("HUD_CAPTURE_FAILED "+stage+" "+e);File.WriteAllText(Path.Combine(directory,"result.txt"),"Failed: "+stage+" "+e); }
            finally { foreach(var peer in qaSessions)peer.Dispose();Application.Quit(ok?0:1); }
        }
    }
}
