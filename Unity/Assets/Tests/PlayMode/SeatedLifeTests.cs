using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Werewolf.Phase01.Tests
{
    // Plugin reference: docs/reference-plugin/04-visibilite-chats-et-interactions.md
    // §§1–2 keep avatar visibility recipient-specific; §5 fixes each player to a seat
    // while allowing gaze rotation. This cosmetic idle must not move a seat or reveal a role.
    public class SeatedLifeTests
    {
        const string CharacterPath = "Assets/Art/Exports/Character/character-seated.fbx";

        [UnityTest]
        public IEnumerator LongIdleMovesTheTorsoAndKeepsBothAnklesAndSeatStable()
        {
            yield return SceneManager.LoadSceneAsync("Campfire", LoadSceneMode.Single);
            yield return null;
            var ring = Object.FindFirstObjectByType<SeatRing>();
            Assert.IsNotNull(ring);
            var seat = ring.LocalSeat;
            Assert.IsNotNull(seat);
            var animator = seat.Avatar.GetComponentInChildren<Animator>();
            Assert.IsNotNull(animator);
            var bones = seat.Avatar.GetComponentsInChildren<Transform>();
            var spine = bones.FirstOrDefault(b => b.name == "Spine");
            var leftAnkle = bones.FirstOrDefault(b => b.name == "Foot.L");
            var rightAnkle = bones.FirstOrDefault(b => b.name == "Foot.R");
            Assert.IsNotNull(spine, "The imported rig must expose Spine");
            Assert.IsNotNull(leftAnkle, "The imported rig must expose Foot.L");
            Assert.IsNotNull(rightAnkle, "The imported rig must expose Foot.R");

#if UNITY_EDITOR
            var clip = AssetDatabase.LoadAllAssetsAtPath(CharacterPath).OfType<AnimationClip>()
                .Where(c => c.name.Contains("Idle") && !c.name.StartsWith("__preview__"))
                .OrderByDescending(c => c.length).FirstOrDefault();
            Assert.IsNotNull(clip, "The FBX must contain its actual Idle clip");
            Assert.That(clip.length, Is.InRange(35f, 37f));
            Assert.IsTrue(clip.isLooping);
            var seatPosition = seat.transform.position;
            var avatarLocalPosition = seat.Avatar.transform.localPosition;
            var avatarLocalRotation = seat.Avatar.transform.localRotation;
            var wasEnabled = animator.enabled;
            animator.enabled = false;
            try
            {
                var leftReference = Vector3.zero;
                var rightReference = Vector3.zero;
                var spineReference = Quaternion.identity;
                var largestTorsoAngle = 0f;
                // Includes multiple breaths, the leaning gesture and both sides of the seam.
                var times = new[] { 0f, 2f, 7f, 12f, 16f, 21f, 28f, clip.length - .04f, clip.length };
                for (var i = 0; i < times.Length; i++)
                {
                    clip.SampleAnimation(animator.gameObject, times[i]);
                    var left = seat.transform.InverseTransformPoint(leftAnkle.position);
                    var right = seat.transform.InverseTransformPoint(rightAnkle.position);
                    if (i == 0)
                    {
                        leftReference = left;
                        rightReference = right;
                        spineReference = spine.localRotation;
                    }
                    else
                    {
                        Assert.Less(Vector3.Distance(leftReference, left), .01f,
                            "Left ankle must retain bench/ground contact at t=" + times[i]);
                        Assert.Less(Vector3.Distance(rightReference, right), .01f,
                            "Right ankle must retain bench/ground contact at t=" + times[i]);
                        largestTorsoAngle = Mathf.Max(largestTorsoAngle,
                            Quaternion.Angle(spineReference, spine.localRotation));
                    }
                    Assert.Less(Vector3.Distance(seatPosition, seat.transform.position), .001f);
                    Assert.Less(Vector3.Distance(avatarLocalPosition, seat.Avatar.transform.localPosition), .001f);
                    Assert.Less(Quaternion.Angle(avatarLocalRotation, seat.Avatar.transform.localRotation), .1f);
                }
                Assert.Greater(largestTorsoAngle, 1f,
                    "The real imported Idle must visibly animate the torso over time");
            }
            finally { animator.enabled = wasEnabled; }
#endif
        }

        [UnityTest]
        public IEnumerator SeatedAvatarsUseDistinctDeterministicPhasesWithoutRootMotion()
        {
            yield return SceneManager.LoadSceneAsync("Campfire", LoadSceneMode.Single);
            yield return null;
            var ring = Object.FindFirstObjectByType<SeatRing>();
            Assert.IsNotNull(ring);
            Assert.GreaterOrEqual(ring.Seats.Count, 2);
            var first = ring.Seats[0].Avatar.GetComponent<SeatedLife>();
            var second = ring.Seats[1].Avatar.GetComponent<SeatedLife>();
            Assert.IsNotNull(first);
            Assert.IsNotNull(second);
            Assert.AreNotEqual(first.Phase, second.Phase);
            Assert.AreNotEqual(first.PlaybackSpeed, second.PlaybackSpeed);
            foreach (var life in new[] { first, second })
            {
                var animator = life.GetComponentInChildren<Animator>();
                Assert.IsNotNull(animator);
                Assert.IsFalse(animator.applyRootMotion);
                Assert.AreEqual(life.PlaybackSpeed, animator.speed, .0001f);
                Assert.That(life.Phase, Is.InRange(0f, 1f));
                Assert.That(life.PlaybackSpeed, Is.InRange(.94f, 1.06f));
            }
            var originalPhase = first.Phase;
            var originalSpeed = first.PlaybackSpeed;
            first.Configure("preview-seat-0");
            Assert.AreEqual(originalPhase, first.Phase);
            Assert.AreEqual(originalSpeed, first.PlaybackSpeed);
        }
    }
}
