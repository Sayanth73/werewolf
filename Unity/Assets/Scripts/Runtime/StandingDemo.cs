using UnityEngine;

namespace Werewolf.Phase01
{
    public static class StandingDemo
    {
        public static bool Enabled
        {
            get
            {
#if WEREWOLF_STANDING_DEMO
                return true;
#else
                return false;
#endif
            }
        }
        public static GameObject Avatar => Resources.Load<GameObject>("StandingVillager");
        public static GameObject Body => Resources.Load<GameObject>("StandingBody");

        public static void Configure(GameObject avatar, string identity, SeatedView source = null)
        { avatar.AddComponent<StandingMotion>().Configure(identity, source, source == null);
          avatar.AddComponent<AvatarExpression>(); }

        public static void SetEyeHeight(Camera camera)
        {
            if (camera == null) return;
            // The eye height belongs to the yaw pivot, not its camera child.
            // Otherwise the seated pivot's 1.48 m is added to the standing height.
            var view = camera.GetComponentInParent<SeatedView>();
            if (view != null && view.transform != camera.transform)
            {
                view.transform.localPosition = new Vector3(0, 1.63f, .10f);
                camera.transform.localPosition = Vector3.zero;
            }
            else camera.transform.localPosition = new Vector3(0, 1.63f, .10f);
        }
    }
}
