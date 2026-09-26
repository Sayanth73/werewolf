using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Werewolf.Phase01.Tests
{
    public class SeatedViewTests
    {
#if UNITY_EDITOR
        [Test]
        public void LocalBodyMeshSurvivesReloadWithUvWeightsAndBindposes()
        {
            const string assetPath = "Assets/Art/Derived/LocalBody.asset";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/LocalBody.prefab");
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            Assert.IsNotNull(prefab);
            Assert.IsNotNull(mesh);
            Assert.AreSame(mesh, prefab.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh);
            Assert.Greater(mesh.triangles.Length / 3, 10000);
            Assert.AreEqual(mesh.vertexCount, mesh.uv.Length);
            Assert.AreEqual(mesh.vertexCount, mesh.boneWeights.Length);
            Assert.Greater(mesh.bindposes.Length, 40);
            Assert.AreEqual(assetPath, AssetDatabase.GetAssetPath(mesh));
        }
#endif
        [UnityTest]
        public IEnumerator GazeRemainsBoundedAndContinuousBehindWhenAnimatorIsStopped()
        {
            yield return SceneManager.LoadSceneAsync("Campfire");
            yield return null;
            var view = Object.FindFirstObjectByType<SeatedView>();
            var gaze = Object.FindFirstObjectByType<ExternalGaze>();
            Assert.IsNotNull(gaze);
            var animator = gaze.GetComponentInChildren<Animator>();
            animator.enabled = false;
            var neck = System.Array.Find(gaze.GetComponentsInChildren<Transform>(), t => t.name == "Neck");
            var head = System.Array.Find(gaze.GetComponentsInChildren<Transform>(), t => t.name == "Head");
            Assert.IsNotNull(neck);
            Assert.IsNotNull(head);
            view.SetOrientation(0, 0);
            yield return null;
            var neckRest = neck.localRotation;
            var headRest = head.localRotation;
            view.SetOrientation(75, 20);
            for (var i = 0; i < 45; i++) yield return null;
            Assert.That(Mathf.Abs(gaze.AppliedYaw), Is.LessThanOrEqualTo(75.01f));
            Assert.That(Quaternion.Angle(neckRest, neck.localRotation), Is.LessThan(40));
            Assert.That(Quaternion.Angle(headRest, head.localRotation), Is.LessThan(55));
            view.SetOrientation(179, 0);
            for (var i = 0; i < 45; i++) yield return null;
            var nearBack = gaze.AppliedYaw;
            view.SetOrientation(181, 0);
            yield return null;
            Assert.That(Mathf.Abs(nearBack - gaze.AppliedYaw), Is.LessThan(5f));
            Assert.That(Quaternion.Angle(neckRest, neck.localRotation), Is.LessThan(5f));
            Assert.That(Quaternion.Angle(headRest, head.localRotation), Is.LessThan(5f));
        }

        [UnityTest]
        public IEnumerator SelfTargetPitchReturnsOnFirstLookWithoutEyeMovement()
        {
            yield return SceneManager.LoadSceneAsync("Campfire"); yield return null;
            var view = Object.FindFirstObjectByType<SeatedView>();
            var eye = Camera.main.transform.position;
            view.SetSceneTargeting(true);
            view.SetOrientation(0, 70);
            Assert.That(view.Pitch, Is.EqualTo(70).Within(.01f));
            view.SetSceneTargeting(false);
            Assert.That(view.Pitch, Is.EqualTo(70).Within(.01f));
            view.ApplyLook(new Vector2(0, 50));
            Assert.That(view.Pitch, Is.LessThan(70), "The first upward look must be applied");
            var recovered = view.Pitch;
            view.ApplyLook(new Vector2(0, -100));
            Assert.That(view.Pitch, Is.EqualTo(recovered).Within(.01f),
                "Looking farther down cannot extend the old self-target limit");
            Assert.That(Vector3.Distance(eye, Camera.main.transform.position), Is.LessThan(.001f));
        }

        [UnityTest]
        public IEnumerator TwoFullTurnsAndIdleLeaveEyePositionFixed()
        {
            yield return SceneManager.LoadSceneAsync("Campfire");
            yield return null;
            var view = Object.FindFirstObjectByType<SeatedView>();
            Assert.IsNotNull(view);
            var camera = Camera.main.transform;
            var point = camera.position;
            view.SetOrientation(0, 0);
            point = camera.position;
            foreach (var angle in new[] { 90f, 180f, 270f, 360f, 720f, -90f, -180f, -720f })
            {
                view.SetOrientation(angle, 0);
                Assert.That(Vector3.Distance(point, camera.position), Is.LessThan(.001f), "eye orbit at " + angle);
            }
            view.SetOrientation(0, 0);
            view.ApplyLook(new Vector2(6000, 0));
            Assert.Greater(view.Yaw, 720);
            view.ApplyLook(new Vector2(-12000, 0));
            Assert.Less(view.Yaw, -720);
            view.SetOrientation(0, -1000);
            Assert.That(view.Pitch, Is.InRange(-80f, -50f));
            Assert.That(Vector3.Distance(point, camera.position), Is.LessThan(.001f));
            view.SetOrientation(0, 1000);
            Assert.That(view.Pitch, Is.InRange(50f, 85f));
            Assert.That(Vector3.Distance(point, camera.position), Is.LessThan(.001f));
            var yaw = view.Yaw;
            Assert.IsFalse(view.SetOrientation(float.NaN, 0));
            Assert.IsFalse(view.SetOrientation(0, float.PositiveInfinity));
            Assert.AreEqual(yaw, view.Yaw);
            yield return new WaitForSeconds(.2f);
            Assert.That(Vector3.Distance(point, camera.position), Is.LessThan(.001f));
            Assert.AreEqual(yaw, view.Yaw);
        }
    }
}
