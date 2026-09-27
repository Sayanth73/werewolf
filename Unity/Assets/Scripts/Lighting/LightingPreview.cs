using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Werewolf.Phase01
{
    public enum LightMoment { Day, Night }

    // Public scenery only. Role visibility remains the responsibility of the game projection.
    [Serializable]
    public struct LightingState
    {
        public float SunElevation;
        public float SunIntensity;
        public Color SunColor;
        public float FillIntensity;
        public Color FillColor;
        public float FireIntensity;
        public Color FireColor;
        public Color AmbientColor;
        public Color FogColor;
        public float FogDensity;
        public Color SkyTop;
        public Color SkyHorizon;
        public Color SkyGround;
        public Color SkySun;
        public float SkySunVisibility;
        public float SkyExposure;

        public static LightingState Day => new LightingState
        {
            SunElevation = 52f, SunIntensity = 1.6f, SunColor = new Color(1f, .91f, .78f),
            FillIntensity = .62f, FillColor = new Color(.68f, .77f, .90f),
            FireIntensity = .65f, FireColor = new Color(1f, .47f, .23f),
            AmbientColor = new Color(.29f, .32f, .37f),
            FogColor = new Color(.46f, .55f, .65f), FogDensity = .008f,
            SkyTop = new Color(.27f, .49f, .73f), SkyHorizon = new Color(.68f, .80f, .90f),
            SkyGround = new Color(.34f, .38f, .43f), SkySun = new Color(1f, .91f, .70f),
            SkySunVisibility = 1f, SkyExposure = 1f
        };
        public static LightingState Night => new LightingState
        {
            SunElevation = -10f, SunIntensity = .015f, SunColor = new Color(.30f, .40f, .64f),
            FillIntensity = .08f, FillColor = new Color(.28f, .38f, .60f),
            FireIntensity = 3.8f, FireColor = new Color(1f, .63f, .34f),
            AmbientColor = new Color(.026f, .039f, .067f),
            FogColor = new Color(.020f, .032f, .061f), FogDensity = .026f,
            SkyTop = new Color(.010f, .020f, .061f), SkyHorizon = new Color(.055f, .080f, .15f),
            SkyGround = new Color(.013f, .020f, .039f), SkySun = new Color(.23f, .32f, .52f),
            SkySunVisibility = 0f, SkyExposure = .72f
        };

        public static LightingState Lerp(LightingState a, LightingState b, float t)
        {
            t = Mathf.Clamp01(t);
            if (t <= 0f) return a;
            if (t >= 1f) return b;
            return new LightingState
            {
                SunElevation = Mathf.LerpUnclamped(a.SunElevation, b.SunElevation, t),
                SunIntensity = Mathf.LerpUnclamped(a.SunIntensity, b.SunIntensity, t),
                SunColor = Color.LerpUnclamped(a.SunColor, b.SunColor, t),
                FillIntensity = Mathf.LerpUnclamped(a.FillIntensity, b.FillIntensity, t),
                FillColor = Color.LerpUnclamped(a.FillColor, b.FillColor, t),
                FireIntensity = Mathf.LerpUnclamped(a.FireIntensity, b.FireIntensity, t),
                FireColor = Color.LerpUnclamped(a.FireColor, b.FireColor, t),
                AmbientColor = Color.LerpUnclamped(a.AmbientColor, b.AmbientColor, t),
                FogColor = Color.LerpUnclamped(a.FogColor, b.FogColor, t),
                FogDensity = Mathf.LerpUnclamped(a.FogDensity, b.FogDensity, t),
                SkyTop = Color.LerpUnclamped(a.SkyTop, b.SkyTop, t),
                SkyHorizon = Color.LerpUnclamped(a.SkyHorizon, b.SkyHorizon, t),
                SkyGround = Color.LerpUnclamped(a.SkyGround, b.SkyGround, t),
                SkySun = Color.LerpUnclamped(a.SkySun, b.SkySun, t),
                SkySunVisibility = Mathf.LerpUnclamped(a.SkySunVisibility, b.SkySunVisibility, t),
                SkyExposure = Mathf.LerpUnclamped(a.SkyExposure, b.SkyExposure, t)
            };
        }

        static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        static bool Finite(Color color) => Finite(color.r) && Finite(color.g) &&
            Finite(color.b) && Finite(color.a);
        public bool IsValid => Finite(SunElevation) && SunElevation >= -90f && SunElevation <= 90f &&
            Finite(SunIntensity) && SunIntensity >= 0f && Finite(SunColor) &&
            Finite(FillIntensity) && FillIntensity >= 0f && Finite(FillColor) &&
            Finite(FireIntensity) && FireIntensity >= 0f && Finite(FireColor) &&
            Finite(AmbientColor) && Finite(FogColor) && Finite(FogDensity) && FogDensity >= 0f &&
            Finite(SkyTop) && Finite(SkyHorizon) && Finite(SkyGround) && Finite(SkySun) &&
            Finite(SkySunVisibility) && SkySunVisibility >= 0f && SkySunVisibility <= 1f &&
            Finite(SkyExposure) && SkyExposure >= 0f;
    }

    public sealed class LightingPreview : MonoBehaviour
    {
        [SerializeField] Light sun;
        [SerializeField] Light fill;
        [SerializeField] Light fire;
        [SerializeField] Material skyMaterial;
        [SerializeField] LightingState day = default;
        [SerializeField] LightingState night = default;

        LightingState current, origin, destination;
        LightMoment targetMoment = LightMoment.Day;
        float elapsed, duration, sunAzimuth;
        bool configured, transitioning, hasCustomPresets, savedSettings;
        Material skyInstance, previousSky;
        Color previousAmbient, previousFogColor;
        float previousFogDensity;
        bool previousFog;
        FogMode previousFogMode;
        AmbientMode previousAmbientMode;

        static readonly int TopId = Shader.PropertyToID("_TopColor");
        static readonly int HorizonId = Shader.PropertyToID("_HorizonColor");
        static readonly int GroundId = Shader.PropertyToID("_GroundColor");
        static readonly int SunColorId = Shader.PropertyToID("_SunColor");
        static readonly int SunDirectionId = Shader.PropertyToID("_SunDirection");
        static readonly int SunVisibilityId = Shader.PropertyToID("_SunVisibility");
        static readonly int ExposureId = Shader.PropertyToID("_Exposure");

        public LightingState CurrentState { get { EnsureInitialized(); return current; } }
        public LightMoment TargetMoment => targetMoment;
        public bool IsTransitioning => transitioning;
        public float TransitionProgress => transitioning && duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;

        void Awake()
        {
            EnsureInitialized();
            if (sun != null || fill != null || fire != null || skyMaterial != null)
                Configure(sun, fill, fire, skyMaterial);
        }

        void EnsureInitialized()
        {
            if (configured) return;
            if (!hasCustomPresets && day.SunIntensity == 0f && night.FireIntensity == 0f)
            { day = LightingState.Day; night = LightingState.Night; }
            if (!day.IsValid || !night.IsValid)
                throw new InvalidOperationException("Lighting presets must contain finite, valid values.");
            current = day;
            configured = true;
        }

        public void SetPresets(LightingState dayState, LightingState nightState)
        {
            if (!dayState.IsValid || !nightState.IsValid)
                throw new ArgumentException("Lighting presets must contain finite, valid values.");
            EnsureInitialized();
            day = dayState; night = nightState; hasCustomPresets = true;
            if (!transitioning)
            { current = targetMoment == LightMoment.Day ? day : night; Apply(); }
        }

        public void Configure(Light sunLight, Light fillLight, Light fireLight, Material sky)
        {
            EnsureInitialized();
            if (!savedSettings)
            {
                previousSky = RenderSettings.skybox;
                previousAmbient = RenderSettings.ambientLight;
                previousAmbientMode = RenderSettings.ambientMode;
                previousFog = RenderSettings.fog;
                previousFogMode = RenderSettings.fogMode;
                previousFogColor = RenderSettings.fogColor;
                previousFogDensity = RenderSettings.fogDensity;
                savedSettings = true;
            }
            ReleaseSkyInstance();
            sun = sunLight; fill = fillLight; fire = fireLight; skyMaterial = sky;
            if (sun != null) sunAzimuth = sun.transform.eulerAngles.y;
            skyInstance = sky != null ? new Material(sky) { name = sky.name + " (runtime lighting)" } : null;
            if (skyInstance != null) RenderSettings.skybox = skyInstance;
            Apply();
        }

        public void SetNight(bool isNight, float seconds = 5f) =>
            TransitionTo(isNight ? LightMoment.Night : LightMoment.Day, seconds);

        public void TransitionTo(LightMoment target, float seconds)
        {
            if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < 0f)
                throw new ArgumentOutOfRangeException(nameof(seconds));
            if (target != LightMoment.Day && target != LightMoment.Night)
                throw new ArgumentOutOfRangeException(nameof(target));
            EnsureInitialized();
            if (target == targetMoment && transitioning && seconds > 0f) return;
            if (target == targetMoment && !transitioning && seconds > 0f) return;
            origin = current;
            destination = target == LightMoment.Day ? day : night;
            targetMoment = target;
            duration = seconds; elapsed = 0f;
            transitioning = seconds > 0f;
            if (!transitioning) { current = destination; Apply(); }
        }

        public void Tick(float deltaSeconds)
        {
            if (float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds) || deltaSeconds < 0f)
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
            if (!transitioning) return;
            elapsed = Mathf.Min(duration, elapsed + deltaSeconds);
            var t = duration <= 0f ? 1f : elapsed / duration;
            // Smoothstep has zero velocity at both ends and remains continuous on interruption.
            current = t >= 1f ? destination : LightingState.Lerp(origin, destination, t * t * (3f - 2f * t));
            if (t >= 1f) transitioning = false;
            Apply();
        }

        void Update() => Tick(Time.unscaledDeltaTime);

        void Apply()
        {
            if (!savedSettings) return;
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(current.SunElevation, sunAzimuth, 0f);
                sun.intensity = current.SunIntensity; sun.color = current.SunColor;
            }
            if (fill != null) { fill.intensity = current.FillIntensity; fill.color = current.FillColor; }
            if (fire != null) { fire.intensity = current.FireIntensity; fire.color = current.FireColor; }
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = current.AmbientColor;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = current.FogColor;
            RenderSettings.fogDensity = current.FogDensity;
            if (skyInstance == null) return;
            if (skyInstance.HasProperty(TopId)) skyInstance.SetColor(TopId, current.SkyTop);
            if (skyInstance.HasProperty(HorizonId)) skyInstance.SetColor(HorizonId, current.SkyHorizon);
            if (skyInstance.HasProperty(GroundId)) skyInstance.SetColor(GroundId, current.SkyGround);
            if (skyInstance.HasProperty(SunColorId)) skyInstance.SetColor(SunColorId, current.SkySun);
            if (skyInstance.HasProperty(SunVisibilityId)) skyInstance.SetFloat(SunVisibilityId, current.SkySunVisibility);
            if (skyInstance.HasProperty(ExposureId)) skyInstance.SetFloat(ExposureId, current.SkyExposure);
            if (skyInstance.HasProperty(SunDirectionId))
            {
                var direction = sun != null ? -sun.transform.forward :
                    Quaternion.Euler(current.SunElevation, sunAzimuth, 0f) * Vector3.back;
                skyInstance.SetVector(SunDirectionId, new Vector4(direction.x, direction.y, direction.z, 0f));
            }
        }

        void OnDestroy()
        {
            if (!savedSettings) return;
            if (skyInstance != null && RenderSettings.skybox == skyInstance)
                RenderSettings.skybox = previousSky;
            RenderSettings.ambientMode = previousAmbientMode;
            RenderSettings.ambientLight = previousAmbient;
            RenderSettings.fog = previousFog;
            RenderSettings.fogMode = previousFogMode;
            RenderSettings.fogColor = previousFogColor;
            RenderSettings.fogDensity = previousFogDensity;
            ReleaseSkyInstance();
        }

        void ReleaseSkyInstance()
        {
            if (skyInstance == null) return;
            if (Application.isPlaying) Destroy(skyInstance);
            else DestroyImmediate(skyInstance);
            skyInstance = null;
        }
    }
}
