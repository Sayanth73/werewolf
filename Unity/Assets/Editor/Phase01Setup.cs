using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Werewolf.Phase01.Editor
{
    public static class Phase01Setup
    {
        [MenuItem("Werewolf/Phase 01/Create Campfire Scene")]
        public static void CreateScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory("Assets/Settings");
            Directory.CreateDirectory("Assets/Input");

            const string rendererPath = "Assets/Settings/Phase01Renderer.asset";
            const string pipelinePath = "Assets/Settings/Phase01RenderPipeline.asset";
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, rendererPath);
            }
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
            }
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;

            var settings = Resources.FindObjectsOfTypeAll<PlayerSettings>().First();
            var serialized = new SerializedObject(settings);
            serialized.FindProperty("activeInputHandler").intValue = 1;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PlayerSettings.companyName = "Werewolf";
            PlayerSettings.productName = "WerewolfPhase01";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);

            const string inputPath = "Assets/Input/Observation.inputactions";
            if (!File.Exists(inputPath))
            {
                var actions = ScriptableObject.CreateInstance<InputActionAsset>();
                var map = new InputActionMap("Observation");
                map.AddAction("Look", InputActionType.PassThrough, "<Mouse>/delta");
                map.AddAction("Pointer", InputActionType.Button, "<Mouse>/leftButton");
                map.AddAction("Escape", InputActionType.Button, "<Keyboard>/escape");
                actions.AddActionMap(map);
                File.WriteAllText(inputPath, actions.ToJson());
                Object.DestroyImmediate(actions);
                AssetDatabase.ImportAsset(inputPath);
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var seat = new GameObject("SeatAnchor");
            seat.transform.position = new Vector3(0, 0, -5);
            var pivot = new GameObject("ViewPivot");
            pivot.transform.SetParent(seat.transform, false);
            pivot.transform.localPosition = new Vector3(0, 1.35f, 0);
            var cameraObject = new GameObject("SeatedCamera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(pivot.transform, false);
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 65;
            camera.nearClipPlane = 0.03f;
            camera.clearFlags = CameraClearFlags.Skybox;
            cameraObject.AddComponent<AudioListener>();

            var sun = new GameObject("WorkLight").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.85f, 0.67f);
            sun.intensity = 1.25f;
            sun.transform.rotation = Quaternion.Euler(40, -25, 0);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.23f, 0.26f, 0.32f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "WORK_GEOMETRY_Ground";
            ground.transform.localScale = new Vector3(2.5f, 1, 2.5f);
            Colorize(ground, new Color(0.25f, 0.29f, 0.25f));
            var hearth = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hearth.name = "WORK_GEOMETRY_Hearth";
            hearth.transform.position = new Vector3(0, 0.22f, 0);
            hearth.transform.localScale = new Vector3(0.8f, 0.22f, 0.8f);
            Colorize(hearth, new Color(0.38f, 0.29f, 0.23f));
            var flame = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            flame.name = "WORK_GEOMETRY_FireMarker";
            flame.transform.position = new Vector3(0, 0.78f, 0);
            flame.transform.localScale = new Vector3(0.38f, 0.7f, 0.38f);
            Colorize(flame, new Color(1f, 0.39f, 0.08f));
            var fireLight = flame.AddComponent<Light>();
            fireLight.type = LightType.Point;
            fireLight.range = 8f;
            fireLight.intensity = 3f;
            fireLight.color = new Color(1f, 0.36f, 0.1f);
            var seatMarker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            seatMarker.name = "WORK_GEOMETRY_SeatMarker";
            seatMarker.transform.position = new Vector3(0, 0.4f, -5.3f);
            seatMarker.transform.localScale = new Vector3(1.3f, 0.2f, 0.6f);
            Colorize(seatMarker, new Color(0.35f, 0.19f, 0.1f));

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Campfire.unity");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Campfire.unity", true) };
            AssetDatabase.SaveAssets();
            Debug.Log("PHASE01_SETUP_SCENE_CREATED");
        }

        [MenuItem("Werewolf/Phase 01/Attach Runtime")]
        public static void AttachRuntime()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Campfire.unity", OpenSceneMode.Single);
            var seat = GameObject.Find("SeatAnchor");
            var pivot = GameObject.Find("ViewPivot");
            var camera = GameObject.Find("SeatedCamera");
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Input/Observation.inputactions");
            if (seat == null || pivot == null || camera == null || actions == null)
                throw new System.InvalidOperationException("Campfire scene or Observation actions are incomplete");
            var view = pivot.GetComponent<SeatedView>() ?? pivot.AddComponent<SeatedView>();
            view.Configure(seat.transform, camera.transform, actions);
            if (seat.GetComponent<PlayerEvidence>() == null) seat.AddComponent<PlayerEvidence>();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("PHASE01_RUNTIME_ATTACHED");
        }

        private static void Colorize(GameObject target, Color color)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.color = color;
            var path = $"Assets/Settings/{target.name}.mat";
            AssetDatabase.CreateAsset(material, path);
            target.GetComponent<Renderer>().sharedMaterial = material;
        }
    }
}
