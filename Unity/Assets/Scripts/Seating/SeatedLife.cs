using UnityEngine;

namespace Werewolf.Phase01
{
    /// <summary>Cosmetic playback only. Never moves the seat, camera or game target.</summary>
    public sealed class SeatedLife : MonoBehaviour
    {
        Animator animator;
        public float Phase { get; private set; }
        public float PlaybackSpeed { get; private set; }

        public void Configure(string identity)
        {
            animator = GetComponentInChildren<Animator>();
            if (animator == null || animator.runtimeAnimatorController == null) return;
            // Stable across processes, unlike string.GetHashCode; no gameplay RNG.
            uint seed = 2166136261;
            foreach (var c in identity ?? "villager") seed = unchecked((seed ^ c) * 16777619);
            Phase = (seed % 10007) / 10007f;
            PlaybackSpeed = .94f + ((seed >> 16) % 1009) / 1009f * .12f;
            animator.applyRootMotion = false;
            animator.speed = PlaybackSpeed;
            animator.Play(0, 0, Phase);
        }
    }
}
