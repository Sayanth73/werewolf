using System;
using System.Collections.Generic;
using UnityEngine;

namespace Werewolf.Phase01
{
    [Serializable] public sealed class StandingTurnLibrary { public StandingTurn[] turns; }
    [Serializable] public sealed class StandingTurn
    {
        public string state, fbx;
        public float angle, duration;
        public StandingSwing[] swings;
        public StandingYawKey[] yawKeys;
        public float Yaw(float time)
        {
            if (yawKeys == null || yawKeys.Length == 0) return 0;
            for (var i = 1; i < yawKeys.Length; i++)
                if (time <= yawKeys[i].time)
                    return Mathf.Lerp(yawKeys[i-1].value, yawKeys[i].value,
                        Mathf.InverseLerp(yawKeys[i-1].time, yawKeys[i].time, time));
            return yawKeys[yawKeys.Length-1].value;
        }
    }
    [Serializable] public sealed class StandingSwing { public int foot; public float start, end; }
    [Serializable] public sealed class StandingYawKey { public float time, value; }

    /// <summary>
    /// Reference 04 §§1–2,5: cosmetic, role-neutral animation around a fixed logical anchor.
    /// Blender authors balance/limbs/contact timing. Unity layers live gaze and locks supports.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class StandingMotion : MonoBehaviour
    {
        sealed class Leg
        {
            public Transform upper, lower, foot;
            public Vector3 planted;
            public Quaternion plantedRotation;
            public float upperLength, lowerLength;
        }
        readonly Leg[] legs = new Leg[2];
        Animator animator;
        Transform anchor, spine, chest, neck, head;
        Transform[] bones;
        Vector3[] restPositions, previousPositions, entryPositions;
        Quaternion[] restRotations, previousRotations, entryRotations;
        StandingTurnLibrary library;
        StandingTurn turn;
        SeatedView source;
        Vector3 origin;
        Quaternion orientation;
        bool ready, hasBase;
        float desiredYaw, desiredPitch, lookYaw, lookPitch, yawVelocity, pitchVelocity;
        float torsoYaw, torsoVelocity, stanceYaw, bodyYaw, turnTime, requestTimer, restTimer;
        float idleTime, idleSpeed, demoPhase;
        int swingFoot = -1, finishedSwings;
        static readonly int Idle = Animator.StringToHash("IdleStanding");
        public bool PreviewAttention { get; set; }
        public bool IsReady => ready;
        public bool IsStepping => turn != null;
        public int SwingFoot => swingFoot;
        public float BodyYaw => bodyYaw;
        public float LookYaw => lookYaw;
        public float LookPitch => lookPitch;
        public int CompletedSteps { get; private set; }
        public Vector3 PlantedFoot(int index) => anchor.TransformPoint(legs[index].planted);
        public Vector3 ActualFoot(int index) => legs[index].foot.position;

        public void Configure(string identity, SeatedView gazeSource = null, bool previewAttention = false)
        {
            source = gazeSource;
            PreviewAttention = previewAttention;
            anchor = transform.parent;
            origin = transform.localPosition;
            orientation = transform.localRotation;
            animator = GetComponentInChildren<Animator>();
            var data = Resources.Load<TextAsset>("StandingTurns");
            library = data == null ? null : JsonUtility.FromJson<StandingTurnLibrary>(data.text);
            if (animator == null || library?.turns == null || library.turns.Length != 4)
            {
                Debug.LogError("Standing animation requires its authored four-turn library", this);
                enabled = false;
                return;
            }
            uint seed = 2166136261;
            foreach (var c in identity ?? "standing") seed = unchecked((seed ^ c)*16777619);
            demoPhase = seed % 1900 / 100f;
            idleTime = (seed % 10007)/10007f*22;
            idleSpeed = .96f+(seed%1009)/1009f*.08f;
            bones = GetComponentsInChildren<Transform>();
            restPositions = new Vector3[bones.Length]; restRotations = new Quaternion[bones.Length];
            previousPositions = new Vector3[bones.Length]; previousRotations = new Quaternion[bones.Length];
            entryPositions = new Vector3[bones.Length]; entryRotations = new Quaternion[bones.Length];
            SavePose(restPositions, restRotations);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            // Explicit clip sampling keeps authored contacts and their metadata on the same clock.
            animator.speed = 0;
            animator.Play(Idle, 0, idleTime/22);
            animator.Update(0);
        }

        public bool SetLook(float yaw, float pitch)
        {
            if (!float.IsFinite(yaw) || !float.IsFinite(pitch)) return false;
            desiredYaw = Mathf.Repeat(yaw, 360);
            desiredPitch = Mathf.Clamp(pitch, -35, 35);
            return true;
        }

        bool InitializeBones()
        {
            if (anchor == null || animator == null) return false;
            var lookup = new Dictionary<string, Transform>();
            foreach (var item in bones) lookup[item.name] = item;
            if (!lookup.TryGetValue("SpineUpper", out spine) || !lookup.TryGetValue("Chest", out chest)
                || !lookup.TryGetValue("Neck", out neck) || !lookup.TryGetValue("Head", out head)) return false;
            for (var i = 0; i < 2; i++)
            {
                var suffix = i == 0 ? ".L" : ".R";
                if (!lookup.TryGetValue("UpperLeg"+suffix, out var upper)
                    || !lookup.TryGetValue("LowerLeg"+suffix, out var lower)
                    || !lookup.TryGetValue("Foot"+suffix, out var foot)) return false;
                legs[i] = new Leg { upper=upper, lower=lower, foot=foot,
                    upperLength=Vector3.Distance(upper.position, lower.position),
                    lowerLength=Vector3.Distance(lower.position, foot.position) };
                CaptureContact(i);
            }
            ready = true;
            return true;
        }

        void LateUpdate()
        {
            if (!ready && !InitializeBones()) return;
            var dt = Mathf.Min(Time.deltaTime, .1f);
            if (source != null) SetLook(source.Yaw, source.Pitch);
            else if (PreviewAttention)
            {
                var time = (Time.time+demoPhase)%32;
                SetLook(time < 6 ? 12 : time < 12 ? 78 : time < 19 ? -95 : time < 26 ? 160 : 0,
                    time < 19 ? 2 : -4);
            }
            lookYaw = Mathf.SmoothDampAngle(lookYaw, desiredYaw, ref yawVelocity, .12f, 360, dt);
            lookPitch = Mathf.SmoothDamp(lookPitch, desiredPitch, ref pitchVelocity, .16f, 180, dt);
            TickAnimation(dt);
            SavePose(previousPositions, previousRotations);
            hasBase = true;
            var remaining = Mathf.Clamp(Mathf.DeltaAngle(bodyYaw, lookYaw), -72, 72);
            torsoYaw = Mathf.SmoothDamp(torsoYaw, remaining*.28f, ref torsoVelocity, .25f, 120, dt);
            Turn(spine, anchor.up, torsoYaw*.6f);
            Turn(chest, anchor.up, torsoYaw*.4f);
            Turn(neck, anchor.up, (remaining-torsoYaw)*.34f);
            Turn(head, anchor.up, (remaining-torsoYaw)*.66f);
            var right = anchor.TransformDirection(Quaternion.Euler(0, bodyYaw+remaining, 0)*Vector3.right);
            Turn(neck, right, lookPitch*.35f);
            Turn(head, right, lookPitch*.65f);
            for (var i = 0; i < 2; i++) Solve(legs[i]);
        }

        void TickAnimation(float dt)
        {
            if (turn == null)
            {
                restTimer = Mathf.Max(0, restTimer-dt);
                var delta = Mathf.DeltaAngle(stanceYaw, lookYaw);
                requestTimer = Mathf.Abs(delta)>38 ? requestTimer+dt : 0;
                if (requestTimer >= .18f && restTimer <= 0)
                {
                    var angle = Mathf.Sign(delta)*(Mathf.Abs(delta)>80 ? 90 : 45);
                    turn = Array.Find(library.turns, item => Mathf.Abs(item.angle-angle)<.1f);
                    turnTime = 0; finishedSwings = 0; requestTimer = 0;
                    Array.Copy(previousPositions, entryPositions, bones.Length);
                    Array.Copy(previousRotations, entryRotations, bones.Length);
                }
            }
            // Clear additive rotations, including constant curves Unity may omit writing.
            RestorePose(restPositions, restRotations);
            transform.localPosition = origin;
            transform.localRotation = orientation*Quaternion.Euler(0, stanceYaw, 0);
            if (turn == null)
            {
                idleTime += dt*idleSpeed;
                animator.Play(Idle, 0, Mathf.Repeat(idleTime/22, 1));
                animator.Update(0);
                bodyYaw = stanceYaw;
                swingFoot = -1;
                return;
            }
            turnTime = Mathf.Min(turnTime+dt, turn.duration);
            animator.Play(Animator.StringToHash(turn.state), 0, turnTime/turn.duration);
            animator.Update(0);
            if (hasBase && turnTime < .14f)
                BlendFromEntry(Mathf.SmoothStep(0, 1, turnTime/.14f));
            bodyYaw = stanceYaw+turn.Yaw(turnTime);
            swingFoot = -1;
            for (var i = 0; i < turn.swings.Length; i++)
            {
                var swing = turn.swings[i];
                if (turnTime >= swing.start && turnTime < swing.end)
                { swingFoot = swing.foot; CaptureContact(swing.foot); }
                if (i >= finishedSwings && turnTime >= swing.end)
                { CaptureContact(swing.foot); finishedSwings = i+1; CompletedSteps++; }
            }
            if (turnTime < turn.duration) return;
            // Clip final pose equals idle0 rotated by angle. Rebase at the following frame.
            stanceYaw += turn.angle;
            bodyYaw = stanceYaw;
            idleTime = 0;
            turn = null;
            swingFoot = -1;
            restTimer = .16f;
        }

        void CaptureContact(int index)
        {
            legs[index].planted = anchor.InverseTransformPoint(legs[index].foot.position);
            legs[index].plantedRotation = Quaternion.Inverse(anchor.rotation)*legs[index].foot.rotation;
        }
        void SavePose(Vector3[] positions, Quaternion[] rotations)
        {
            for (var i = 0; i < bones.Length; i++)
            { positions[i] = bones[i].localPosition; rotations[i] = bones[i].localRotation; }
        }
        void RestorePose(Vector3[] positions, Quaternion[] rotations)
        {
            for (var i = 0; i < bones.Length; i++)
            {
                if (bones[i] == transform) continue;
                bones[i].localPosition = positions[i]; bones[i].localRotation = rotations[i];
            }
        }
        void BlendFromEntry(float weight)
        {
            for (var i = 0; i < bones.Length; i++)
            {
                if (bones[i] == transform) continue;
                bones[i].localPosition = Vector3.Lerp(entryPositions[i], bones[i].localPosition, weight);
                bones[i].localRotation = Quaternion.Slerp(entryRotations[i], bones[i].localRotation, weight);
            }
        }
        static void Turn(Transform bone, Vector3 axis, float degrees)
        { bone.rotation = Quaternion.AngleAxis(degrees, axis)*bone.rotation; }
        void Solve(Leg leg)
        {
            var target = anchor.TransformPoint(leg.planted);
            var root = leg.upper.position;
            var delta = target-root;
            var distance = Mathf.Clamp(delta.magnitude, .001f, leg.upperLength+leg.lowerLength-.0001f);
            var direction = delta.normalized;
            var along = (leg.upperLength*leg.upperLength-leg.lowerLength*leg.lowerLength+distance*distance)/(2*distance);
            var height = Mathf.Sqrt(Mathf.Max(0, leg.upperLength*leg.upperLength-along*along));
            var forward = anchor.TransformDirection(Quaternion.Euler(0, bodyYaw, 0)*Vector3.forward);
            var pole = Vector3.ProjectOnPlane(forward, direction).normalized;
            var knee = root+direction*along+pole*height;
            leg.upper.rotation = Quaternion.FromToRotation(leg.lower.position-root, knee-root)*leg.upper.rotation;
            leg.lower.rotation = Quaternion.FromToRotation(leg.foot.position-leg.lower.position,
                target-leg.lower.position)*leg.lower.rotation;
            leg.foot.rotation = anchor.rotation*leg.plantedRotation;
        }
    }
}
