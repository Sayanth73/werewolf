using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Werewolf.Phase01.Editor
{
    // Original Blender assets only. Plugin reference 04 §§1–2,5:
    // scenery and public light must never change recipient visibility or targeting.
    public static class Phase01VillageIntegration
    {
        const string Export = "Assets/Art/Exports/Village/";
        const string Materials = "Assets/Art/Materials/Village/";
        [Serializable] sealed class Palette { public Swatch[] materials; }
        [Serializable] sealed class Swatch
        {
            public string name, baseColor, emissionColor;
            public float roughness, metallic, emissionStrength;
        }

        [MenuItem("Werewolf/Phase 01/Integrate Village")]
        public static void Integrate()
        {
            Directory.CreateDirectory(Materials);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var palette = JsonUtility.FromJson<Palette>(File.ReadAllText(Export + "palette.json"));
            var pavingShader = Shader.Find("Werewolf/VillagePaving");
            if (pavingShader == null) throw new InvalidOperationException("Village paving shader missing");
            var materials = new Dictionary<string, Material>(StringComparer.Ordinal);
            foreach (var swatch in palette.materials)
            {
                var path = Materials + swatch.name + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, path); }
                if (swatch.name.StartsWith("Paving_", StringComparison.Ordinal))
                {
                    mat.shader = pavingShader;
                    var earth = swatch.name.Contains("Joint") || swatch.name.Contains("Infill")
                        || swatch.name.Contains("Fissure") || swatch.name.Contains("Moss")
                        || swatch.name.Contains("Earth") || swatch.name.Contains("Dirt");
                    mat.SetFloat("_OcclusionStrength", earth ? 0.105f : 0.075f);
                    var exposedEarth = swatch.name.Contains("Infill") || swatch.name.Contains("Earth");
                    mat.SetFloat("_BumpScale", exposedEarth ? 0.85f : 0f);
                }
                mat.SetColor("_BaseColor", ColorOf(swatch.baseColor));
                mat.SetFloat("_Smoothness", 1 - swatch.roughness);
                mat.SetFloat("_Metallic", swatch.metallic);
                mat.SetFloat("_Cull", 2);
                if (swatch.emissionStrength > 0)
                { mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", ColorOf(swatch.emissionColor) * swatch.emissionStrength); }
                else mat.DisableKeyword("_EMISSION");
                EditorUtility.SetDirty(mat); materials.Add(swatch.name, mat);
            }
            var root = new GameObject("Village");
            foreach (var asset in new[] { "ground", "buildings" })
            {
                var path = Export + asset + ".fbx";
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                importer.importAnimation = false;
                importer.animationType = ModelImporterAnimationType.None;
                importer.importCameras = false; importer.importLights = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
                importer.importNormals = ModelImporterNormals.Import;
                importer.SaveAndReimport();
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
                instance.name = asset; instance.transform.SetParent(root.transform, false);
                foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
                {
                    var assigned = renderer.sharedMaterials;
                    for (var i = 0; i < assigned.Length; i++)
                    {
                        var name = assigned[i] != null ? assigned[i].name : "";
                        if (!materials.TryGetValue(name, out var material))
                            throw new InvalidOperationException("Village palette missing material: " + name);
                        assigned[i] = material;
                    }
                    renderer.sharedMaterials = assigned;
                    renderer.receiveShadows = true;
                    renderer.shadowCastingMode = ShadowCastingMode.On;
                }
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefabs/Village.prefab");
            UnityEngine.Object.DestroyImmediate(root);
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Campfire.unity", OpenSceneMode.Single);
            foreach (var name in new[] { "Village", "WORK_GEOMETRY_Ground", "WORK_GEOMETRY_GroundPlane" })
            { var old = GameObject.Find(name); if (old != null) UnityEngine.Object.DestroyImmediate(old); }
            PrefabUtility.InstantiatePrefab(prefab, scene);
            var sun = GameObject.Find("WorkLight")?.GetComponent<Light>();
            var fill = GameObject.Find("Phase01_ArtFillLight")?.GetComponent<Light>();
            var fire = GameObject.Find("Phase01_Fire")?.GetComponentInChildren<Light>();
            if (sun == null || fill == null || fire == null) throw new InvalidOperationException("Existing circle lights missing");
            sun.shadows = LightShadows.Soft; sun.shadowBias = .035f; sun.shadowNormalBias = .3f;
            sun.shadowStrength = .85f;
            fill.shadows = LightShadows.None;
            fire.shadows = LightShadows.Soft;
            var sky = AssetDatabase.LoadAssetAtPath<Material>(Materials + "VillageSky.mat");
            if (sky == null)
            { sky = new Material(Shader.Find("Werewolf/VillageSky")); AssetDatabase.CreateAsset(sky, Materials + "VillageSky.mat"); }
            var lighting = UnityEngine.Object.FindFirstObjectByType<LightingPreview>();
            if (lighting == null) lighting = new GameObject("VillageLighting").AddComponent<LightingPreview>();
            lighting.SetPresets(LightingState.Day, LightingState.Night);
            lighting.Configure(sun, fill, fire, sky);
            lighting.TransitionTo(LightMoment.Day, 0);
            // Keep the authored asset in the scene; Configure clones it at runtime.
            if (RenderSettings.skybox != null) sky.CopyPropertiesFromMaterial(RenderSettings.skybox);
            RenderSettings.skybox = sky;
            EditorUtility.SetDirty(sky);
            RenderSettings.sun = sun;
            var camera = Camera.main;
            if (camera != null) { camera.clearFlags = CameraClearFlags.Skybox; camera.farClipPlane = 180; }
            var pipeline = new SerializedObject(AssetDatabase.LoadMainAssetAtPath("Assets/Settings/Phase01RenderPipeline.asset"));
            pipeline.FindProperty("m_MSAA").intValue = 4;
            pipeline.FindProperty("m_SoftShadowsSupported").boolValue = true;
            pipeline.FindProperty("m_MainLightShadowmapResolution").intValue = 4096;
            pipeline.FindProperty("m_ShadowCascadeCount").intValue = 4;
            pipeline.FindProperty("m_ShadowDistance").floatValue = 55;
            pipeline.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("PHASE01_VILLAGE_INTEGRATED");
        }

        static Color ColorOf(string hex)
        { return ColorUtility.TryParseHtmlString(hex, out var result) ? result : Color.white; }
    }
}
