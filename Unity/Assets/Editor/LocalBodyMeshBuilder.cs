using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Werewolf.Phase01.Editor
{
    public static class LocalBodyMeshBuilder
    {
        const string CharacterPath = "Assets/Art/Exports/Character/character-seated.fbx";
        const string MeshPath = "Assets/Art/Derived/LocalBody.asset";
        const string PrefabPath = "Assets/Prefabs/LocalBody.prefab";

        [MenuItem("Werewolf/Phase 01/Build Local Body Mesh")]
        public static void Build()
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(CharacterPath);
            if (importer == null) throw new InvalidOperationException("Character FBX importer missing");
            if (!importer.isReadable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
            }
            var external = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/SeatedVillager.prefab");
            if (external == null) throw new InvalidOperationException("SeatedVillager prefab missing");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(external);
            try
            {
                var skin = instance.GetComponentInChildren<SkinnedMeshRenderer>();
                if (skin == null || skin.sharedMesh == null) throw new InvalidOperationException("Skinned mesh missing");
                var source = skin.sharedMesh;
                var weights = source.boneWeights;
                var allowed = skin.bones.Select(b => b.name).Select(name =>
                    name.Contains("Arm") || name.Contains("Hand") || name.Contains("Leg") ||
                    name.Contains("Foot") || name.Contains("Toes") || name.Contains("Thumb") ||
                    name.Contains("Index") || name.Contains("Middle") || name.Contains("Ring") ||
                    name.Contains("Pinky") || name == "Hips" || name == "Spine").ToArray();
                var mesh = UnityEngine.Object.Instantiate(source);
                mesh.name = "LocalBody_ArmsLegs_" + source.name;
                var retained = 0;
                for (var submesh = 0; submesh < source.subMeshCount; submesh++)
                {
                    var triangles = source.GetTriangles(submesh);
                    var kept = new System.Collections.Generic.List<int>(triangles.Length / 2);
                    for (var t = 0; t < triangles.Length; t += 3)
                    {
                        if (!Part(weights[triangles[t]], allowed) || !Part(weights[triangles[t + 1]], allowed) ||
                            !Part(weights[triangles[t + 2]], allowed)) continue;
                        kept.Add(triangles[t]); kept.Add(triangles[t + 1]); kept.Add(triangles[t + 2]);
                    }
                    retained += kept.Count / 3;
                    mesh.SetTriangles(kept, submesh, false);
                }
                if (retained < 1000) throw new InvalidOperationException("Local body mesh too sparse: " + retained);
                mesh.bounds = source.bounds;
                Directory.CreateDirectory("Assets/Art/Derived");
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
                if (existing == null) AssetDatabase.CreateAsset(mesh, MeshPath);
                else
                {
                    EditorUtility.CopySerialized(mesh, existing);
                    UnityEngine.Object.DestroyImmediate(mesh);
                    mesh = existing;
                    EditorUtility.SetDirty(mesh);
                }
                skin.sharedMesh = mesh;
                foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
                {
                    renderer.gameObject.layer = 9;
                    if (renderer != skin) renderer.enabled = false;
                }
                instance.name = "LocalBody";
                instance.AddComponent<LocalBodyView>();
                PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"LOCAL_BODY_MESH sourceTriangles={source.triangles.Length / 3} retainedTriangles={retained} " +
                    $"vertices={mesh.vertexCount} bones={skin.bones.Length} bindposes={mesh.bindposes.Length} uv={mesh.uv.Length}");
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }

        static bool Part(BoneWeight weight, bool[] allowed)
        {
            var score = 0f;
            if (allowed[weight.boneIndex0]) score += weight.weight0;
            if (allowed[weight.boneIndex1]) score += weight.weight1;
            if (allowed[weight.boneIndex2]) score += weight.weight2;
            if (allowed[weight.boneIndex3]) score += weight.weight3;
            return score > .78f;
        }
    }
}
