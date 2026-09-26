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
        public string InputDeviceId => "";
        public int ListeningVolume => 100;
        public event Action Changed;
        public LobbyUiPreferences(bool isolatedQa = false)
        {
            prefix = isolatedQa ? "werewolf.lobby.ui.qa." : "werewolf.lobby.ui.";
            ReduceMotion = PlayerPrefs.GetInt(prefix + "motion", 0) != 0;
            HighContrast = PlayerPrefs.GetInt(prefix + "contrast", 0) != 0;
            TextScale = Mathf.Clamp(PlayerPrefs.GetFloat(prefix + "text", 1), 1, 1.5f);
            if (TextScale != 1 && TextScale != 1.25f && TextScale != 1.5f) TextScale = 1;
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
        public void SetInputDevice(string value) { }
        public void SetListeningVolume(int value) { }
    }
}
