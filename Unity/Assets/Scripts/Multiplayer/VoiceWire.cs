using System;
using System.IO;

namespace Werewolf.Multiplayer
{
    // VoiceIntent has no claimed author or audience. TLS membership supplies identity.
    public static class VoiceWire
    {
        public const int BlockBytes = 164;
        public const int IntentBytes = 176;
        public const int FrameBytes = 192;
        public const int MaximumListeners = 11;

        public static byte[] WriteIntent(long epoch, uint sequence, byte[] block)
        {
            if (epoch <= 0 || sequence == 0 || block == null || block.Length != BlockBytes ||
                block[2] > 88 || block[3] != 0)
                throw new ArgumentException("Invalid voice intent");
            var bytes = new byte[IntentBytes];
            Buffer.BlockCopy(BitConverter.GetBytes(epoch), 0, bytes, 0, 8);
            Buffer.BlockCopy(BitConverter.GetBytes(sequence), 0, bytes, 8, 4);
            Buffer.BlockCopy(block, 0, bytes, 12, BlockBytes);
            return bytes;
        }
        public static bool TryReadIntent(byte[] payload, out long epoch, out uint sequence, out byte[] block)
        {
            epoch = 0; sequence = 0; block = null;
            if (payload == null || payload.Length != IntentBytes) return false;
            epoch = BitConverter.ToInt64(payload, 0); sequence = BitConverter.ToUInt32(payload, 8);
            if (epoch <= 0 || sequence == 0 || payload[14] > 88 || payload[15] != 0) return false;
            block = new byte[BlockBytes]; Buffer.BlockCopy(payload, 12, block, 0, BlockBytes);
            return true;
        }
        public static byte[] WriteFrame(Guid author, long epoch, uint sequence, byte[] block)
        {
            if (author == Guid.Empty) throw new ArgumentException("Missing authenticated author");
            var bytes = new byte[FrameBytes];
            Buffer.BlockCopy(author.ToByteArray(), 0, bytes, 0, 16);
            Buffer.BlockCopy(WriteIntent(epoch, sequence, block), 0, bytes, 16, IntentBytes);
            return bytes;
        }
        public static bool TryReadFrame(byte[] payload, out Guid author, out long epoch, out uint sequence, out byte[] block)
        {
            author = Guid.Empty; epoch = 0; sequence = 0; block = null;
            if (payload == null || payload.Length != FrameBytes) return false;
            var id = new byte[16]; Buffer.BlockCopy(payload, 0, id, 0, 16); author = new Guid(id);
            if (author == Guid.Empty) return false;
            var intent = new byte[IntentBytes]; Buffer.BlockCopy(payload, 16, intent, 0, IntentBytes);
            return TryReadIntent(intent, out epoch, out sequence, out block);
        }
        public static byte[] WriteAccess(long epoch, bool canSend, Guid[] audible)
        {
            if (epoch <= 0 || audible == null || audible.Length > MaximumListeners)
                throw new ArgumentException("Invalid voice access");
            using (var stream = new MemoryStream()) using (var writer = new BinaryWriter(stream))
            {
                writer.Write(epoch); writer.Write((byte)(canSend ? 1 : 0)); writer.Write((byte)audible.Length);
                foreach (var id in audible)
                { if (id == Guid.Empty) throw new ArgumentException("Invalid listener"); writer.Write(id.ToByteArray()); }
                return stream.ToArray();
            }
        }
        public static bool TryReadAccess(byte[] payload, out long epoch, out bool canSend, out Guid[] audible)
        {
            epoch = 0; canSend = false; audible = null;
            if (payload == null || payload.Length < 10 || payload.Length > 10 + 16 * MaximumListeners) return false;
            epoch = BitConverter.ToInt64(payload, 0);
            var count = payload[9];
            if (epoch <= 0 || payload[8] > 1 || count > MaximumListeners || payload.Length != 10 + count * 16)
                return false;
            canSend = payload[8] != 0; audible = new Guid[count];
            for (int i = 0; i < count; i++)
            {
                var id = new byte[16]; Buffer.BlockCopy(payload, 10 + i * 16, id, 0, 16);
                audible[i] = new Guid(id);
                if (audible[i] == Guid.Empty) return false;
                for (int j = 0; j < i; j++) if (audible[i] == audible[j]) return false;
            }
            return true;
        }
    }
}
