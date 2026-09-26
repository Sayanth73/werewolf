using System;
using System.Diagnostics;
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
        readonly Func<string, int, AudioClip> injectedStart;
        readonly Action<string> injectedEnd;
        readonly Action<AudioClip> releaseClip;
        AudioClip ownedClip;
        string ownedDevice;
        // Injectable only for synthetic AudioClip lifecycle tests; normal construction uses Unity Microphone.
        public UnityVoiceInput(Func<string, int, AudioClip> start = null,
            Action<string> end = null, Action<AudioClip> release = null)
        {
            injectedStart = start; injectedEnd = end;
            releaseClip = release ?? (clip => UnityEngine.Object.Destroy(clip));
        }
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
            Stop(ownedDevice);
            var clip = injectedStart != null ? injectedStart(device, frequency) :
                Microphone.Start(device, true, 1, frequency);
            ownedClip = clip; ownedDevice = device;
            return clip == null ? null : new Clip(clip);
        }
        public int GetPosition(string device) => Microphone.GetPosition(device);
        public void Stop(string device)
        {
            var captured = ownedClip;
            if (ReferenceEquals(captured, null)) return;
            var currentDevice = ownedDevice;
            ownedClip = null; ownedDevice = null;
            try
            { if (injectedEnd != null) injectedEnd(currentDevice); else Microphone.End(currentDevice); }
            finally { releaseClip(captured); }
        }
    }

    public sealed class VoiceCapture
    {
        readonly IVoiceInput input;
        readonly Func<double> seconds;
        readonly short[] block = new short[VoiceCodec.SamplesPerBlock];
        readonly double[] filter = new double[31];
        readonly double[] history = new double[31];
        IVoiceClip clip;
        string device;
        double startedAt, polledAt, progressAt, windowRemaining, sum;
        int lastPosition, blockLength, historyCursor;
        bool starting, failed;
        public VoiceCapture(IVoiceInput input, Func<double> seconds = null)
        {
            this.input = input ?? throw new ArgumentNullException(nameof(input));
            this.seconds = seconds ?? (() => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency);
        }
        public bool Active { get; private set; }
        public bool Failed => failed;
        public bool NoDevice { get; private set; }
        public bool Start(string selectedDevice)
        {
            Stop(); failed = false; NoDevice = false;
            device = selectedDevice;
            try
            {
                var devices = input.Devices;
                if (devices == null || devices.Length == 0 ||
                    !string.IsNullOrEmpty(device) && Array.IndexOf(devices, device) < 0)
                { NoDevice = true; failed = true; return false; }
                if (string.IsNullOrEmpty(device)) device = devices[0];
                input.GetDeviceCaps(device, out var minimum, out var maximum);
                int requested = minimum == 0 && maximum == 0 ? 48000 :
                    maximum >= 48000 && minimum <= 48000 ? 48000 :
                    maximum >= 44100 && minimum <= 44100 ? 44100 : maximum;
                if (requested <= 0) { failed = true; return false; }
                clip = input.Start(device, requested);
                if (clip == null || clip.Frequency < 16000 || clip.Channels < 1 || clip.Channels > 8 ||
                    clip.Frames <= 0)
                { Stop(); failed = true; return false; }
                startedAt = polledAt = progressAt = seconds();
                PrepareFilter();
                lastPosition = 0; windowRemaining = clip.Frequency / 16000.0;
                sum = 0; blockLength = 0; starting = true;
                return true;
            }
            catch (Exception)
            { Stop(); failed = true; return false; }
        }
        public void Tick(Action<byte[]> send)
        {
            if (clip == null || send == null) return;
            try
            {
                var now = seconds();
                var position = input.GetPosition(device);
                if (position < 0 || position >= clip.Frames)
                { Stop(); failed = true; return; }
                if (starting && position == 0)
                {
                    if (now - startedAt >= 2) { Stop(); failed = true; }
                    return;
                }
                if (starting) { starting = false; Active = true; }
                var advanced = (position - lastPosition + clip.Frames) % clip.Frames;
                if (advanced == 0)
                {
                    if (now - progressAt >= 2) { Stop(); failed = true; }
                    return;
                }
                progressAt = now;
                if (now - polledAt >= clip.Frames / (double)clip.Frequency || advanced > clip.Frames / 2)
                {
                    // The ring no longer identifies which samples are fresh. Discard all history.
                    lastPosition = position; polledAt = now; ResetResampler(); return;
                }
                var offset = lastPosition;
                var maximumFreshFrames = clip.Frequency / 5;
                if (now - polledAt > .2 && advanced > maximumFreshFrames)
                {
                    // A delayed Unity poll must not turn old microphone history into fresh voice.
                    // Keep only the newest 200 ms and restart the filter at that boundary.
                    offset = (offset + advanced - maximumFreshFrames) % clip.Frames;
                    advanced = maximumFreshFrames;
                    ResetResampler();
                }
                while (advanced > 0)
                {
                    var frames = Math.Min(advanced, Math.Min(clip.Frames - offset, 4096));
                    var samples = new float[frames * clip.Channels];
                    if (!clip.GetData(samples, offset)) { Stop(); failed = true; return; }
                    for (var frame = 0; frame < frames; frame++)
                    {
                        double mono = 0;
                        for (var channel = 0; channel < clip.Channels; channel++)
                            mono += samples[frame * clip.Channels + channel];
                        history[historyCursor] = mono / clip.Channels;
                        double filtered = 0;
                        for (var tap = 0; tap < filter.Length; tap++)
                            filtered += filter[tap] * history[(historyCursor - tap + history.Length) % history.Length];
                        historyCursor = (historyCursor + 1) % history.Length;
                        AddSample(filtered, send);
                    }
                    advanced -= frames; offset = (offset + frames) % clip.Frames;
                }
                lastPosition = position; polledAt = now;
            }
            catch (Exception)
            { Stop(); failed = true; }
        }
        void AddSample(double value, Action<byte[]> send)
        {
            // Integrate each input frame over the output window. The box kernel removes
            // frequencies above the reduced sample rate without resetting phase at Tick.
            var remaining = 1.0;
            var ratio = clip.Frequency / 16000.0;
            while (remaining > 1e-9)
            {
                var portion = Math.Min(remaining, windowRemaining);
                sum += value * portion;
                remaining -= portion; windowRemaining -= portion;
                if (windowRemaining > 1e-9) continue;
                var pcm = (short)Math.Max(short.MinValue, Math.Min(short.MaxValue,
                    Math.Round(sum / ratio * short.MaxValue)));
                block[blockLength++] = pcm;
                sum = 0; windowRemaining = ratio;
                if (blockLength != block.Length) continue;
                send(VoiceCodec.Encode321(block));
                blockLength = 0;
            }
        }
        void PrepareFilter()
        {
            Array.Clear(history, 0, history.Length); historyCursor = 0;
            const double cutoffHz = 6800;
            var normalized = cutoffHz / clip.Frequency;
            double total = 0;
            for (var tap = 0; tap < filter.Length; tap++)
            {
                var distance = tap - (filter.Length - 1) / 2.0;
                var sinc = distance == 0 ? 2 * normalized :
                    Math.Sin(2 * Math.PI * normalized * distance) / (Math.PI * distance);
                var hamming = .54 - .46 * Math.Cos(2 * Math.PI * tap / (filter.Length - 1));
                filter[tap] = sinc * hamming; total += filter[tap];
            }
            for (var tap = 0; tap < filter.Length; tap++) filter[tap] /= total;
        }
        void ResetResampler()
        {
            sum = 0; blockLength = 0; windowRemaining = clip.Frequency / 16000.0;
            Array.Clear(history, 0, history.Length); historyCursor = 0;
        }
        public void Stop()
        {
            if (clip != null) try { input.Stop(device); } catch (Exception) { }
            clip = null; Active = false; starting = false;
            failed = false; sum = 0; blockLength = 0; windowRemaining = 0;
            Array.Clear(history, 0, history.Length); historyCursor = 0;
        }
    }
}
