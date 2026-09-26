using System;

namespace Werewolf.Multiplayer
{
    public static class VoiceCodec
    {
        public const int SamplesPerBlock = 321;
        public const int BlockBytes = 164;
        static readonly int[] Steps = { 7,8,9,10,11,12,13,14,16,17,19,21,23,25,28,31,34,37,41,45,50,55,60,66,73,80,88,97,107,118,130,143,157,173,190,209,230,253,279,307,337,371,408,449,494,544,598,658,724,796,876,963,1060,1166,1282,1411,1552,1707,1878,2066,2272,2499,2749,3024,3327,3660,4026,4428,4871,5358,5894,6484,7132,7845,8630,9493,10442,11487,12635,13899,15289,16818,18500,20350,22385,24623,27086,29794,32767 };
        static readonly int[] IndexChange = { -1,-1,-1,-1,2,4,6,8 };

        static int Clamp(int value, int minimum, int maximum) => Math.Max(minimum, Math.Min(maximum, value));

        static short Apply(int nibble, ref int predictor, ref int index)
        {
            int step = Steps[index];
            int difference = step >> 3;
            if ((nibble & 1) != 0) difference += step >> 2;
            if ((nibble & 2) != 0) difference += step >> 1;
            if ((nibble & 4) != 0) difference += step;
            predictor = Clamp(predictor + ((nibble & 8) != 0 ? -difference : difference), short.MinValue, short.MaxValue);
            index = Clamp(index + IndexChange[nibble & 7], 0, 88);
            return (short)predictor;
        }

        public static byte[] Encode321(short[] pcm)
        {
            if (pcm == null || pcm.Length != SamplesPerBlock) throw new ArgumentException("Expected 321 PCM samples", nameof(pcm));
            byte[] best = null;
            long bestError = long.MaxValue;
            for (int initialIndex = 0; initialIndex <= 88; initialIndex++)
            {
                var block = new byte[BlockBytes];
                int predictor = pcm[0], index = initialIndex;
                long error = 0;
                block[0] = (byte)predictor; block[1] = (byte)(predictor >> 8); block[2] = (byte)initialIndex;
                for (int sample = 1; sample < SamplesPerBlock; sample++)
                {
                    int delta = pcm[sample] - predictor;
                    int step = Steps[index], magnitude = Math.Abs(delta), code = 0;
                    if (magnitude >= step) { code |= 4; magnitude -= step; }
                    if (magnitude >= step >> 1) { code |= 2; magnitude -= step >> 1; }
                    if (magnitude >= step >> 2) code |= 1;
                    if (delta < 0) code |= 8;
                    Apply(code, ref predictor, ref index);
                    long difference = pcm[sample] - predictor;
                    error += difference * difference;
                    int offset = 4 + (sample - 1) / 2;
                    if ((sample & 1) == 1) block[offset] = (byte)code;
                    else block[offset] |= (byte)(code << 4);
                }
                if (error < bestError) { bestError = error; best = block; }
            }
            return best;
        }

        public static short[] DecodeBlock(byte[] block)
        {
            if (block == null || (block.Length != BlockBytes && block.Length != 256))
                throw new ArgumentException("Expected 164 or 256 byte IMA-WAV block", nameof(block));
            int index = block[2];
            if (index > 88 || block[3] != 0) throw new ArgumentException("Invalid IMA-WAV header", nameof(block));
            int predictor = (short)(block[0] | block[1] << 8);
            var pcm = new short[1 + (block.Length - 4) * 2];
            pcm[0] = (short)predictor;
            int sample = 1;
            for (int i = 4; i < block.Length; i++)
            {
                pcm[sample++] = Apply(block[i] & 15, ref predictor, ref index);
                pcm[sample++] = Apply(block[i] >> 4, ref predictor, ref index);
            }
            return pcm;
        }
    }
}
