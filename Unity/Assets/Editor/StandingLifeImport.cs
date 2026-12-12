using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Werewolf.Phase01.Editor
{
    // Reference: docs/reference-plugin/04-visibilite-chats-et-interactions.md §§1, 2, 5.
    // This neutral visual asset conveys no private role information and no locomotion.
    public static class StandingLifeImport
    {
        [Serializable] sealed class MouthMaterialSpec { public string name; public float[] color; public float smoothness; public string texture; }
        [Serializable] sealed class MouthContract { public MouthMaterialSpec[] materialSlots; }
        const string MouthContractPath = "../art/blender/face-retopology-v04/mouth-contract.json";
        const string ModelPath = "Assets/Art/Exports/StandingCharacter/character-standing.fbx";
        const string MaterialPath = "Assets/Art/Materials/Villageois fourni - URP.mat";
        const string ControllerPath = "Assets/Art/StandingVillager.controller";
        const string ExternalPath = "Assets/Resources/StandingVillager.prefab";
        const string BodyPath = "Assets/Resources/StandingBody.prefab";
        const string MeshPath = "Assets/Art/Derived/StandingBody.asset";

        [MenuItem("Werewolf/Phase 01/Import Standing Life")]
        public static void Integrate()
        {
            if (!File.Exists(ModelPath)) throw new FileNotFoundException(ModelPath);
            Directory.CreateDirectory("Assets/Resources");
            Directory.CreateDirectory("Assets/Art/Derived");
            AssetDatabase.ImportAsset(ModelPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.importBlendShapes = true;
            // Lip borders may coincide at rest but must remain separate while opening.
            importer.weldVertices = false;
            importer.isReadable = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importBlendShapeNormals = ModelImporterNormals.Import;
            importer.animationCompression = ModelImporterAnimationCompression.Off;
            importer.SaveAndReimport();
            var clips = importer.defaultClipAnimations;
            if (clips.Length != 1)
                throw new InvalidOperationException("Expected one IdleStanding FBX take; found " +
                    string.Join(", ", clips.Select(c => c.name)));
            clips[0].name = "IdleStanding";
            clips[0].loopTime = true;
            clips[0].loopPose = false;
            clips[0].lockRootPositionXZ = true;
            clips[0].lockRootHeightY = true;
            clips[0].lockRootRotation = true;
            importer.clipAnimations = clips;
            importer.SaveAndReimport();

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var assets = AssetDatabase.LoadAllAssetsAtPath(ModelPath);
            var avatar = assets.OfType<Avatar>().FirstOrDefault(a => a.isValid);
            var idle = assets.OfType<AnimationClip>().FirstOrDefault(c =>
                c.name.Contains("IdleStanding") && !c.name.StartsWith("__preview__"));
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (model == null || avatar == null || idle == null || material == null || !idle.isLooping ||
                idle.length < 20 || idle.length > 24)
                throw new InvalidOperationException("Standing model, Generic avatar, 20–24s loop or material missing");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            var machine = controller.layers[0].stateMachine;
            foreach (var state in machine.states.ToArray()) machine.RemoveState(state.state);
            var standing = machine.AddState("IdleStanding");
            standing.motion = idle;
            machine.defaultState = standing;
            var contractPath = "../art/blender/standing-life-v02/animation-contract.json";
            var contract = JsonUtility.FromJson<StandingTurnLibrary>(File.ReadAllText(contractPath));
            if (contract?.turns == null || contract.turns.Length != 4)
                throw new InvalidOperationException("Four authored standing turns required");
            foreach (var turn in contract.turns)
            {
                if (turn.yawKeys == null || turn.yawKeys.Length < 2 ||
                    Mathf.Abs(turn.yawKeys[0].value) > .01f ||
                    Mathf.Abs(turn.Yaw(turn.duration)-turn.angle) > .1f)
                    throw new InvalidOperationException("Turn yaw endpoints disagree with clip: "+turn.state);
                for (var key = 1; key < turn.yawKeys.Length; key++)
                    if (turn.yawKeys[key].time <= turn.yawKeys[key-1].time ||
                        (turn.yawKeys[key].value-turn.yawKeys[key-1].value)*Mathf.Sign(turn.angle) < -.01f)
                        throw new InvalidOperationException("Turn yaw curve reverses: "+turn.state);
                var path = "Assets/Art/Exports/StandingCharacter/"+Path.GetFileName(turn.fbx);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var turnImporter = (ModelImporter)AssetImporter.GetAtPath(path);
                turnImporter.animationType = ModelImporterAnimationType.Generic;
                turnImporter.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                turnImporter.sourceAvatar = avatar;
                turnImporter.importAnimation = true;
                turnImporter.materialImportMode = ModelImporterMaterialImportMode.None;
                turnImporter.animationCompression = ModelImporterAnimationCompression.Off;
                turnImporter.SaveAndReimport();
                var takes = turnImporter.defaultClipAnimations;
                if (takes.Length != 1) throw new InvalidOperationException("One take required: "+path);
                takes[0].name = turn.state;
                takes[0].loopTime = false;
                takes[0].loopPose = false;
                takes[0].lockRootPositionXZ = true;
                takes[0].lockRootHeightY = true;
                takes[0].lockRootRotation = true;
                turnImporter.clipAnimations = takes;
                turnImporter.SaveAndReimport();
                var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                    .Single(c => c.name == turn.state);
                if (Mathf.Abs(clip.length-turn.duration) > .05f)
                    throw new InvalidOperationException("Duration mismatch for "+turn.state);
                machine.AddState(turn.state).motion = clip;
            }
            File.Copy(contractPath, "Assets/Resources/StandingTurns.json", true);
            AssetDatabase.ImportAsset("Assets/Resources/StandingTurns.json");
            EditorUtility.SetDirty(controller);

            var external = CreatePrefab(model, avatar, controller, material, ExternalPath, null);
            var sourceSkin = external.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (sourceSkin == null || sourceSkin.sharedMesh == null)
                throw new InvalidOperationException("Standing skinned mesh missing");
            var filtered = MakeBodyMesh(sourceSkin);
            CreatePrefab(model, avatar, controller, material, BodyPath, filtered);
            AssetDatabase.SaveAssets();
            Debug.Log("STANDING_LIFE_INTEGRATED clip=" + idle.name + " duration=" + idle.length +
                " loop=" + idle.isLooping + " bodyTriangles=" + filtered.triangles.Length / 3);
        }

        static GameObject CreatePrefab(GameObject model, Avatar avatar, AnimatorController controller,
            Material material, string path, Mesh bodyMesh)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            try
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
                instance.transform.SetParent(root.transform, false);
                var skins = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if (skins.Length == 0) throw new InvalidOperationException("No skinned mesh in standing FBX");
                foreach (var skin in skins)
                {
                    skin.sharedMaterials = MouthMaterials(material, skin.sharedMesh.subMeshCount);
                    if (bodyMesh != null) skin.sharedMesh = bodyMesh;
                }
                var animator = root.GetComponentInChildren<Animator>(true);
                if (animator == null) animator = instance.AddComponent<Animator>();
                animator.avatar = avatar;
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                return PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        static Material[] MouthMaterials(Material skinMaterial, int count)
        {
            if (!File.Exists(MouthContractPath)) return Enumerable.Repeat(skinMaterial, count).ToArray();
            var contract = JsonUtility.FromJson<MouthContract>(File.ReadAllText(MouthContractPath));
            if (contract?.materialSlots == null || contract.materialSlots.Length != count || contract.materialSlots[0].name != "Skin")
                throw new InvalidOperationException("Mouth material slots do not match the authored contract");
            var materials = new Material[count];
            materials[0] = skinMaterial;
            for (var i = 1; i < count; i++)
            {
                var spec = contract.materialSlots[i];
                if (spec.name != "OralCavity" && spec.name != "Teeth" && spec.name != "Tongue" && spec.name != "Gums" && spec.name != "FaceSkin")
                    throw new InvalidOperationException("Unexpected mouth material: "+spec.name);
                if (spec.color == null || spec.color.Length != 4)
                    throw new InvalidOperationException("Mouth material requires RGBA: "+spec.name);
                var path = "Assets/Art/Materials/Mouth-"+spec.name+".mat";
                var item = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (item == null)
                {
                    item = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    AssetDatabase.CreateAsset(item, path);
                }
                item.name = "Mouth-"+spec.name;
                item.SetColor("_BaseColor", new Color(spec.color[0],spec.color[1],spec.color[2],spec.color[3]));
                item.SetFloat("_Smoothness", Mathf.Clamp01(spec.smoothness));
                item.SetFloat("_Metallic", 0);
                Texture2D texture = null;
                if (!string.IsNullOrEmpty(spec.texture))
                {
                    AssetDatabase.ImportAsset(spec.texture, ImportAssetOptions.ForceSynchronousImport);
                    var textureImporter = (TextureImporter)AssetImporter.GetAtPath(spec.texture);
                    textureImporter.sRGBTexture = true;
                    textureImporter.textureCompression = TextureImporterCompression.Uncompressed;
                    textureImporter.wrapMode = TextureWrapMode.Clamp;
                    textureImporter.SaveAndReimport();
                    texture = AssetDatabase.LoadAssetAtPath<Texture2D>(spec.texture);
                    if (texture == null) throw new InvalidOperationException("Missing face color atlas: "+spec.texture);
                }
                item.SetTexture("_BaseMap", texture);
                EditorUtility.SetDirty(item);
                materials[i] = item;
            }
            File.Copy(MouthContractPath, "Assets/Resources/ArticulatedMouth.json", true);
            AssetDatabase.ImportAsset("Assets/Resources/ArticulatedMouth.json");
            return materials;
        }

        static Mesh MakeBodyMesh(SkinnedMeshRenderer skin)
        {
            var source = skin.sharedMesh;
            var weights = source.boneWeights;
            var allowed = skin.bones.Select(b =>
                b.name.Contains("Arm") || b.name.Contains("Hand") ||
                b.name.Contains("Leg") || b.name.Contains("Foot") ||
                b.name.Contains("Toes") || b.name.Contains("Thumb") ||
                b.name.Contains("Index") || b.name.Contains("Middle") ||
                b.name.Contains("Ring") || b.name.Contains("Pinky") ||
                b.name == "Hips" || b.name == "Spine").ToArray();
            var mesh = UnityEngine.Object.Instantiate(source);
            mesh.name = "StandingBody_ArmsLegs_" + source.name;
            var retained = 0;
            for (var submesh = 0; submesh < source.subMeshCount; submesh++)
            {
                var triangles = source.GetTriangles(submesh);
                var kept = new List<int>(triangles.Length / 2);
                for (var t = 0; t < triangles.Length; t += 3)
                {
                    if (!Part(weights[triangles[t]], allowed) ||
                        !Part(weights[triangles[t + 1]], allowed) ||
                        !Part(weights[triangles[t + 2]], allowed)) continue;
                    kept.Add(triangles[t]); kept.Add(triangles[t + 1]); kept.Add(triangles[t + 2]);
                }
                retained += kept.Count / 3;
                mesh.SetTriangles(kept, submesh, false);
            }
            if (retained < 1000) throw new InvalidOperationException("Standing body mesh too sparse: " + retained);
            mesh.bounds = source.bounds;
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (existing == null) AssetDatabase.CreateAsset(mesh, MeshPath);
            else
            {
                EditorUtility.CopySerialized(mesh, existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                mesh = existing;
                EditorUtility.SetDirty(mesh);
            }
            return mesh;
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
