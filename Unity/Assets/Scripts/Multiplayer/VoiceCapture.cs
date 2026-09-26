using System;
using UnityEngine;

namespace Werewolf.Multiplayer
{
    public interface IVoiceClip
    {
        int Frequency { get; }
        int Channels { get; }
        int Frames { get; }
        bool GetData(float[] data, int offsetFrames);
    }

    public interface IVoiceInput
    {
        string[] Devices { get; }
        void GetDeviceCaps(string device, out int minimum, out int maximum);
        IVoiceClip Start(string device, int frequency);
        int GetPosition(string device);
        void Stop(string device);
    }

    public sealed class UnityVoiceInput : IVoiceInput
    {
        sealed class Clip : IVoiceClip
        {
            readonly AudioClip clip;
            public Clip(AudioClip clip) { this.clip = clip; }
            public int Frequency => clip.frequency;
            public int Channels => clip.channels;
            public int Frames => clip.samples;
            public bool GetData(float[] data, int offsetFrames) => clip.GetData(data, offsetFrames);
        }

        public string[] Devices => Microphone.devices;
        public void GetDeviceCaps(string device, out int minimum, out int maximum)
            => Microphone.GetDeviceCaps(device, out minimum, out maximum);
        public IVoiceClip Start(string device, int frequency)
        {
            var clip = Microphone.Start(device, true, 1, frequency);
            return clip == null ? null : new Clip(clip);
        }
        public int GetPosition(string device) => Microphone.GetPosition(device);
        public void Stop(string device) => Microphone.End(device);
    }

    public sealed class VoiceCapture
    {
        public VoiceCapture(IVoiceInput input, Func<double> seconds = null) { }
        public bool Active => false;
        public bool Failed => false;
        public bool Start(string device) => false;
        public void Tick(Action<byte[]> send) { }
        public void Stop() { }
    }
}
