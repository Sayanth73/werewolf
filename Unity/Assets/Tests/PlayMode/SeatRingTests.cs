using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Werewolf.Phase01.Tests
{
    public class SeatRingTests
    {
        [UnityTest]
        public IEnumerator SceneSupportsEveryCountAndAtomicReplacement()
        {
            yield return SceneManager.LoadSceneAsync("Campfire");
            yield return null;
            var ring = Object.FindFirstObjectByType<SeatRing>();
            Assert.IsNotNull(ring);
            for (var count = 6; count <= 12; count++)
            {
                Assert.IsTrue(ring.Configure(count));
                yield return null;
                Assert.AreEqual(count, ring.Seats.Count);
                Assert.AreEqual(count, ring.GetComponentsInChildren<SeatInstance>().Length);
                foreach (var seat in ring.Seats)
                {
                    Assert.IsNotNull(seat.Bench);
                    Assert.IsNotNull(seat.Avatar);
                    Assert.AreEqual(seat.transform, seat.Bench.transform.parent);
                    Assert.AreEqual(seat.transform, seat.Avatar.transform.parent);
                }
            }
            var previous = new SeatInstance[ring.Seats.Count];
            for (var i = 0; i < previous.Length; i++) previous[i] = ring.Seats[i];
            Assert.IsFalse(ring.Configure(5));
            Assert.IsFalse(ring.Configure(13));
            Assert.AreEqual(12, ring.Seats.Count);
            for (var i = 0; i < previous.Length; i++) Assert.AreSame(previous[i], ring.Seats[i]);
            Assert.IsTrue(ring.Configure(6));
            yield return null;
            Assert.AreEqual(6, ring.GetComponentsInChildren<SeatInstance>().Length);
        }
    }
}
