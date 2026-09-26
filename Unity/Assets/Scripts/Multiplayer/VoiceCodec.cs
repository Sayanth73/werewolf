using System;

namespace Werewolf.Multiplayer
{
    public static class VoiceCodec
    {
        public const int SamplesPerBlock = 321;
        public const int BlockBytes = 164;
        public static byte[] Encode321(short[] pcm) => new byte[BlockBytes];
        public static short[] DecodeBlock(byte[] block) => new short[0];
    }
}
