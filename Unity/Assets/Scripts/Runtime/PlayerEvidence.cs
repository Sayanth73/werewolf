using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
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
        }

        private IEnumerator Start()
        {
            var args = Environment.GetCommandLineArgs();
            if (!args.Contains("--qa-evidence")) yield break;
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
            };
            File.WriteAllText(Path.Combine(directory, "runtime.json"), JsonUtility.ToJson(report, true));
            ScreenCapture.CaptureScreenshot(screenshot);
            Debug.Log("PHASE01_EVIDENCE_DIR=" + directory);
        }
    }
}
