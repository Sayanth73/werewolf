using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Werewolf.Game;
using Werewolf.Multiplayer;
using Object = UnityEngine.Object;

namespace Werewolf.Phase01.Tests
{
    // Ref03 §2 and Ref04 §§1–2,4–5,8: wolf skin is private to eligible recipients;
    // the ordinary avatar remains the animation, voice and selection authority.
    public class WolfMotionTests
    {
        [UnityTest]
        public IEnumerator RaisedArmDoesNotPullThighVertices()
        {
            var wolf=Object.Instantiate(Resources.Load<GameObject>("StandingWolf"));
            yield return null;
            var before=new Mesh();var after=new Mesh();
            try
            {
                var skin=wolf.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r=>r.name.StartsWith("Wolf_Body_Detail"));
                var arm=wolf.GetComponentsInChildren<Transform>().Single(t=>t.name=="UpperArm.R");
                skin.BakeMesh(before);
                arm.rotation=Quaternion.AngleAxis(-70,wolf.transform.right)*arm.rotation;
                skin.BakeMesh(after);
                var a=before.vertices;var b=after.vertices;var checkedVertices=0;float maximum=0;
                // BakeMesh contains the FBX armature's 100x skin scale already.
                Vector3 World(Vector3 point) => skin.transform.position + skin.transform.rotation * point;
                for(var i=0;i<a.Length;i++)
                {
                    var p=wolf.transform.InverseTransformPoint(World(a[i]));
                    if(p.y<.30f || p.y>1.08f || Mathf.Abs(p.x)>.40f || Mathf.Abs(p.z)>.30f)continue;
                    checkedVertices++;
                    maximum=Mathf.Max(maximum,Vector3.Distance(World(a[i]),World(b[i])));
                }
                Assert.Greater(checkedVertices,1000,"The regression must inspect real lower-body vertices");
                Assert.Less(maximum,.001f,"Arm rotation must not pull the thigh surface");
            }
            finally {Object.DestroyImmediate(before);Object.DestroyImmediate(after);Object.DestroyImmediate(wolf);}
        }

        [Test]
        public void WolfAppearanceIsRecipientSpecificAndRevokedOnDayDeathAndLostSight()
        {
            var partner = Guid.NewGuid();
            GameView View(GameRole viewerRole, ScenePeriod period, bool alive, bool connected, bool seen)
            {
                var seat = new GameSeat(partner, "Partner", 1, alive, connected);
                return new GameView(Guid.NewGuid(), Guid.NewGuid(), 1, 1, 1,
                    GamePhase.Wolves, 1, 0, 0, Guid.NewGuid(), viewerRole, GameCamp.Wolves,
                    new[] { seat }, new[] { seat }, false, false,
                    visiblePlayerIds: seen ? new[] { partner } : System.Array.Empty<Guid>(),
                    scenePeriod: period);
            }
            Assert.IsTrue(RoleAppearance.ShouldShowWolf(View(GameRole.Wolf, ScenePeriod.Night, true, true, true), partner, true));
            Assert.IsFalse(RoleAppearance.ShouldShowWolf(View(GameRole.Villager, ScenePeriod.Night, true, true, true), partner, true));
            Assert.IsFalse(RoleAppearance.ShouldShowWolf(View(GameRole.Wolf, ScenePeriod.Day, true, true, true), partner, true));
            Assert.IsFalse(RoleAppearance.ShouldShowWolf(View(GameRole.Wolf, ScenePeriod.Night, false, true, true), partner, true));
            Assert.IsFalse(RoleAppearance.ShouldShowWolf(View(GameRole.Wolf, ScenePeriod.Night, true, false, true), partner, true));
            Assert.IsFalse(RoleAppearance.ShouldShowWolf(View(GameRole.Wolf, ScenePeriod.Night, true, true, false), partner, true));
            Assert.IsFalse(RoleAppearance.ShouldShowWolf(View(GameRole.Wolf, ScenePeriod.Night, true, true, true), partner, false));
            Assert.IsFalse(RoleAppearance.ShouldShowWolf(View(GameRole.Wolf, ScenePeriod.Night, true, true, true), Guid.NewGuid(), true));
        }

        [UnityTest]
        public IEnumerator WolfFollowsGestureStepsAndVoiceWithoutMovingStation()
        {
            var prefab = Resources.Load<GameObject>("StandingWolf");
            Assert.NotNull(prefab, "The full wolf prefab must be present in Resources");
            var station = new GameObject("WolfMotionStation");
            var source = Object.Instantiate(Resources.Load<GameObject>("StandingVillager"), station.transform);
            var motion = source.AddComponent<StandingMotion>(); motion.Configure("wolf-motion-test");
            var expression = source.AddComponent<AvatarExpression>();
            yield return null;
            var wolf = Object.Instantiate(prefab, station.transform);
            var follow = wolf.AddComponent<WolfMotionRetarget>();
            Assert.IsTrue(follow.Configure(source), "The full bound wolf skeleton and MouthOpen are required");
            Assert.AreSame(station.transform, wolf.transform.parent);
            Assert.That(wolf.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length, Is.GreaterThanOrEqualTo(3));
            Assert.IsTrue(wolf.GetComponentsInChildren<Transform>(true).Any(t => t.name == "Hock.L"));
            var wolfHead = wolf.GetComponentsInChildren<Transform>().Single(t => t.name == "Head");
            var rest = wolfHead.localRotation;
            expression.PlayGesture(GestureKind.Nod, 0, 0);
            yield return new WaitForSeconds(.4f);
            Assert.That(Quaternion.Angle(rest, wolfHead.localRotation), Is.GreaterThan(1f));
            expression.SetSpeech(.8f);
            yield return new WaitForSeconds(.15f);
            foreach (var skin in wolf.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                for (var i = 0; i < skin.sharedMesh.blendShapeCount; i++)
                    if (skin.sharedMesh.GetBlendShapeName(i).EndsWith("MouthOpen"))
                        Assert.That(skin.GetBlendShapeWeight(i), Is.InRange(65f, 85f));
            expression.SetSpeech(0);
            yield return new WaitForSeconds(.2f);
            foreach (var skin in wolf.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                for (var i = 0; i < skin.sharedMesh.blendShapeCount; i++)
                    if (skin.sharedMesh.GetBlendShapeName(i).EndsWith("MouthOpen"))
                        Assert.That(skin.GetBlendShapeWeight(i), Is.Zero);
            Assert.AreEqual(Vector3.zero, station.transform.position);
            Assert.Less(Vector3.Distance(motion.ActualFoot(0), motion.PlantedFoot(0)), .02f);
            var originalFeet = new[] { follow.ActualFoot(0), follow.ActualFoot(1) };
            expression.PlayGesture(GestureKind.Point, 0, 0);
            var pointEnd = Time.time + 2f;
            while(Time.time < pointEnd)
            {
                yield return null;
                Assert.IsFalse(motion.IsStepping, "Pointing alone must not start a turn step");
                for(var i=0;i<2;i++)
                    Assert.Less(Vector3.Distance(originalFeet[i], follow.ActualFoot(i)), .015f,
                        "Both paws remain planted during an isolated point gesture");
            }
            var maxTravel = new float[2];
            var previousSwing = -1;
            var supportStart = Vector3.zero;
            Assert.IsTrue(motion.SetLook(150, 0));
            var until = Time.time + 4.7f;
            while (Time.time < until)
            {
                yield return null;
                Assert.AreEqual(Vector3.zero, station.transform.position, "Logical seat never moves");
                for (var foot = 0; foot < 2; foot++)
                {
                    maxTravel[foot] = Mathf.Max(maxTravel[foot],
                        Vector3.Distance(originalFeet[foot], follow.ActualFoot(foot)));
                    Assert.Less(Vector3.Distance(follow.ActualFoot(foot), follow.TargetFoot(foot)), .08f,
                        "Digitigrade foot should reach the source-driven contact");
                }
                if (motion.SwingFoot >= 0)
                {
                    var support = 1 - motion.SwingFoot;
                    if (motion.SwingFoot != previousSwing) supportStart = follow.ActualFoot(support);
                    else Assert.Less(Vector3.Distance(supportStart, follow.ActualFoot(support)), .08f,
                        "The wolf's support foot must not slide around its turning root");
                }
                previousSwing = motion.SwingFoot;
            }
            Assert.GreaterOrEqual(motion.CompletedSteps, 2);
            Assert.Greater(maxTravel[0], .08f);
            Assert.Greater(maxTravel[1], .08f);
            Assert.IsTrue(motion.SetLook(0, 0));
            yield return new WaitForSeconds(4.7f);
            Assert.Less(Vector3.Distance(originalFeet[0], follow.ActualFoot(0)), .15f,
                "A return to rest must not leave an accumulated foot offset");
            Assert.Less(Vector3.Distance(originalFeet[1], follow.ActualFoot(1)), .15f);
            source.SetActive(false);
            yield return null;
            Assert.IsFalse(wolf.activeSelf, "Wolf must hide immediately with its source avatar");
            Object.Destroy(station);
        }
    }
}
