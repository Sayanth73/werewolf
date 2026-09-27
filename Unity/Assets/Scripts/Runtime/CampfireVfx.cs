using UnityEngine;
using UnityEngine.Rendering;

namespace Werewolf.Phase01
{
    // Public scenery only: no collider, role data, camera or targeting changes.
    public sealed class CampfireVfx : MonoBehaviour
    {
        public Material flameMaterial, smokeMaterial, emberMaterial;
        public GameObject hearthModel;
        Light oldLight;
        bool oldLightEnabled;
        Light hearthLight;
        LightingPreview lighting;
        float originalIntensity;
        float originalRange;

        void Start()
        {
            if (flameMaterial == null || smokeMaterial == null || emberMaterial == null) return;
            if (hearthModel != null)
            {
                foreach (var mesh in GetComponentsInChildren<MeshRenderer>()) mesh.enabled = false;
                Instantiate(hearthModel, transform, false);
            }
            oldLight = GetComponent<Light>();
            if (oldLight != null)
            {
                oldLightEnabled = oldLight.enabled;
                oldLight.enabled = false;
                var lamp = new GameObject("Flame light");lamp.transform.SetParent(transform,false);
                lamp.transform.localPosition = new Vector3(0,.65f,0);
                hearthLight = lamp.AddComponent<Light>();
                hearthLight.type = LightType.Point;hearthLight.range = oldLight.range;
                originalRange = oldLight.range;
                hearthLight.color = oldLight.color;
            }
            lighting = FindFirstObjectByType<LightingPreview>();
            if (hearthLight != null) originalIntensity = oldLight != null ? oldLight.intensity : hearthLight.intensity;
            // Compact campfire: short tongues stay among the logs instead of forming a tall column.
            var flames = Make("Living flames", flameMaterial, new Vector3(0, .34f, 0), 10, .55f, .95f, .05f, .10f, .26f, .44f);
            var flameShape = flames.shape; flameShape.radius = .20f;
            var main = flames.main;
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(.30f, .44f);
            main.startSizeY = new ParticleSystem.MinMaxCurve(.40f, .62f);
            main.startSizeZ = 1;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1,.9f,.72f,.95f), Color.white);
            var sheet = flames.textureSheetAnimation;
            sheet.enabled = true; sheet.numTilesX = 8; sheet.numTilesY = 8;
            sheet.mode = ParticleSystemAnimationMode.Grid;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0, 1, 1));
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 1f);
            var renderer = flames.GetComponent<ParticleSystemRenderer>();
            renderer.SetActiveVertexStreams(new System.Collections.Generic.List<ParticleSystemVertexStream> {
                ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color,
                ParticleSystemVertexStream.UV, ParticleSystemVertexStream.UV2, ParticleSystemVertexStream.AnimBlend });
            Fade(flames, .0f, 1f, 0f);
            var noise = flames.noise; noise.enabled = true; noise.strength = .035f; noise.frequency = 1.6f; noise.scrollSpeed = .4f;

            var smoke = Make("Thin rising smoke", smokeMaterial, new Vector3(0, .75f, 0), 2.5f, 2, 3.5f, .23f, .38f, .25f, .42f);
            main = smoke.main; main.startColor = new Color(.24f, .23f, .22f, .12f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            Fade(smoke, 0, .7f, 0);
            var size = smoke.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, .65f, 1, 2.8f));
            noise = smoke.noise; noise.enabled = true; noise.strength = .17f; noise.frequency = .7f; noise.scrollSpeed = .2f;
            var drift = smoke.velocityOverLifetime; drift.enabled = true;
            drift.x = .06f; drift.z = .025f;

            var sparks = Make("Rising embers", emberMaterial, new Vector3(0, .28f, 0), 5, .8f, 2.1f, .35f, .85f, .012f, .028f);
            main = sparks.main; main.startColor = new Color(1, .35f, .045f, .85f);
            Fade(sparks, .6f, 1, 0);
            noise = sparks.noise; noise.enabled = true; noise.strength = .15f; noise.frequency = 1.7f;
            var coal = Make("Glowing coal bed", emberMaterial, new Vector3(0, .15f, 0), 8, .6f, 1.6f, 0, 0, .035f, .07f);
            main = coal.main; main.startColor = new Color(.9f, .15f, .015f, .65f);
            Fade(coal, 0, 1, 0);
            foreach (var system in GetComponentsInChildren<ParticleSystem>()) system.Play();
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--qa-fire-motion") >= 0)
            {
                var oldVisible = 0;
                foreach (var mesh in GetComponentsInChildren<MeshRenderer>())
                    if (mesh.name.Contains("Fire_Flame") && mesh.enabled) oldVisible++;
                Debug.Log("FIRE_V19_RUNTIME oldVisible=" + oldVisible + " layers=" +
                    GetComponentsInChildren<ParticleSystem>().Length + " colliders=" + GetComponentsInChildren<Collider>().Length);
            }
        }

        ParticleSystem Make(string label, Material material, Vector3 position, float rate,
            float minLife, float maxLife, float minSpeed, float maxSpeed, float minSize, float maxSize)
        {
            var obj = new GameObject(label); obj.transform.SetParent(transform, false);
            obj.transform.localPosition = position;
            // Particle cone points along local Z; turn it upward. Billboards remain camera-facing.
            obj.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            var ps = obj.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.duration = 4; main.prewarm = true;
            main.maxParticles = 80; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(minLife, maxLife);
            main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            var emission = ps.emission; emission.rateOverTime = rate;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 7; shape.radius = .17f;
            var render = ps.GetComponent<ParticleSystemRenderer>(); render.sharedMaterial = material;
            render.renderMode = ParticleSystemRenderMode.Billboard; render.sortMode = ParticleSystemSortMode.Distance;
            render.shadowCastingMode = ShadowCastingMode.Off; render.receiveShadows = false;
            return ps;
        }

        static void Fade(ParticleSystem ps, float first, float middle, float last)
        {
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(first, 0), new GradientAlphaKey(middle, .2f), new GradientAlphaKey(middle * .65f, .65f), new GradientAlphaKey(last, 1) });
            var color = ps.colorOverLifetime; color.enabled = true; color.color = gradient;
        }

        void LateUpdate()
        {
            if (hearthLight == null) return;
            var baseline = lighting != null ? lighting.CurrentState.FireIntensity : originalIntensity;
            var t = Time.time;
            // Signed, continuous noise: irregular breaths without a periodic orbit or hard flashes.
            var breath = Mathf.Clamp((Mathf.PerlinNoise(t * 1.8f, .7f) - .5f) * 3f, -1f, 1f);
            var flutter = Mathf.Clamp((Mathf.PerlinNoise(t * 4.3f, 2.3f) - .5f) * 3f, -1f, 1f);
            var flicker = 1f + .30f * breath + .12f * flutter;
            hearthLight.intensity = baseline * flicker * .65f;
            hearthLight.range = originalRange * (1f + .07f * breath);
            if (lighting != null) hearthLight.color = lighting.CurrentState.FireColor;
            hearthLight.transform.localPosition = new Vector3(
                .24f * (Mathf.PerlinNoise(t * 1.1f, 8.2f) - .5f) * 2f,
                .56f + .10f * breath,
                .24f * (Mathf.PerlinNoise(3.9f, t * 1.4f) - .5f) * 2f);
        }
        void OnDisable()
        {
            if (hearthLight != null) hearthLight.enabled = false;
            if (oldLight != null) oldLight.enabled = oldLightEnabled;
        }
    }
}
