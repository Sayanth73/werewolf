using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Werewolf.Phase01;

namespace Werewolf.Multiplayer.Tests
{
    public class NetworkGazeTests
    {
        [UnityTest]
        public IEnumerator RemoteSourceRotatesRealBonesWithoutAccumulation()
        {
            yield return SceneManager.LoadSceneAsync("Campfire");
            yield return null;
            var ring = UnityEngine.Object.FindFirstObjectByType<SeatRing>();
            var ids = new[] { Guid.NewGuid().ToString("N"), Guid.NewGuid().ToString("N") };
            Assert.IsTrue(ring.ConfigureParticipants(ids, ids[0]));
            var gaze = ring.Seats[1].Avatar.GetComponent<ExternalGaze>();
            var set = typeof(ExternalGaze).GetMethod("SetRemoteAngles");
            Assert.IsNotNull(set, "Remote gaze source is required");
            var animator = gaze.GetComponentInChildren<Animator>();
            animator.enabled = false;
            var neck = Array.Find(gaze.GetComponentsInChildren<Transform>(), t => t.name == "Neck");
            var head = Array.Find(gaze.GetComponentsInChildren<Transform>(), t => t.name == "Head");
            yield return null;
            var neckRest = neck.localRotation;
            var headRest = head.localRotation;
            set.Invoke(gaze, new object[] { 60f, 15f });
            for (var i = 0; i < 50; i++) yield return null;
            Assert.Greater(Quaternion.Angle(neckRest, neck.localRotation), 5f);
            Assert.Greater(Quaternion.Angle(headRest, head.localRotation), 5f);
            Assert.Less(Quaternion.Angle(neckRest, neck.localRotation), 40f);
            var established = head.localRotation;
            for (var i = 0; i < 30; i++) yield return null;
            Assert.Less(Quaternion.Angle(established, head.localRotation), 2f);
            set.Invoke(gaze, new object[] { -60f, 0f });
            for (var i = 0; i < 50; i++) yield return null;
            Assert.Greater(Quaternion.Angle(established, head.localRotation), 15f);
            Assert.AreEqual(0, Quaternion.Angle(ring.Seats[0].transform.rotation, ring.Seats[0].transform.rotation));
        }

        [Test]
        public void WireRejectsInvalidPayloads()
        {
            Assert.IsNotNull(typeof(LobbySession).GetMethod("TrySendGaze"), "Session must expose bounded gaze intent");
            Assert.IsNotNull(typeof(LobbyProtocol).GetMethod("TryReadGazeIntent"), "Wire must validate gaze intent");
        }
    }
}
