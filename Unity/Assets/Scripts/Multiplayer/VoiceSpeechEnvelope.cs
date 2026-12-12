using System;

namespace Werewolf.Multiplayer
{
    // Local visual energy only. This does not classify speech or add a network signal.
    public static class VoiceSpeechEnvelope
    {
        public const int WindowSamples = 160; // 10 ms at the voice codec's 16 kHz rate.

        public static float FromEnergy(double squaredPcm, int samples)
        {
            if (samples <= 0 || squaredPcm <= 0) return 0f;
            var rms = Math.Sqrt(squaredPcm / samples) / 32768.0;
            // Suppress codec/open-mic noise; normal conversation reaches visible motion.
            return (float)Math.Max(0, Math.Min(1, (rms - 0.018) / 0.16));
        }

        public static float FromPcm(short[] pcm)
        {
            if (pcm == null || pcm.Length == 0) return 0f;
            double energy = 0;
            for (var i = 0; i < pcm.Length; i++) energy += (double)pcm[i] * pcm[i];
            return FromEnergy(energy, pcm.Length);
        }

        public static float Follow(float previous, float measured)
        {
            if (measured <= 0f) return previous * 0.25f;
            return measured > previous ? previous * 0.2f + measured * 0.8f :
                previous * 0.55f + measured * 0.45f;
        }
    }
}
