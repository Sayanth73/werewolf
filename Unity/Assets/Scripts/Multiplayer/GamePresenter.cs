using System;
using UnityEngine;
using UnityEngine.UI;
using Werewolf.Game;
using Werewolf.Phase01;

namespace Werewolf.Multiplayer
{
    // Passive, recipient-projected announcements (reference-plugin/04 §§1–3).
    // LobbyMenu remains the sole owner of keyboard navigation and scene input.
    public sealed class GamePresenter : MonoBehaviour
    {
        LobbySession session;
        LobbyUiPreferences preferences;
        LobbyMenu menu;
        GameObject bar;
        Image surface, veilImage;
        RectTransform panel;
        Text phaseLabel, status, timer, timerCaption;
        GameView current;
        double receivedAt;
        float veilFrom, veilTo;
        double veilStartedAt;
        const float VeilDurationSeconds = 3f;
        int lastWidth, lastHeight;
        bool compactHud;
        LightingPreview worldLighting;
        ScenePeriod? lastScenePeriod;
        public GameView Current => current;

        public void Initialize(LobbySession source, LobbyUiPreferences settings)
        {
            if (session != null) session.GameViewChanged -= OnView;
            if (preferences != null) preferences.Changed -= Restyle;
            session = source; preferences = settings;
            worldLighting = FindFirstObjectByType<LightingPreview>();
            lastScenePeriod = null;
            menu = GetComponentInChildren<LobbyMenu>(true);
            if (session != null) session.GameViewChanged += OnView;
            if (preferences != null) preferences.Changed += Restyle;
            BuildBar(); BuildVeil();
            if (session?.LocalGameView != null) OnView(session.LocalGameView);
        }

        void BuildVeil()
        {
            var veil = new GameObject("Voile de nuit", typeof(RectTransform), typeof(Canvas), typeof(Image));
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
            panel = background.GetComponent<RectTransform>();
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, 1);
            panel.pivot = new Vector2(.5f, 1); panel.anchoredPosition = new Vector2(0, -24);
            surface = background.GetComponent<Image>(); surface.raycastTarget = false;
            phaseLabel = Label("Phase", panel);
            status = Label("État personnel", panel);
            timerCaption = Label("Temps restant", panel);
            timer = Label("Compte à rebours", panel);
            Restyle(); bar.SetActive(false);
        }

        static Text Label(string name, Transform parent)
        {
            var label = new GameObject(name, typeof(RectTransform), typeof(Text));
            label.transform.SetParent(parent, false);
            return label.GetComponent<Text>();
        }

        void Restyle()
        {
            if (panel == null) return;
            if (preferences?.ReduceMotion == true && worldLighting != null && worldLighting.IsTransitioning)
                worldLighting.TransitionTo(worldLighting.TargetMoment, 0);
            var scale = preferences?.TextScale ?? 1;
            var contrast = preferences?.HighContrast ?? false;
            compactHud = CompactVoteHud(current);
            UiStyle.Surface(surface, UiStyle.Panel(contrast), true);
            UiStyle.Text(phaseLabel, Mathf.RoundToInt(20 * scale), true, role: UiTextRole.Section);
            UiStyle.Text(status, Mathf.RoundToInt(14 * scale), color: contrast ? UiStyle.Ivory : UiStyle.Muted,
                role: UiTextRole.Caption);
            UiStyle.Text(timerCaption, Mathf.RoundToInt(14 * scale), align: TextAnchor.MiddleRight,
                color: contrast ? UiStyle.Ivory : UiStyle.Muted, role: UiTextRole.Caption);
            UiStyle.Text(timer, Mathf.RoundToInt(22 * scale), align: TextAnchor.MiddleRight,
                role: UiTextRole.Section);
            var factor = Mathf.Sqrt(Mathf.Max(1, Screen.width) / 1280f * Mathf.Max(1, Screen.height) / 720f);
            var width = Mathf.Min(compactHud ? 500 + 100 * (scale - 1) :
                570 + 280 * (scale - 1), Screen.width / factor - 48);
            panel.sizeDelta = new Vector2(width, compactHud ? 20 + 32 * scale : 26 + 50 * scale);
            var timerWidth = 110 * scale;
            Place(phaseLabel.rectTransform, 20, compactHud ? -10 : -12,
                width - timerWidth - 48, 28 * scale);
            Place(status.rectTransform, 20, -14 - 28 * scale, width - timerWidth - 48, 22 * scale);
            Place(timerCaption.rectTransform, width - timerWidth - 20, -12, timerWidth, 18 * scale);
            Place(timer.rectTransform, width - timerWidth - 20,
                compactHud ? -8 : -12 - 18 * scale, timerWidth, 30 * scale);
            status.gameObject.SetActive(!compactHud);
            timerCaption.gameObject.SetActive(!compactHud);
            lastWidth = Screen.width; lastHeight = Screen.height;
        }

        static void Place(RectTransform rect, float left, float top, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(left, top); rect.sizeDelta = new Vector2(width, height);
        }

        void OnView(GameView view)
        {
            current = view; receivedAt = Time.realtimeSinceStartupAsDouble;
            // Public day/night only; reference-plugin/04 §§1–2,5.
            // LobbyScenePresenter continues to enforce per-recipient avatar permissions.
            var period = view?.ScenePeriod ?? ScenePeriod.Day;
            if (worldLighting != null && lastScenePeriod != period)
                worldLighting.SetNight(period == ScenePeriod.Night,
                    preferences?.ReduceMotion == true ? 0 : 5);
            lastScenePeriod = period;
            Restyle();
            bar?.SetActive(view != null && (menu == null || menu.ScreenName == "Vue"));
            if (view == null && veilImage != null)
            { var color = veilImage.color; color.a = 0; veilImage.color = color;
              veilFrom = veilTo = 0; veilStartedAt = receivedAt; }
            else if (view != null && veilImage != null)
            {
                var target = worldLighting == null && view.ScenePeriod == ScenePeriod.Night ? .76f : 0f;
                if (!Mathf.Approximately(target, veilTo))
                { veilFrom = veilImage.color.a; veilTo = target; veilStartedAt = receivedAt; }
            }
        }

        void Update()
        {
            if (current == null || status == null) return;
            if (Screen.width != lastWidth || Screen.height != lastHeight ||
                compactHud != CompactVoteHud(current)) Restyle();
            // Public phase information is also present in menus; avoid overlaying their content.
            bar.SetActive(menu == null || menu.ScreenName == "Vue");
            if (veilImage != null)
            {
                var color = veilImage.color;
                // The opacity is presentation only. Recipient permissions have already changed
                // synchronously in the scene and target components before this frame renders.
                if (preferences?.ReduceMotion == true)
                {
                    color.a = veilTo;
                    veilFrom = veilTo; // A later preference change cannot replay the old fade.
                    veilStartedAt = Time.realtimeSinceStartupAsDouble;
                }
                else color.a = Mathf.Lerp(veilFrom, veilTo, Mathf.Clamp01((float)
                    ((Time.realtimeSinceStartupAsDouble - veilStartedAt) / VeilDurationSeconds)));
                veilImage.color = color;
            }
            var indefinite = current.Deadline == double.MaxValue;
            var remaining = indefinite ? 0 : Math.Max(0, current.Deadline - current.ServerNow -
                (Time.realtimeSinceStartupAsDouble - receivedAt));
            var seconds = Math.Max(0, (int)Math.Ceiling(remaining));
            phaseLabel.text = PhaseName(current.Phase, current.UpcomingRole);
            status.text = current.Phase == GamePhase.CaptainSuccession &&
                current.ScenePeriod == ScenePeriod.Night && current.CanVote ?
                "Choisissez le successeur dans le menu" :
                current.IsAsleep ? "Vous dormez. Le tour continue." :
                current.Witch?.CanAct == true ? menu?.SelectedPotion == GameCommandKind.HealWolfVictim ?
                    "Potion de vie · visez la victime" : menu?.SelectedPotion == GameCommandKind.PoisonTarget ?
                    "Potion de mort · visez un vivant" : "Choisissez une potion dans le menu" :
                current.CanConsult ? "Visez un autre vivant pour consulter" :
                current.CanVote ? "Visez un personnage pour choisir" : "La partie continue";
            timerCaption.text = indefinite ? "" : "Temps restant";
            timer.text = indefinite ? "" : (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
        }

        static bool CompactVoteHud(GameView view) => view != null && view.CanObserveVote &&
            (view.Phase == GamePhase.Wolves || view.Phase == GamePhase.CaptainElection ||
             view.Phase == GamePhase.VillageVote || view.Phase == GamePhase.CaptainTieBreak);

        static string PhaseName(GamePhase phase, GamePhase? upcoming = null)
        {
            switch (phase)
            {
                case GamePhase.FirstNight: return "Première nuit";
                case GamePhase.NightAnnouncement: return "La nuit tombe";
                case GamePhase.RoleTransition: return upcoming == GamePhase.Seer ? "La Voyante va se réveiller" :
                    upcoming == GamePhase.Witch ? "La Sorcière va se réveiller" : "Les loups vont se réveiller";
                case GamePhase.Seer: return "La Voyante se réveille";
                case GamePhase.Witch: return "La Sorcière se réveille";
                case GamePhase.Wolves: return "Les loups se réveillent";
                case GamePhase.NightEndTransition: return "La nuit se termine";
                case GamePhase.Dawn: return "Aube";
                case GamePhase.PreDay: return "L’aube se lève";
                case GamePhase.CaptainElection: return "Élection du Capitaine";
                case GamePhase.VillageVote: return "Vote du village";
                case GamePhase.CaptainTieBreak: return "Départage du Capitaine";
                case GamePhase.CaptainSuccession: return "Succession du Capitaine";
                case GamePhase.Day: return "Jour";
                default: return "Résultat";
            }
        }

        void OnDestroy()
        {
            if (session != null) session.GameViewChanged -= OnView;
            if (preferences != null) preferences.Changed -= Restyle;
        }
    }
}
