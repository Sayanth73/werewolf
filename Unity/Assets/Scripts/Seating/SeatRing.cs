using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Werewolf.Phase01
{
    public sealed class SeatInstance : MonoBehaviour
    {
        public int Id { get; private set; }
        public string PlayerId { get; private set; }
        public GameObject Bench { get; private set; }
        public GameObject Avatar { get; private set; }
        public void Initialize(int id, GameObject bench, GameObject avatar, string playerId = null)
        { Id = id; Bench = bench; Avatar = avatar; PlayerId = playerId; }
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
        string localPlayerId;
        bool networkManaged;
        public IReadOnlyList<SeatInstance> Seats => seats;
        public SeatInstance LocalSeat => seats.FirstOrDefault(s => s.PlayerId == localPlayerId) ??
            (networkManaged ? null : seats.FirstOrDefault());
        public int Count => seats.Count;

        public void ConfigureReferences(GameObject bench, GameObject avatar, GameObject body, Transform rig, SeatedView view)
        { benchPrefab = bench; avatarPrefab = avatar; localBodyPrefab = body; localCameraRig = rig; seatedView = view; }

        void Start() { if (!networkManaged && seats.Count == 0) Configure(initialCount); }

        public void SetNetworkManaged(bool value) { networkManaged = value; }

        public bool ConfigureParticipants(IReadOnlyList<string> playerIds, string localId)
        {
            if (playerIds == null || playerIds.Count < 1 || playerIds.Count > 12 ||
                string.IsNullOrEmpty(localId) || playerIds.Any(string.IsNullOrEmpty) ||
                playerIds.Distinct(System.StringComparer.Ordinal).Count() != playerIds.Count ||
                !playerIds.Contains(localId) || benchPrefab == null || avatarPrefab == null || localCameraRig == null)
                return false;
            var standingModel = StandingDemo.Avatar;
            var standing = standingModel != null;
            var layoutCount = Mathf.Max(6, playerIds.Count);
            var poses = SeatLayout.Create(layoutCount, SeatLayout.RadiusFor(layoutCount));
            var nextRoot = new GameObject("NetworkSeats_" + playerIds.Count).transform;
            nextRoot.SetParent(transform, false);
            var next = new List<SeatInstance>(playerIds.Count);
            for (var i = 0; i < layoutCount; i++)
            {
                var seatObject = new GameObject("Seat_" + i);
                seatObject.transform.SetParent(nextRoot, false);
                seatObject.transform.localPosition = poses[i].Position;
                seatObject.transform.localRotation = poses[i].Rotation;
                var bench = Instantiate(benchPrefab, seatObject.transform);
                bench.name = "Bench_" + i;
                if (standing) bench.SetActive(false);
                if (i >= playerIds.Count) continue;
                var seat = seatObject.AddComponent<SeatInstance>();
                var avatar = Instantiate(standing ? standingModel : avatarPrefab, seat.transform);
                avatar.name = "Avatar_" + i;
                if (standing)
                {
                    avatar.AddComponent<StandingMotion>().Configure(playerIds[i], playerIds[i] == localId ? seatedView : null);
                    avatar.AddComponent<AvatarExpression>();
                    if (i == 0) AlmaAppearance.TryAttach(avatar, false);
                }
                else avatar.AddComponent<SeatedLife>().Configure(playerIds[i]);
                if (playerIds[i] == localId)
                {
                    SetLayerOnRenderers(bench, 8);
                    SetLayerOnRenderers(avatar, 8);
                    if (!standing) avatar.AddComponent<ExternalGaze>().Configure(seatedView);
                }
                else if (!standing) avatar.AddComponent<ExternalGaze>().ConfigureRemote();
                seat.Initialize(i, bench, avatar, playerIds[i]);
                next.Add(seat);
            }
            if (localCameraRig.parent != null && localCameraRig.parent != transform)
                localCameraRig.SetParent(transform, true);
            if (seats.Count > 0 && seats[0] != null) Destroy(seats[0].transform.parent.gameObject);
            seats.Clear(); seats.AddRange(next);
            localPlayerId = localId;
            networkManaged = true;
            var local = LocalSeat;
            localCameraRig.SetParent(local.transform, false);
            localCameraRig.localPosition = Vector3.zero;
            localCameraRig.localRotation = Quaternion.identity;
            if (seatedView != null)
            {
                var yaw = seatedView.Yaw;
                var pitch = seatedView.Pitch;
                seatedView.Configure(local.transform, Camera.main.transform, null);
                seatedView.SetOrientation(yaw, pitch);
            }
            if (standing) StandingDemo.SetEyeHeight(Camera.main);
            var bodyModel = standing ? StandingDemo.Body : localBodyPrefab;
            if (bodyModel != null)
            {
                var body = Instantiate(bodyModel, local.transform);
                body.name = "LocalBody";
                if (standing)
                {
                    body.AddComponent<StandingMotion>().Configure(localId, seatedView);
                    body.AddComponent<AvatarExpression>();
                    if (local.Id == 0) AlmaAppearance.TryAttach(body, true);
                    SetLayerOnRenderers(body, 9);
                }
                else
                {
                    body.AddComponent<SeatedLife>().Configure(localId);
                    (body.GetComponent<LocalBodyView>() ?? body.AddComponent<LocalBodyView>()).Configure(seatedView);
                }
            }
            return true;
        }

        public void ClearParticipants()
        {
            if (localCameraRig != null && localCameraRig.parent != null && localCameraRig.parent != transform)
                localCameraRig.SetParent(transform, true);
            if (seats.Count > 0 && seats[0] != null) Destroy(seats[0].transform.parent.gameObject);
            seats.Clear(); localPlayerId = null;
        }

        static void SetLayerOnRenderers(GameObject root, int layer)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>()) renderer.gameObject.layer = layer;
        }

        public bool Configure(int count)
        {
            if (count < 6 || count > 12) return false;
            if (benchPrefab == null || avatarPrefab == null || localCameraRig == null) return false;
            var poses = SeatLayout.Create(count, SeatLayout.RadiusFor(count));
            var nextRoot = new GameObject("SeatConfiguration_" + count).transform;
            nextRoot.SetParent(transform, false);
            var next = new List<SeatInstance>(count);
            var standing = StandingDemo.Enabled || System.Environment.GetCommandLineArgs().Contains("--qa-social");
            var model = standing ? StandingDemo.Avatar : avatarPrefab;
            if (model == null) { Destroy(nextRoot.gameObject); return false; }
            for (var i = 0; i < count; i++)
            {
                var seat = new GameObject("Seat_" + i).AddComponent<SeatInstance>();
                seat.transform.SetParent(nextRoot, false);
                seat.transform.localPosition = poses[i].Position;
                seat.transform.localRotation = poses[i].Rotation;
                var bench = Instantiate(benchPrefab, seat.transform);
                bench.name = "Bench_" + i;
                if (standing) bench.SetActive(false);
                if (i == 0)
                    foreach (var renderer in bench.GetComponentsInChildren<Renderer>()) renderer.gameObject.layer = 8;
                var avatar = Instantiate(model, seat.transform);
                avatar.name = "Avatar_" + i;
                if (standing) StandingDemo.Configure(avatar, "preview-seat-" + i, i == 0 ? seatedView : null);
                else avatar.AddComponent<SeatedLife>().Configure("preview-seat-" + i);
                if (i == 0)
                {
                    foreach (var renderer in avatar.GetComponentsInChildren<Renderer>()) renderer.gameObject.layer = 8;
                    if (!standing) avatar.AddComponent<ExternalGaze>().Configure(seatedView);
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
            if (standing) StandingDemo.SetEyeHeight(Camera.main);
            var bodyModel = standing ? StandingDemo.Body : localBodyPrefab;
            if (bodyModel != null)
            {
                var body = Instantiate(bodyModel, next[0].transform);
                body.name = "LocalBody";
                if (standing)
                {
                    SetLayerOnRenderers(body, 9);
                    StandingDemo.Configure(body, "preview-seat-0", seatedView);
                }
                else
                {
                    body.AddComponent<SeatedLife>().Configure("preview-seat-0");
                    (body.GetComponent<LocalBodyView>() ?? body.AddComponent<LocalBodyView>()).Configure(seatedView);
                }
            }
            return true;
        }
    }
}
