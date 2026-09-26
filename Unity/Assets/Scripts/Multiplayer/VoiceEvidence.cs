using System;
using System.Diagnostics;
using System.Collections.Generic;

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
            public int Stops { get; private set; }
            public bool Running => running;
            public bool DevicesAvailable = true;
            public bool FailNextStart;
            public string[] Devices => DevicesAvailable ? new[] { "QA signal synthétique" } : Array.Empty<string>();
            public void GetDeviceCaps(string device, out int minimum, out int maximum)
            { minimum = maximum = 48000; }
            public IVoiceClip Start(string device, int frequency)
            {
                if (device != Devices[0] || frequency != 48000)
                    throw new ArgumentException("Unexpected synthetic source");
                if (FailNextStart) { FailNextStart = false; return null; }
                Starts++; running = true; started = Stopwatch.GetTimestamp();
                return new Tone();
            }
            public int GetPosition(string device)
            {
                if (!running) return 0;
                return (int)((Stopwatch.GetTimestamp() - started) * 48000L /
                    Stopwatch.Frequency % 48000);
            }
            public void Stop(string device) { Stops++; running = false; }
        }

        public static VoiceEvidence Current { get; private set; }
        readonly Permission permission = new Permission();
        readonly Input input = new Input();
        public int SyntheticStarts => input.Starts;
        public int SyntheticStops => input.Stops;
        public bool SyntheticRunning => input.Running;
        public bool DevicesAvailable { get => input.DevicesAvailable; set => input.DevicesAvailable = value; }
        public void FailNextStart() => input.FailNextStart = true;
        public VoicePermissionStatus PermissionStatus
        { get => permission.Status; set => permission.Status = value; }
        public static VoiceController CreateController()
        {
            Current = new VoiceEvidence();
            return new VoiceController(Current.permission, Current.input);
        }
    }

    // Observes only authenticated TLS metadata, before LobbySession parses a
    // frame. Never retains PCM, encoded audio, invitation or role information.
    public sealed class VoiceWireAudit
    {
        readonly object gate = new object();
        readonly HashSet<Guid> audible = new HashSet<Guid>();
        readonly Dictionary<Guid, int> framesByAuthor = new Dictionary<Guid, int>();
        long epoch;
        int allowed, forbidden;
        public long AccessEpoch { get { lock (gate) return epoch; } }
        public int AllowedFrames { get { lock (gate) return allowed; } }
        public int ForbiddenFrames { get { lock (gate) return forbidden; } }
        public int FramesFrom(Guid author)
        { lock (gate) return framesByAuthor.TryGetValue(author, out var n) ? n : 0; }
        public void Observe(FrameType type, byte[] payload)
        {
            if (type == FrameType.VoiceAccess)
            {
                if (!VoiceWire.TryReadAccess(payload, out var next, out _, out var authors))
                { lock (gate) forbidden++; return; }
                lock (gate)
                {
                    if (next <= epoch) return;
                    epoch = next; audible.Clear();
                    foreach (var author in authors) audible.Add(author);
                }
            }
            else if (type == FrameType.VoiceFrame)
            {
                if (!VoiceWire.TryReadFrame(payload, out var author, out var frameEpoch,
                    out _, out _))
                { lock (gate) forbidden++; return; }
                lock (gate)
                {
                    if (frameEpoch != epoch || !audible.Contains(author)) { forbidden++; return; }
                    allowed++;
                    framesByAuthor[author] = FramesFromUnlocked(author) + 1;
                }
            }
        }
        int FramesFromUnlocked(Guid author)
            => framesByAuthor.TryGetValue(author, out var n) ? n : 0;
    }
}
