using System;
using System.Collections.Generic;
using UnityEngine;
using Werewolf.Multiplayer;

namespace Werewolf.Phase01
{
    // Ref04 §§1–2,5,8: cosmetic only. Caller owns visibility/audio permission.
    // Runs after StandingMotion's fresh base pose, never changes the logical station.
    [DefaultExecutionOrder(200)]
    public sealed class AvatarExpression : MonoBehaviour
    {
        readonly List<(SkinnedMeshRenderer renderer, int index)> mouths = new();
        readonly List<(Transform bone, Vector3 axis, float angle)> curledFingers = new();
        Transform head, neck, upper, lower, hand, indexRoot, indexTip;
        float requestedSpeech, opening, gestureTime, yaw, pitch;
        GestureKind gesture;
        bool initialized;
        public float MouthOpening => opening;
        public bool HasMouth => mouths.Count > 0;
        public bool IsGesturing => gesture != 0;
        public GestureKind ActiveGesture => gesture;
        public float PointWeight { get; private set; }
        public void SetSpeech(float level) => requestedSpeech = float.IsFinite(level) ? Mathf.Clamp01(level) : 0;
        public void PlayGesture(GestureKind kind, float lookYaw, float lookPitch)
        {
            if (kind < GestureKind.Point || kind > GestureKind.Shake || !float.IsFinite(lookYaw) || !float.IsFinite(lookPitch)) return;
            gesture = kind; gestureTime = 0; PointWeight = 0; yaw = lookYaw; pitch = Mathf.Clamp(lookPitch, -30, 30);
        }
        public void Clear()
        {
            requestedSpeech = opening = 0; gesture = 0; gestureTime = 0; PointWeight = 0;
            foreach (var item in mouths) if (item.renderer != null) item.renderer.SetBlendShapeWeight(item.index, 0);
        }
        void OnDisable() => Clear();
        void Initialize()
        {
            foreach (var renderer in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (renderer.sharedMesh == null) continue;
                for (var i = 0; i < renderer.sharedMesh.blendShapeCount; i++)
                    if (renderer.sharedMesh.GetBlendShapeName(i).EndsWith("MouthOpen", StringComparison.Ordinal)) mouths.Add((renderer, i));
            }
            foreach (var bone in GetComponentsInChildren<Transform>(true))
            {
                switch (bone.name)
                {
                    case "Head": head=bone; break; case "Neck": neck=bone; break;
                    case "UpperArm.R": upper=bone; break; case "LowerArm.R": lower=bone; break;
                    case "Hand.R": hand=bone; break; case "Index.01.R": indexRoot=bone; break;
                    case "Index.03.R": indexTip=bone; break;
                }
                if (bone.name.EndsWith(".R", StringComparison.Ordinal) &&
                    (bone.name.StartsWith("Middle.") || bone.name.StartsWith("Ring.") || bone.name.StartsWith("Pinky."))) {
                    var tip = bone.childCount > 0 ? bone.GetChild(0).position : bone.position+(bone.position-bone.parent.position);
                    var inward = transform.parent.position-bone.position; inward.y=0;
                    var axis = Vector3.Cross(tip-bone.position, inward.normalized).normalized;
                    curledFingers.Add((bone, bone.InverseTransformDirection(axis), bone.name.Contains(".01.") ? 55 : bone.name.Contains(".02.") ? 60 : 35));
                }
            }
            initialized = true;
        }
        void LateUpdate()
        {
            if (!initialized) Initialize();
            float dt = Mathf.Min(Time.deltaTime, .1f);
            // Short attack, slightly slower closure: no random flapping when there is no voice.
            opening = Mathf.MoveTowards(opening, requestedSpeech, dt*(requestedSpeech > opening ? 12 : 9));
            foreach (var item in mouths) if (item.renderer != null) item.renderer.SetBlendShapeWeight(item.index, opening*100);
            if (gesture == 0 || head == null) return;
            gestureTime += dt;
            float duration = gesture == GestureKind.Point ? 1.8f : 1.25f;
            float weight = Mathf.SmoothStep(0, 1, gestureTime/.28f)*Mathf.SmoothStep(0, 1, (duration-gestureTime)/.4f);
            if (gestureTime >= duration) { gesture=0; PointWeight=0; return; }
            var anchor = transform.parent;
            if (gesture == GestureKind.Point) { PointWeight=weight; Point(anchor, weight); }
            else
            {
                float oscillation = Mathf.Sin(gestureTime/duration*Mathf.PI*4)*weight;
                var axis = gesture == GestureKind.Nod ? head.right : anchor.up;
                float degrees = oscillation*(gesture == GestureKind.Nod ? 9 : 13);
                if (neck != null) neck.rotation = Quaternion.AngleAxis(degrees*.3f, axis)*neck.rotation;
                head.rotation = Quaternion.AngleAxis(degrees*.7f, axis)*head.rotation;
            }
        }
        void Point(Transform anchor, float weight)
        {
            if (upper == null || lower == null || hand == null) return;
            var motion = GetComponent<StandingMotion>();
            float body = motion != null ? motion.BodyYaw : yaw;
            float aimYaw = body+Mathf.Clamp(Mathf.DeltaAngle(body, yaw), -70, 70);
            Vector3 direction = anchor.TransformDirection(Quaternion.Euler(pitch, aimYaw, 0)*Vector3.forward);
            Vector3 shoulder = upper.position;
            float a = Vector3.Distance(shoulder, lower.position), b = Vector3.Distance(lower.position, hand.position);
            Vector3 target = shoulder+direction*(a+b)*.94f;
            Vector3 delta = target-shoulder;
            float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(a-b)+.001f, a+b-.001f);
            Vector3 along = delta.normalized;
            Vector3 bend = Vector3.ProjectOnPlane(-anchor.up+anchor.right*.24f, along).normalized;
            float x = (a*a-b*b+distance*distance)/(2*distance);
            Vector3 elbow = shoulder+along*x+bend*Mathf.Sqrt(Mathf.Max(0,a*a-x*x));
            var upperStart = upper.localRotation;
            var lowerStart = lower.localRotation;
            upper.rotation = Quaternion.FromToRotation(lower.position-shoulder, elbow-shoulder)*upper.rotation;
            lower.rotation = Quaternion.FromToRotation(hand.position-lower.position, target-lower.position)*lower.rotation;
            var upperSolved = upper.localRotation;
            var lowerSolved = lower.localRotation;
            upper.localRotation = Quaternion.Slerp(upperStart, upperSolved, weight);
            lower.localRotation = Quaternion.Slerp(lowerStart, lowerSolved, weight);
            if (indexRoot != null && indexTip != null)
            {
                var aim = Quaternion.FromToRotation(indexTip.position-indexRoot.position, direction)*hand.rotation;
                hand.rotation = Quaternion.Slerp(hand.rotation, aim, weight);
            }
            foreach (var finger in curledFingers) finger.bone.localRotation *= Quaternion.AngleAxis(finger.angle*weight, finger.axis);
        }
    }
}
