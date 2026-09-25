using System;
using UnityEngine;

namespace Werewolf.Phase01
{
    public readonly struct SeatPose
    {
        public readonly int Id;
        public readonly Vector3 Position;
        public readonly Quaternion Rotation;
        public SeatPose(int id, Vector3 position, Quaternion rotation)
        { Id = id; Position = position; Rotation = rotation; }
    }

    public static class SeatLayout
    {
        public static float RadiusFor(int count)
        {
            if (count < 6 || count > 12) throw new ArgumentOutOfRangeException(nameof(count));
            return Mathf.Lerp(2.6f, 3.4f, (count - 6) / 6f);
        }

        public static SeatPose[] Create(int count, float radius)
        {
            if (count < 6 || count > 12) throw new ArgumentOutOfRangeException(nameof(count));
            if (float.IsNaN(radius) || float.IsInfinity(radius) || radius < 2.5f || radius > 20f)
                throw new ArgumentOutOfRangeException(nameof(radius));
            var poses = new SeatPose[count];
            for (var id = 0; id < count; id++)
            {
                var angle = id * Mathf.PI * 2f / count - Mathf.PI / 2f;
                var position = new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius);
                poses[id] = new SeatPose(id, position, Quaternion.LookRotation(-position.normalized, Vector3.up));
            }
            return poses;
        }
    }
}
