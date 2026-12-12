using System;
using UnityEngine;

namespace Werewolf.Multiplayer
{
    public sealed class LobbyUiPreferences
    {
        readonly string prefix;
        public bool ReduceMotion { get; private set; }
        public bool HighContrast { get; private set; }
        public float TextScale { get; private set; }
        public string InputDeviceId { get; private set; }
        public int MusicVolume { get; private set; }
        public int EffectsVolume { get; private set; }
        public int AmbienceVolume { get; private set; }
        public bool NotificationSounds { get; private set; }
        public int ListeningVolume { get; private set; }
        public event Action Changed;
        public LobbyUiPreferences(bool isolatedQa = false)
        {
            prefix = isolatedQa ? "werewolf.lobby.ui.qa." : "werewolf.lobby.ui.";
            ReduceMotion = PlayerPrefs.GetInt(prefix + "motion", 0) != 0;
            HighContrast = PlayerPrefs.GetInt(prefix + "contrast", 0) != 0;
            TextScale = Mathf.Clamp(PlayerPrefs.GetFloat(prefix + "text", 1), 1, 1.5f);
            if (TextScale != 1 && TextScale != 1.25f && TextScale != 1.5f) TextScale = 1;
            InputDeviceId = PlayerPrefs.GetString(prefix + "input-device", "");
            MusicVolume = Mathf.Clamp(PlayerPrefs.GetInt(prefix + "music-volume", 45), 0, 100);
            EffectsVolume = Mathf.Clamp(PlayerPrefs.GetInt(prefix + "effects-volume", 65), 0, 100);
            AmbienceVolume = Mathf.Clamp(PlayerPrefs.GetInt(prefix + "ambience-volume", EffectsVolume), 0, 100);
            NotificationSounds = PlayerPrefs.GetInt(prefix + "notification-sounds", 1) != 0;
            ListeningVolume = Mathf.Clamp(PlayerPrefs.GetInt(prefix + "listening-volume", 100), 0, 100);
        }
        public void SetReduceMotion(bool value)
        { ReduceMotion = value; PlayerPrefs.SetInt(prefix + "motion", value ? 1 : 0); PlayerPrefs.Save(); Changed?.Invoke(); }
        public void SetHighContrast(bool value)
        { HighContrast = value; PlayerPrefs.SetInt(prefix + "contrast", value ? 1 : 0); PlayerPrefs.Save(); Changed?.Invoke(); }
        public void SetTextScale(float value)
        {
            if (value != 1 && value != 1.25f && value != 1.5f) throw new ArgumentOutOfRangeException(nameof(value));
            TextScale = value; PlayerPrefs.SetFloat(prefix + "text", value); PlayerPrefs.Save(); Changed?.Invoke();
        }
        public void SetInputDevice(string value)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            InputDeviceId = value;
            PlayerPrefs.SetString(prefix + "input-device", value); PlayerPrefs.Save(); Changed?.Invoke();
        }
        public void SetMusicVolume(int value)
        { MusicVolume = Mathf.Clamp(value, 0, 100); PlayerPrefs.SetInt(prefix + "music-volume", MusicVolume); PlayerPrefs.Save(); Changed?.Invoke(); }
        public void SetEffectsVolume(int value)
        { EffectsVolume = Mathf.Clamp(value, 0, 100); PlayerPrefs.SetInt(prefix + "effects-volume", EffectsVolume); PlayerPrefs.Save(); Changed?.Invoke(); }
        public void SetAmbienceVolume(int value)
        { AmbienceVolume = Mathf.Clamp(value, 0, 100); PlayerPrefs.SetInt(prefix + "ambience-volume", AmbienceVolume); PlayerPrefs.Save(); Changed?.Invoke(); }
        public void SetNotificationSounds(bool value)
        { NotificationSounds = value; PlayerPrefs.SetInt(prefix + "notification-sounds", value ? 1 : 0); PlayerPrefs.Save(); Changed?.Invoke(); }
        public void SetListeningVolume(int value)
        {
            if (value < 0 || value > 100) throw new ArgumentOutOfRangeException(nameof(value));
            ListeningVolume = value;
            PlayerPrefs.SetInt(prefix + "listening-volume", value); PlayerPrefs.Save(); Changed?.Invoke();
        }
    }
}
