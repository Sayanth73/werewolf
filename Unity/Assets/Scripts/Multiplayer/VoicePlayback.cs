using System;
using UnityEngine;

namespace Werewolf.Multiplayer
{
    public sealed class VoicePlayback : MonoBehaviour
    {
        public void Initialize(Guid localId) { }
        public void Enqueue(Guid sender, long epoch, uint sequence, short[] pcm) { }
        public void Reset(long epoch) { }
        public void SetVolume(float gain) { }
        public void Stop() { }
        public int BufferedBlocks(Guid sender) => 0;
        public int SourceCount => 0;
        public int ObservedNonzeroSamples => 0;
    }
}
