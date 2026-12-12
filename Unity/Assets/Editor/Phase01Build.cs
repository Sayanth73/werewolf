using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Werewolf.Phase01.Editor
{
    public static class Phase01Build
    {
        private const string Scene = "Assets/Scenes/Campfire.unity";
        private const string VoicePlugin = "Assets/Plugins/macOS/WerewolfVoicePermission.bundle";
        private const string MicrophoneUsage = "Le microphone sert uniquement au chat vocal intégré lorsque vous l'activez.";

        [MenuItem("Werewolf/Phase 01/Inspect Build Profile API")]
        public static void InspectProfileApi()
        {
            var type = typeof(BuildProfile);
            foreach (var member in type.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance)
                         .Where(m => m.Name.Contains("Create") || m.Name.Contains("buildTarget") || m.Name.Contains("platform")))
                Debug.Log("PHASE01_PROFILE_API=" + member);
        }

        public static void BuildMac() => Build(BuildTarget.StandaloneOSX, "macos");
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "windows");

        [MenuItem("Werewolf/Phase 01/Create Build Profiles")]
        public static void CreateProfiles()
        {
            Directory.CreateDirectory("Assets/Settings/BuildProfiles");
            CreateProfile(BuildTarget.StandaloneOSX, "MacOS");
            CreateProfile(BuildTarget.StandaloneWindows64, "Windows");
            AssetDatabase.SaveAssets();
            Debug.Log("PHASE01_PROFILES_CREATED");
        }

        private static void CreateProfile(BuildTarget target, string name)
        {
            string path = $"Assets/Settings/BuildProfiles/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<BuildProfile>(path);
            if (existing != null)
            {
                SetProfileArchitecture(existing, target);
                return;
            }
            var method = typeof(BuildProfile).GetMethod("CreateInstance",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null,
                new[] { typeof(BuildTarget), typeof(StandaloneBuildSubtarget) }, null);
            if (method == null) throw new MissingMethodException("Unity BuildProfile.CreateInstance(BuildTarget, subtarget)");
            var profile = (BuildProfile)method.Invoke(null, new object[] { target, StandaloneBuildSubtarget.Player });
            if (profile == null) throw new InvalidOperationException("Unity did not create BuildProfile");
            profile.overrideGlobalScenes = true;
            profile.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
            AssetDatabase.CreateAsset(profile, path);
            SetProfileArchitecture(profile, target);
            Debug.Log($"PHASE01_PROFILE={path};target={target}");
        }

        private static void SetProfileArchitecture(BuildProfile profile, BuildTarget target)
        {
            if (target != BuildTarget.StandaloneOSX) return;
            var serialized = new SerializedObject(profile);
            var architecture = serialized.FindProperty("m_PlatformBuildProfile")?.FindPropertyRelative("m_Architecture");
            if (architecture == null) throw new InvalidOperationException("macOS BuildProfile architecture setting is missing");
            architecture.intValue = 1; // ARM64; Unity's default value 2 is Universal.
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(profile);
        }

        private static void Build(BuildTarget target, string name)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(target), target))
                throw new InvalidOperationException($"Build target {target} is not supported by this editor");
            var args = Environment.GetCommandLineArgs();
            int outputIndex = Array.IndexOf(args, "--phase01-output");
            if (outputIndex < 0 || outputIndex + 1 >= args.Length)
                throw new ArgumentException("Missing --phase01-output");
            var outputDirectory = Path.GetFullPath(args[outputIndex + 1]);
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "../"));
            var repoRoot = Path.GetFullPath(Path.Combine(projectRoot, "../"));
            var allowed = Path.Combine(repoRoot, "artifacts", "builds") + Path.DirectorySeparatorChar;
            if (!outputDirectory.StartsWith(allowed, StringComparison.Ordinal))
                throw new ArgumentException("Build output must stay under artifacts/builds");
            Directory.CreateDirectory(outputDirectory);

            VerifyConsentPluginImport();

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            if (target == BuildTarget.StandaloneOSX)
            {
                PlayerSettings.SetArchitecture(NamedBuildTarget.Standalone, 1);
                // Unity's Mac feature extractor reads this shared serialized setting
                // before building; the public setter is exposed under iOS.
                PlayerSettings.iOS.microphoneUsageDescription = MicrophoneUsage;
            }
            var output = Path.Combine(outputDirectory, name == "macos" ? "WerewolfPhase01.app" : "WerewolfPhase01.exe");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                locationPathName = output,
                target = target,
                extraScriptingDefines = Environment.GetCommandLineArgs().Contains("--bot-demo")
                    ? new[] { "WEREWOLF_BOT_DEMO" }
                    : Environment.GetCommandLineArgs().Contains("--social-playable")
                    ? new[] { "WEREWOLF_STANDING_DEMO", "WEREWOLF_SOCIAL_DEMO", "WEREWOLF_SOCIAL_PLAYABLE" }
                    : Environment.GetCommandLineArgs().Contains("--social-demo")
                    ? new[] { "WEREWOLF_STANDING_DEMO", "WEREWOLF_SOCIAL_DEMO" }
                    : Environment.GetCommandLineArgs().Contains("--standing-demo")
                    ? new[] { "WEREWOLF_STANDING_DEMO" }
                    : Environment.GetCommandLineArgs().Contains("--seated-demo")
                        ? new[] { "WEREWOLF_SEATED_DEMO" } : Array.Empty<string>(),
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            var result = $"{{\"target\":\"{name}\",\"unityVersion\":\"{Application.unityVersion}\",\"result\":\"{summary.result}\",\"totalErrors\":{summary.totalErrors},\"output\":\"{output}\"}}";
            File.WriteAllText(Path.Combine(outputDirectory, "build-report.json"), result);
            Debug.Log("PHASE01_BUILD_REPORT=" + result);
            if (summary.result != BuildResult.Succeeded || summary.totalErrors != 0 || !File.Exists(output) && !Directory.Exists(output))
                throw new InvalidOperationException("Phase 01 Player build failed");
            // Development-only SpaceWar profile; never publish this build as our Steam app.
            var steamIdDirectory = target == BuildTarget.StandaloneOSX
                ? Path.Combine(output, "Contents", "MacOS") : outputDirectory;
            File.WriteAllText(Path.Combine(steamIdDirectory, "steam_appid.txt"), "480\n");
            if (target == BuildTarget.StandaloneOSX)
                EnsureMacMicrophoneUsageDescription(output);
        }

        private static void VerifyConsentPluginImport()
        {
            var importer = AssetImporter.GetAtPath(VoicePlugin) as PluginImporter;
            if (importer == null || importer.GetCompatibleWithAnyPlatform() ||
                !importer.GetCompatibleWithPlatform(BuildTarget.StandaloneOSX) ||
                importer.GetCompatibleWithPlatform(BuildTarget.StandaloneWindows64))
                throw new InvalidOperationException("Voice consent bundle must import on macOS only");
        }

        // Also verify the final plist key before sealing and archiving the app.
        private static void EnsureMacMicrophoneUsageDescription(string appPath)
        {
            var path = Path.Combine(appPath, "Contents", "Info.plist");
            var document = new XmlDocument { XmlResolver = null };
            document.Load(path);
            // XmlDocument serializes Apple's external DTD as an invalid empty
            // internal subset ("[]"); the plist does not require a DTD.
            if (document.DocumentType != null)
                document.RemoveChild(document.DocumentType);
            var dictionary = document.SelectSingleNode("/plist/dict");
            if (dictionary == null) throw new InvalidDataException("Mac Player Info.plist has no dictionary");
            XmlNode value = null;
            for (var node = dictionary.FirstChild; node != null; node = node.NextSibling)
                if (node.Name == "key" && node.InnerText == "NSMicrophoneUsageDescription")
                { value = node.NextSibling; break; }
            if (value == null || value.Name != "string")
            {
                var key = document.CreateElement("key");
                key.InnerText = "NSMicrophoneUsageDescription";
                value = document.CreateElement("string");
                dictionary.AppendChild(key);
                dictionary.AppendChild(value);
            }
            value.InnerText = MicrophoneUsage;
            document.Save(path);
        }
    }
}
