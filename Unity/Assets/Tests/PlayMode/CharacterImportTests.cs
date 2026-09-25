using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Werewolf.Phase01.Tests
{
    public class CharacterImportTests
    {
        [UnityTest]
        public IEnumerator SeatedModelHasValidGenericRigAndStableRenderedBounds()
        {
            yield return SceneManager.LoadSceneAsync("Campfire", LoadSceneMode.Single);
            yield return null;
            var ring = Object.FindFirstObjectByType<SeatRing>();
            Assert.IsNotNull(ring);
            var character = ring.LocalSeat.Avatar;
            var bench = ring.LocalSeat.Bench;
            Assert.IsNotNull(character);
            Assert.IsNotNull(bench);
            var animator = character.GetComponentInChildren<Animator>();
            var skin = character.GetComponentInChildren<SkinnedMeshRenderer>();
            Assert.IsNotNull(animator);
            Assert.IsNotNull(animator.avatar);
            Assert.IsTrue(animator.avatar.isValid, "Generic avatar must import correctly");
            Assert.IsNotNull(skin);
            Assert.Greater(skin.bones.Length, 40);
            Assert.IsNotNull(skin.sharedMesh);
            Assert.Greater(skin.sharedMesh.vertexCount, 10000);
            Assert.IsTrue(Finite(skin.bounds));
            Assert.Greater(skin.bounds.size.magnitude, .5f);

#if UNITY_EDITOR
            const string path = "Assets/Art/Exports/Character/character-seated.fbx";
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            Assert.IsNotNull(importer);
            Assert.AreEqual(ModelImporterAnimationType.Generic, importer.animationType);
            var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__")).ToArray();
            Assert.GreaterOrEqual(clips.Length, 5);
            Assert.IsTrue(clips.All(c => c.length > .2f));
            var idle = clips.FirstOrDefault(c => c.name.Contains("Idle"));
            var left = clips.FirstOrDefault(c => c.name.Contains("Regard_Gauche"));
            var right = clips.FirstOrDefault(c => c.name.Contains("Regard_Droite"));
            Assert.IsNotNull(idle);
            Assert.IsNotNull(left);
            Assert.IsNotNull(right);
            animator.enabled = false;
            Quaternion[] middle = null;
            Quaternion[] turnedLeft = null;
            Quaternion[] turnedRight = null;
            foreach (var clip in new[] { idle, left, right })
            {
                clip.SampleAnimation(animator.gameObject, clip.length * .5f);
                Assert.IsTrue(Finite(skin.bounds), "Bounds invalid during " + clip.name);
                Assert.Greater(skin.bounds.size.magnitude, .5f);
                var rotations = skin.bones.Select(b => b.rotation).ToArray();
                if (clip == idle) middle = rotations;
                else if (clip == left) turnedLeft = rotations;
                else turnedRight = rotations;
            }
            Assert.That(MaxAngle(middle, turnedLeft), Is.GreaterThan(5f), "Left gaze clip must move skinned bones");
            Assert.That(MaxAngle(middle, turnedRight), Is.GreaterThan(5f), "Right gaze clip must move skinned bones");
            Assert.That(MaxAngle(turnedLeft, turnedRight), Is.GreaterThan(10f));
            animator.enabled = true;
#endif
            // Scale is not used to disguise a contact error.
            Assert.That(character.transform.localScale, Is.EqualTo(Vector3.one));
            Assert.That(bench.transform.localScale, Is.EqualTo(Vector3.one));
        }

        static bool Finite(Bounds bounds)
        {
            var values = new[] { bounds.center.x, bounds.center.y, bounds.center.z,
                bounds.size.x, bounds.size.y, bounds.size.z };
            return values.All(v => !float.IsNaN(v) && !float.IsInfinity(v));
        }

        static float MaxAngle(Quaternion[] a, Quaternion[] b)
        {
            return a.Zip(b, Quaternion.Angle).Max();
        }
    }
}
