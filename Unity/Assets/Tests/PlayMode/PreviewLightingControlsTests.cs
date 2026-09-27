using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Werewolf.Phase01.Tests
{
    public sealed class PreviewLightingControlsTests
    {
        [UnityTest]
        public IEnumerator SettingsExposeLocalMomentAndDurationWithoutClosingAtLargeText()
        {
            yield return SceneManager.LoadSceneAsync("Campfire");
            yield return null;
            var controls = Object.FindFirstObjectByType<PreviewControls>();
            Assert.That(controls, Is.Not.Null);
            var lightObject = new GameObject("Lighting for preview controls");
            var lighting = lightObject.AddComponent<LightingPreview>();
            lighting.enabled = false;
            controls.Configure(controls.Ring, controls.View, lighting);
            controls.ShowSettings();
            Assert.That(controls.SettingsOpen, Is.True);
            Assert.That(controls.TransitionDurationSeconds, Is.EqualTo(5f));
            var panel = controls.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name == "Réglages de test" && t.GetComponent<Image>() != null);
            Assert.That(panel, Is.Not.Null);
            var captions = panel.GetComponentsInChildren<Button>().Select(b => b.name).ToArray();
            foreach (var caption in new[] { "Jour", "Nuit", "2 s", "5 s", "10 s" })
                Assert.That(captions, Does.Contain(caption));
            Assert.That(controls.TrySetDuration(10f), Is.True);
            Assert.That(controls.TrySetDuration(float.NaN), Is.False);
            Assert.That(controls.TrySetMoment(LightMoment.Night), Is.True);
            Assert.That(lighting.TargetMoment, Is.EqualTo(LightMoment.Night));
            lighting.Tick(5f);
            Assert.That(lighting.IsTransitioning, Is.True, "Selected 10 s duration must reach only midpoint.");
            controls.SetTextScale(1.5f);
            Assert.That(controls.SettingsOpen, Is.True);
            Assert.That(controls.TextScale, Is.EqualTo(1.5f));
            Assert.That(controls.TransitionDurationSeconds, Is.EqualTo(10f));
            Assert.That(controls.TrySetMoment(LightMoment.Day), Is.True);
            Assert.That(lighting.TargetMoment, Is.EqualTo(LightMoment.Day));
            controls.SetTextScale(0f);
            Assert.That(controls.TextScale, Is.EqualTo(1f));
            controls.Resume();
            Assert.That(controls.SettingsOpen, Is.False);
            Object.Destroy(lightObject);
            yield return null;
        }
    }
}
