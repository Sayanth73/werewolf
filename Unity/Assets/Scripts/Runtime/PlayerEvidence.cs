using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Werewolf.Phase01
{
    public sealed class PlayerEvidence : MonoBehaviour
    {
        [Serializable]
        private sealed class Report
        {
            public string platform;
            public string architecture;
            public string buildId;
            public string scene;
            public string camera;
            public bool cameraActive;
            public string screenshot;
            public string timestampUtc;
            public int count;
            public float yaw;
            public float pitch;
            public string moment;
        }

        private IEnumerator Start()
        {
            var args = Environment.GetCommandLineArgs();
            if (!args.Contains("--qa-evidence")) yield break;
            // Evidence must keep rendering when desktop focus returns to the task.
            Application.runInBackground = true;
            yield return null;
            var ring = FindFirstObjectByType<SeatRing>();
            var view = FindFirstObjectByType<SeatedView>();
            var lighting = FindFirstObjectByType<LightingPreview>();
            var count = ParseInt(args, "--qa-count", 6, 12);
            var yaw = ParseFloat(args, "--qa-yaw");
            var pitch = ParseFloat(args, "--qa-pitch");
            if (count.HasValue && ring != null) ring.Configure(count.Value);
            if (view != null && (yaw.HasValue || pitch.HasValue))
                view.SetOrientation(yaw ?? view.Yaw, pitch ?? view.Pitch);
            var momentIndex = Array.IndexOf(args, "--qa-moment");
            if (momentIndex >= 0)
            {
                if (momentIndex + 1 < args.Length && Enum.TryParse<LightMoment>(args[momentIndex + 1], true, out var moment) &&
                    (moment == LightMoment.Day || moment == LightMoment.Night)) lighting?.TransitionTo(moment, 0);
                else Debug.LogWarning("PHASE01_QA_REJECTED --qa-moment");
            }
            yield return new WaitForEndOfFrame();

            var id = DateTime.UtcNow.ToString("yyyyMMddTHHmmssZ") + "-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            var directory = Path.Combine(Application.persistentDataPath, "Phase01Evidence", id);
            Directory.CreateDirectory(directory);
            var camera = Camera.main;
            var screenshot = Path.Combine(directory, "frame.png");
            var buildIdIndex = Array.IndexOf(args, "--qa-build-id");
            var report = new Report
            {
                platform = Application.platform.ToString(),
                architecture = RuntimeInformation.ProcessArchitecture.ToString(),
                buildId = buildIdIndex >= 0 && buildIdIndex + 1 < args.Length ? args[buildIdIndex + 1] : Application.version,
                scene = SceneManager.GetActiveScene().name,
                camera = camera != null ? camera.name : "",
                cameraActive = camera != null && camera.enabled && camera.gameObject.activeInHierarchy,
                screenshot = screenshot,
                timestampUtc = DateTime.UtcNow.ToString("O")
                ,count = ring != null ? ring.Count : 0
                ,yaw = view != null ? view.Yaw : 0
                ,pitch = view != null ? view.Pitch : 0
                ,moment = lighting != null ? lighting.TargetMoment.ToString() : "legacy"
            };
            File.WriteAllText(Path.Combine(directory, "runtime.json"), JsonUtility.ToJson(report, true));
            ScreenCapture.CaptureScreenshot(screenshot);
            Debug.Log("PHASE01_EVIDENCE_DIR=" + directory);
            if (args.Contains("--qa-village") && args.Contains("--qa-preview") &&
                view != null && lighting != null && ring != null)
                yield return CaptureVillage(directory, ring, view, lighting);
            if (args.Contains("--qa-sweep") && view != null)
            {
                for (var i = 0; i < 37; i++)
                {
                    view.SetOrientation(i * 10f, 0);
                    yield return new WaitForEndOfFrame();
                    ScreenCapture.CaptureScreenshot(Path.Combine(directory, $"yaw-{i:D3}.png"));
                    yield return new WaitForSeconds(.08f);
                }
                for (var i = 0; i < 17; i++)
                {
                    view.SetOrientation(180, Mathf.Lerp(-60f, 58f, i / 16f));
                    yield return new WaitForEndOfFrame();
                    ScreenCapture.CaptureScreenshot(Path.Combine(directory, $"pitch-{i:D3}.png"));
                    yield return new WaitForSeconds(.08f);
                }
                for (var i = 0; i < 37; i++)
                {
                    view.SetOrientation(i * 10f, 58f);
                    yield return new WaitForEndOfFrame();
                    ScreenCapture.CaptureScreenshot(Path.Combine(directory, $"low-{i:D3}.png"));
                    yield return new WaitForSeconds(.08f);
                }
                Debug.Log("PHASE01_SWEEP_COMPLETE=" + directory);
            }
        }

        IEnumerator CaptureVillage(string directory, SeatRing ring, SeatedView view, LightingPreview lighting)
        {
            // Deterministic public scenery probe. Does not manufacture a game role/view.
            view.SetMenuOpen(true);
            lighting.enabled = false;
            var angles = new[] { 0f, 180f, 270f, 222f, 90f, 0f };
            var axes = new[] { "feu", "oppose", "ruelle", "auberge", "forge", "sol" };
            foreach (var number in new[] { 6, 12 })
            {
                ring.Configure(number);
                foreach (var phase in new[] { "jour", "coucher-milieu", "nuit", "aube-milieu" })
                {
                    if (phase == "jour") lighting.TransitionTo(LightMoment.Day, 0);
                    else if (phase == "nuit") lighting.TransitionTo(LightMoment.Night, 0);
                    else
                    {
                        var dawn = phase == "aube-milieu";
                        lighting.TransitionTo(dawn ? LightMoment.Night : LightMoment.Day, 0);
                        lighting.TransitionTo(dawn ? LightMoment.Day : LightMoment.Night, 5);
                        lighting.Tick(2.5f);
                    }
                    for (var i = 0; i < angles.Length; i++)
                    {
                        view.SetOrientation(angles[i], axes[i] == "sol" ? 50 : -7);
                        yield return new WaitForEndOfFrame();
                        ScreenCapture.CaptureScreenshot(Path.Combine(directory, $"macos-{number}-{phase}-{axes[i]}.png"));
                        yield return null;
                    }
                }
                view.SetOrientation(30, -10);
                foreach (var dawn in new[] { false, true })
                {
                    lighting.TransitionTo(dawn ? LightMoment.Night : LightMoment.Day, 0);
                    lighting.TransitionTo(dawn ? LightMoment.Day : LightMoment.Night, 5);
                    var name = dawn ? "dawn" : "dusk";
                    for (var frame = 0; frame <= 60; frame++)
                    {
                        if (frame > 0) lighting.Tick(5f / 60);
                        yield return new WaitForEndOfFrame();
                        ScreenCapture.CaptureScreenshot(Path.Combine(directory, $"{name}-{number}-{frame:D3}.png"));
                        yield return null;
                    }
                }
            }
            var fireMotion = Array.IndexOf(Environment.GetCommandLineArgs(), "--qa-fire-motion") >= 0;
            if (fireMotion || Array.IndexOf(Environment.GetCommandLineArgs(), "--qa-cloud-motion") >= 0)
            {
                ring.Configure(6);
                view.SetOrientation(0, fireMotion ? 8 : -7);
                var prefix = fireMotion ? "fire" : "cloud";
                var lastFrame = fireMotion ? 200 : 120;
                foreach (var moment in new[] { LightMoment.Day, LightMoment.Night })
                {
                    lighting.TransitionTo(moment, 0);
                    var started = Time.realtimeSinceStartup;
                    var times = new System.Text.StringBuilder("frame,elapsedSeconds\n");
                    for (var frame = 0; frame <= lastFrame; frame++)
                    {
                        while (Time.realtimeSinceStartup < started + frame * .1f)
                            yield return null;
                        yield return new WaitForEndOfFrame();
                        times.AppendLine(frame + "," + (Time.realtimeSinceStartup - started)
                            .ToString("F4", System.Globalization.CultureInfo.InvariantCulture));
                        ScreenCapture.CaptureScreenshot(Path.Combine(directory,
                            $"{prefix}-{moment}-{frame:D3}.png"));
                        yield return null;
                    }
                    File.WriteAllText(Path.Combine(directory, $"{prefix}-{moment}-times.csv"), times.ToString());
                }
            }
            if (fireMotion && Camera.main != null)
            {
                var camera = Camera.main;
                var position = camera.transform.position;
                var rotation = camera.transform.rotation;
                var wasEnabled = view.enabled;
                view.enabled = false;
                lighting.TransitionTo(LightMoment.Night, 0);
                for (var side = 0; side < 4; side++)
                {
                    var angle = side * Mathf.PI * .5f;
                    camera.transform.position = new Vector3(Mathf.Sin(angle) * 3.4f, 1.3f, Mathf.Cos(angle) * 3.4f);
                    camera.transform.LookAt(new Vector3(0, .45f, 0));
                    yield return new WaitForEndOfFrame();
                    ScreenCapture.CaptureScreenshot(Path.Combine(directory, $"fire-side-{side}.png"));
                    yield return null;
                }
                camera.transform.SetPositionAndRotation(position, rotation);
                view.enabled = wasEnabled;
            }
            lighting.TransitionTo(LightMoment.Day, 0);
            lighting.enabled = true;
            // QA-only overview proves the connected blocks and their three approaches.
            // The normal seated camera, permissions and gameplay never enter this path.
            var overviewCamera = Camera.main;
            if (overviewCamera != null)
            {
                var position = overviewCamera.transform.position;
                var rotation = overviewCamera.transform.rotation;
                var fov = overviewCamera.fieldOfView;
                var viewEnabled = view.enabled;
                view.enabled = false;
                overviewCamera.transform.position = new Vector3(31, 49, -51);
                overviewCamera.transform.rotation = Quaternion.LookRotation(
                    new Vector3(0, 1, 0) - overviewCamera.transform.position);
                overviewCamera.fieldOfView = 52;
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(directory, "village-overview.png"));
                yield return null;
                overviewCamera.transform.SetPositionAndRotation(position, rotation);
                overviewCamera.fieldOfView = fov;
                view.enabled = viewEnabled;
            }
            var controls = FindFirstObjectByType<PreviewControls>();
            if (controls != null)
            {
                foreach (var scale in new[] { 1f, 1.5f })
                {
                    controls.SetTextScale(scale);
                    controls.ShowSettings();
                    yield return new WaitForEndOfFrame();
                    ScreenCapture.CaptureScreenshot(Path.Combine(directory, $"settings-{scale * 100:0}.png"));
                    yield return null;
                }
                controls.Resume();
            }
            view.SetMenuOpen(false);
            yield return new WaitForSecondsRealtime(.5f);
            Debug.Log("PHASE01_VILLAGE_COMPLETE=" + directory);
        }

        static int? ParseInt(string[] args, string option, int min, int max)
        {
            var index = Array.IndexOf(args, option);
            if (index < 0) return null;
            if (index + 1 < args.Length && int.TryParse(args[index + 1], out var value) && value >= min && value <= max)
                return value;
            Debug.LogWarning("PHASE01_QA_REJECTED " + option);
            return null;
        }

        static float? ParseFloat(string[] args, string option)
        {
            var index = Array.IndexOf(args, option);
            if (index < 0) return null;
            if (index + 1 < args.Length && float.TryParse(args[index + 1], NumberStyles.Float,
                CultureInfo.InvariantCulture, out var value) && float.IsFinite(value)) return value;
            Debug.LogWarning("PHASE01_QA_REJECTED " + option);
            return null;
        }
    }
}
