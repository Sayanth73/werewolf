using System;
using System.Collections.Generic;
using UnityEngine;

namespace Werewolf.Phase01
{
    // Purely visual follower. The original avatar retains the animation, gesture,
    // expression, logical seat, visibility and interaction ownership (plugin 04 §§1–2,4–5).
    [DefaultExecutionOrder(250)]
    public sealed class AlmaAppearance : MonoBehaviour
    {
        struct Bone
        {
            public Transform transform;
            public Quaternion restRootRotation;
            public Vector3 restRootPosition;
        }

        struct Pair
        {
            public Bone source, target;
        }

        static readonly string[] Matched = {
            "Hips", "Chest", "Neck", "Head",
            "Clavicle.R", "UpperArm.R", "LowerArm.R", "Hand.R",
            "Index.01.R", "Index.02.R", "Index.03.R",
            "Middle.01.R", "Middle.02.R", "Middle.03.R",
            "Ring.01.R", "Ring.02.R", "Ring.03.R",
            "Pinky.01.R", "Pinky.02.R", "Pinky.03.R",
            "UpperLeg.L", "LowerLeg.L", "Foot.L", "UpperLeg.R", "LowerLeg.R", "Foot.R"
        };

        // V17 mesh names. The last 30 are bound to Alma:Expression, not the local body.
        static readonly string[] MeshNames = {
            "Alma · Fer", "Alma · Ombre", "Alma · Nuit", "Alma · Indigo", "Alma · Cuir",
            "Alma · Cognac", "Alma · Lacet", "Alma · Talon", "Alma · Or", "Alma · Bleuet",
            "Alma · Lin", "Alma · Creme", "Cou et clavicules", "Alma · Liseron", "Jupon",
            "Alma · Bronze", "Lucioles", "Lucioles.001", "Main et avant-bras",
            "Main et avant-bras.001", "Alma · Ongle", "Phalène.001", "Torchon.001",
            "Masque", "Portrait · Porcelaine", "Portrait · Sépia", "Sourcil droit",
            "Sourcil gauche", "Conjonctive", "Regard · Cercle", "Regard · Iris",
            "Regard · Pupille", "Regard · Éclat", "Paupière", "Liseré inférieur",
            "Ligne des cils", "Pli de paupière", "Lèvre haute", "Muqueuse",
            "Liseré de bouche", "Lèvre basse", "Palais", "Portrait · Dents",
            "Dents basses", "Langue", "Portrait · Charbon", "Portrait · Brun",
            "Portrait · Safran", "Portrait · SafranOmbre", "Portrait · SafranClair",
            "Portrait · Reflet", "Portrait · Acajou", "Portrait · Encre"
        };

        readonly List<Pair> pairs = new List<Pair>();
        Transform source;
        AvatarExpression expression;
        Bone sourceHips, almaHips, sourceSpine, sourceSpineUpper, almaSpine;
        Bone sourceUpperRight, sourceHandRight, almaUpperRight, almaLowerRight, almaHandRight;
        Bone almaIndexRoot, almaIndexTip;
        Vector3 initialLocalPosition;
        Quaternion initialLocalRotation;
        float upperLength, lowerLength;
        bool ready;
        public bool IsReady => ready;

        public static bool TryAttach(GameObject driver, bool localBody)
        {
            if (driver == null || driver.GetComponent<StandingMotion>() == null ||
                driver.GetComponent<AvatarExpression>() == null) return false;
            var prefab = Resources.Load<GameObject>("AlmaDebout");
            if (prefab == null) return false;
            var oldRenderers = driver.GetComponentsInChildren<Renderer>(true);
            var model = Instantiate(prefab, driver.transform, false);
            model.name = "AlmaDebout";
            if (model.GetComponentInChildren<Animator>(true) != null)
            {
                model.SetActive(false);
                Destroy(model);
                Debug.LogError("AlmaDebout must not contain an Animator", driver);
                return false;
            }
            var follower = model.AddComponent<AlmaAppearance>();
            if (!follower.Configure(driver.transform, localBody))
            {
                model.SetActive(false);
                Destroy(model);
                Debug.LogError("AlmaDebout skeleton or V17 surfaces do not match the visual contract", driver);
                return false;
            }
            if (!localBody) model.AddComponent<AlmaBlink>();
            // Do not touch forceRenderingOff: role and recipient visibility own it.
            foreach (var renderer in oldRenderers) if (renderer != null) renderer.enabled = false;
            return true;
        }

        bool Configure(Transform driver, bool localBody)
        {
            source = driver;
            expression = driver.GetComponent<AvatarExpression>();
            initialLocalPosition = transform.localPosition;
            initialLocalRotation = transform.localRotation;
            var renderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (renderers.Length != MeshNames.Length) return false;
            var expected = new HashSet<string>(MeshNames, StringComparer.Ordinal);
            foreach (var renderer in renderers)
                if (!expected.Remove(renderer.name)) return false;
            if (expected.Count != 0) return false;
            var sourceBones = Capture(driver, "", false);
            var targetBones = Capture(transform, "Alma:", true);
            foreach (var name in Matched)
                if (sourceBones.TryGetValue(name, out var from) && targetBones.TryGetValue(name, out var to))
                    pairs.Add(new Pair { source = from, target = to });
            if (!localBody && (!sourceBones.ContainsKey("Chest") || !sourceBones.ContainsKey("Neck") ||
                !sourceBones.ContainsKey("Head"))) return false;
            if (!sourceBones.TryGetValue("Hips", out sourceHips) ||
                !targetBones.TryGetValue("Hips", out almaHips) ||
                !sourceBones.TryGetValue("Spine", out sourceSpine) ||
                !sourceBones.TryGetValue("SpineUpper", out sourceSpineUpper) ||
                !targetBones.TryGetValue("Spine", out almaSpine) ||
                !sourceBones.TryGetValue("UpperArm.R", out sourceUpperRight) ||
                !sourceBones.TryGetValue("Hand.R", out sourceHandRight) ||
                !targetBones.TryGetValue("UpperArm.R", out almaUpperRight) ||
                !targetBones.TryGetValue("LowerArm.R", out almaLowerRight) ||
                !targetBones.TryGetValue("Hand.R", out almaHandRight) ||
                !targetBones.TryGetValue("Index.01.R", out almaIndexRoot) ||
                !targetBones.TryGetValue("Index.03.R", out almaIndexTip)) return false;
            upperLength = Vector3.Distance(almaUpperRight.transform.position, almaLowerRight.transform.position);
            lowerLength = Vector3.Distance(almaLowerRight.transform.position, almaHandRight.transform.position);
            if (upperLength < .01f || lowerLength < .01f) return false;
            foreach (var renderer in renderers)
            {
                if (localBody && (renderer.name == "Cou et clavicules" ||
                    Array.IndexOf(MeshNames, renderer.name) >= 23)) renderer.enabled = false;
            }
            ready = true;
            Follow();
            return true;
        }

        // The skin inverse bind matrices give rest axes independent of the current
        // animation frame. Names alone cannot establish an axis correspondence.
        static Dictionary<string, Bone> Capture(Transform root, string prefix, bool authoredPose)
        {
            var result = new Dictionary<string, Bone>(StringComparer.Ordinal);
            foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (skin.sharedMesh == null) continue;
                var bindposes = skin.sharedMesh.bindposes;
                var bones = skin.bones;
                for (var i = 0; i < Mathf.Min(bindposes.Length, bones.Length); i++)
                {
                    var bone = bones[i];
                    if (bone == null || !bone.name.StartsWith(prefix, StringComparison.Ordinal)) continue;
                    var name = bone.name.Substring(prefix.Length);
                    if (result.ContainsKey(name)) continue;
                    var restWorld = skin.transform.localToWorldMatrix * bindposes[i].inverse;
                    var restRoot = root.worldToLocalMatrix * restWorld;
                    result.Add(name, new Bone { transform = bone,
                        restRootRotation = authoredPose ? Quaternion.Inverse(root.rotation) * bone.rotation : restRoot.rotation,
                        restRootPosition = authoredPose ? root.InverseTransformPoint(bone.position) :
                            new Vector3(restRoot.m03, restRoot.m13, restRoot.m23) });
                }
            }
            return result;
        }

        void LateUpdate()
        {
            if (!ready || source == null) return;
            if (!source.gameObject.activeInHierarchy) { gameObject.SetActive(false); return; }
            Follow();
        }

        void Follow()
        {
            transform.SetLocalPositionAndRotation(initialLocalPosition, initialLocalRotation);
            // World rotations are assigned in hierarchy order. Each source pose
            // is compared with its own bind pose, then applied to Alma's authored
            // rest pose. This preserves the hand-held lantern and hip-side arm.
            Apply(sourceHips, almaHips);
            var pelvisDelta = source.InverseTransformPoint(sourceHips.transform.position) - sourceHips.restRootPosition;
            almaHips.transform.position = transform.TransformPoint(almaHips.restRootPosition + pelvisDelta);
            // The global SpineUpper pose contains both driver Spine and
            // SpineUpper. Applying it once avoids double yaw downstream.
            Apply(sourceSpineUpper, almaSpine);
            foreach (var pair in pairs)
                if (pair.source.transform != sourceHips.transform) Apply(pair.source, pair.target);

            // AvatarExpression has already applied MouthOpen and its authored
            // Point envelope to both driver and Alma descendants this frame.
            var pointWeight = expression != null ? expression.PointWeight : 0f;
            if (pointWeight > 0f) PointRightArm(pointWeight);
        }

        void Apply(Bone from, Bone to)
        {
            // Conjugate the source's rest-space delta into the target's rest axes.
            var sourceCurrent = Quaternion.Inverse(source.rotation) * from.transform.rotation;
            var worldDelta = sourceCurrent * Quaternion.Inverse(from.restRootRotation);
            to.transform.rotation = transform.rotation * worldDelta * to.restRootRotation;
        }

        void PointRightArm(float weight)
        {
            var shoulder = almaUpperRight.transform.position;
            var driverAim = sourceHandRight.transform.position - sourceUpperRight.transform.position;
            if (driverAim.sqrMagnitude < .0001f) return;
            var direction = driverAim.normalized;
            var target = shoulder + direction * (upperLength + lowerLength) * .94f;
            var reach = target - shoulder;
            var distance = Mathf.Clamp(reach.magnitude, Mathf.Abs(upperLength - lowerLength) + .001f,
                upperLength + lowerLength - .001f);
            var along = reach.normalized;
            var pole = Vector3.ProjectOnPlane(-source.up + source.right * .24f, along).normalized;
            if (pole.sqrMagnitude < .001f) pole = Vector3.ProjectOnPlane(source.forward, along).normalized;
            var x = (upperLength * upperLength - lowerLength * lowerLength + distance * distance) / (2 * distance);
            var elbow = shoulder + along * x + pole * Mathf.Sqrt(Mathf.Max(0, upperLength * upperLength - x * x));
            var upperStart = almaUpperRight.transform.localRotation;
            var lowerStart = almaLowerRight.transform.localRotation;
            var upperAxis = almaLowerRight.transform.position - shoulder;
            if (upperAxis.sqrMagnitude > .000001f)
                almaUpperRight.transform.rotation = Quaternion.FromToRotation(upperAxis, elbow - shoulder) * almaUpperRight.transform.rotation;
            var lowerAxis = almaHandRight.transform.position - almaLowerRight.transform.position;
            if (lowerAxis.sqrMagnitude > .000001f)
                almaLowerRight.transform.rotation = Quaternion.FromToRotation(lowerAxis, target - almaLowerRight.transform.position) * almaLowerRight.transform.rotation;
            var upperSolved = almaUpperRight.transform.localRotation;
            var lowerSolved = almaLowerRight.transform.localRotation;
            almaUpperRight.transform.localRotation = Quaternion.Slerp(upperStart, upperSolved, weight);
            almaLowerRight.transform.localRotation = Quaternion.Slerp(lowerStart, lowerSolved, weight);
            var fingerAxis = almaIndexTip.transform.position - almaIndexRoot.transform.position;
            if (fingerAxis.sqrMagnitude > .000001f)
            {
                var alignedHand = Quaternion.FromToRotation(fingerAxis, direction) * almaHandRight.transform.rotation;
                almaHandRight.transform.rotation = Quaternion.Slerp(almaHandRight.transform.rotation, alignedHand, weight);
            }
        }
    }
}
