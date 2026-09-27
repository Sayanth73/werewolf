using System;
using NUnit.Framework;
using UnityEngine;
using Werewolf.Phase01;

namespace Werewolf.Phase01.Tests
{
    public sealed class LightingTransitionTests
    {
        GameObject holder;
        LightingPreview lighting;

        [SetUp]
        public void SetUp()
        {
            holder = new GameObject("Lighting under test");
            lighting = holder.AddComponent<LightingPreview>();
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(holder);

        [Test]
        public void EditorReconfigurationReleasesOnlyItsTemporarySky()
        {
            var source = new Material(Shader.Find("Werewolf/VillageSky"));
            try
            {
                lighting.Configure(null, null, null, source);
                var first = RenderSettings.skybox;
                lighting.Configure(null, null, null, source);
                Assert.That(first == null, Is.True);
                Assert.That(source != null, Is.True);
                UnityEngine.Object.DestroyImmediate(holder);
                holder = null;
                Assert.That(source != null, Is.True);
            }
            finally { UnityEngine.Object.DestroyImmediate(source); }
        }

        [Test]
        public void DuskAndDawnReachExactEndpointsAndFractionalTicksAccumulate()
        {
            var day = lighting.CurrentState;
            lighting.TransitionTo(LightMoment.Night, 5f);
            lighting.Tick(2f);
            Assert.That(lighting.CurrentState.SunIntensity, Is.LessThan(day.SunIntensity));
            Assert.That(lighting.CurrentState.FireIntensity, Is.GreaterThan(day.FireIntensity));
            lighting.Tick(3f);
            Assert.That(lighting.CurrentState.SunIntensity, Is.EqualTo(LightingState.Night.SunIntensity));
            Assert.That(lighting.IsTransitioning, Is.False);
            lighting.TransitionTo(LightMoment.Day, 5f);
            lighting.Tick(5f);
            Assert.That(lighting.CurrentState.SunIntensity, Is.EqualTo(day.SunIntensity));
            Assert.That(lighting.CurrentState.SkyTop, Is.EqualTo(day.SkyTop));
        }

        [Test]
        public void ReversingStartsAtDisplayedStateAndRepeatedTargetDoesNotRestart()
        {
            lighting.TransitionTo(LightMoment.Night, 5f);
            lighting.Tick(2f);
            var shown = lighting.CurrentState;
            var progress = lighting.TransitionProgress;
            lighting.TransitionTo(LightMoment.Night, 5f);
            Assert.That(lighting.TransitionProgress, Is.EqualTo(progress));
            lighting.TransitionTo(LightMoment.Day, 5f);
            Assert.That(lighting.CurrentState.SunIntensity, Is.EqualTo(shown.SunIntensity));
            Assert.That(lighting.CurrentState.SkyTop, Is.EqualTo(shown.SkyTop));
            lighting.Tick(5f);
            Assert.That(lighting.CurrentState.SunIntensity, Is.EqualTo(LightingState.Day.SunIntensity));
        }

        [Test]
        public void ZeroDurationAppliesImmediatelyAndInvalidInputsNeverMutate()
        {
            lighting.TransitionTo(LightMoment.Night, 5f);
            lighting.Tick(1f);
            lighting.TransitionTo(LightMoment.Night, 0f);
            Assert.That(lighting.CurrentState.SunIntensity, Is.EqualTo(LightingState.Night.SunIntensity));
            Assert.That(lighting.IsTransitioning, Is.False);
            var state = lighting.CurrentState;
            foreach (var invalid in new[] { -1f, float.NaN, float.PositiveInfinity, float.NegativeInfinity })
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => lighting.TransitionTo(LightMoment.Day, invalid));
                Assert.Throws<ArgumentOutOfRangeException>(() => lighting.Tick(invalid));
                Assert.That(lighting.CurrentState.SunIntensity, Is.EqualTo(state.SunIntensity));
                Assert.That(lighting.TargetMoment, Is.EqualTo(LightMoment.Night));
            }
        }
    }
}
