using System;
using System.Collections.Generic;
using UnityEngine;

namespace Werewolf.Phase01
{
    // Cosmetic V17 Replique blink. Ref. plugin 01 §4 and 04 §§1–2,4–5,8:
    // visibility, targeting, identity and communication remain owned by the game.
    [DefaultExecutionOrder(300)]
    public sealed class AlmaBlink : MonoBehaviour
    {
        // Replique, frames 14–23 at 30 fps, read from AlmaDebout.almaglb.
        // The speech pose's Squint/Cheek/EyeWide is gated by eyelid closure so
        // the open-eye rest mesh is untouched. Regard_00 is the closed-eye fix.
        static readonly string[] SurfaceNames = {
            "Conjonctive", "Regard · Cercle", "Regard · Iris", "Regard · Pupille",
            "Regard · Éclat", "Paupière", "Liseré inférieur", "Ligne des cils", "Pli de paupière"
        };
        static readonly string[] ShapeNames = {
            "Blink.L", "Blink.R", "Squint.L", "Squint.R", "Cheek.L", "Cheek.R",
            "EyeWide.L", "EyeWide.R", "Regard_00"
        };
        static readonly float[][] Samples = {
            new[] { 0f, .125f, .861f, 1f, .88525f, .427f, .2073f, .07285f, 0f, 0f },
            new[] { 0f, .068318f, .67833f, 1f, .97955f, .53245f, .26289f, .10389f, .01365f, 0f },
            new[] { .28694f, .27985f, .26432f, .23471f, .19223f, .13814f, .073648f, 0f, 0f, 0f },
            new[] { .28694f, .27985f, .26432f, .23471f, .19223f, .13814f, .073648f, 0f, 0f, 0f },
            new[] { .0056727f, .0043777f, .0029937f, .001531f, 0f, 0f, 0f, 0f, 0f, 0f },
            new[] { .0056727f, .0043777f, .0029937f, .001531f, 0f, 0f, 0f, 0f, 0f, 0f },
            new[] { 0f, 0f, 0f, 0f, 0f, .21042f, .40265f, .57151f, .71185f, .81849f },
            new[] { 0f, 0f, 0f, 0f, 0f, 0f, .15904f, .31424f, .45094f, .56501f },
            new[] { 0f, 0f, 0f, -1f, 0f, 0f, 0f, 0f, 0f, 0f }
        };
        const float Duration = 9f / 30f;

        struct Channel
        {
            public SkinnedMeshRenderer renderer;
            public int index, shape;
            public float rest;
        }

        readonly List<Channel> channels = new List<Channel>();
        uint randomState;
        float untilNext, elapsed;
        bool initialized, blinking;

        public void BlinkNow()
        {
            Initialize();
            if (blinking || channels.Count == 0) return;
            for (int i = 0; i < channels.Count; i++)
            {
                var channel = channels[i];
                if (channel.renderer == null) continue;
                channel.rest = channel.renderer.GetBlendShapeWeight(channel.index);
                channels[i] = channel;
            }
            elapsed = 0f;
            blinking = true;
        }

        public void Clear()
        {
            if (!blinking) return;
            foreach (var channel in channels)
                if (channel.renderer != null)
                    channel.renderer.SetBlendShapeWeight(channel.index, channel.rest);
            blinking = false;
            elapsed = 0f;
        }

        void OnEnable()
        {
            if (randomState == 0) randomState = (uint)GetInstanceID() * 747796405u + 2891336453u;
            untilNext = NextInterval();
        }

        void OnDisable() => Clear();
        void OnDestroy() => Clear();

        void Initialize()
        {
            if (initialized) return;
            initialized = true;
            foreach (var renderer in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (renderer.sharedMesh == null || Array.IndexOf(SurfaceNames, renderer.sharedMesh.name) < 0) continue;
                var mesh = renderer.sharedMesh;
                for (int i = 0; i < mesh.blendShapeCount; i++)
                {
                    int shape = Array.IndexOf(ShapeNames, mesh.GetBlendShapeName(i));
                    if (shape >= 0) channels.Add(new Channel { renderer = renderer, index = i, shape = shape });
                }
            }
        }

        void LateUpdate()
        {
            Initialize();
            float dt = Mathf.Min(Time.deltaTime, .1f);
            if (!blinking)
            {
                untilNext -= dt;
                if (untilNext <= 0f) BlinkNow();
                return;
            }
            elapsed += dt;
            if (elapsed >= Duration)
            {
                Clear();
                untilNext = NextInterval();
                return;
            }
            float frame = elapsed * 30f;
            int key = Mathf.Min((int)frame, 8);
            float fraction = frame - key;
            float closure = Mathf.Max(Sample(0, key, fraction), Sample(1, key, fraction));
            foreach (var channel in channels)
            {
                if (channel.renderer == null) continue;
                float value = Sample(channel.shape, key, fraction);
                float weight = channel.shape < 2
                    ? channel.rest + (100f - channel.rest) * value
                    : channel.rest + 100f * value * closure;
                channel.renderer.SetBlendShapeWeight(channel.index, weight);
            }
        }

        static float Sample(int shape, int key, float fraction) =>
            Mathf.LerpUnclamped(Samples[shape][key], Samples[shape][key + 1], fraction);

        float NextInterval()
        {
            // Per-avatar state; never touches UnityEngine.Random or game state.
            randomState ^= randomState << 13;
            randomState ^= randomState >> 17;
            randomState ^= randomState << 5;
            return 3.2f + (randomState & 0xffff) * (2.3f / 65535f);
        }
    }
}
