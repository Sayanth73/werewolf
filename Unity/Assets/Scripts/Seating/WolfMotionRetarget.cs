using System;
using System.Collections.Generic;
using UnityEngine;

namespace Werewolf.Phase01
{
    /// <summary>
    /// Visual-only follower. The hidden villager remains the authoritative animation,
    /// expression, seat and interaction target (reference-plugin/04 §§1–2,5,8).
    /// </summary>
    [DefaultExecutionOrder(300)]
    public sealed class WolfMotionRetarget : MonoBehaviour
    {
        struct Bone
        {
            public Transform transform;
            public Quaternion restLocalRotation;
            public Vector3 restRootPosition;
        }
        struct Pair { public Bone source, secondSource, target; public bool hasSecondSource; }
        sealed class Leg
        {
            public Bone upper, lower, hock, foot, sourceFoot;
            public float thigh, shin;
            public Vector3 hockToFoot;
            public Vector3 targetFoot;
        }
        static readonly string[] Matched = {
            "Hips", "Chest", "Neck", "Head", "UpperArm.L", "LowerArm.L", "Hand.L",
            "UpperArm.R", "LowerArm.R", "Hand.R", "UpperLeg.L", "LowerLeg.L",
            "UpperLeg.R", "LowerLeg.R", "Foot.L", "Foot.R"
        };
        readonly List<Pair> pairs = new();
        readonly List<(SkinnedMeshRenderer renderer, int index)> mouths = new();
        readonly Leg[] legs = new Leg[2];
        Transform source;
        AvatarExpression expression;
        Bone sourceHips, wolfHips;
        bool ready;
        public bool IsReady => ready;
        public Transform Source => source;
        public Vector3 ActualFoot(int index) => legs[index].foot.transform.position;
        public Vector3 TargetFoot(int index) => legs[index].targetFoot;

        public bool Configure(GameObject villager)
        {
            ready = false; pairs.Clear(); mouths.Clear();
            if (villager == null || villager.transform.parent != transform.parent) return false;
            source = villager.transform;
            expression = villager.GetComponent<AvatarExpression>();
            var sourceBones = Capture(source);
            var wolfBones = Capture(transform);
            if (sourceBones.Count == 0 || wolfBones.Count == 0) return false;
            if (!sourceBones.TryGetValue("Hips", out sourceHips) ||
                !wolfBones.TryGetValue("Hips", out wolfHips)) return false;
            foreach (var name in Matched)
                if (sourceBones.TryGetValue(name, out var from) && wolfBones.TryGetValue(name, out var to))
                    pairs.Add(new Pair { source = from, target = to });
            if (sourceBones.TryGetValue("Spine", out var spineSource) &&
                sourceBones.TryGetValue("SpineUpper", out var upperSpineSource) &&
                wolfBones.TryGetValue("Spine", out var spineWolf))
                pairs.Add(new Pair { source = spineSource, secondSource = upperSpineSource,
                    hasSecondSource = true, target = spineWolf });
            foreach (var side in new[] { ".L", ".R" })
            foreach (var digit in new[] { "Thumb", "Index", "Middle", "Ring" })
            {
                var numbered = digit + ".01" + side;
                var claw = "Claw" + (digit == "Thumb" ? 1 : digit == "Index" ? 2 : digit == "Middle" ? 3 : 4) + side;
                if (sourceBones.TryGetValue(numbered, out var from) && wolfBones.TryGetValue(claw, out var to))
                    pairs.Add(new Pair { source = from, target = to });
            }
            for (var i = 0; i < 2; i++)
            {
                var side = i == 0 ? ".L" : ".R";
                if (!wolfBones.TryGetValue("UpperLeg" + side, out var upper) ||
                    !wolfBones.TryGetValue("LowerLeg" + side, out var lower) ||
                    !wolfBones.TryGetValue("Hock" + side, out var hock) ||
                    !wolfBones.TryGetValue("Foot" + side, out var foot) ||
                    !sourceBones.TryGetValue("Foot" + side, out var sourceFoot)) return false;
                legs[i] = new Leg { upper = upper, lower = lower, hock = hock,
                    foot = foot, sourceFoot = sourceFoot,
                    thigh = Vector3.Distance(upper.restRootPosition, lower.restRootPosition),
                    shin = Vector3.Distance(lower.restRootPosition, hock.restRootPosition),
                    hockToFoot = foot.restRootPosition - hock.restRootPosition };
            }
            foreach (var renderer in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (renderer.sharedMesh == null) continue;
                for (var i = 0; i < renderer.sharedMesh.blendShapeCount; i++)
                    if (renderer.sharedMesh.GetBlendShapeName(i).EndsWith("MouthOpen", StringComparison.Ordinal))
                        mouths.Add((renderer, i));
            }
            ready = pairs.Count >= 12 && mouths.Count > 0;
            if (ready) Follow();
            return ready;
        }

        // Bindposes are stable even when this component is added in the middle of a gesture.
        static Dictionary<string, Bone> Capture(Transform root)
        {
            var bind = new Dictionary<Transform, Matrix4x4>();
            foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (skin.sharedMesh == null) continue;
                var matrices = skin.sharedMesh.bindposes;
                var bones = skin.bones;
                for (var i = 0; i < Mathf.Min(matrices.Length, bones.Length); i++)
                    if (bones[i] != null && !bind.ContainsKey(bones[i]))
                        bind.Add(bones[i], skin.transform.localToWorldMatrix * matrices[i].inverse);
            }
            var result = new Dictionary<string, Bone>();
            foreach (var entry in bind)
            {
                var t = entry.Key;
                var world = entry.Value;
                // Unweighted armature container is static; a weighted parent uses its
                // bind matrix. Never infer a weighted parent's rest from its live pose.
                var local = bind.TryGetValue(t.parent, out var parent) ? parent.inverse * world :
                    (t.parent != null ? t.parent.worldToLocalMatrix : root.worldToLocalMatrix) * world;
                result[t.name] = new Bone { transform = t,
                    restLocalRotation = local.rotation,
                    restRootPosition = root.worldToLocalMatrix.MultiplyPoint3x4(world.GetColumn(3)) };
            }
            return result;
        }

        void LateUpdate()
        {
            if (source == null || !source.gameObject.activeInHierarchy) { gameObject.SetActive(false); return; }
            if (ready) Follow();
        }

        public void Follow()
        {
            if (!ready || source == null || !source.gameObject.activeInHierarchy) return;
            transform.SetLocalPositionAndRotation(source.localPosition, source.localRotation);
            transform.localScale = source.localScale;
            foreach (var pair in pairs)
            {
                if (pair.source.transform == null || pair.target.transform == null) continue;
                var delta = Quaternion.Inverse(pair.source.restLocalRotation) * pair.source.transform.localRotation;
                if (pair.hasSecondSource)
                    delta *= Quaternion.Inverse(pair.secondSource.restLocalRotation) * pair.secondSource.transform.localRotation;
                pair.target.transform.localRotation = pair.target.restLocalRotation * delta;
            }
            // FBX armatures can import with a scale-100 container. Apply the
            // driver's pelvis displacement in root space, then let Unity convert
            // through the wolf's own parent scale.
            var sourcePelvisDelta = source.InverseTransformPoint(sourceHips.transform.position) -
                sourceHips.restRootPosition;
            wolfHips.transform.position = transform.TransformPoint(wolfHips.restRootPosition + sourcePelvisDelta);
            foreach (var leg in legs) SolveLeg(leg);
            var opening = expression != null ? expression.MouthOpening * 100f : 0f;
            foreach (var mouth in mouths)
                if (mouth.renderer != null) mouth.renderer.SetBlendShapeWeight(mouth.index, opening);
        }

        void SolveLeg(Leg leg)
        {
            if (leg == null || leg.thigh < .001f || leg.shin < .001f) return;
            leg.hock.transform.localRotation = leg.hock.restLocalRotation;
            // Offset is anchored to the seat, not the turning body. A support foot
            // therefore follows the driver's planted contact without circular slide.
            var restOffset = leg.foot.restRootPosition - leg.sourceFoot.restRootPosition;
            var targetFoot = leg.sourceFoot.transform.position + source.parent.TransformVector(restOffset);
            leg.targetFoot = targetFoot;
            var hockTarget = targetFoot - transform.TransformVector(leg.hockToFoot);
            var hip = leg.upper.transform.position;
            var reach = hockTarget - hip;
            var distance = Mathf.Clamp(reach.magnitude, .001f, leg.thigh + leg.shin - .001f);
            var direction = reach.normalized;
            var x = (leg.thigh * leg.thigh - leg.shin * leg.shin + distance * distance) / (2 * distance);
            var bend = Vector3.ProjectOnPlane(transform.forward, direction).normalized;
            if (bend.sqrMagnitude < .01f) bend = Vector3.ProjectOnPlane(transform.up, direction).normalized;
            var knee = hip + direction * x + bend * Mathf.Sqrt(Mathf.Max(0, leg.thigh * leg.thigh - x * x));
            var upperAxis = leg.lower.transform.position - hip;
            if (upperAxis.sqrMagnitude > .000001f)
                leg.upper.transform.rotation = Quaternion.FromToRotation(upperAxis, knee - hip) * leg.upper.transform.rotation;
            var lowerAxis = leg.hock.transform.position - leg.lower.transform.position;
            if (lowerAxis.sqrMagnitude > .000001f)
                leg.lower.transform.rotation = Quaternion.FromToRotation(lowerAxis, hockTarget - leg.lower.transform.position) * leg.lower.transform.rotation;
            var ankleAxis = leg.foot.transform.position - leg.hock.transform.position;
            if (ankleAxis.sqrMagnitude > .000001f)
                leg.hock.transform.rotation = Quaternion.FromToRotation(ankleAxis, targetFoot - leg.hock.transform.position) * leg.hock.transform.rotation;
        }
    }
}
