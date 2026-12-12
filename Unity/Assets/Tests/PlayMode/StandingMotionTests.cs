using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Werewolf.Phase01.Tests
{
    // Reference: docs/REFERENCE-LOUPGAROU.md chapter 04 and
    // docs/reference-plugin/04-visibilite-chats-et-interactions.md §§1–2, 5.
    // The public avatar is role-neutral and stays at its assigned place while turning.
    public class StandingMotionTests
    {
        GameObject anchor;
        StandingMotion motion;
        Transform head;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var prefab = Resources.Load<GameObject>("StandingVillager");
            Assert.IsNotNull(prefab, "The real imported standing prefab must be in Resources");
            anchor = new GameObject("StandingTestAnchor");
            anchor.transform.SetPositionAndRotation(new Vector3(3.7f, 1.2f, -2.4f),
                Quaternion.Euler(0, 63, 0));
            var avatar = Object.Instantiate(prefab, anchor.transform);
            avatar.transform.localPosition = Vector3.zero;
            avatar.transform.localRotation = Quaternion.identity;
            motion = avatar.AddComponent<StandingMotion>();
            motion.Configure("test");
            head = avatar.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Head");
            Assert.IsNotNull(head, "The imported rig must expose Head");
            Assert.IsNotNull(avatar.GetComponentInChildren<Animator>());
            yield return null; // Animator first evaluates its real IdleStanding clip.
            Assert.IsTrue(motion.IsReady, "StandingMotion must resolve the actual imported bones");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (anchor != null) Object.Destroy(anchor);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TwentyDegreeLookMovesHeadWithoutStartingAStep()
        {
            var initialHead = head.localRotation;
            var initialAnchor = anchor.transform.position;
            Assert.IsTrue(motion.SetLook(20, 0));
            var until = Time.time + 1f;
            while (Time.time < until)
            {
                yield return null;
                Assert.AreEqual(0, motion.CompletedSteps);
                Assert.IsFalse(motion.IsStepping);
                Assert.Less(Mathf.Abs(motion.BodyYaw), .1f);
                Assert.Less(Vector3.Distance(initialAnchor, anchor.transform.position), .0001f);
            }
            Assert.Greater(Quaternion.Angle(initialHead, head.localRotation), 3f);
            Assert.Less(Quaternion.Angle(initialHead, head.localRotation), 20f);
            Assert.That(motion.LookYaw, Is.InRange(16f, 24f));
        }

        [UnityTest]
        public IEnumerator LargeLookTurnsBodyWithAlternatingPlantedFeet()
        {
            var initialAnchor = anchor.transform.position;
            var initialRotation = anchor.transform.rotation;
            var baseline = new[] { motion.PlantedFoot(0), motion.PlantedFoot(1) };
            Assert.IsTrue(motion.SetLook(150, 0));
            var until = Time.time + 4.7f;
            var previousSwing = -2;
            var observedLeft = false;
            var observedRight = false;
            var supportPosition = Vector3.zero;
            var supportRotation = Quaternion.identity;
            while (Time.time < until)
            {
                yield return null;
                Assert.Less(Vector3.Distance(initialAnchor, anchor.transform.position), .0001f,
                    "The logical place must never drift");
                Assert.Less(Quaternion.Angle(initialRotation, anchor.transform.rotation), .01f);
                for (var foot = 0; foot < 2; foot++)
                    Assert.Less(Vector3.Distance(motion.ActualFoot(foot), motion.PlantedFoot(foot)), .01f,
                        "IK foot contact must hold during support and swing, foot " + foot+
                        " body="+motion.BodyYaw+" swing="+motion.SwingFoot+
                        " target="+motion.PlantedFoot(foot)+" actual="+motion.ActualFoot(foot));
                var raised = 0;
                for (var foot = 0; foot < 2; foot++)
                    if (Vector3.Dot(motion.PlantedFoot(foot) - baseline[foot], anchor.transform.up) > .02f)
                        raised++;
                Assert.LessOrEqual(raised, 1, "Both feet must not lift together");

                var swing = motion.SwingFoot;
                if (swing == 0) observedLeft = true;
                if (swing == 1) observedRight = true;
                var support = swing >= 0 ? 1 - swing : -1;
                if (support >= 0)
                {
                    if (swing != previousSwing)
                    {
                        supportPosition = motion.ActualFoot(support);
                        supportRotation = FindFoot(support).rotation;
                    }
                    else
                    {
                        Assert.Less(Vector3.Distance(supportPosition, motion.ActualFoot(support)), .01f,
                            "Supporting foot position must stay fixed until phase switch");
                        Assert.Less(Quaternion.Angle(supportRotation, FindFoot(support).rotation), 1f,
                            "Supporting foot world rotation must stay fixed until phase switch");
                    }
                }
                previousSwing = swing;
            }
            Assert.IsTrue(observedLeft && observedRight, "Both feet must participate");
            Assert.GreaterOrEqual(motion.CompletedSteps, 2);
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(motion.BodyYaw, motion.LookYaw)), 35f,
                "The torso must follow a sustained large look");
        }

        [UnityTest]
        public IEnumerator SettledLookDoesNotAccumulateRotationOrFootDrift()
        {
            Assert.IsTrue(motion.SetLook(150, 0));
            var settleUntil = Time.time + 5f;
            while (Time.time < settleUntil) yield return null;
            Assert.IsFalse(motion.IsStepping);
            var body = motion.BodyYaw;
            var headRotation = head.localRotation;
            var left = motion.ActualFoot(0);
            var right = motion.ActualFoot(1);
            var steps = motion.CompletedSteps;
            var anchorPosition = anchor.transform.position;
            var stableUntil = Time.time + 5f;
            while (Time.time < stableUntil)
            {
                yield return null;
                Assert.IsFalse(motion.IsStepping);
                Assert.AreEqual(steps, motion.CompletedSteps);
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(body, motion.BodyYaw)), .5f);
                Assert.Less(Quaternion.Angle(headRotation, head.localRotation), 1f);
                Assert.Less(Vector3.Distance(left, motion.ActualFoot(0)), .01f);
                Assert.Less(Vector3.Distance(right, motion.ActualFoot(1)), .01f);
                Assert.Less(Vector3.Distance(anchorPosition, anchor.transform.position), .0001f);
            }
        }

        [UnityTest]
        public IEnumerator AuthoredTurnsRebaseWithoutChangingTheirFinalPose()
        {
            motion.enabled = false;
            var animator = motion.GetComponentInChildren<Animator>();
            var data = JsonUtility.FromJson<StandingTurnLibrary>(Resources.Load<TextAsset>("StandingTurns").text);
            var names = new[] { "Foot.L", "Foot.R", "Hand.L", "Hand.R", "Head", "Hips" };
            var all = motion.GetComponentsInChildren<Transform>();
            var selected = names.Select(n => all.First(t => t.name == n)).ToArray();
            var idle = Animator.StringToHash("IdleStanding");
            animator.Play(idle, 0, 0); animator.Update(0);
            var loopStart = selected.Select(t => t.position).ToArray();
            animator.Play(idle, 0, .99999f); animator.Update(0);
            for (var i = 0; i < selected.Length; i++)
                Assert.Less(Vector3.Distance(loopStart[i], selected[i].position), .003f,
                    "Idle loop must close without a positional jump: "+names[i]);
            foreach (var turn in data.turns)
            {
                motion.transform.localRotation = Quaternion.identity;
                animator.Play(idle, 0, 0); animator.Update(0);
                var starts = selected.Select(t => anchor.transform.InverseTransformPoint(t.position)).ToArray();
                var rotations = selected.Select(t => Quaternion.Inverse(anchor.transform.rotation)*t.rotation).ToArray();
                animator.Play(Animator.StringToHash(turn.state), 0, .99999f); animator.Update(0);
                for (var i = 0; i < selected.Length; i++)
                {
                    var expected = Quaternion.Euler(0, turn.angle, 0)*starts[i];
                    var actual = anchor.transform.InverseTransformPoint(selected[i].position);
                    Assert.Less(Vector3.Distance(expected, actual), .012f, turn.state+" endpoint "+names[i]);
                    var expectedRotation = Quaternion.Euler(0, turn.angle, 0)*rotations[i];
                    var actualRotation = Quaternion.Inverse(anchor.transform.rotation)*selected[i].rotation;
                    Assert.Less(Quaternion.Angle(expectedRotation, actualRotation), 2f,
                        turn.state+" rotation "+names[i]);
                }
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator AuthoredIdleHasRelaxedArmsAndVisibleAsymmetry()
        {
            motion.enabled = false;
            var animator = motion.GetComponentInChildren<Animator>();
            animator.Play(Animator.StringToHash("IdleStanding"), 0, 0); animator.Update(0);
            var all = motion.GetComponentsInChildren<Transform>();
            Transform Bone(string name) => all.First(t => t.name == name);
            var hips = Bone("Hips");
            foreach (var side in new[] { ".L", ".R" })
            {
                var shoulder = Bone("UpperArm"+side);
                var elbow = Bone("LowerArm"+side);
                var hand = Bone("Hand"+side);
                var direction = (elbow.position-shoulder.position).normalized;
                Assert.Less(Vector3.Angle(direction, -anchor.transform.up), 28f,
                    "Upper arm should hang near vertically, not a wide bodybuilder pose");
                Assert.Less(Vector3.Dot(hand.position-hips.position, anchor.transform.up), -.05f,
                    "Hand should hang below the hips");
            }
            var left = anchor.transform.InverseTransformPoint(Bone("Hand.L").position);
            var right = anchor.transform.InverseTransformPoint(Bone("Hand.R").position);
            Assert.Greater(Mathf.Abs(left.y-right.y)+Mathf.Abs(left.z-right.z), .008f,
                "Relaxed hands must not be identical mirrored poses");
            var initialHands = new[] { Bone("Hand.L").position, Bone("Hand.R").position };
            var samples = new System.Collections.Generic.List<Vector3[]> { initialHands };
            for (var sample = 1; sample <= 20; sample++)
            {
                animator.Play(Animator.StringToHash("IdleStanding"), 0, sample/21f); animator.Update(0);
                samples.Add(new[] { Bone("Hand.L").position, Bone("Hand.R").position });
            }
            // Measure the full excursion, not only displacement from the midpoint at t=0.
            var movement = new float[2];
            foreach (var a in samples)
                foreach (var b in samples)
                    for (var hand = 0; hand < 2; hand++)
                        movement[hand] = Mathf.Max(movement[hand], Vector3.Distance(a[hand], b[hand]));
            Assert.Greater(movement[0], .01f, "Left arm must settle visibly over the idle, not remain frozen");
            Assert.Greater(movement[1], .01f, "Right arm must settle visibly over the idle, not remain frozen");
            yield return null;
        }

        [UnityTest]
        public IEnumerator BodyNeverRollsBackAtTurnBoundaries()
        {
            var hips = motion.GetComponentsInChildren<Transform>().First(t => t.name == "Hips");
            var initial = Quaternion.Inverse(anchor.transform.rotation)*hips.rotation;
            var previousRate = Time.captureFramerate;
            Time.captureFramerate = 24;
            try
            {
                foreach (var yaw in new[] { 95f, -120f, 175f, 0f })
                {
                    motion.SetLook(yaw, 0);
                    for (var frame = 0; frame < 125; frame++)
                    {
                        yield return null;
                        var expected = anchor.transform.rotation*Quaternion.Euler(0, motion.BodyYaw, 0)*initial;
                        var error = Quaternion.Angle(expected, hips.rotation);
                        Assert.Less(error, 5f, "Body orientation disagrees with its continuous turn: yaw="+
                            yaw+" frame="+frame+" body="+motion.BodyYaw+" stepping="+motion.IsStepping);
                    }
                }
            }
            finally { Time.captureFramerate = previousRate; }
        }

        Transform FindFoot(int index)
        {
            var name = index == 0 ? "Foot.L" : "Foot.R";
            return motion.GetComponentsInChildren<Transform>(true).First(t => t.name == name);
        }
    }
}
