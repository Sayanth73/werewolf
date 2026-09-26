using System;
using System.Collections;
using System.Threading;
using System.Threading.Tasks;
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
            yield return new WaitForSecondsRealtime(.5f);
            for (var i = 0; i < 5; i++) yield return null;
            Assert.Greater(Quaternion.Angle(neckRest, neck.localRotation), 5f);
            Assert.Greater(Quaternion.Angle(headRest, head.localRotation), 5f);
            Assert.Less(Quaternion.Angle(neckRest, neck.localRotation), 40f);
            var established = head.localRotation;
            yield return new WaitForSecondsRealtime(.2f);
            Assert.Less(Quaternion.Angle(established, head.localRotation), 2f);
            set.Invoke(gaze, new object[] { -60f, 0f });
            yield return new WaitForSecondsRealtime(.5f);
            Assert.Greater(Quaternion.Angle(established, head.localRotation), 15f);
            Assert.AreEqual(0, Quaternion.Angle(ring.Seats[0].transform.rotation, ring.Seats[0].transform.rotation));
        }

        [Test]
        public void WireRejectsInvalidPayloads()
        {
            Assert.IsFalse(LobbyProtocol.TryReadGazeIntent(LobbyProtocol.GazeIntent(1, float.NaN, 0), out _, out _, out _));
            Assert.IsFalse(LobbyProtocol.TryReadGazeIntent(LobbyProtocol.GazeIntent(1, 181, 0), out _, out _, out _));
            Assert.IsFalse(LobbyProtocol.TryReadGazeIntent(LobbyProtocol.GazeIntent(0, 0, 0), out _, out _, out _));
            Assert.IsFalse(LobbyProtocol.TryReadGazeIntent(new byte[28], out _, out _, out _));
        }

        [UnityTest]
        public IEnumerator RealTlsIntentTurnsOnlyTheIdentifiedAvatar()
        {
            yield return SceneManager.LoadSceneAsync("Campfire");
            yield return null;
            var ring = UnityEngine.Object.FindFirstObjectByType<SeatRing>();
            using (var host = new LobbySession()) using (var guest = new LobbySession())
            {
                var start = host.HostAsync(new HostOptions { Nickname = "Hôte", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                while (!start.IsCompleted) yield return null;
                if (start.IsFaulted) throw start.Exception;
                var join = guest.JoinAsync(host.HostInvitation, "Invité", CancellationToken.None);
                var deadline = Time.realtimeSinceStartup + 10f;
                while (!join.IsCompleted && Time.realtimeSinceStartup < deadline)
                { host.Pump(); yield return null; }
                Assert.IsTrue(join.IsCompleted);
                if (join.IsFaulted) throw join.Exception;
                Assert.AreEqual(LobbyState.Joined, guest.State);
                var presenter = new GameObject("TestPresenter").AddComponent<LobbyScenePresenter>();
                presenter.Initialize(host, ring);
                yield return null;
                Assert.AreEqual(2, ring.Count);
                var target = ring.Seats[1].Avatar.GetComponent<ExternalGaze>();
                target.GetComponentInChildren<Animator>().enabled = false;
                var head = Array.Find(target.GetComponentsInChildren<Transform>(), t => t.name == "Head");
                var other = ring.Seats[0].Avatar.transform.rotation;
                yield return null;
                var rest = head.localRotation;
                Guid deliveredId = Guid.Empty;
                host.GazeReceived += sample => { if (sample.PlayerId == guest.LocalPlayerId) deliveredId = sample.PlayerId; };
                Assert.IsTrue(guest.TrySendGaze(60f, 15f));
                deadline = Time.realtimeSinceStartup + 5f;
                while (target.AppliedYaw < 55f && Time.realtimeSinceStartup < deadline)
                { host.Pump(); guest.Pump(); yield return null; }
                Assert.Greater(target.AppliedYaw, 50f);
                Assert.AreEqual(guest.LocalPlayerId, deliveredId);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.Greater(Quaternion.Angle(rest, head.localRotation), 10f);
                Assert.Less(Quaternion.Angle(rest, head.localRotation), 55f);
                Assert.AreEqual(other, ring.Seats[0].Avatar.transform.rotation);
                Guid projectedId = Guid.Empty;
                guest.GazeReceived += sample => projectedId = sample.PlayerId;
                presenter.enabled = false;
                yield return new WaitForSecondsRealtime(.12f);
                Assert.IsTrue(host.TrySendGaze(-60f, 0f));
                deadline = Time.realtimeSinceStartup + 5f;
                while (projectedId == Guid.Empty && Time.realtimeSinceStartup < deadline)
                { host.Pump(); guest.Pump(); yield return null; }
                Assert.AreEqual(host.LocalPlayerId, projectedId);
                UnityEngine.Object.Destroy(presenter.gameObject);
            }
        }
    }
}
