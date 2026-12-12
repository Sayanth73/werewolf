using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Werewolf.Multiplayer;

namespace Werewolf.Audio
{
    // Opt-in local screenshots only; no connection, invitation or microphone activation.
    public sealed class AudioEvidence : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        { if(Environment.GetCommandLineArgs().Contains("--qa-audio"))new GameObject("Audio evidence").AddComponent<AudioEvidence>(); }
        IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();var index=Array.IndexOf(args,"--qa-report");
            if(index<0 || index+1>=args.Length){Application.Quit(2);yield break;}
            var path=Path.GetFullPath(args[index+1]);Directory.CreateDirectory(Path.GetDirectoryName(path));
            LobbyMenu menu=null;float deadline=Time.realtimeSinceStartup+20;
            while(menu==null && Time.realtimeSinceStartup<deadline){menu=FindFirstObjectByType<LobbyMenu>();yield return null;}
            if(menu==null){File.WriteAllText(path,"Menu absent");Application.Quit(2);yield break;}
            var scale=menu.Preferences.TextScale;
            foreach(var size in new[]{1f,1.5f})
            {
                menu.Preferences.SetTextScale(size);menu.ShowAccessibility();yield return new WaitForSecondsRealtime(.6f);
                foreach(var scroll in menu.GetComponentsInChildren<ScrollRect>())scroll.verticalNormalizedPosition=0;
                yield return new WaitForEndOfFrame();
                var texture=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(path),"audio-settings-"+(int)(size*100)+".png"),texture.EncodeToPNG());Destroy(texture);
            }
            menu.Preferences.SetTextScale(scale);
            File.WriteAllText(path,"Settings captured at 100/150%. Player running with audio sources: "+FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Length);
            Application.Quit();
        }
    }
}
