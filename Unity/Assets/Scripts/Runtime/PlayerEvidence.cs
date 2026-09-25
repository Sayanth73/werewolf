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
        }

        private IEnumerator Start()
        {
            var args = Environment.GetCommandLineArgs();
            if (!args.Contains("--qa-evidence")) yield break;
            yield return null;
            var ring = FindFirstObjectByType<SeatRing>();
            var view = FindFirstObjectByType<SeatedView>();
            var count = ParseInt(args, "--qa-count", 6, 12);
            var yaw = ParseFloat(args, "--qa-yaw");
            var pitch = ParseFloat(args, "--qa-pitch");
            if (count.HasValue && ring != null) ring.Configure(count.Value);
            if (view != null && (yaw.HasValue || pitch.HasValue))
                view.SetOrientation(yaw ?? view.Yaw, pitch ?? view.Pitch);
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
            };
            File.WriteAllText(Path.Combine(directory, "runtime.json"), JsonUtility.ToJson(report, true));
            ScreenCapture.CaptureScreenshot(screenshot);
            Debug.Log("PHASE01_EVIDENCE_DIR=" + directory);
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
