using System.Collections.Generic;
using UnityEngine;

namespace Werewolf.Phase01
{
    public sealed class SeatInstance : MonoBehaviour
    {
        public int Id { get; private set; }
        public GameObject Bench { get; private set; }
        public GameObject Avatar { get; private set; }
        public void Initialize(int id, GameObject bench, GameObject avatar)
        { Id = id; Bench = bench; Avatar = avatar; }
    }

    public sealed class SeatRing : MonoBehaviour
    {
        [SerializeField] GameObject benchPrefab;
        [SerializeField] GameObject avatarPrefab;
        [SerializeField] GameObject localBodyPrefab;
        [SerializeField] Transform localCameraRig;
        [SerializeField] SeatedView seatedView;
        [SerializeField] int initialCount = 6;
        readonly List<SeatInstance> seats = new List<SeatInstance>();
        public IReadOnlyList<SeatInstance> Seats => seats;
        public SeatInstance LocalSeat => seats.Count > 0 ? seats[0] : null;
        public int Count => seats.Count;

        public void ConfigureReferences(GameObject bench, GameObject avatar, GameObject body, Transform rig, SeatedView view)
        { benchPrefab = bench; avatarPrefab = avatar; localBodyPrefab = body; localCameraRig = rig; seatedView = view; }

        void Start() { if (seats.Count == 0) Configure(initialCount); }

        public bool Configure(int count)
        {
            if (count < 6 || count > 12) return false;
            if (benchPrefab == null || avatarPrefab == null || localCameraRig == null) return false;
            var poses = SeatLayout.Create(count, SeatLayout.RadiusFor(count));
            var nextRoot = new GameObject("SeatConfiguration_" + count).transform;
            nextRoot.SetParent(transform, false);
            var next = new List<SeatInstance>(count);
            for (var i = 0; i < count; i++)
            {
                var seat = new GameObject("Seat_" + i).AddComponent<SeatInstance>();
                seat.transform.SetParent(nextRoot, false);
                seat.transform.localPosition = poses[i].Position;
                seat.transform.localRotation = poses[i].Rotation;
                var bench = Instantiate(benchPrefab, seat.transform);
                bench.name = "Bench_" + i;
                if (i == 0)
                    foreach (var renderer in bench.GetComponentsInChildren<Renderer>()) renderer.gameObject.layer = 8;
                var avatar = Instantiate(avatarPrefab, seat.transform);
                avatar.name = "Avatar_" + i;
                if (i == 0)
                {
                    foreach (var renderer in avatar.GetComponentsInChildren<Renderer>()) renderer.gameObject.layer = 8;
                    avatar.AddComponent<ExternalGaze>().Configure(seatedView);
                }
                seat.Initialize(i, bench, avatar);
                next.Add(seat);
            }
            // All new instances exist before old ones are released.
            if (localCameraRig.parent != null && localCameraRig.parent != transform)
                localCameraRig.SetParent(transform, true);
            if (seats.Count > 0 && seats[0] != null) Destroy(seats[0].transform.parent.gameObject);
            seats.Clear();
            seats.AddRange(next);
            localCameraRig.SetParent(next[0].transform, false);
            localCameraRig.localPosition = Vector3.zero;
            localCameraRig.localRotation = Quaternion.identity;
            if (seatedView != null) seatedView.Configure(next[0].transform, Camera.main.transform, null);
            if (localBodyPrefab != null)
            {
                var body = Instantiate(localBodyPrefab, next[0].transform);
                body.name = "LocalBody";
                (body.GetComponent<LocalBodyView>() ?? body.AddComponent<LocalBodyView>()).Configure(seatedView);
            }
            return true;
        }
    }
}
