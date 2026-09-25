using UnityEngine;

namespace Werewolf.Phase01
{
    public sealed class LocalBodyView : MonoBehaviour
    {
        SeatedView view;
        Transform leftShin, rightShin;
        Quaternion leftRest, rightRest;
        bool ready;
        public void Configure(SeatedView seatedView) { view = seatedView; }
        void LateUpdate()
        {
            if (view == null) return;
            var yaw = Quaternion.Euler(0, Mathf.Repeat(view.Yaw, 360), 0);
            transform.localRotation = yaw;
            var eye = view.transform.localPosition;
            var offset = yaw * new Vector3(-eye.x, 0, -eye.z);
            transform.localPosition = new Vector3(eye.x + offset.x, 0, eye.z + offset.z);
            if (!ready)
            {
                foreach (var bone in GetComponentsInChildren<Transform>())
                {
                    if (bone.name == "LowerLeg.L") leftShin = bone;
                    if (bone.name == "LowerLeg.R") rightShin = bone;
                }
                if (leftShin == null || rightShin == null) return;
                leftRest = leftShin.localRotation;
                rightRest = rightShin.localRotation;
                ready = true;
            }
            BendShin(leftShin, leftRest);
            BendShin(rightShin, rightRest);
        }

        void BendShin(Transform bone, Quaternion rest)
        {
            bone.rotation = Quaternion.AngleAxis(-28f, transform.right) * (bone.parent.rotation * rest);
        }
    }
}
