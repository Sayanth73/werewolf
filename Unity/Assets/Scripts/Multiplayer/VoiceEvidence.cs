using System;
using System.Diagnostics;

namespace Werewolf.Multiplayer
{
    // Local Player QA source. The normal VoiceController, codec, TLS route and
    // AudioSource callback stay in use; this replaces only the OS microphone.
    public sealed class VoiceEvidence
    {
        sealed class Permission : IVoicePermission
        {
            public VoicePermissionStatus Status = VoicePermissionStatus.Authorized;
            public VoicePermissionStatus GetStatus() => Status;
            public VoicePermissionStatus RequestAtUserGesture() => Status;
            public void CancelPending() { }
        }

        sealed class Tone : IVoiceClip
        {
            public int Frequency => 48000;
            public int Channels => 1;
            public int Frames => 48000;
            public bool GetData(float[] data, int offsetFrames)
            {
                for (int i = 0; i < data.Length; i++)
                    data[i] = (float)(0.28 * Math.Sin(2 * Math.PI * 440 *
                        ((offsetFrames + i) % Frames) / Frequency));
                return true;
            }
        }

        sealed class Input : IVoiceInput
        {
            long started;
            bool running;
            public int Starts { get; private set; }
            public string[] Devices => new[] { "QA signal synthétique" };
            public void GetDeviceCaps(string device, out int minimum, out int maximum)
            { minimum = maximum = 48000; }
            public IVoiceClip Start(string device, int frequency)
            {
                if (device != Devices[0] || frequency != 48000)
                    throw new ArgumentException("Unexpected synthetic source");
                Starts++; running = true; started = Stopwatch.GetTimestamp();
                return new Tone();
            }
            public int GetPosition(string device)
            {
                if (!running) return 0;
                return (int)((Stopwatch.GetTimestamp() - started) * 48000L /
                    Stopwatch.Frequency % 48000);
            }
            public void Stop(string device) { running = false; }
        }

        public static VoiceEvidence Current { get; private set; }
        readonly Permission permission = new Permission();
        readonly Input input = new Input();
        public int SyntheticStarts => input.Starts;
        public VoicePermissionStatus PermissionStatus
        { get => permission.Status; set => permission.Status = value; }
        public static VoiceController CreateController()
        {
            Current = new VoiceEvidence();
            return new VoiceController(Current.permission, Current.input);
        }
    }
}
