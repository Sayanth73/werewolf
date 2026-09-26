using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Werewolf.Phase01;

namespace Werewolf.Multiplayer.Tests
{
    public class NetworkSeatsTests
    {
        [UnityTest]
        public IEnumerator NetworkRosterUsesRealLocalSeatAndRejectsInvalidChanges()
        {
            yield return SceneManager.LoadSceneAsync("Campfire");
            yield return null;
            var ring = UnityEngine.Object.FindFirstObjectByType<SeatRing>();
            Assert.IsNotNull(ring);
            var configure = typeof(SeatRing).GetMethod("ConfigureParticipants");
            Assert.IsNotNull(configure, "SeatRing needs the network roster contract");
            var ids = Enumerable.Range(0, 12).Select(i => Guid.NewGuid().ToString("N")).ToArray();
            foreach (var count in new[] { 1, 2, 5, 6, 7, 8, 9, 10, 11, 12 })
            {
                var roster = ids.Take(count).ToArray();
                Assert.IsTrue((bool)configure.Invoke(ring, new object[] { roster, roster[count - 1] }));
                yield return null;
                Assert.AreEqual(count, ring.Seats.Count);
                Assert.AreEqual(roster[count - 1], ring.LocalSeat.GetType().GetProperty("PlayerId")?.GetValue(ring.LocalSeat));
                Assert.AreEqual(count - 1, ring.LocalSeat.Id);
                Assert.AreEqual(count, ring.Seats.Count(s => s.Avatar != null));
                Assert.AreEqual(Math.Max(6, count), ring.GetComponentsInChildren<Transform>()
                    .Count(t => t.name.StartsWith("Bench_", StringComparison.Ordinal) &&
                        t.parent != null && t.parent.name.StartsWith("Seat_", StringComparison.Ordinal)));
            }
            var previous = ring.LocalSeat;
            Assert.IsFalse((bool)configure.Invoke(ring, new object[] { new[] { ids[0], ids[0] }, ids[0] }));
            Assert.IsFalse((bool)configure.Invoke(ring, new object[] { ids, "unknown" }));
            Assert.AreSame(previous, ring.LocalSeat);
            Assert.IsTrue((bool)configure.Invoke(ring, new object[] { new[] { ids[0] }, ids[0] }));
            yield return null;
            Assert.AreEqual(1, ring.GetComponentsInChildren<SeatInstance>().Length);
        }
    }
}
