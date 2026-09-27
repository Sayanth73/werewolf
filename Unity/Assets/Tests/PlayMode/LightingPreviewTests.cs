using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Werewolf.Phase01;

namespace Werewolf.Phase01.Tests
{
    public sealed class LightingPreviewTests
    {
        [UnityTest]
        public IEnumerator DayNightChangesSceneLightsFogAndRuntimeSky()
        {
            var shader = Shader.Find("Werewolf/VillageSky");
            Assert.That(shader, Is.Not.Null, "Original village sky shader must be imported.");
            var sourceSky = new Material(shader);
            var sunObject = new GameObject("sun");
            var fillObject = new GameObject("fill");
            var fireObject = new GameObject("fire");
            var controllerObject = new GameObject("lighting");
            var sun = sunObject.AddComponent<Light>(); sun.type = LightType.Directional;
            var fill = fillObject.AddComponent<Light>(); fill.type = LightType.Directional;
            var fire = fireObject.AddComponent<Light>(); fire.type = LightType.Point;
            var controller = controllerObject.AddComponent<LightingPreview>();
            controller.enabled = false; // Advance deterministically with Tick.
            controller.Configure(sun, fill, fire, sourceSky);
            var runtimeSky = RenderSettings.skybox;
            Assert.That(runtimeSky, Is.Not.SameAs(sourceSky));
            var daySun = sun.intensity;
            var dayFill = fill.intensity;
            var dayFire = fire.intensity;
            var dayAmbient = RenderSettings.ambientLight;
            var daySky = runtimeSky.GetColor("_TopColor");
            controller.TransitionTo(LightMoment.Night, 5f);
            controller.Tick(2.5f);
            Assert.That(sun.intensity, Is.LessThan(daySun));
            Assert.That(sun.intensity, Is.GreaterThan(LightingState.Night.SunIntensity));
            Assert.That(runtimeSky.GetColor("_TopColor"), Is.Not.EqualTo(daySky));
            controller.Tick(2.5f);
            Assert.That(sun.intensity, Is.EqualTo(LightingState.Night.SunIntensity));
            Assert.That(fill.intensity, Is.LessThan(dayFill));
            Assert.That(fire.intensity, Is.GreaterThan(dayFire));
            Assert.That(RenderSettings.ambientLight.r, Is.LessThan(dayAmbient.r));
            Assert.That(RenderSettings.fogDensity, Is.EqualTo(LightingState.Night.FogDensity));
            Assert.That(Vector4.Distance(runtimeSky.GetColor("_TopColor"), LightingState.Night.SkyTop), Is.LessThan(.00001f));
            Assert.That(Vector4.Distance(sourceSky.GetColor("_TopColor"), daySky), Is.LessThan(.00001f),
                "Shared sky asset must not be mutated.");
            Object.Destroy(controllerObject);
            Object.Destroy(sunObject);
            Object.Destroy(fillObject);
            Object.Destroy(fireObject);
            Object.Destroy(sourceSky);
            yield return null;
        }
    }
}
