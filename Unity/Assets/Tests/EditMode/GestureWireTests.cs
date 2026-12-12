using System;
using NUnit.Framework;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class GestureWireTests
    {
        [Test]
        public void IntentAndViewAreBoundedAndRejectInvalidData()
        {
            var id = Guid.NewGuid();
            var intent = GestureWire.WriteIntent(GestureKind.Point, 4, 90f, -12f, 3);
            Assert.That(intent.Length, Is.EqualTo(GestureWire.IntentBytes));
            Assert.That(GestureWire.TryReadIntent(intent, out var kind, out var sequence,
                out var yaw, out var pitch, out var epoch), Is.True);
            Assert.That((kind, sequence, yaw, pitch, epoch), Is.EqualTo((GestureKind.Point, 4, 90f, -12f, 3L)));
            var view = GestureWire.WriteView(id, GestureKind.Nod, 5, 0f, 10f, 3);
            Assert.That(view.Length, Is.EqualTo(GestureWire.ViewBytes));
            Assert.That(GestureWire.TryReadView(view, out var author, out kind, out sequence,
                out yaw, out pitch, out epoch), Is.True);
            Assert.That(author, Is.EqualTo(id));
            Assert.That(kind, Is.EqualTo(GestureKind.Nod));
            Assert.That(GestureWire.TryReadIntent(new byte[GestureWire.IntentBytes - 1],
                out _, out _, out _, out _, out _), Is.False);
            intent[0] = 4;
            Assert.That(GestureWire.TryReadIntent(intent, out _, out _, out _, out _, out _), Is.False);
            Assert.That(GestureWire.Valid(GestureKind.Shake, float.NaN, 0), Is.False);
            Assert.That(GestureWire.Valid(GestureKind.Point, 0, 60), Is.False);
            Assert.That(GestureWire.TryReadView(new byte[GestureWire.ViewBytes + 1],
                out _, out _, out _, out _, out _, out _), Is.False);
        }
    }
}
