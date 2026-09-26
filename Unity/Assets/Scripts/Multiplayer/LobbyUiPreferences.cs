using System;
using UnityEngine;

namespace Werewolf.Multiplayer
{
    public sealed class LobbyUiPreferences
    {
        const string Prefix = "werewolf.lobby.ui.";
        public bool ReduceMotion { get; private set; }
        public bool HighContrast { get; private set; }
        public float TextScale { get; private set; }
        public event Action Changed;
        public LobbyUiPreferences()
        {
            ReduceMotion = PlayerPrefs.GetInt(Prefix + "motion", 0) != 0;
            HighContrast = PlayerPrefs.GetInt(Prefix + "contrast", 0) != 0;
            TextScale = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "text", 1), 1, 1.5f);
            if (TextScale != 1 && TextScale != 1.25f && TextScale != 1.5f) TextScale = 1;
        }
        public void SetReduceMotion(bool value)
        { ReduceMotion = value; PlayerPrefs.SetInt(Prefix + "motion", value ? 1 : 0); PlayerPrefs.Save(); Changed?.Invoke(); }
        public void SetHighContrast(bool value)
        { HighContrast = value; PlayerPrefs.SetInt(Prefix + "contrast", value ? 1 : 0); PlayerPrefs.Save(); Changed?.Invoke(); }
        public void SetTextScale(float value)
        {
            if (value != 1 && value != 1.25f && value != 1.5f) throw new ArgumentOutOfRangeException(nameof(value));
            TextScale = value; PlayerPrefs.SetFloat(Prefix + "text", value); PlayerPrefs.Save(); Changed?.Invoke();
        }
    }
}
