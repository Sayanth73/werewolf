using System;

namespace Werewolf.Multiplayer
{
    // Network voice is deliberately independent of game chat and gaze permissions.
    public static class VoiceWire
    {
        public const int BlockBytes = 164;
        public const int IntentBytes = 176;
        public const int FrameBytes = 192;

        public static byte[] WriteIntent(long epoch, uint sequence, byte[] block) => new byte[IntentBytes];
        public static bool TryReadIntent(byte[] payload, out long epoch, out uint sequence, out byte[] block)
        { epoch = 0; sequence = 0; block = null; return false; }
        public static byte[] WriteFrame(Guid author, long epoch, uint sequence, byte[] block) => new byte[FrameBytes];
        public static bool TryReadFrame(byte[] payload, out Guid author, out long epoch, out uint sequence, out byte[] block)
        { author = Guid.Empty; epoch = 0; sequence = 0; block = null; return false; }
        public static byte[] WriteAccess(long epoch, bool canSend, Guid[] audible) => Array.Empty<byte>();
        public static bool TryReadAccess(byte[] payload, out long epoch, out bool canSend, out Guid[] audible)
        { epoch = 0; canSend = false; audible = null; return false; }
    }
}
