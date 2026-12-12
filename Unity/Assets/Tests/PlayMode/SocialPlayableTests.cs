using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Werewolf.Phase01.Tests
{
    // Ref04 §§1–2,5,8: anchored participant; offline cosmetic simulation only.
    public class SocialPlayableTests
    {
        [UnityTest]
        public IEnumerator PlayerOwnsEyeLevelViewAcrossConversationTurns()
        {
            yield return SceneManager.LoadSceneAsync("Campfire");
            yield return null;
            var ring=Object.FindFirstObjectByType<SeatRing>();
            typeof(SeatRing).GetField("avatarPrefab",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
                .SetValue(ring,Resources.Load<GameObject>("StandingVillager"));
            var demo=new GameObject("PlayableTest").AddComponent<SocialCrowdDemo>();
            demo.Interactive=true;demo.EnableMicrophone=false;
            float deadline=Time.time+12;
            while(!demo.Ready && Time.time<deadline)yield return null;
            Assert.IsTrue(demo.Ready);
            var view=demo.PlayerView;var camera=Camera.main;
            var anchor=view.SeatAnchor;
            Assert.That(camera.transform.position.y-anchor.position.y,Is.EqualTo(1.63f).Within(.01f));
            view.SetInputCaptured(false);view.SetOrientation(67,12);
            var position=camera.transform.position;var rotation=camera.transform.rotation;
            var anchorPosition=anchor.position;
            float until=Time.time+6;
            while(Time.time<until)
            {
                yield return null;
                Assert.That(demo.ActiveSpeaker,Is.InRange(1,5),"User never receives a scripted line");
                Assert.Less(Vector3.Distance(camera.transform.position,position),.001f);
                Assert.Less(Quaternion.Angle(camera.transform.rotation,rotation),.01f);
                Assert.Less(Vector3.Distance(anchor.position,anchorPosition),.001f);
            }
            Assert.IsFalse(demo.TryPlayerGesture(Werewolf.Multiplayer.GestureKind.Point),"Released pointer cannot trigger a gesture");
            Object.Destroy(demo.gameObject);
        }
    }
}
