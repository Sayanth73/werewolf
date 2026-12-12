using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Werewolf.Multiplayer;

namespace Werewolf.Phase01.Tests
{
    // Ref04 §§1–2,5,8: visual additions do not move stations, vote, or outlive visibility.
    public class AvatarExpressionTests
    {
        [UnityTest]
        public IEnumerator MouthTracksEnergyAndHiddenAvatarClosesImmediately()
        {
            var anchor=new GameObject("ExpressionTest");
            var avatar=Object.Instantiate(Resources.Load<GameObject>("StandingVillager"),anchor.transform);
            avatar.AddComponent<StandingMotion>().Configure("expression");
            var expression=avatar.AddComponent<AvatarExpression>();
            yield return null;
            Assert.IsTrue(expression.HasMouth,"Real supplied character must expose MouthOpen");
            expression.SetSpeech(.7f);
            yield return new WaitForSeconds(.15f);
            Assert.That(expression.MouthOpening,Is.InRange(.65f,.75f));
            expression.SetSpeech(0);
            yield return new WaitForSeconds(.15f);
            Assert.That(expression.MouthOpening,Is.Zero);
            expression.SetSpeech(1);
            expression.PlayGesture(GestureKind.Nod,0,0);
            yield return null;
            avatar.SetActive(false);
            Assert.That(expression.MouthOpening,Is.Zero);
            Assert.IsFalse(expression.IsGesturing);
            Object.Destroy(anchor);
        }
        [UnityTest]
        public IEnumerator GesturesMoveHeadAndHandThenReturnWithoutMovingFeet()
        {
            var anchor=new GameObject("GestureTest");
            var avatar=Object.Instantiate(Resources.Load<GameObject>("StandingVillager"),anchor.transform);
            var motion=avatar.AddComponent<StandingMotion>();motion.Configure("gesture");
            var expression=avatar.AddComponent<AvatarExpression>();
            yield return null;
            var hand=avatar.GetComponentsInChildren<Transform>().Single(t=>t.name=="Hand.R");
            var head=avatar.GetComponentsInChildren<Transform>().Single(t=>t.name=="Head");
            var start=hand.position; var rotation=head.localRotation;
            expression.PlayGesture(GestureKind.Point,0,0);
            yield return new WaitForSeconds(.7f);
            Assert.Greater(Vector3.Distance(start,hand.position),.25f);
            Assert.Less(Vector3.Distance(motion.ActualFoot(0),motion.PlantedFoot(0)),.01f);
            yield return new WaitForSeconds(1.4f);
            Assert.IsFalse(expression.IsGesturing);
            Assert.Less(Vector3.Distance(start,hand.position),.1f);
            expression.PlayGesture(GestureKind.Nod,0,0);
            yield return new WaitForSeconds(.44f);
            Assert.Greater(Quaternion.Angle(rotation,head.localRotation),3);
            Assert.AreEqual(Vector3.zero,anchor.transform.position);
            yield return new WaitForSeconds(1);
            Assert.IsFalse(expression.IsGesturing);
            Object.Destroy(anchor);
        }
    }
}
