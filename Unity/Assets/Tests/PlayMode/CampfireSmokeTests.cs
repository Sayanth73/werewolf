using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Werewolf.Phase01.Tests
{
    public class CampfireSmokeTests
    {
        [UnityTest]
        public IEnumerator CampfireSceneOpensWithAnActiveCamera()
        {
            const string path = "Assets/Scenes/Campfire.unity";
            Assert.GreaterOrEqual(SceneUtility.GetBuildIndexByScenePath(path), 0,
                "Campfire scene missing from Player build settings");

            yield return SceneManager.LoadSceneAsync("Campfire", LoadSceneMode.Single);
            yield return null;

            Assert.AreEqual("Campfire", SceneManager.GetActiveScene().name);
            Assert.IsNotNull(Camera.main, "Campfire must contain an active MainCamera");
            var camera = Camera.main;
            var view = camera.transform.parent.GetComponent("SeatedView");
            Assert.IsNotNull(view, "SeatedView missing from the camera pivot");
            var anchorPosition = camera.transform.root.position;
            var cameraPosition = camera.transform.position;
            var yaw = (float)view.GetType().GetProperty("Yaw").GetValue(view);
            var pitch = (float)view.GetType().GetProperty("Pitch").GetValue(view);
            view.GetType().GetMethod("ApplyLook").Invoke(view, new object[] { new Vector2(50, 20) });
            Assert.AreNotEqual(yaw, (float)view.GetType().GetProperty("Yaw").GetValue(view));
            Assert.AreNotEqual(pitch, (float)view.GetType().GetProperty("Pitch").GetValue(view));
            Assert.That(Vector3.Distance(anchorPosition, camera.transform.root.position), Is.LessThan(0.0001f));
            Assert.That(Vector3.Distance(cameraPosition, camera.transform.position), Is.LessThan(0.0001f));
            view.GetType().GetMethod("ApplyLook").Invoke(view, new object[] { new Vector2(3000, -3000) });
            Assert.Greater((float)view.GetType().GetProperty("Yaw").GetValue(view), 360f);
            Assert.LessOrEqual((float)view.GetType().GetProperty("Pitch").GetValue(view), 80f);
            view.GetType().GetMethod("SetInputCaptured").Invoke(view, new object[] { false });
            Assert.IsFalse((bool)view.GetType().GetProperty("InputCaptured").GetValue(view));
            Assert.IsTrue(camera.enabled && camera.gameObject.activeInHierarchy);
        }
    }
}
