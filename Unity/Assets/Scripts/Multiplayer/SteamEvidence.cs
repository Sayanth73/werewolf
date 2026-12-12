using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace Werewolf.Multiplayer
{
    // Explicit QA only, never active for an ordinary player or friend invitation.
    public sealed class SteamEvidence : MonoBehaviour
    {
        [Serializable] sealed class Report
        { public bool initialized, hosted; public string state, error; public int appId = 480; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (Environment.GetCommandLineArgs().Contains("--qa-steam-smoke"))
                new GameObject("Steam smoke evidence").AddComponent<SteamEvidence>();
        }
        async void Start()
        {
            var args = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(args, "--qa-report");
            if (index < 0 || index + 1 >= args.Length) { Application.Quit(2); return; }
            var path = Path.GetFullPath(args[index + 1]);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = new Report();
            LobbyMenu menu = null;
            try
            {
                var until = DateTime.UtcNow.AddSeconds(30);
                while ((menu = FindFirstObjectByType<LobbyMenu>()) == null && DateTime.UtcNow < until) await Task.Delay(100);
                if (menu == null) throw new InvalidOperationException("Menu absent");
                menu.SetNickname("Essai Steam"); menu.SetSteamMode(true); menu.TryOpenCreate(); menu.BeginHost();
                while ((menu.Session.State == LobbyState.Opening || menu.Session.State == LobbyState.Idle) && DateTime.UtcNow < until) await Task.Delay(100);
                report.initialized = SteamOnline.Instance.Available;
                report.hosted = menu.Session.State == LobbyState.Joined && menu.Session.UsesSteam;
                report.state = menu.Session.State.ToString();
                report.error = menu.Session.OnlineError ?? SteamOnline.Instance.Status;
                await Task.Delay(1000);
                ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(path), "steam-menu.png"));
                await Task.Delay(1500);
            }
            catch (Exception error) { report.error = error.Message; }
            finally
            {
                if (menu?.Session != null) await menu.Session.LeaveAsync();
                File.WriteAllText(path, JsonUtility.ToJson(report, true));
                Application.Quit(report.hosted ? 0 : 2);
            }
        }
    }
}
