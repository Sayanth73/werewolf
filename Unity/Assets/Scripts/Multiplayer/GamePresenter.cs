using System;
using UnityEngine;
using UnityEngine.UI;
using Werewolf.Game;

namespace Werewolf.Multiplayer
{
    // Passive status layer. LobbyMenu remains the sole owner of keyboard navigation.
    public sealed class GamePresenter : MonoBehaviour
    {
        LobbySession session;
        LobbyUiPreferences preferences;
        GameObject bar;
        Text status;
        GameView current;
        double receivedAt;
        string lastText;
        public GameView Current => current;
        public void Initialize(LobbySession source, LobbyUiPreferences settings)
        {
            if (session != null) session.GameViewChanged -= OnView;
            session = source; preferences = settings;
            if (session != null) session.GameViewChanged += OnView;
            if (preferences != null) preferences.Changed += Restyle;
            BuildBar();
            if (session?.LocalGameView != null) OnView(session.LocalGameView);
        }
        void BuildBar()
        {
            bar = new GameObject("GameStatusCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            bar.transform.SetParent(transform, false);
            var canvas = bar.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 150;
            var scaler = bar.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
            var background = new GameObject("État de la partie", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(bar.transform, false);
            var rect = background.GetComponent<RectTransform>(); rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(1, 1); rect.pivot = new Vector2(.5f, 1);
            rect.sizeDelta = new Vector2(0, 52); rect.anchoredPosition = Vector2.zero;
            background.GetComponent<Image>().color = new Color(.09f, .11f, .12f, .95f);
            background.GetComponent<Image>().raycastTarget = false;
            var label = new GameObject("Phase et temps restant", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(background.transform, false);
            var textRect = label.GetComponent<RectTransform>(); textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one; textRect.offsetMin = new Vector2(24, 0);
            textRect.offsetMax = new Vector2(-24, 0);
            status = label.GetComponent<Text>(); status.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            status.color = new Color(.965f, .941f, .894f); status.alignment = TextAnchor.MiddleLeft;
            status.fontStyle = FontStyle.Bold; status.supportRichText = false; status.raycastTarget = false;
            Restyle(); bar.SetActive(false);
        }
        void Restyle()
        { if (status != null) status.fontSize = Mathf.RoundToInt(16 * (preferences?.TextScale ?? 1f)); }
        void OnView(GameView view)
        { current = view; receivedAt = Time.realtimeSinceStartupAsDouble; lastText = null; bar?.SetActive(view != null); }
        void Update()
        {
            if (current == null || status == null) return;
            var remaining = Math.Max(0, current.Deadline - current.ServerNow -
                (Time.realtimeSinceStartupAsDouble - receivedAt));
            var seconds = Math.Max(0, (int)Math.Ceiling(remaining));
            var phase = current.Phase == GamePhase.FirstNight ? "Première nuit" :
                current.Phase == GamePhase.Wolves ? "Les loups se réveillent" :
                current.Phase == GamePhase.Dawn ? "Aube" : current.Phase == GamePhase.Day ? "Jour" : "Résultat";
            var personal = current.CanSeeGaze ? "Éveillé" : "Vous dormez";
            var label = phase + "  ·  Temps restant : " + (seconds / 60).ToString("00") + ":" +
                (seconds % 60).ToString("00") + "  ·  " + personal;
            if (label == lastText) return;
            status.text = label; lastText = label;
        }
        void OnDestroy()
        {
            if (session != null) session.GameViewChanged -= OnView;
            if (preferences != null) preferences.Changed -= Restyle;
        }
    }
}
