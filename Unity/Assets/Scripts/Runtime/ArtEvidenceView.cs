using System;
using System.Linq;
using System.Collections;
using UnityEngine;

namespace Werewolf.Phase01
{
    /// <summary>Moves only QA capture viewpoint; ordinary seated observation is untouched.</summary>
    public sealed class ArtEvidenceView : MonoBehaviour
    {
        private Transform target;
        private bool quarter;
        private bool roundtrip;
        private IEnumerator Start()
        {
            var args = Environment.GetCommandLineArgs();
            var front = args.Contains("--qa-art-front");
            quarter = args.Contains("--qa-art-quarter");
            roundtrip = args.Contains("--qa-art-roundtrip");
            if (!front && !quarter && !roundtrip) yield break;
            yield return null;
            var ring = FindFirstObjectByType<SeatRing>();
            var character = ring != null && ring.LocalSeat != null ? ring.LocalSeat.Avatar : null;
            if (character == null)
            {
                Debug.LogError("PHASE01_ART_VIEW_UNAVAILABLE: SeatRing avatar missing");
                yield break;
            }
            target = character.transform;
            Camera.main.cullingMask = (Camera.main.cullingMask | (1 << 8)) & ~(1 << 9);
        }

        private void LateUpdate()
        {
            if (target == null || Camera.main == null) return;
            var eye = target.position + target.forward * (roundtrip ? 1.5f : 2.5f) +
                target.right * (roundtrip ? 1.55f : quarter ? 1.65f : 0f) +
                Vector3.up * (roundtrip ? .8f : 1.35f);
            var focus = target.position + Vector3.up * (roundtrip ? .55f : 1.05f);
            Camera.main.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye, Vector3.up));
        }
    }
}
