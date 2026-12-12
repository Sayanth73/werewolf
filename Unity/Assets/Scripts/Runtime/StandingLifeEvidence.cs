using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Werewolf.Phase01
{
    public sealed class StandingLifeEvidence : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (StandingDemo.Enabled && Environment.GetCommandLineArgs().Contains("--qa-standing-life"))
                new GameObject("Standing life evidence").AddComponent<StandingLifeEvidence>();
        }

        IEnumerator Start()
        {
            Application.runInBackground = true;
            yield return null;
            yield return null;
            var args = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(args, "--qa-motion-dir");
            if (index < 0 || index+1 >= args.Length) yield break;
            var directory = args[index+1];
            Directory.CreateDirectory(directory);
            var ring = FindFirstObjectByType<SeatRing>();
            var view = FindFirstObjectByType<SeatedView>();
            var preview = FindFirstObjectByType<PreviewControls>();
            if (preview != null) { preview.ShutdownUi(); preview.enabled = false; }
            if (view != null) view.enabled = false;
            FindFirstObjectByType<LightingPreview>()?.TransitionTo(LightMoment.Day, 0);
            var target = ring.Seats[1].Avatar.GetComponent<StandingMotion>();
            target.PreviewAttention = false;
            var anchor = target.transform.parent;
            var camera = Camera.main;
            camera.cullingMask = (camera.cullingMask | (1 << 8)) & ~(1 << 9);
            var previousRate = Time.captureFramerate;
            Time.captureFramerate = 24;
            var samples = new System.Text.StringBuilder("frame,seconds,look,body,swing,steps,leftError,rightError\n");
            float maxFootError = 0;
            for (var frame = 0; frame < 864; frame++)
            {
                var time = frame/24f;
                var yaw = time < 5 ? 0 : time < 9 ? 28 : time < 14 ? 95
                    : time < 20 ? -120 : time < 26 ? 175 : 0;
                target.SetLook(yaw, time < 20 ? 0 : 8);
                var close = time < 28;
                var eye = anchor.position + anchor.forward*(close ? 2.8f : 4.2f)
                    + anchor.right*(close ? 1.6f : .2f) + Vector3.up*(close ? 1.25f : 1.63f);
                var focus = anchor.position+Vector3.up*.95f;
                camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus-eye));
                camera.fieldOfView = close ? 44 : 60;
                yield return new WaitForEndOfFrame();
                var left = Vector3.Distance(target.ActualFoot(0), target.PlantedFoot(0));
                var right = Vector3.Distance(target.ActualFoot(1), target.PlantedFoot(1));
                maxFootError = Mathf.Max(maxFootError, left, right);
                var texture = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(directory, $"frame-{frame:D4}.png"), texture.EncodeToPNG());
                Destroy(texture);
                samples.AppendFormat(CultureInfo.InvariantCulture, "{0},{1:F3},{2:F3},{3:F3},{4},{5},{6:F6},{7:F6}\n",
                    frame, time, target.LookYaw, target.BodyYaw, target.SwingFoot, target.CompletedSteps, left, right);
            }
            Time.captureFramerate = previousRate;
            File.WriteAllText(Path.Combine(directory, "timing.csv"), samples.ToString());
            File.WriteAllText(Path.Combine(directory, "result.txt"),
                "Actual Unity Player, 36s/24fps. Scripted gaze in an offline art demo. Max ankle target error="+
                maxFootError.ToString("F6", CultureInfo.InvariantCulture)+"m. Steps="+target.CompletedSteps+"\n");
            Debug.Log("STANDING_LIFE_MOVIE_COMPLETE="+directory);
        }
    }
}
