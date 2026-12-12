using System.Collections;
using UnityEngine;

namespace Werewolf.Phase01
{
    /// <summary>Build-only art demo: existing seat/camera controls, no lobby or match.</summary>
    public sealed class SeatedDemo : MonoBehaviour
    {
        public static bool Enabled
        {
            get
            {
#if WEREWOLF_SEATED_DEMO || WEREWOLF_STANDING_DEMO
                return true;
#else
                return false;
#endif
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (Enabled) new GameObject("Seated demonstration").AddComponent<SeatedDemo>();
        }

        IEnumerator Start()
        {
            yield return null;
            FindFirstObjectByType<LightingPreview>()?.TransitionTo(LightMoment.Day, 0);
            Debug.Log((StandingDemo.Enabled ? "STANDING_DEMO_READY" : "SEATED_DEMO_READY")+" offline=true defaultSeats=6");
        }
    }
}
