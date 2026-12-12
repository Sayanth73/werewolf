using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Werewolf.Phase01.Editor
{
    public static class SeatedLifeImport
    {
        public static void Integrate()
        {
            const string path = "Assets/Art/Exports/Character/character-seated.fbx";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.loopTime = clip.name.Contains("Idle");
                clip.loopPose = false; // Authored closed seam; don't redistribute contact motion.
                clip.lockRootPositionXZ = true;
                clip.lockRootHeightY = true;
                clip.lockRootRotation = true;
            }
            importer.clipAnimations = clips;
            importer.animationCompression = ModelImporterAnimationCompression.Off;
            importer.SaveAndReimport();
            var idle = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .First(c => c.name.Contains("Idle") && !c.name.StartsWith("__preview__"));
            if (idle.length < 35 || !idle.isLooping) throw new InvalidOperationException("Idle is not a long looping clip");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Art/SeatedVillager.controller");
            controller.layers[0].stateMachine.defaultState.motion = idle;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log("SEATED_LIFE_INTEGRATED duration=" + idle.length + " loop=" + idle.isLooping);
        }
    }
}
