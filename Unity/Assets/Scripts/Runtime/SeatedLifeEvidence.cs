using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Werewolf.Phase01
{
    /// <summary>Opt-in offline art inspection. No entry point from a network match.</summary>
    public sealed class SeatedLifeEvidence : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var args = Environment.GetCommandLineArgs();
            if (args.Contains("--qa-preview") && args.Contains("--qa-seated-life"))
                new GameObject("Seated life evidence").AddComponent<SeatedLifeEvidence>();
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
            var lighting = FindFirstObjectByType<LightingPreview>();
            lighting?.TransitionTo(LightMoment.Day, 0);
            var target = ring.Seats[1].Avatar.transform;
            var animator = target.GetComponentInChildren<Animator>();
            animator.Play(0, 0, 0);
            animator.speed = 1;
            var gaze = target.GetComponent<ExternalGaze>() ?? target.gameObject.AddComponent<ExternalGaze>();
            gaze.ConfigureRemote();
            var camera = Camera.main;
            camera.cullingMask = (camera.cullingMask | (1 << 8)) & ~(1 << 9);
            var previousRate = Time.captureFramerate;
            Time.captureFramerate = 24;
            var timing = new System.Text.StringBuilder("frame,clip_time,yaw,pitch\n");
            // A fixed close view first, then the normal distance around the circle.
            for (var frame = 0; frame < 864; frame++)
            {
                var time = frame/24f;
                var yaw = time < 6 ? 0 : time < 12 ? 32 : time < 19 ? -24 : 0;
                var pitch = time < 12 ? 0 : time < 19 ? 5 : 0;
                gaze.SetRemoteAngles(yaw, pitch); // Scripted camera directions for this demonstration only.
                var close = time < 24;
                var eye = target.position + target.forward*(close ? 2.4f : 4.0f)
                    + target.right*(close ? 1.2f : .2f) + Vector3.up*(close ? 1.15f : 1.3f);
                var focus = target.position+Vector3.up*.78f;
                camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus-eye));
                camera.fieldOfView = close ? 42 : 60;
                yield return new WaitForEndOfFrame();
                var texture = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(directory, $"frame-{frame:D4}.png"), texture.EncodeToPNG());
                Destroy(texture);
                timing.Append(frame).Append(',').Append(time.ToString("F3", CultureInfo.InvariantCulture))
                    .Append(',').Append(yaw).Append(',').Append(pitch).Append('\n');
            }
            Time.captureFramerate = previousRate;
            File.WriteAllText(Path.Combine(directory, "timing.csv"), timing.ToString());
            File.WriteAllText(Path.Combine(directory, "result.txt"),
                "Actual Unity Player; 36 seconds at 24 fps; authored body animation; scripted gaze inputs; offline art preview only.\n");
            Debug.Log("SEATED_LIFE_MOVIE_COMPLETE="+directory);
        }
    }
}
