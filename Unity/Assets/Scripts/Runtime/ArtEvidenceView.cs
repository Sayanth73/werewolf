using System;
using System.Linq;
using System.Collections;
using UnityEngine;

namespace Werewolf.Phase01
{
    /// <summary>Moves only QA capture viewpoint; ordinary seated observation is untouched.</summary>
    public sealed class ArtEvidenceView : MonoBehaviour
    {
        private IEnumerator Start()
        {
            var args = Environment.GetCommandLineArgs();
            var front = args.Contains("--qa-art-front");
            var quarter = args.Contains("--qa-art-quarter");
            var roundtrip = args.Contains("--qa-art-roundtrip");
            if (!front && !quarter && !roundtrip) yield break;
            yield return null;
            var ring = FindFirstObjectByType<SeatRing>();
            var character = ring != null && ring.LocalSeat != null ? ring.LocalSeat.Avatar : null;
            if (character == null)
            {
                Debug.LogError("PHASE01_ART_VIEW_UNAVAILABLE: SeatRing avatar missing");
                yield break;
            }
            Camera.main.cullingMask = (Camera.main.cullingMask | (1 << 8)) & ~(1 << 9);
            transform.position = character.transform.position +
                (roundtrip ? new Vector3(1.55f, -.55f, -1.5f) :
                    quarter ? new Vector3(1.65f, 0, -2.25f) : new Vector3(0, 0, -2.5f));
            var eye = transform.position + Vector3.up * 1.35f;
            var focus = character.transform.position + Vector3.up * (roundtrip ? .55f : 1.05f);
            transform.rotation = Quaternion.LookRotation(focus - eye, Vector3.up);
        }
    }
}
