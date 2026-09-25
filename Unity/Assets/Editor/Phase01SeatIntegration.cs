using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Werewolf.Phase01.Editor
{
    public static class Phase01SeatIntegration
    {
        [MenuItem("Werewolf/Phase 01/Integrate Seat Ring")]
        public static void Integrate()
        {
            LocalBodyMeshBuilder.Build();
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Campfire.unity", OpenSceneMode.Single);
            Remove("Phase01_Character");
            Remove("Phase01_Bench");
            var oldRing = GameObject.Find("SeatRing");
            if (oldRing != null) UnityEngine.Object.DestroyImmediate(oldRing);
            var ring = new GameObject("SeatRing").AddComponent<SeatRing>();
            var anchor = GameObject.Find("SeatAnchor");
            if (anchor == null) throw new InvalidOperationException("SeatAnchor missing");
            var view = anchor.GetComponentInChildren<SeatedView>();
            var camera = Camera.main;
            if (view == null || camera == null) throw new InvalidOperationException("Seated camera missing");
            camera.cullingMask &= ~(1 << 8); // local external avatar retains full mesh for all other cameras
            camera.fieldOfView = 70;
            camera.nearClipPlane = .025f;
            view.transform.localPosition = new Vector3(0, 1.48f, .16f);
            camera.transform.localPosition = Vector3.zero;
            view.Configure(anchor.transform, camera.transform, null);
            var viewSettings = new SerializedObject(view);
            viewSettings.FindProperty("minPitch").floatValue = -60f;
            viewSettings.FindProperty("maxPitch").floatValue = 58f;
            viewSettings.ApplyModifiedPropertiesWithoutUndo();
            ring.ConfigureReferences(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Bench.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/SeatedVillager.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/LocalBody.prefab"),
                anchor.transform, view);
            var controls = anchor.GetComponent<PreviewControls>() ?? anchor.AddComponent<PreviewControls>();
            controls.Configure(ring, view);
            var ground = GameObject.Find("WORK_GEOMETRY_Ground");
            if (ground != null) ground.transform.localScale = new Vector3(16, 1, 16);
            var fill = GameObject.Find("Phase01_ArtFillLight")?.GetComponent<Light>();
            if (fill != null)
            {
                fill.intensity = 1.55f;
                fill.shadows = LightShadows.Soft;
                fill.shadowStrength = .7f;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("PHASE01_SEAT_RING_INTEGRATED");
        }

        static void Remove(string name)
        {
            var objectInScene = GameObject.Find(name);
            if (objectInScene != null) UnityEngine.Object.DestroyImmediate(objectInScene);
        }
    }
}
