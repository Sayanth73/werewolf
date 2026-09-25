using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Werewolf.Phase01.Tests
{
    public class PreviewControlsTests
    {
        [UnityTest]
        public IEnumerator MenusReleasePointerAndRejectInvalidCount()
        {
            yield return SceneManager.LoadSceneAsync("Campfire");
            yield return null;
            var controls = Object.FindFirstObjectByType<PreviewControls>();
            Assert.IsNotNull(controls);
            controls.ShowSettings();
            Assert.IsTrue(controls.SettingsOpen);
            Assert.IsFalse(controls.View.InputCaptured);
            Assert.IsFalse(controls.View.TryRecapturePointer());
            Assert.IsFalse(controls.TrySetCount(13));
            Assert.AreEqual(6, controls.Ring.Seats.Count);
            Assert.IsTrue(controls.TrySetCount(12));
            Assert.AreEqual(12, controls.Ring.Seats.Count);
            controls.ShowPause();
            Assert.IsTrue(controls.PauseOpen);
            Assert.IsFalse(controls.SettingsOpen);
            controls.Resume();
            Assert.IsFalse(controls.PauseOpen);
            Assert.IsTrue(controls.View.InputCaptured);
        }
    }
}
