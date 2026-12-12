using UnityEngine;

namespace Werewolf.Phase01
{
    public sealed class ExternalGaze : MonoBehaviour
    {
        SeatedView view;
        Transform neck, head;
        Quaternion neckRest, headRest;
        bool restCaptured;
        float currentYaw, currentPitch;
        float yawVelocity, pitchVelocity;
        float remoteYaw, remotePitch;
        bool remote;
        double lastRealtime;
        public float AppliedYaw => currentYaw;
        public float AppliedPitch => currentPitch;
        public void Configure(SeatedView seatedView) { remote = false; view = seatedView; FindBones(); }
        public void ConfigureRemote() { remote = true; view = null; FindBones(); }
        public bool SetRemoteAngles(float yaw, float pitch)
        {
            if (!float.IsFinite(yaw) || !float.IsFinite(pitch) || yaw < -180f || yaw > 180f ||
                pitch < -60f || pitch > 58f) return false;
            remote = true; view = null; remoteYaw = yaw; remotePitch = pitch;
            return true;
        }
        void FindBones()
        {
            foreach (var bone in GetComponentsInChildren<Transform>())
            {
                if (bone.name == "Neck") neck = bone;
                if (bone.name == "Head") head = bone;
            }
        }
        void LateUpdate()
        {
            if (!remote && view == null) return;
            if (neck == null || head == null) FindBones();
            if (!restCaptured && neck != null && head != null)
            {
                neckRest = neck.localRotation;
                headRest = head.localRotation;
                restCaptured = true;
            }
            var signed = Mathf.DeltaAngle(0, remote ? remoteYaw : view.Yaw);
            // Fade to neutral across the entire rear quadrant; both sides meet continuously at 180°.
            var fade = Mathf.Clamp01((180f - Mathf.Abs(signed)) / 90f);
            var targetYaw = Mathf.Clamp(signed, -75f, 75f) * fade;
            var targetPitch = Mathf.Clamp(remote ? remotePitch : view.Pitch, -30f, 30f) * fade;
            var realtime = Time.realtimeSinceStartupAsDouble;
            // Occluded desktop Players can render only a few frames while their sockets
            // keep pumping. Use elapsed wall time so a remote pose still settles.
            var elapsed = lastRealtime > 0 ? (float)System.Math.Max(0d, System.Math.Min(.25d, realtime - lastRealtime)) : Time.deltaTime;
            lastRealtime = realtime;
            var step = Mathf.Max(Time.deltaTime, elapsed);
            // Ease into and out of a turn instead of stopping abruptly at the target.
            currentYaw = Mathf.SmoothDampAngle(currentYaw, targetYaw, ref yawVelocity, .14f, 240f, step);
            currentPitch = Mathf.SmoothDampAngle(currentPitch, targetPitch, ref pitchVelocity, .14f, 180f, step);
            if (neck != null) neck.localRotation = neckRest * Quaternion.Euler(currentPitch * .35f, currentYaw * .4f, 0);
            if (head != null) head.localRotation = headRest * Quaternion.Euler(currentPitch * .65f, currentYaw * .6f, 0);
        }
    }
}
