using NUnit.Framework;
using UnityEngine;

namespace Werewolf.Phase01.Tests
{
    public class SeatLayoutTests
    {
        [Test]
        public void EverySupportedCountHasUniqueSeatsFacingTheFire()
        {
            for (var count = 6; count <= 12; count++)
            {
                var seats = SeatLayout.Create(count, SeatLayout.RadiusFor(count));
                Assert.AreEqual(count, seats.Length);
                for (var i = 0; i < count; i++)
                {
                    Assert.AreEqual(i, seats[i].Id);
                    Assert.That(Vector3.Angle(seats[i].Rotation * Vector3.forward, -seats[i].Position), Is.LessThan(.05f));
                    for (var j = 0; j < i; j++)
                        Assert.That(Vector3.Distance(seats[i].Position, seats[j].Position), Is.GreaterThan(1.6f));
                }
            }
        }

        [Test]
        public void InvalidCountsAndRadiusAreRejected()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => SeatLayout.Create(5, 3));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => SeatLayout.Create(13, 3));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => SeatLayout.Create(6, float.NaN));
        }
    }
}
