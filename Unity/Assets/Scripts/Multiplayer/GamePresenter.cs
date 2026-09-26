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
        GameObject veil;
        Image veilImage;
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
            BuildVeil();
            if (session?.LocalGameView != null) OnView(session.LocalGameView);
        }
        void BuildVeil()
        {
            veil = new GameObject("Voile de nuit", typeof(RectTransform), typeof(Canvas), typeof(Image));
            veil.transform.SetParent(transform, false);
            var canvas = veil.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var rect = veil.GetComponent<RectTransform>(); rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            veilImage = veil.GetComponent<Image>(); veilImage.raycastTarget = false;
            veilImage.color = new Color(.025f, .035f, .06f, 0);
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
        {
            current = view; receivedAt = Time.realtimeSinceStartupAsDouble; lastText = null;
            bar?.SetActive(view != null);
            if (view == null && veilImage != null)
            { var color = veilImage.color; color.a = 0; veilImage.color = color; }
        }
        void Update()
        {
            if (current == null || status == null) return;
            if (veilImage != null)
            {
                var night = current.Phase == GamePhase.FirstNight || current.Phase == GamePhase.NightAnnouncement ||
                current.Phase == GamePhase.RoleTransition || current.Phase == GamePhase.Wolves ||
                    current.Phase == GamePhase.NightEndTransition;
                var target = night ? .76f : 0;
                var duration = preferences != null && preferences.ReduceMotion ? .08f : .16f;
                var color = veilImage.color;
                color.a = Mathf.MoveTowards(color.a, target, Time.unscaledDeltaTime * .76f / duration);
                veilImage.color = color;
            }
            var indefinite = current.Deadline == double.MaxValue;
            var remaining = indefinite ? 0 : Math.Max(0, current.Deadline - current.ServerNow -
                (Time.realtimeSinceStartupAsDouble - receivedAt));
            var seconds = Math.Max(0, (int)Math.Ceiling(remaining));
            var phase = current.Phase == GamePhase.FirstNight ? "Première nuit" :
                current.Phase == GamePhase.NightAnnouncement ? "La nuit tombe" :
                current.Phase == GamePhase.RoleTransition ? "Les loups vont se réveiller" :
                current.Phase == GamePhase.Wolves ? "Les loups se réveillent" :
                current.Phase == GamePhase.NightEndTransition ? "La nuit se termine" :
                current.Phase == GamePhase.Dawn ? "Aube" : current.Phase == GamePhase.PreDay ? "L’aube se lève" :
                current.Phase == GamePhase.CaptainElection ? "Élection du Capitaine" :
                current.Phase == GamePhase.VillageVote ? "Vote du village" :
                current.Phase == GamePhase.CaptainTieBreak ? "Départage du Capitaine" :
                current.Phase == GamePhase.Day ? "Jour" : "Résultat";
            var personal = current.IsAsleep ? "Vous dormez" : "Éveillé";
            var label = phase + "  ·  Temps restant : " + (indefinite ? "--:--" :
                (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00")) + "  ·  " + personal;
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
