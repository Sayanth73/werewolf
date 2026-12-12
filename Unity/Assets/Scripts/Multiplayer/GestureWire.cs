using System;
using System.IO;

namespace Werewolf.Multiplayer
{
    // Visual-only gestures. No game command, role, target or vote data travels here.
    public enum GestureKind : byte { Point = 1, Nod = 2, Shake = 3 }

    public static class GestureWire
    {
        public const int IntentBytes = 21;
        public const int ViewBytes = 37;

        public static bool Valid(GestureKind kind, float yaw, float pitch) =>
            (kind == GestureKind.Point || kind == GestureKind.Nod || kind == GestureKind.Shake) &&
            float.IsFinite(yaw) && yaw >= -180f && yaw <= 180f &&
            float.IsFinite(pitch) && pitch >= -60f && pitch <= 58f;

        public static byte[] WriteIntent(GestureKind kind, int sequence, float yaw, float pitch, long epoch)
        {
            if (!Valid(kind, yaw, pitch) || sequence <= 0 || epoch < 0)
                throw new ArgumentException("Invalid gesture intent");
            using (var stream = new MemoryStream(IntentBytes))
            using (var writer = new BinaryWriter(stream))
            { writer.Write((byte)kind); writer.Write(sequence); writer.Write(yaw); writer.Write(pitch);
              writer.Write(epoch); return stream.ToArray(); }
        }

        public static bool TryReadIntent(byte[] payload, out GestureKind kind, out int sequence,
            out float yaw, out float pitch, out long epoch)
        {
            kind = 0; sequence = 0; yaw = pitch = 0; epoch = 0;
            if (payload == null || payload.Length != IntentBytes) return false;
            using (var reader = new BinaryReader(new MemoryStream(payload, false)))
            { kind = (GestureKind)reader.ReadByte(); sequence = reader.ReadInt32();
              yaw = reader.ReadSingle(); pitch = reader.ReadSingle(); epoch = reader.ReadInt64(); }
            return sequence > 0 && epoch >= 0 && Valid(kind, yaw, pitch);
        }

        public static byte[] WriteView(Guid playerId, GestureKind kind, int sequence,
            float yaw, float pitch, long epoch)
        {
            if (playerId == Guid.Empty) throw new ArgumentException("Missing gesture sender", nameof(playerId));
            var payload = new byte[ViewBytes];
            Buffer.BlockCopy(playerId.ToByteArray(), 0, payload, 0, 16);
            Buffer.BlockCopy(WriteIntent(kind, sequence, yaw, pitch, epoch), 0, payload, 16, IntentBytes);
            return payload;
        }

        public static bool TryReadView(byte[] payload, out Guid playerId, out GestureKind kind,
            out int sequence, out float yaw, out float pitch, out long epoch)
        {
            playerId = Guid.Empty; kind = 0; sequence = 0; yaw = pitch = 0; epoch = 0;
            if (payload == null || payload.Length != ViewBytes) return false;
            var id = new byte[16]; Buffer.BlockCopy(payload, 0, id, 0, 16);
            playerId = new Guid(id);
            var intent = new byte[IntentBytes]; Buffer.BlockCopy(payload, 16, intent, 0, IntentBytes);
            return playerId != Guid.Empty && TryReadIntent(intent, out kind, out sequence,
                out yaw, out pitch, out epoch);
        }
    }
}
