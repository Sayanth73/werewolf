using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Werewolf.Phase01.Editor
{
    /// <summary>Idempotent integration; never calls Phase01Setup.CreateScene.</summary>
    public static class Phase01ArtImport
    {
        const string Character = "Assets/Art/Exports/Character/character-seated.fbx";
        const string Bench = "Assets/Art/Exports/Circle/bench.fbx";
        const string BenchBefore = "Assets/Art/Exports/Circle/bench-before.fbx";
        const string Fire = "Assets/Art/Exports/Circle/fire.fbx";
        const string Scene = "Assets/Scenes/Campfire.unity";
        const string Prefabs = "Assets/Prefabs";
        const string Materials = "Assets/Art/Materials";

        [MenuItem("Werewolf/Phase 01/Import Seated Art")]
        public static void ImportArt()
        {
            var benchPath = Environment.GetCommandLineArgs().Contains("--phase01-bench-before") ? BenchBefore : Bench;
            Directory.CreateDirectory(Prefabs);
            Directory.CreateDirectory(Materials);
            ConfigureImporter(Character, true);
            ConfigureImporter(benchPath, false);
            ConfigureImporter(Fire, false);
            ConfigureTexture("Assets/Art/Exports/Character/character-normal.png", true);
            ConfigureTexture("Assets/Art/Exports/Character/character-basecolor.png", false);
            ConfigureTexture("Assets/Art/Exports/Character/character-metallic-smoothness.png", false, true);
            var characterMaterial = MakeMaterial("Villageois fourni - URP", new Color(1, 1, 1),
                "Assets/Art/Exports/Character/character-basecolor.png", "Assets/Art/Exports/Character/character-normal.png",
                "Assets/Art/Exports/Character/character-metallic-smoothness.png");
            var wood = MakeMaterial("Bois original", Color.white, "Assets/Art/Exports/Circle/circle-basecolor.png");
            var woodDark = MakeMaterial("Bois sombre original", new Color(.18f, .095f, .048f));
            var stone = MakeMaterial("Pierre originale", new Color(.32f, .31f, .28f));
            var flame = MakeMaterial("Flamme ambre originale", new Color(1f, .54f, .10f), emission: true);
            var ember = MakeMaterial("Braise originale", new Color(.9f, .24f, .055f), emission: true);

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Character);
            var avatar = AssetDatabase.LoadAllAssetsAtPath(Character).OfType<Avatar>().FirstOrDefault();
            var clips = AssetDatabase.LoadAllAssetsAtPath(Character).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase)).ToArray();
            if (model == null || avatar == null || !avatar.isValid || !clips.Any(c => c.name.Contains("Idle")))
                throw new InvalidOperationException("Character Generic avatar or Idle clip missing");
            var controllerPath = "Assets/Art/SeatedVillager.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var stateMachine = controller.layers[0].stateMachine;
            foreach (var state in stateMachine.states.ToArray()) stateMachine.RemoveState(state.state);
            var idle = stateMachine.AddState("Assise — Idle");
            idle.motion = clips.First(c => c.name.Contains("Idle"));
            stateMachine.defaultState = idle;
            // Other gaze clips remain importable and may be driven in a later plan.
            var characterPrefab = MakePrefab(model, "SeatedVillager", (r) =>
            {
                var skin = r.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if (skin.Length == 0) throw new InvalidOperationException("Imported villager has no skinned mesh");
                foreach (var mesh in skin) mesh.sharedMaterials = Enumerable.Repeat(characterMaterial, mesh.sharedMaterials.Length).ToArray();
                var animator = r.GetComponentInChildren<Animator>() ?? r.AddComponent<Animator>();
                animator.avatar = avatar;
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
            });
            var benchPrefab = MakePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(benchPath), "Bench", (r) =>
            {
                foreach (var renderer in r.GetComponentsInChildren<MeshRenderer>(true))
                    renderer.sharedMaterial = renderer.name.Contains("Slat") ? wood : woodDark;
            });
            var firePrefab = MakePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Fire), "Fire", (r) =>
            {
                foreach (var renderer in r.GetComponentsInChildren<MeshRenderer>(true))
                    renderer.sharedMaterial = renderer.name.Contains("Stone") ? stone :
                        renderer.name.Contains("Flame") ? flame : renderer.name.Contains("Log") ? woodDark : ember;
                var light = r.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = 8f;
                light.intensity = 3f;
                light.color = new Color(1f, .36f, .1f);
                light.transform.localPosition = new Vector3(0, .5f, 0);
            });

            var scene = EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
            var seatAnchor = GameObject.Find("SeatAnchor");
            if (seatAnchor != null && seatAnchor.GetComponent<ArtEvidenceView>() == null)
                seatAnchor.AddComponent<ArtEvidenceView>();
            RemoveSceneObject("WORK_GEOMETRY_Hearth");
            RemoveSceneObject("WORK_GEOMETRY_FireMarker");
            RemoveSceneObject("WORK_GEOMETRY_SeatMarker");
            RemoveSceneObject("Phase01_Character");
            RemoveSceneObject("Phase01_Bench");
            RemoveSceneObject("Phase01_Fire");
            RemoveSceneObject("Phase01_ArtFillLight");
            var character = (GameObject)PrefabUtility.InstantiatePrefab(characterPrefab, scene);
            character.name = "Phase01_Character";
            character.transform.SetPositionAndRotation(new Vector3(0, 0, 3.4f), Quaternion.Euler(0, 180, 0));
            var seat = (GameObject)PrefabUtility.InstantiatePrefab(benchPrefab, scene);
            seat.name = "Phase01_Bench";
            seat.transform.SetPositionAndRotation(new Vector3(0, 0, 3.4f), Quaternion.Euler(0, 180, 0));
            var fireObject = (GameObject)PrefabUtility.InstantiatePrefab(firePrefab, scene);
            fireObject.name = "Phase01_Fire";
            fireObject.transform.position = Vector3.zero;
            var fill = new GameObject("Phase01_ArtFillLight").AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = 1.7f;
            fill.color = new Color(1f, .96f, .90f);
            fill.transform.rotation = Quaternion.LookRotation(new Vector3(0, -.55f, 1f));
            var skinBounds = character.GetComponentInChildren<SkinnedMeshRenderer>().bounds;
            var seatBounds = seat.GetComponentsInChildren<MeshRenderer>().Select(r => r.bounds)
                .Aggregate((a, b) => { a.Encapsulate(b); return a; });
            Debug.Log($"PHASE01_ART_BOUNDS skin={skinBounds} seat={seatBounds} child={character.transform.GetChild(0).localPosition} " +
                      $"scale={character.transform.GetChild(0).localScale}");
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"PHASE01_ART_IMPORTED avatar={avatar.isValid} clips={string.Join(",", clips.Select(c => c.name))} " +
                      $"skin={character.GetComponentsInChildren<SkinnedMeshRenderer>().Length}");
        }

        static void ConfigureImporter(string path, bool animated)
        {
            if (!File.Exists(path)) throw new FileNotFoundException(path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType = animated ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            importer.avatarSetup = animated ? ModelImporterAvatarSetup.CreateFromThisModel : ModelImporterAvatarSetup.NoAvatar;
            importer.importAnimation = animated;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importNormals = ModelImporterNormals.Import;
            importer.SaveAndReimport();
        }

        static void ConfigureTexture(string path, bool normal, bool linear = false)
        {
            if (!File.Exists(path)) throw new FileNotFoundException(path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !linear && !normal;
            importer.maxTextureSize = 4096;
            importer.SaveAndReimport();
        }

        static Material MakeMaterial(string name, Color color, string baseMap = null, string normalMap = null,
            string metallicSmoothnessMap = null, bool emission = false)
        {
            var path = $"{Materials}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            if (baseMap != null) material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(baseMap));
            if (normalMap != null)
            {
                material.EnableKeyword("_NORMALMAP");
                material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalMap));
            }
            if (metallicSmoothnessMap != null)
            {
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
                material.SetFloat("_Metallic", 1f);
                material.SetFloat("_Smoothness", 1f);
                material.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(metallicSmoothnessMap));
            }
            if (emission)
            {
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                material.SetColor("_EmissionColor", color * 1.5f);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        static GameObject MakePrefab(GameObject model, string name, Action<GameObject> configure)
        {
            if (model == null) throw new InvalidOperationException("Missing model " + name);
            var root = new GameObject(name);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.transform.SetParent(root.transform, false);
            configure(root);
            var path = $"{Prefabs}/{name}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        static void RemoveSceneObject(string name)
        {
            var obj = GameObject.Find(name);
            if (obj != null) UnityEngine.Object.DestroyImmediate(obj);
        }
    }
}
