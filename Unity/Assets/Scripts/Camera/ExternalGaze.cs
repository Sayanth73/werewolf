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
        public float AppliedYaw => currentYaw;
        public void Configure(SeatedView seatedView) { view = seatedView; FindBones(); }
        public void ConfigureRemote() { view = null; FindBones(); }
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
            if (view == null) return;
            if (neck == null || head == null) FindBones();
            if (!restCaptured && neck != null && head != null)
            {
                neckRest = neck.localRotation;
                headRest = head.localRotation;
                restCaptured = true;
            }
            var signed = Mathf.DeltaAngle(0, view.Yaw);
            // Fade to neutral across the entire rear quadrant; both sides meet continuously at 180°.
            var fade = Mathf.Clamp01((180f - Mathf.Abs(signed)) / 90f);
            var targetYaw = Mathf.Clamp(signed, -75f, 75f) * fade;
            var targetPitch = Mathf.Clamp(view.Pitch, -30f, 30f) * fade;
            currentYaw = Mathf.MoveTowards(currentYaw, targetYaw, 240f * Time.deltaTime);
            currentPitch = Mathf.MoveTowards(currentPitch, targetPitch, 180f * Time.deltaTime);
            if (neck != null) neck.localRotation = neckRest * Quaternion.Euler(currentPitch * .35f, currentYaw * .4f, 0);
            if (head != null) head.localRotation = headRest * Quaternion.Euler(currentPitch * .65f, currentYaw * .6f, 0);
        }
    }
}
