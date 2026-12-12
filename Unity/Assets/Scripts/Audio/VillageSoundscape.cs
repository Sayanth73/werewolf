using System;
using System.Collections.Generic;
using UnityEngine;
using Werewolf.Game;
using Werewolf.Multiplayer;
using Werewolf.Phase01;

namespace Werewolf.Audio
{
    // Reference: plugin 01 §§1–5, 04 §§1–5,8,10. All event cues use recipient-filtered data.
    public sealed class VillageSoundscape : MonoBehaviour
    {
        LobbySession session;
        LobbyUiPreferences preferences;
        VoicePlayback playback;
        VoiceController voice;
        AudioSource fire, wind, day, night, musicDay, musicNight, ambienceCues, cues;
        GameView previous;
        readonly HashSet<Guid> roster = new HashSet<Guid>();
        readonly HashSet<Guid> nextRoster = new HashSet<Guid>();
        readonly Dictionary<ChatChannel, long> chatIds = new Dictionary<ChatChannel, long>();
        Guid rosterSession;
        LobbyState previousState;
        float musicClock;
        LobbySnapshot lastRosterSnapshot;
        ChatChannel previousWrite;
        ChatChannel previousRead;
        bool rosterSeeded, chatSeeded, writeSeeded, micSeeded, micEnabled, warned, observedLobby;
        long warningTurn;
        float viewReceivedAt, nightBlend, duck = 1, fade, nextAmbientAt, lastInterfaceAt = -10, lastRosterAt = -10, lastChatAt = -10;
        public float NightBlend => nightBlend;
        public float SpeechDucking => duck;
        public static float PeriodTarget(ScenePeriod period) => period == ScenePeriod.Night ? 1 : 0;
        public static float DuckTarget(float speech) => speech > .025f ? .3f : 1f;

        public void Initialize(LobbySession value, LobbyUiPreferences settings, VoicePlayback received, VoiceController microphone)
        {
            if (session != null) { session.GameViewChanged -= Changed; session.ChatChanged -= OnChat; session.GameResultChanged -= OnCommandResult; }
            session = value; preferences = settings; playback = received; voice = microphone;
            fire = Loop("fire"); wind = Loop("wind"); day = Loop("day"); night = Loop("night");
            musicDay = Loop("music-day"); musicNight = Loop("music-night");
            ambienceCues = Source("Ambient details"); cues = Source("Local sound cues");
            var hearth = FindFirstObjectByType<CampfireVfx>();
            if (hearth != null)
            {
                fire.transform.position = hearth.transform.position;
                fire.transform.SetParent(null, true);
                fire.spatialBlend = .8f; fire.rolloffMode = AudioRolloffMode.Linear;
                fire.minDistance = 6f; fire.maxDistance = 22f; fire.dopplerLevel = 0; fire.spread = 80;
                fire.transform.SetParent(transform, true);
            }
            previous = session.LocalGameView; viewReceivedAt = Time.realtimeSinceStartup;
            nightBlend = previous == null ? 0 : PeriodTarget(previous.ScenePeriod);
            warningTurn = previous?.TurnId ?? 0;
            nextAmbientAt = Time.realtimeSinceStartup + UnityEngine.Random.Range(16f, 28f);
            SeedRoster(); SeedChat();
            previousWrite = session.LocalChatPermissions.Write; writeSeeded = true;
            previousRead = session.LocalChatPermissions.Read;
            observedLobby = previous == null && session.State == LobbyState.Joined && session.PublicSnapshot != null;
            micEnabled = voice?.LocalMicrophoneEnabled ?? false; micSeeded = true;
            session.GameViewChanged += Changed; session.ChatChanged += OnChat; session.GameResultChanged += OnCommandResult;
            previousState = session.State;
        }
        AudioSource Source(string name)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false; source.spatialBlend = 0; source.volume = 0;
            source.priority = 180; return source;
        }
        AudioSource Loop(string name)
        {
            var source = Source(name); source.clip = Resources.Load<AudioClip>("Audio/" + name);
            source.loop = true; if (source.clip != null) source.Play(); return source;
        }
        void Changed(GameView next)
        {
            if (next == null) { previous = null; warned = false; warningTurn = 0; return; }
            viewReceivedAt = Time.realtimeSinceStartup;
            if (previous == null && observedLobby && next.Revision <= 1) Notification("start");
            if (previous != null && next.GameId == previous.GameId && next.Revision > previous.Revision)
                foreach (var name in VillageSoundCuePolicy.ForTransition(previous, next)) Notification(name);
            if (previous == null || next.GameId != previous.GameId || next.TurnId != previous.TurnId)
            { warned = false; warningTurn = next.TurnId; }
            observedLobby = false;
            previous = next;
        }
        void SeedRoster()
        {
            roster.Clear();
            var snapshot = session?.PublicSnapshot;
            rosterSession = session?.SessionId ?? Guid.Empty; rosterSeeded = snapshot != null;
            lastRosterSnapshot = snapshot;
            if (snapshot != null) foreach (var player in snapshot.Players) roster.Add(player.PlayerId);
        }
        void CheckRoster()
        {
            if (session.SessionId != rosterSession || session.State != LobbyState.Joined)
            { SeedRoster(); return; }
            var snapshot = session.PublicSnapshot;
            if (snapshot == null) { rosterSeeded = false; roster.Clear(); return; }
            if (!rosterSeeded) { SeedRoster(); return; }
            if (ReferenceEquals(snapshot, lastRosterSnapshot)) return;
            lastRosterSnapshot = snapshot;
            nextRoster.Clear();
            foreach (var player in snapshot.Players) nextRoster.Add(player.PlayerId);
            if (session.LocalGameView == null)
            {
                bool joined = false, left = false;
                observedLobby = true;
                foreach (var id in nextRoster) if (id != session.LocalPlayerId && !roster.Contains(id)) joined = true;
                foreach (var id in roster) if (id != session.LocalPlayerId && !nextRoster.Contains(id)) left = true;
                if (Time.realtimeSinceStartup - lastRosterAt >= .4f && (joined || left))
                { lastRosterAt = Time.realtimeSinceStartup; Notification(joined ? "join" : "leave"); }
            }
            roster.Clear(); foreach (var id in nextRoster) roster.Add(id);
        }
        void SeedChat()
        {
            chatIds.Clear(); chatSeeded = true;
            foreach (var entry in session.LocalChatEntries)
                if (!chatIds.TryGetValue(entry.Channel, out var id) || entry.MessageId > id)
                    chatIds[entry.Channel] = entry.MessageId;
        }
        void OnChat()
        {
            var read = session.LocalChatPermissions.Read;
            var write = session.LocalChatPermissions.Write;
            if (!writeSeeded) { previousWrite = write; writeSeeded = true; }
            else if (write != previousWrite)
            {
                previousWrite = write; previousRead = read;
                SeedChat(); Notification("channel"); return;
            }
            if (read != previousRead)
            {
                previousRead = read; SeedChat(); return;
            }
            if (!chatSeeded) { SeedChat(); return; }
            bool incoming = false;
            foreach (var entry in session.LocalChatEntries)
            {
                if (!session.LocalChatPermissions.CanRead(entry.Channel)) continue;
                if (!chatIds.TryGetValue(entry.Channel, out var id) || entry.MessageId > id)
                {
                    chatIds[entry.Channel] = entry.MessageId;
                    if (entry.AuthorId != session.LocalPlayerId &&
                        (entry.Channel == ChatChannel.Wolves || entry.Channel == ChatChannel.Dead))
                        incoming = true;
                }
            }
            if (incoming && Time.realtimeSinceStartup - lastChatAt >= .8f)
            { lastChatAt = Time.realtimeSinceStartup; Notification("message"); }
        }
        void CheckMic()
        {
            if (voice == null || session.State != LobbyState.Joined) { micSeeded = false; return; }
            bool enabled = voice.LocalMicrophoneEnabled;
            if (!micSeeded) { micEnabled = enabled; micSeeded = true; return; }
            if (enabled != micEnabled) { micEnabled = enabled; Notification(enabled ? "mic-on" : "mic-off"); }
        }
        void OnCommandResult(CommandResult result)
        { if (result.Status == GameCommandStatus.Rejected) PlayInterfaceCue("error"); }
        public static float MusicBreath(float seconds)
        {
            // 72 s phrase, 8 s fade, 16 s silence, 8 s return. Ambient beds continue.
            float phase = Mathf.Repeat(seconds, 104f);
            if (phase < 72) return 1;
            if (phase < 80) return 1 - Mathf.SmoothStep(0, 1, (phase - 72) / 8);
            if (phase < 96) return 0;
            return Mathf.SmoothStep(0, 1, (phase - 96) / 8);
        }
        void Notification(string name)
        {
            if (preferences == null) return;
            bool optional = name == "message" || name == "join" || name == "leave" ||
                name == "channel" || name == "mic-on" || name == "mic-off";
            if (optional && !preferences.NotificationSounds) return;
            PlayCue(name, cues, .45f);
        }
        void PlayCue(string name, AudioSource source, float gain)
        {
            if (source == null || preferences == null ||
                source == cues && preferences.EffectsVolume == 0 ||
                source == ambienceCues && preferences.AmbienceVolume == 0) return;
            var clip = Resources.Load<AudioClip>("Audio/" + name);
            if (clip != null)
            {
                source.volume = source == cues ? preferences.EffectsVolume / 100f : preferences.AmbienceVolume / 100f;
                source.PlayOneShot(clip, gain);
            }
        }
        // Local interface only. A private action must never call this on a different client.
        public void PlayInterfaceCue(string name)
        {
            if (name != "click" && name != "back" && name != "error") return;
            if (Time.realtimeSinceStartup - lastInterfaceAt < .07f) return;
            lastInterfaceAt = Time.realtimeSinceStartup; PlayCue(name, cues, .32f);
        }
        void Update()
        {
            if (preferences == null || session == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
            float target = session.LocalGameView == null ? 0 : PeriodTarget(session.LocalGameView.ScenePeriod);
            nightBlend = Mathf.MoveTowards(nightBlend, target, dt / 4f);
            float speech = voice?.SpeechLevel ?? 0;
            var players = session.PublicSnapshot?.Players;
            if (players != null && playback != null)
                foreach (var player in players) speech = Mathf.Max(speech, playback.SpeechLevel(player.PlayerId));
            float goal = DuckTarget(speech);
            duck = Mathf.MoveTowards(duck, goal, dt * (goal < duck ? 5f : .65f));
            fade = Mathf.MoveTowards(fade, 1, dt / 2);
            float ambient = preferences.AmbienceVolume / 100f * fade;
            musicClock += dt;
            float music = preferences.MusicVolume / 100f * fade * duck * MusicBreath(musicClock);
            fire.volume = .35f * ambient; wind.volume = .17f * ambient * (.7f + .3f * duck);
            day.volume = .25f * ambient * (1 - nightBlend);
            night.volume = .25f * ambient * nightBlend;
            musicDay.volume = .55f * music * (1 - nightBlend);
            musicNight.volume = .55f * music * nightBlend;
            ambienceCues.volume = ambient; cues.volume = preferences.EffectsVolume / 100f;
            if (session.State == LobbyState.Joined && session.LocalGameView == null) observedLobby = true;
            if (session.State != previousState)
            {
                if (session.State == LobbyState.Failed) PlayInterfaceCue("error");
                else if (session.State == LobbyState.Joined) Notification("join");
                previousState = session.State;
            }
            CheckRoster(); CheckMic(); CheckDeadline(); CheckAmbient();
        }
        void CheckDeadline()
        {
            var view = session.LocalGameView;
            if (view == null || view.TurnId != warningTurn || warned || view.Deadline <= 0 ||
                !VillageSoundCuePolicy.CanWarn(view)) return;
            double remaining = view.Deadline - (view.ServerNow + Time.realtimeSinceStartup - viewReceivedAt);
            if (remaining > 0 && remaining <= 10) { warned = true; Notification("warning"); }
        }
        void CheckAmbient()
        {
            if (Time.realtimeSinceStartup < nextAmbientAt) return;
            nextAmbientAt = Time.realtimeSinceStartup + UnityEngine.Random.Range(20f, 40f);
            if (session.State == LobbyState.Joined && preferences.AmbienceVolume > 0)
                PlayCue(UnityEngine.Random.value < .5f ? "creak" : "rustle", ambienceCues, .12f);
        }
        void OnDestroy()
        {
            if (session != null) { session.GameViewChanged -= Changed; session.ChatChanged -= OnChat; session.GameResultChanged -= OnCommandResult; }
        }
    }
}
