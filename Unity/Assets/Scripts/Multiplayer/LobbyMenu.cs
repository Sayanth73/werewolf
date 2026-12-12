using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Werewolf.Phase01;
using Werewolf.Game;

namespace Werewolf.Multiplayer
{
    public sealed class LobbyMenu : MonoBehaviour
    {
        enum Screen { Accueil, Création, Rejoindre, Attente, Salon, Confirmation, Perte,
            Accessibilité, Vue, Carte, Partie, Discussion, ConfirmationPartie }
        static readonly Color Charcoal = UiStyle.Charcoal, Slate = UiStyle.Slate,
            Amber = UiStyle.Amber, Ivory = UiStyle.Ivory, Muted = UiStyle.Muted,
            ErrorColor = UiStyle.Error;
        MultiplayerBootstrap bootstrap;
        SeatedView view;
        LobbyUiPreferences preferences;
        GameObject canvasObject, panelObject, contentObject;
        GameObject voiceHudObject;
        Image voiceHudIcon;
        Button voiceHudButton, voiceMenuButton;
        Text voiceHudLabel, voiceChannelLabel, voiceStatusLabel, voiceSpeakerLabel;
        Text listeningVolumeLabel;
        Slider listeningVolumeSlider;
        bool changingAudioVolume;
        GameObject stickyComposition, stickyNavigation, stickyActions, stickyComposer;
        GameObject stickyPhase;
        Text phaseCountdown;
        double gameViewReceivedAt;
        bool seerResultOpen;
        SeerResultView lastSeerResult;
        WitchView lastWitchView;
        Transform currentContent;
        CanvasGroup group;
        RectTransform panelRect;
        Font font;
        readonly List<Selectable> focusOrder = new List<Selectable>();
        Screen screen = Screen.Accueil, previousScreen;
        Screen discussionReturn = Screen.Salon;
        string nickname = "", invitation = "", address = "", port = "7777", fieldError = "", status = "";
        bool advanced, noLan, redacted, opening, stopping, pendingHost;
        bool steamMode, showSteamFriends;
        SteamOnline steamOnline;
        long shownRevision = -1;
        int operation, lastWidth, lastHeight;
        CancellationTokenSource operationToken;
        Selectable initialFocus;
        InputField invitationField;
        Text invitationValue;
        Text errorLabel;
        Text connectionStatus;
        Text chatCountLabel;
        Text chatFeedbackLabel;
        InputField chatDraftField;
        Button chatSendButton;
        Transform chatHistoryRoot;
        ChatChannel shownChatReadable, shownChatSelected;
        bool shownChatCanWrite;
        string shownChatReadOnlyFeedback;
        GameChatPanel chatPanel;
        SceneVoteInteraction sceneVote;
        int sceneEnteredFrame = -1;
        int menuOpenedBySceneFrame = -1;
        bool sceneMouseDown;
        float copyFeedbackUntil;
        bool retryConnection;
        bool launching;
        Guid shownGameId;
        GamePhase shownPhase;
        Guid pendingVoteCommand;
        Guid? pendingVoteTarget;
        string voteFeedback = "";
        string witchFeedback = "";
        long witchOpenedTurn = -1;
        bool potionGestureBlocked;
        bool menuGestureBlocked;
        bool hudPointer, chatEditing, successionPointer;
        CompactGameChat compactChat;
        UiState accessibilityReturn;
        float targetAlpha = 1;
        float alphaVelocity;
        float[] pendingScrollPositions;
        int pendingScrollFrame = -1;
        sealed class UiState
        {
            public string FocusName;
            public int FocusOccurrence;
            public float[] ScrollPositions;
            public bool Editing;
            public int Caret, SelectionAnchor, SelectionFocus;
        }
        public string ScreenName => screen.ToString();
        public bool ChatEditing => chatEditing;
        public bool IsCameraSuspended => view != null && !view.InputCaptured;
        public LobbyUiPreferences Preferences => preferences;
        public LobbySession Session => bootstrap != null ? bootstrap.Session : null;
        VoiceController Voice => bootstrap != null ? bootstrap.VoiceController : null;
        public string VisibleStatus => status;
        public bool EvidenceRedacted => redacted;
        public GameCommandKind? SelectedPotion => sceneVote?.SelectedPotion;
        public int VisiblePlayerCount => Session?.PublicSnapshot?.Players?.Count ?? 0;
        public bool SceneInputAllowed => Session?.State == LobbyState.Joined &&
            screen == Screen.Vue && Time.frameCount > sceneEnteredFrame &&
            !potionGestureBlocked && !menuGestureBlocked && !hudPointer && !chatEditing && !successionPointer &&
            view != null && view.InputCaptured && view.CaptureFrame != Time.frameCount &&
            !(EventSystem.current?.currentSelectedGameObject?.GetComponent<InputField>() is InputField);
        public void SetSceneVote(SceneVoteInteraction interaction) { sceneVote = interaction; }
        public void SetCompactChat(CompactGameChat chat) { compactChat = chat; }
        public void SetHudPointer(bool value)
        { if (hudPointer == value) return; hudPointer = value; UpdateSceneCapture(); }
        public void SetChatEditing(bool value)
        { if (chatEditing == value) return; chatEditing = value; UpdateSceneCapture(); }
        public void SetSuccessionPointer(bool value)
        { if(successionPointer==value)return;successionPointer=value;UpdateSceneCapture(); }
        void UpdateSceneCapture()
        {
            var suspended = screen != Screen.Vue || hudPointer || chatEditing || successionPointer;
            view?.SetMenuOpen(suspended);
            if (!suspended) { sceneEnteredFrame = Time.frameCount; view?.TryRecapturePointer(); }
        }

        public void Initialize(MultiplayerBootstrap owner, SeatedView seated, LobbyUiPreferences local)
        {
            bootstrap = owner; view = seated; preferences = local;
            preferences.Changed += Refresh;
            if (Session != null) Session.GameViewChanged += OnGameView;
            if (Session != null) Session.GameResultChanged += OnGameResult;
            if (Session != null) chatPanel = new GameChatPanel(Session, OnChatChanged);
            font = UiStyle.Font;
            address = DetectLan(out noLan);
            BuildRoot(); Show(Screen.Accueil);
            if (!Application.isEditor && !Environment.GetCommandLineArgs().Any(a => a.StartsWith("--qa-")))
                steamOnline = SteamOnline.Instance;
        }
        static string DetectLan(out bool unavailable)
        {
            try
            {
                foreach (var ip in Dns.GetHostAddresses(Dns.GetHostName()))
                    if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip))
                    { unavailable = false; return ip.ToString(); }
            }
            catch { }
            unavailable = true; return "127.0.0.1";
        }
        void BuildRoot()
        {
            canvasObject = new GameObject("LobbyCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 200;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
            group = canvasObject.GetComponent<CanvasGroup>();
            panelObject = new GameObject("LobbyPanel", typeof(RectTransform), typeof(Image));
            panelObject.transform.SetParent(canvasObject.transform, false);
            UiStyle.Surface(panelObject.GetComponent<Image>(), UiStyle.Panel(preferences.HighContrast), true);
            panelRect = panelObject.GetComponent<RectTransform>();
            panelRect.anchorMin = panelRect.anchorMax = new Vector2(.5f, .5f);
            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
            viewport.transform.SetParent(panelObject.transform, false);
            var vr = viewport.GetComponent<RectTransform>();
            vr.anchorMin = Vector2.zero; vr.anchorMax = Vector2.one;
            vr.offsetMin = new Vector2(24, 24); vr.offsetMax = new Vector2(-24, -24);
            // Mask needs opaque stencil alpha even when its graphic is hidden.
            viewport.GetComponent<Image>().color = Color.white;
            viewport.GetComponent<Mask>().showMaskGraphic = false;
            var scroll = panelObject.AddComponent<ScrollRect>();
            scroll.viewport = vr; scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            contentObject = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentObject.transform.SetParent(viewport.transform, false);
            var cr = contentObject.GetComponent<RectTransform>();
            cr.anchorMin = new Vector2(0, 1); cr.anchorMax = Vector2.one; cr.pivot = new Vector2(.5f, 1);
            cr.anchoredPosition = Vector2.zero; cr.sizeDelta = Vector2.zero;
            var layout = contentObject.GetComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlHeight = true; layout.childForceExpandHeight = false;
            layout.childControlWidth = true; layout.childForceExpandWidth = true;
            layout.spacing = 12;
            var fitter = contentObject.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = cr;
            currentContent = contentObject.transform;
            var scrollbarObject = new GameObject("Barre de défilement", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
            scrollbarObject.transform.SetParent(panelObject.transform, false);
            var barRect = scrollbarObject.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(1, 0); barRect.anchorMax = Vector2.one;
            barRect.offsetMin = new Vector2(-14, 24); barRect.offsetMax = new Vector2(-4, -24);
            UiStyle.Surface(scrollbarObject.GetComponent<Image>(), Slate);
            var handle = new GameObject("Poignée", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(scrollbarObject.transform, false);
            var handleRect = handle.GetComponent<RectTransform>();
            handleRect.anchorMin = Vector2.zero; handleRect.anchorMax = Vector2.one;
            handleRect.offsetMin = Vector2.zero; handleRect.offsetMax = Vector2.zero;
            handle.GetComponent<Image>().color = Muted;
            var scrollbar = scrollbarObject.GetComponent<Scrollbar>();
            scrollbar.handleRect = handleRect; scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            BuildVoiceHud();
            Resize();
        }
        void BuildVoiceHud()
        {
            voiceHudObject = new GameObject("Micro dans la scène", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            voiceHudObject.transform.SetParent(transform, false);
            var canvas = voiceHudObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 180;
            var scaler = voiceHudObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
            var control = new GameObject("Contrôle du microphone dans la scène", typeof(RectTransform),
                typeof(Image), typeof(Button), typeof(LayoutElement));
            control.transform.SetParent(voiceHudObject.transform, false);
            var rect = control.GetComponent<RectTransform>();
            // Scene target details occupy the lower left, including at 150% text.
            rect.anchorMin = rect.anchorMax = new Vector2(1, 0);
            rect.pivot = new Vector2(1, 0); rect.anchoredPosition = new Vector2(-24, 24);
            control.GetComponent<Image>().color = Color.clear;
            voiceHudButton = control.GetComponent<Button>();
            voiceHudButton.onClick.AddListener(ToggleVoice);
            var label = new GameObject("État du microphone", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(control.transform, false);
            var labelRect = label.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero; labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(34, 0); labelRect.offsetMax = new Vector2(0, 0);
            voiceHudLabel = label.GetComponent<Text>();
            var icon = new GameObject("Microphone dessiné",typeof(RectTransform),typeof(Image));
            icon.transform.SetParent(control.transform,false);voiceHudIcon=icon.GetComponent<Image>();voiceHudIcon.raycastTarget=false;
            voiceHudIcon.sprite=HudVisual.Microphone;voiceHudIcon.preserveAspect=true;
            RestyleVoiceHud();
            voiceHudObject.SetActive(false);
        }
        void RestyleVoiceHud()
        {
            if (voiceHudButton == null || preferences == null) return;
            var scale = preferences.TextScale;
            var rect = voiceHudButton.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(170 * scale, 36 * scale);
            voiceHudButton.GetComponent<LayoutElement>().preferredHeight = 36 * scale;
            HudVisual.Text(voiceHudLabel, Mathf.RoundToInt(14 * scale), false,TextAnchor.MiddleLeft);
            var iconRect=voiceHudIcon.rectTransform;iconRect.anchorMin=iconRect.anchorMax=new Vector2(0,.5f);iconRect.pivot=new Vector2(0,.5f);
            iconRect.anchoredPosition=Vector2.zero;iconRect.sizeDelta=new Vector2(30*scale,30*scale);
            voiceHudLabel.rectTransform.offsetMin=new Vector2(34*scale,0);
            voiceHudButton.GetComponent<Image>().color=preferences.HighContrast?new Color(.05f,.045f,.04f,.92f):Color.clear;
        }
        void ToggleVoice()
        {
            if (Voice == null || Session?.State != LobbyState.Joined) return;
            potionGestureBlocked = true; menuGestureBlocked = true;
            Voice.SetMicrophoneEnabled(Voice.NeedsActivationRetry || !Voice.LocalMicrophoneEnabled);
            UpdateVoicePresentation();
        }
        void UpdateVoicePresentation()
        {
            var joined = Session?.State == LobbyState.Joined;
            if (voiceHudObject != null)
                voiceHudObject.SetActive(joined && screen == Screen.Vue);
            if (Voice == null || !joined) return;
            var action = Voice.NeedsActivationRetry ? "Réessayer l’activation" :
                Voice.LocalMicrophoneEnabled ? "Couper le micro" : "Activer le micro";
            var state = Voice.StatusText;
            if (voiceHudLabel != null)
                voiceHudLabel.text = !Voice.LocalMicrophoneEnabled ? "Micro coupé" :
                    Voice.CaptureActive ? "Micro actif" :
                    state.Contains("nuit") ? "Micro activé · nuit muette · M" :
                    state.Contains("attente") ? "Autorisation en attente · M" :
                    Voice.NeedsActivationRetry ? "Réessayer le micro · M" :
                    state.Contains("refusé") ? "Accès micro refusé · M" :
                    state.Contains("indisponible") || state.Contains("Aucun") ||
                    state.Contains("échouée") || state.Contains("plus disponible") ? "Micro indisponible · M" :
                    "Activation du micro… · M";
            if (voiceHudLabel != null && voiceHudButton != null)
            {
                var scale = preferences.TextScale;
                voiceHudButton.GetComponent<RectTransform>().sizeDelta = new Vector2(
                    Mathf.Clamp(voiceHudLabel.preferredWidth + 40 * scale, 130 * scale, 260 * scale), 36 * scale);
            }
            if(voiceHudIcon!=null)
            {
                voiceHudIcon.color=Voice.CaptureActive?new Color(.57f,.83f,.65f):new Color(1f,.39f,.30f);
                voiceHudIcon.sprite=HudVisual.MicrophoneIcon(!Voice.CaptureActive);
            }
            UpdateVoiceLabel(voiceStatusLabel, state);
            UpdateVoiceLabel(voiceChannelLabel, VoiceChannelText());
            if (voiceSpeakerLabel != null)
            {
                var playback = bootstrap?.VoicePlayback;
                var game = Session?.LocalGameView;
                var names = game != null ? game.Seats.Where(seat => playback?.HeardRecently(seat.PlayerId) == true)
                    .Select(seat => seat.Name) :
                    Session?.PublicSnapshot?.Players?.Where(player => playback?.HeardRecently(player.PlayerId) == true)
                    .Select(player => player.Nickname);
                UpdateVoiceLabel(voiceSpeakerLabel,
                    names == null || !names.Any() ? "Aucune voix reçue" :
                    "Parle : " + string.Join(", ", names));
            }
            if (voiceMenuButton != null)
            {
                var label = voiceMenuButton.GetComponentInChildren<Text>();
                if (label != null) label.text = action;
            }
        }
        void UpdateVoiceLabel(Text label, string value)
        {
            if (label == null || label.text == value) return;
            label.text = value;
            var row = label.transform.parent.GetComponent<LayoutElement>();
            if (row == null) return;
            var width = label.rectTransform.rect.width;
            if (width < 120) width = Mathf.Max(120, panelRect.rect.width - 64);
            var settings = label.GetGenerationSettings(new Vector2(width, 0));
            var needed = label.cachedTextGeneratorForLayout.GetPreferredHeight(value, settings) /
                label.pixelsPerUnit;
            row.preferredHeight = Mathf.Max(label.fontSize + 10, needed + 10);
            LayoutRebuilder.MarkLayoutForRebuild(row.transform.parent as RectTransform);
        }
        void Resize()
        {
            if (panelRect == null) return;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            var compact = UnityEngine.Screen.width < 900;
            scaler.referenceResolution = compact ? new Vector2(720, 540) : new Vector2(1280, 720);
            var factor = Mathf.Sqrt((UnityEngine.Screen.width / scaler.referenceResolution.x) *
                (UnityEngine.Screen.height / scaler.referenceResolution.y));
            factor = Mathf.Max(.1f, factor);
            var availableWidth = UnityEngine.Screen.width / factor - 48;
            var desktopSalon = (screen == Screen.Salon || screen == Screen.Confirmation) && availableWidth >= 1100;
            var broadMenu = screen == Screen.Partie || screen == Screen.Carte ||
                screen == Screen.Discussion || screen == Screen.Accessibilité;
            var width = Mathf.Min(desktopSalon ? 1040 : broadMenu || compact ? 720 : 560,
                availableWidth);
            var desiredHeight = screen == Screen.Accueil ? 340 : screen == Screen.Attente ? 260 :
                screen == Screen.Accessibilité ? 590 : 640;
            var height = Mathf.Min(desiredHeight, UnityEngine.Screen.height / factor - 48);
            panelRect.sizeDelta = new Vector2(width, height);
            var anchorX = desktopSalon || broadMenu ? .5f : availableWidth >= 1100 ? .27f : .5f;
            panelRect.anchorMin = panelRect.anchorMax = new Vector2(anchorX, .5f);
            lastWidth = UnityEngine.Screen.width; lastHeight = UnityEngine.Screen.height;
        }
        void Update()
        {
            if (steamOnline != null && !string.IsNullOrEmpty(steamOnline.LastJoinRequested) &&
                Session != null && (Session.State == LobbyState.Idle || Session.State == LobbyState.Failed) && !opening)
            {
                invitation = steamOnline.ConsumeJoinRequest(); steamMode = true;
                Show(Screen.Rejoindre);
            }
            if (preferences != null) bootstrap?.VoicePlayback?.SetVolume(preferences.ListeningVolume / 100f);
            UpdateVoicePresentation();
            if (Session != null && Session.State == LobbyState.Failed && Session.WasGameInterrupted &&
                (screen == Screen.Partie || screen == Screen.Carte || screen == Screen.Discussion ||
                 screen == Screen.Accessibilité ||
                 screen == Screen.Vue ||
                 screen == Screen.ConfirmationPartie))
            { status = "La partie est interrompue : l'hôte s'est déconnecté. Aucun résultat n'a été attribué.";
              Show(Screen.Perte); }
            if ((screen == Screen.Salon || screen == Screen.Discussion ||
                screen == Screen.Accessibilité && previousScreen == Screen.Salon) && Session != null)
            {
                if (Session.State == LobbyState.Failed &&
                    Session.LocalGameView?.Phase != GamePhase.Result)
                { status = "L'hôte a fermé le salon. Revenez à l'accueil pour créer ou rejoindre un salon."; Show(Screen.Perte); }
                else if (screen == Screen.Salon && Session.PublicSnapshot != null &&
                    Session.PublicSnapshot.Revision != shownRevision) Refresh();
            }
            if (copyFeedbackUntil > 0 && Time.unscaledTime >= copyFeedbackUntil)
            {
                copyFeedbackUntil = 0;
                status = "Connecté";
                if (connectionStatus != null) connectionStatus.text = status;
            }
            if (UnityEngine.Screen.width != lastWidth || UnityEngine.Screen.height != lastHeight) Resize();
            if (group != null)
            {
                group.alpha = UiStyle.Motion(group.alpha, targetAlpha, ref alphaVelocity,
                    preferences != null && preferences.ReduceMotion);
                group.interactable = targetAlpha > .5f && Time.frameCount > menuOpenedBySceneFrame &&
                    !menuGestureBlocked;
                group.blocksRaycasts = group.interactable;
                if (screen == Screen.Vue && group.alpha <= .01f && canvasObject.activeSelf)
                    canvasObject.SetActive(false);
            }
            var keyboard = Keyboard.current;
            if (screen == Screen.Vue && keyboard != null && compactChat != null &&
                Session?.LocalGameView != null)
            {
                if (compactChat.IsEditing)
                {
                    if (keyboard.escapeKey.wasPressedThisFrame) compactChat.CloseInput();
                    else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
                        compactChat.HandleInput();
                    return; // Text input never selects an avatar or toggles a microphone.
                }
                if (keyboard.tKey.wasPressedThisFrame || keyboard.slashKey.wasPressedThisFrame)
                {
                    compactChat.OpenInput(keyboard.slashKey.wasPressedThisFrame ? "/" : "");
                    return;
                }
            }
            if (screen == Screen.Vue && keyboard != null && keyboard.mKey.wasPressedThisFrame &&
                Session?.State == LobbyState.Joined && view != null && view.InputCaptured)
                ToggleVoice();
            var sceneMouse = Mouse.current;
            var mouseDown = sceneMouse != null && sceneMouse.leftButton.isPressed;
            var sceneMousePress = mouseDown && !sceneMouseDown;
            sceneMouseDown = mouseDown;
            if (potionGestureBlocked && !mouseDown &&
                (keyboard == null || !keyboard.enterKey.isPressed && !keyboard.numpadEnterKey.isPressed &&
                 !keyboard.spaceKey.isPressed)) potionGestureBlocked = false;
            if (menuGestureBlocked && !mouseDown &&
                (keyboard == null || !keyboard.enterKey.isPressed && !keyboard.numpadEnterKey.isPressed &&
                 !keyboard.spaceKey.isPressed)) menuGestureBlocked = false;
            UpdatePhaseCountdown();
            if (screen == Screen.Vue &&
                (Session?.LocalGameView?.CanVote == true || Session?.LocalGameView?.CanConsult == true ||
                 sceneVote?.SelectedPotion != null))
            {
                if (SceneInputAllowed && !potionGestureBlocked)
                {
                    if (sceneMousePress) sceneVote?.ActivateFocusedTarget();
                    if (keyboard != null)
                    {
                        if (keyboard.tabKey.wasPressedThisFrame)
                            sceneVote?.CycleTarget(keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed ? -1 : 1);
                        if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame ||
                            keyboard.spaceKey.wasPressedThisFrame) sceneVote?.ActivateFocusedTarget();
                        if (keyboard.leftArrowKey.isPressed) view.ApplyLook(new Vector2(-3f, 0));
                        if (keyboard.rightArrowKey.isPressed) view.ApplyLook(new Vector2(3f, 0));
                        if (keyboard.upArrowKey.isPressed) view.ApplyLook(new Vector2(0, 3f));
                        if (keyboard.downArrowKey.isPressed) view.ApplyLook(new Vector2(0, -3f));
                    }
                }
            }
            if (keyboard == null) return;
            if (keyboard.escapeKey.wasPressedThisFrame && !menuGestureBlocked) Escape();
            if (screen != Screen.Vue && group?.interactable == true &&
                Time.frameCount > menuOpenedBySceneFrame &&
                canvasObject != null && canvasObject.activeSelf &&
                keyboard.tabKey.wasPressedThisFrame)
                MoveFocus(keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed ? -1 : 1);
            if (screen != Screen.Vue && group?.interactable == true &&
                Time.frameCount > menuOpenedBySceneFrame &&
                canvasObject != null && canvasObject.activeSelf &&
                keyboard.spaceKey.wasPressedThisFrame &&
                EventSystem.current?.currentSelectedGameObject?.GetComponent<Button>() is Button button)
                button.onClick.Invoke();
        }
        void LateUpdate()
        {
            if (pendingScrollPositions == null || Time.frameCount <= pendingScrollFrame ||
                panelObject == null) return;
            Canvas.ForceUpdateCanvases();
            var scrolls = panelObject.GetComponentsInChildren<ScrollRect>();
            for (var i = 0; i < scrolls.Length && i < pendingScrollPositions.Length; i++)
                scrolls[i].verticalNormalizedPosition = pendingScrollPositions[i];
            pendingScrollPositions = null;
        }
        void MoveFocus(int direction)
        {
            var enabled = focusOrder.Where(x => x != null && x.IsActive() && x.IsInteractable()).ToList();
            if (enabled.Count == 0 || EventSystem.current == null) return;
            var current = EventSystem.current.currentSelectedGameObject;
            var index = enabled.FindIndex(x => x.gameObject == current);
            index = index < 0 ? (direction > 0 ? 0 : enabled.Count - 1) : (index + direction + enabled.Count) % enabled.Count;
            pendingScrollPositions = null; // Keyboard navigation supersedes a deferred scroll restore.
            EventSystem.current.SetSelectedGameObject(enabled[index].gameObject);
            KeepFocusedControlVisible(enabled[index]);
        }
        void KeepFocusedControlVisible(Selectable selected)
        { KeepRectVisible(selected.GetComponent<RectTransform>()); }
        void KeepRectVisible(RectTransform rect)
        {
            var scroll = rect.GetComponentInParent<ScrollRect>();
            if (scroll == null || scroll.content == null || scroll.viewport == null ||
                !rect.IsChildOf(scroll.content)) return;
            Canvas.ForceUpdateCanvases();
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, rect);
            var viewRect = scroll.viewport.rect;
            var range = scroll.content.rect.height - viewRect.height;
            if (range <= 0) return;
            if (bounds.min.y < viewRect.yMin + 8)
                scroll.verticalNormalizedPosition -= (viewRect.yMin + 8 - bounds.min.y) / range;
            else if (bounds.max.y > viewRect.yMax - 8)
                scroll.verticalNormalizedPosition += (bounds.max.y - viewRect.yMax + 8) / range;
        }
        void Escape()
        {
            if (chatEditing) { compactChat?.CloseInput(); return; }
            if (screen == Screen.Attente) { CancelPending(); return; }
            if (screen == Screen.Discussion) { Show(discussionReturn); return; }
            if (screen == Screen.Partie && seerResultOpen)
            { seerResultOpen = false; Refresh(); return; }
            if (screen == Screen.Vue && sceneVote?.SelectedPotion != null)
            { if (sceneVote.HasPendingIntent) return;
              sceneVote.CancelPotionSelection(); return; }
            if (screen == Screen.Carte || screen == Screen.Partie)
            { if (Session?.LocalGameView?.Phase != GamePhase.Result) Show(Screen.Vue); return; }
            if (screen == Screen.ConfirmationPartie) { Show(Screen.Partie); return; }
            if (screen == Screen.Confirmation) { Show(Screen.Salon); return; }
            if (screen == Screen.Accessibilité) { ReturnFromAccessibility(); return; }
            if (screen == Screen.Création || screen == Screen.Rejoindre || screen == Screen.Perte) { Show(Screen.Accueil); return; }
            if (screen == Screen.Salon) { Show(Screen.Vue); return; }
            if (screen == Screen.Vue) Show(Session?.LocalGameView == null ? Screen.Salon : Screen.Partie);
        }
        void OnGameView(GameView received)
        {
            if (received == null)
            {
                hudPointer = false; compactChat?.CloseInput();
                shownGameId = Guid.Empty; launching = false; pendingVoteCommand = Guid.Empty;
                pendingVoteTarget = null; voteFeedback = "";
                witchFeedback = ""; witchOpenedTurn = -1; potionGestureBlocked = false;
                menuGestureBlocked = false;
                sceneVote?.CancelPotionSelection();
                seerResultOpen = false; lastSeerResult = null; phaseCountdown = null;
                lastWitchView = null;
                if (Session?.State == LobbyState.Joined) Show(Screen.Salon);
                return;
            }
            var phaseChanged = received.Phase != shownPhase;
            gameViewReceivedAt = Time.realtimeSinceStartupAsDouble;
            var newSeerResult = received.SeerLastResult != null &&
                (lastSeerResult == null || lastSeerResult.NightNumber != received.SeerLastResult.NightNumber ||
                 lastSeerResult.TargetId != received.SeerLastResult.TargetId ||
                 lastSeerResult.Role != received.SeerLastResult.Role);
            lastSeerResult = received.SeerLastResult;
            var sameGame = shownGameId == received.GameId;
            var usedLife = sameGame && lastWitchView?.LifeAvailable == true && received.Witch?.LifeAvailable == false;
            var usedDeath = sameGame && lastWitchView?.DeathAvailable == true && received.Witch?.DeathAvailable == false;
            var witchTurnClosed = sameGame && lastWitchView?.CanAct == true &&
                received.Witch?.CanAct == false;
            lastWitchView = received.Witch;
            if (usedLife || usedDeath)
                witchFeedback = usedLife ? "Potion de vie utilisée." :
                    "Potion de mort utilisée.";
            else if (witchTurnClosed) witchFeedback = "";
            else if (phaseChanged && received.Phase != GamePhase.Witch) witchFeedback = "";
            shownPhase = received.Phase;
            launching = false;
            if (phaseChanged)
            { pendingVoteCommand = Guid.Empty; pendingVoteTarget = null; voteFeedback = ""; }
            if (pendingVoteCommand != Guid.Empty && received.OwnVote == pendingVoteTarget)
            { pendingVoteCommand = Guid.Empty; voteFeedback = ""; }
            if (shownGameId != received.GameId)
            { shownGameId = received.GameId; Show(Screen.Vue); }
            else if (newSeerResult)
            {
                // The recipient-projected result is displayed in the private scene feed.
                seerResultOpen = false;
            }
            else if (received.Phase == GamePhase.Witch && received.Witch?.CanAct == true &&
                witchOpenedTurn != received.TurnId)
            {
                witchOpenedTurn = received.TurnId; witchFeedback = "";
                sceneVote?.CancelPotionSelection();
                // Compact potion controls remain in the scene; no modal opening.
            }
            else if (usedLife || usedDeath || witchTurnClosed)
            { potionGestureBlocked = true; }
            else if (phaseChanged && received.Phase == GamePhase.Result) Show(Screen.Partie);
            else if (screen == Screen.Carte || screen == Screen.Partie || screen == Screen.Discussion) Refresh();
        }
        void OnGameResult(CommandResult result)
        {
            if (result == null || result.CommandId != pendingVoteCommand) return;
            if (result.Status == GameCommandStatus.Rejected)
            { pendingVoteCommand = Guid.Empty;
              voteFeedback = "Votre choix n’a pas changé. Le tour est peut-être terminé."; }
            if (screen == Screen.Partie) Refresh();
        }
        public void OnWitchActionRejected(string message, GameCommandError error)
        {
            witchFeedback = message;
            if (error == GameCommandError.ResourceUnavailable || error == GameCommandError.TurnClosed)
            { sceneVote?.CancelPotionSelection(); }
            else if (screen == Screen.Partie) Refresh();
        }
        void GuardMenuFromSceneGesture()
        {
            menuOpenedBySceneFrame = Time.frameCount;
            menuGestureBlocked = true;
            if (group != null)
            { group.interactable = false; group.blocksRaycasts = false; }
        }
        public void ChoosePotion(GameCommandKind kind)
        {
            if (sceneVote?.SelectPotion(kind) != true)
            { bootstrap?.GetComponent<Werewolf.Audio.VillageSoundscape>()?.PlayInterfaceCue("error"); return; }
            bootstrap?.GetComponent<Werewolf.Audio.VillageSoundscape>()?.PlayInterfaceCue("click");
            witchFeedback = "";
            potionGestureBlocked = true;
            SetHudPointer(false);
            Show(Screen.Vue);
        }
        public void PassWitch()
        {
            if (sceneVote?.TryPassWitch() == true)
                witchFeedback = Session?.LocalGameView?.Witch?.CanAct == true ?
                    "Action en cours de validation…" : witchFeedback;
            else
            { if (string.IsNullOrEmpty(witchFeedback))
                  witchFeedback = "Ce tour est terminé. Attendez la prochaine nuit."; }
            Refresh();
        }
        void ChooseVote(Guid? target)
        {
            if (pendingVoteCommand != Guid.Empty) return;
            if (!Session.TryVote(target, out var id))
            { voteFeedback = "Votre choix n’a pas changé. Le tour est peut-être terminé."; Refresh(); return; }
            pendingVoteCommand = id; pendingVoteTarget = target;
            voteFeedback = target.HasValue ? "Choix en cours d’envoi…" : "Annulation en cours d’envoi…";
            if (Session.LastGameResult?.CommandId == id) OnGameResult(Session.LastGameResult);
            if (Session.LocalGameView?.OwnVote == target)
            { pendingVoteCommand = Guid.Empty; voteFeedback = ""; }
            Refresh();
        }
        public bool TryLaunchGame()
        {
            if (screen != Screen.Salon || launching || Session?.HostInvitation == null) return false;
            var issue = Session.PublicSnapshot?.CompositionIssue;
            if (!string.IsNullOrEmpty(issue))
            { fieldError = issue;
              Refresh(); return false; }
            launching = true; fieldError = ""; Refresh();
            if (Session.TryStartGame(Guid.NewGuid())) return true;
            launching = false;
            fieldError = "La partie n'a pas démarré. Vérifiez les joueurs connectés et réessayez.";
            Refresh(); return false;
        }
        public bool TryOpenCreate() { if (screen != Screen.Accueil) return false; fieldError = ""; Show(Screen.Création); return true; }
        public bool TryOpenJoin() { if (screen != Screen.Accueil) return false; fieldError = ""; retryConnection = false; Show(Screen.Rejoindre); return true; }
        public void SetSteamMode(bool value) { steamMode = value; }
        public void SetNickname(string value) { nickname = value ?? ""; }
        public void SetInvitation(string value) { invitation = value ?? ""; }
        public void SetAddress(string value) { address = value ?? ""; }
        public void SetPort(string value) { port = value ?? ""; }

        public bool BeginHost()
        {
            if (screen != Screen.Création || opening || stopping) return false;
            if (!LobbyProtocol.TryNormalizeNickname(nickname, out _))
            { fieldError = "Saisissez un pseudo de 1 à 24 caractères, sans caractères de contrôle."; Refresh(); FocusNamed("Votre pseudo"); return false; }
            var parsedPort = 7777;
            if (!steamMode && (!int.TryParse(port, out parsedPort) || parsedPort < 1 || parsedPort > 65535 ||
                !LobbyInvitation.IsRoutableDestination(address)))
            { fieldError = "Vérifiez l'adresse annoncée et le port TCP."; advanced = true; Refresh(); FocusNamed("Adresse annoncée"); return false; }
            fieldError = ""; opening = true; pendingHost = true; operation++; operationToken = new CancellationTokenSource();
            Show(Screen.Attente); _ = OpenAsync(operation, parsedPort, operationToken.Token); return true;
        }
        async Task OpenAsync(int serial, int bindPort, CancellationToken token)
        {
            try
            {
                if (steamMode) await Session.HostSteamAsync(nickname, token);
                else await Session.HostAsync(new HostOptions { Nickname = nickname, BindPort = bindPort,
                    AdvertisedEndpoint = address }, token);
                if (serial != operation || token.IsCancellationRequested) return;
                opening = false;
                if (Session.State == LobbyState.Joined) { status = "Connecté"; Show(Screen.Salon); }
                else { fieldError = steamMode && !string.IsNullOrEmpty(Session.OnlineError) ? Session.OnlineError : ErrorText(Session.Error); Show(Screen.Création); }
            }
            catch (OperationCanceledException) { }
            catch { if (serial == operation) { opening = false; fieldError = ErrorText(LobbyError.Unreachable); Show(Screen.Création); } }
        }
        public bool BeginJoin()
        {
            if (screen != Screen.Rejoindre || opening || stopping) return false;
            if (!LobbyProtocol.TryNormalizeNickname(nickname, out _))
            { fieldError = "Saisissez un pseudo de 1 à 24 caractères, sans caractères de contrôle."; Refresh(); FocusNamed("Votre pseudo"); return false; }
            var invitationError = LobbyError.CodeInvalid;
            var isSteamCode = invitation != null && invitation.Trim().StartsWith("WG480:", StringComparison.Ordinal);
            if (!isSteamCode && !LobbyInvitation.TryParse(invitation, out _, out invitationError))
            { fieldError = ErrorText(invitationError); Refresh(); FocusNamed("Code ou invitation"); return false; }
            fieldError = ""; opening = true; pendingHost = false; operation++; operationToken = new CancellationTokenSource();
            Show(Screen.Attente); _ = ConnectAsync(operation, operationToken.Token); return true;
        }
        async Task ConnectAsync(int serial, CancellationToken token)
        {
            try
            {
                steamMode = invitation != null && invitation.Trim().StartsWith("WG480:", StringComparison.Ordinal);
                if (steamMode) await Session.JoinSteamAsync(invitation.Trim(), nickname, token);
                else await Session.JoinAsync(invitation, nickname, token);
                if (serial != operation || token.IsCancellationRequested) return;
                opening = false;
                if (Session.State == LobbyState.Joined && Session.PublicSnapshot != null)
                { retryConnection = false; status = "Connecté"; Show(Screen.Salon); }
                else { ShowJoinError(Session.Error); }
            }
            catch (OperationCanceledException) { }
            catch { if (serial == operation) { opening = false; ShowJoinError(LobbyError.Unreachable); } }
        }
        void ShowJoinError(LobbyError error)
        {
            fieldError = steamMode && !string.IsNullOrEmpty(Session.OnlineError) ? Session.OnlineError : ErrorText(error);
            retryConnection = error == LobbyError.Unreachable || error == LobbyError.None;
            if (error == LobbyError.Full || error == LobbyError.VersionMismatch)
                Show(Screen.Accueil);
            else
            {
                Show(Screen.Rejoindre);
                FocusNamed("Code ou invitation");
            }
        }
        public async void CancelPending()
        {
            if (screen != Screen.Attente || stopping) return;
            stopping = true; operation++; operationToken?.Cancel();
            var destination = pendingHost ? Screen.Création : Screen.Rejoindre;
            try { await Session.LeaveAsync(); }
            catch { }
            opening = false; stopping = false; fieldError = ""; Show(destination);
        }
        public async void LeaveLobby()
        {
            if ((screen == Screen.Partie || screen == Screen.Carte) &&
                Session?.LocalGameView?.Phase != GamePhase.Result)
            { Show(Screen.ConfirmationPartie); return; }
            if (screen != Screen.Salon && screen != Screen.Confirmation && screen != Screen.ConfirmationPartie &&
                screen != Screen.Partie && screen != Screen.Carte) return;
            if (Session?.HostInvitation != null && screen != Screen.Confirmation)
            { if (screen != Screen.ConfirmationPartie) { Show(Screen.Confirmation); return; } }
            operation++; operationToken?.Cancel(); stopping = true;
            await Session.LeaveAsync(); stopping = false; status = ""; Show(Screen.Accueil);
        }
        static string ErrorText(LobbyError error)
        {
            switch (error)
            {
                case LobbyError.CodeInvalid: return "Ce code est incomplet ou contient une erreur. Collez l'invitation complète.";
                case LobbyError.CertificateMismatch: return "L'identité de l'hôte ne correspond pas à l'invitation. Demandez une nouvelle invitation.";
                case LobbyError.Full: return "Ce salon compte déjà 12 joueurs. Demandez à l'hôte de vous prévenir lorsqu'une place se libère.";
                case LobbyError.VersionMismatch: return "Cette invitation utilise une autre version du jeu. Utilisez la même version que l'hôte.";
                case LobbyError.AccessDenied: return "Ce salon n'est plus disponible. Demandez une nouvelle invitation à l'hôte.";
                case LobbyError.Unreachable: return "L'hôte est injoignable. Vérifiez son adresse, son port et sa connexion.";
                default: return "La connexion a échoué. Vérifiez l'invitation et l'accès à l'hôte, puis réessayez.";
            }
        }
        public void SetEvidenceRedaction(bool enabled)
        {
            var changed = redacted != enabled;
            redacted = enabled;
            if (invitationValue != null) invitationValue.text = enabled ? "[invitation masquée]" : InvitationPreview(Session?.HostInvitation);
            if (invitationField != null)
            {
                invitationField.contentType = enabled ? InputField.ContentType.Password : InputField.ContentType.Standard;
                invitationField.ForceLabelUpdate();
            }
            if (changed && screen == Screen.Partie &&
                (seerResultOpen || Session?.LocalGameView?.Witch != null)) Refresh();
        }
        void CopyInvitation()
        {
            if (Session?.HostInvitation == null) return;
            GUIUtility.systemCopyBuffer = Session.HostInvitation;
            status = "Invitation copiée";
            copyFeedbackUntil = Time.unscaledTime + 2f;
            if (connectionStatus != null) connectionStatus.text = status;
        }
        public void ShowAccessibility()
        { previousScreen = screen; accessibilityReturn = CaptureUiState(); Show(Screen.Accessibilité); }
        void ReturnFromAccessibility()
        { Show(previousScreen, accessibilityReturn); accessibilityReturn = null; }
        void Show(Screen next, UiState restore = null)
        {
            screen = next;
            if (next == Screen.Vue) sceneEnteredFrame = Time.frameCount;
            if (canvasObject != null && next != Screen.Vue) canvasObject.SetActive(true);
            UpdateSceneCapture();
            if (next == Screen.Vue)
            { targetAlpha = 0; EventSystem.current?.SetSelectedGameObject(null); return; }
            targetAlpha = 1; Resize(); Rebuild(restore);
        }
        void Refresh()
        { if (changingAudioVolume) return; RestyleVoiceHud(); Rebuild(CaptureUiState()); }
        void OnChatChanged()
        {
            if (screen != Screen.Discussion || chatPanel == null) return;
            if (chatPanel.Readable != shownChatReadable || chatPanel.Selected != shownChatSelected ||
                chatPanel.CanWrite != shownChatCanWrite ||
                !chatPanel.CanWrite && chatPanel.Feedback != shownChatReadOnlyFeedback)
            { Refresh(); return; }
            UpdateChatHistory();
            if (chatDraftField != null && chatDraftField.text != chatPanel.Draft)
                chatDraftField.text = chatPanel.Draft;
            if (chatCountLabel != null)
            {
                chatCountLabel.text = chatPanel.ElementCount + "/240 caractères";
                chatCountLabel.color = chatPanel.ElementCount > 240 ? ErrorColor : Muted;
            }
            if (chatFeedbackLabel != null) chatFeedbackLabel.text = chatPanel.Feedback;
            if (chatFeedbackLabel != null)
                chatFeedbackLabel.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(chatPanel.Feedback));
            LayoutChatFooter();
            if (chatSendButton != null)
            {
                chatSendButton.interactable = !chatPanel.IsPending;
                var caption = chatSendButton.GetComponentInChildren<Text>();
                if (caption != null) caption.text = chatPanel.IsPending ?
                    "Envoi…" : "Envoyer";
            }
        }
        void OpenDiscussion()
        { discussionReturn = Session?.LocalGameView == null ? Screen.Salon : Screen.Partie;
          Show(Screen.Discussion); }
        public bool TryOpenDiscussion()
        {
            if (screen != Screen.Salon && screen != Screen.Partie && screen != Screen.Carte)
                return false;
            OpenDiscussion(); return true;
        }
        void LayoutChatFooter()
        {
            if (screen != Screen.Discussion || stickyActions == null || chatPanel == null) return;
            var height = (string.IsNullOrEmpty(chatPanel.Feedback) ? 86 : 112) * preferences.TextScale;
            stickyActions.GetComponent<RectTransform>().offsetMax = new Vector2(-24, 24 + height);
            panelObject.transform.Find("Viewport").GetComponent<RectTransform>().offsetMin =
                new Vector2(24, 36 + height);
        }
        void SetChatDraft(string text)
        {
            chatPanel?.SetDraft(text);
            if (chatCountLabel != null)
            {
                chatCountLabel.text = chatPanel.ElementCount + "/240 caractères";
                chatCountLabel.color = chatPanel.ElementCount > 240 ? ErrorColor : Muted;
            }
        }
        UiState CaptureUiState()
        {
            if (contentObject == null || screen == Screen.Vue) return null;
            var selected = EventSystem.current?.currentSelectedGameObject;
            var state = new UiState { FocusName = selected != null ? selected.name : null,
                ScrollPositions = panelObject.GetComponentsInChildren<ScrollRect>().Select(s =>
                    s.content != null && s.viewport != null &&
                    s.content.rect.height <= s.viewport.rect.height + .5f ? 1f :
                    s.verticalNormalizedPosition).ToArray() };
            if (selected != null)
            {
                state.FocusOccurrence = focusOrder.TakeWhile(s => s != null && s.gameObject != selected)
                    .Count(s => s.gameObject.name == state.FocusName);
                var input = selected.GetComponent<InputField>();
                if (input != null)
                {
                    state.Editing = input.isFocused;
                    state.Caret = input.caretPosition;
                    state.SelectionAnchor = input.selectionAnchorPosition;
                    state.SelectionFocus = input.selectionFocusPosition;
                }
            }
            return state;
        }
        void FocusNamed(string name)
        {
            var target = focusOrder.FirstOrDefault(s => s != null && s.gameObject.name == name);
            if (target == null || EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(target.gameObject);
            KeepFocusedControlVisible(target);
            if (errorLabel != null && (name == "Code ou invitation" || name == "Votre pseudo"))
                KeepRectVisible(errorLabel.transform.parent.GetComponent<RectTransform>());
        }
        void Rebuild(UiState restore)
        {
            if (contentObject == null || screen == Screen.Vue) return;
            UiStyle.Surface(panelObject.GetComponent<Image>(), UiStyle.Panel(preferences.HighContrast), true);
            if (stickyComposition != null)
            { stickyComposition.SetActive(false); Destroy(stickyComposition); stickyComposition = null; }
            if (stickyNavigation != null)
            { stickyNavigation.SetActive(false); Destroy(stickyNavigation); stickyNavigation = null; }
            if (stickyPhase != null)
            { stickyPhase.SetActive(false); Destroy(stickyPhase); stickyPhase = null; phaseCountdown = null; }
            if (stickyActions != null)
            { stickyActions.SetActive(false); Destroy(stickyActions); stickyActions = null; }
            if (stickyComposer != null)
            { stickyComposer.SetActive(false); Destroy(stickyComposer); stickyComposer = null; }
            panelObject.transform.Find("Viewport").GetComponent<RectTransform>().offsetMax = new Vector2(-24, -24);
            panelObject.transform.Find("Viewport").GetComponent<RectTransform>().offsetMin = new Vector2(24, 24);
            foreach (Transform child in contentObject.transform)
            { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            focusOrder.Clear(); initialFocus = null; invitationValue = null; invitationField = null;
            connectionStatus = null; errorLabel = null; chatCountLabel = null;
            voiceMenuButton = null; voiceChannelLabel = null;
            voiceStatusLabel = null; voiceSpeakerLabel = null;
            listeningVolumeLabel = null;
            listeningVolumeSlider = null;
            chatFeedbackLabel = null; chatSendButton = null; chatHistoryRoot = null; chatDraftField = null;
            currentContent = contentObject.transform;
            var title = screen == Screen.Accueil ? "Jouer entre amis" :
                screen == Screen.Création ? "Créer un salon" : screen == Screen.Rejoindre ? "Rejoindre un salon" :
                screen == Screen.Attente ? (pendingHost ? "Ouverture du salon…" : "Connexion à l'hôte…") :
                screen == Screen.Salon || screen == Screen.Confirmation ? "Salon privé" :
                screen == Screen.Carte ? "Votre carte" : screen == Screen.Discussion ? "Discussion" :
                screen == Screen.Partie && Session?.LocalGameView?.Phase != GamePhase.Result &&
                    seerResultOpen && Session?.LocalGameView?.SeerLastResult != null ?
                    "Votre consultation" :
                screen == Screen.Partie || screen == Screen.ConfirmationPartie ?
                    PhaseTitle(Session?.LocalGameView?.Phase ?? GamePhase.FirstNight,
                        Session?.LocalGameView?.UpcomingRole) :
                screen == Screen.Accessibilité ? "Accessibilité" : "Salon terminé";
            if (Session?.LocalGameView != null &&
                (screen == Screen.Carte || screen == Screen.Partie || screen == Screen.Discussion))
                BuildGameNavigation();
            else if (screen == Screen.Discussion) BuildDiscussionNavigation();
            if (screen != Screen.Salon && screen != Screen.Discussion)
                Label(title, 28, Ivory, 50, true);
            switch (screen)
            {
                case Screen.Accueil:
                    ErrorLabel();
                    if (FindFirstObjectByType<PlayableBotDemo>() != null) BuildBotDemoChoices();
                    else
                    {
                        Button("Créer un salon", () => { steamMode = true; TryOpenCreate(); }, true);
                        Button("Rejoindre un salon", () => TryOpenJoin());
                    }
                    Button("Accessibilité", ShowAccessibility);
                    break;
                case Screen.Création:
                    Input("Votre pseudo", nickname, SetNickname, 96);
                    Label("1 à 24 caractères", 14, Muted, 32);
                    Button(steamMode ? "Connexion : Steam · test gratuit" : "Connexion : réseau direct", () => { steamMode = !steamMode; advanced = false; Refresh(); });
                    if (steamMode) Label("Steam ouvert et connecté. Invitez vos amis depuis le salon.", 14, Muted, 50);
                    else Button("Connexion avancée", () => { advanced = !advanced; Refresh(); });
                    if (advanced && !steamMode)
                    {
                        Input("Adresse annoncée", address, SetAddress, 253);
                        Input("Port TCP", port, SetPort, 5);
                        Label("Pour des amis hors de votre réseau, l'adresse et le port de l'hôte doivent être accessibles.", 14, Muted, 70);
                        Label(noLan ? "Aucune adresse LAN détectée ; seule une connexion locale est proposée." :
                            (IPAddress.TryParse(address, out var ip) && (IPAddress.IsLoopback(ip) || IsPrivate(ip)) ?
                            "Adresse locale : accessible aux joueurs du même réseau." :
                            "Les joueurs distants doivent pouvoir atteindre ce port sur votre réseau."), 14, Muted, 70);
                    }
                    ErrorLabel(); Button("Créer le salon", () => BeginHost(), true); Button("Retour", () => Show(Screen.Accueil));
                    break;
                case Screen.Rejoindre:
                    Input("Votre pseudo", nickname, SetNickname, 96);
                    Label("1 à 24 caractères", 14, Muted, 32);
                    invitationField = Input("Code ou invitation", invitation, SetInvitation, 2048, true);
                    if (redacted) { invitationField.contentType = InputField.ContentType.Password; invitationField.ForceLabelUpdate(); }
                    Label("Steam : acceptez l’invitation de votre ami avec ce jeu ouvert. Vous pouvez aussi coller le code après avoir été invité.", 14, Muted, 70);
                    ErrorLabel(); Button(retryConnection ? "Réessayer la connexion" : "Rejoindre le salon", () => BeginJoin(), true);
                    Button("Retour", () => Show(Screen.Accueil));
                    break;
                case Screen.Attente:
                    Label("Veuillez patienter. Vous pouvez annuler à tout moment.", 16, Muted, 50);
                    Button(pendingHost ? "Annuler l’ouverture" : "Annuler la connexion", CancelPending, true);
                    break;
                case Screen.Salon: BuildSalon(); break;
                case Screen.Discussion:
                    BuildChat();
                    break;
                case Screen.Carte: BuildCard(); break;
                case Screen.Partie: BuildGameMenu(); break;
                case Screen.ConfirmationPartie:
                    Label("Quitter la partie ? Votre personnage sera éliminé et vous ne pourrez pas la rejoindre de nouveau.", 20, Ivory, 110);
                    Button("Rester dans la partie", () => Show(Screen.Partie), true);
                    Button("Quitter la partie", LeaveLobby, false, true);
                    break;
                case Screen.Confirmation:
                    Label("Fermer le salon ? Tous les invités seront déconnectés.", 20, Ivory, 75);
                    Button("Garder le salon ouvert", () => Show(Screen.Salon), true);
                    Button("Fermer le salon", LeaveLobby, false, true);
                    break;
                case Screen.Perte:
                    Label(status, 16, ErrorColor, 110);
                    Button("Retour à l'accueil", () => { _ = Session.LeaveAsync(); Show(Screen.Accueil); }, true);
                    break;
                case Screen.Accessibilité: BuildAccessibility(); break;
            }
            if (Session?.State == LobbyState.Joined &&
                (screen == Screen.Salon || screen == Screen.Partie || screen == Screen.Discussion ||
                 screen == Screen.Carte || screen == Screen.Accessibilité))
                BuildVoiceControls();
            UpdateVoicePresentation();
            Canvas.ForceUpdateCanvases();
            var scrolls = panelObject.GetComponentsInChildren<ScrollRect>();
            for (var i = 0; i < scrolls.Length; i++)
                scrolls[i].verticalNormalizedPosition = restore != null && i < restore.ScrollPositions.Length ?
                    restore.ScrollPositions[i] : 1;
            pendingScrollPositions = Enumerable.Range(0, scrolls.Length)
                .Select(i => restore != null && i < restore.ScrollPositions.Length ?
                    restore.ScrollPositions[i] : 1f).ToArray();
            pendingScrollFrame = Time.frameCount;
            var focus = restore == null ? null : focusOrder.Where(s => s != null && s.gameObject.name == restore.FocusName)
                .Skip(restore.FocusOccurrence).FirstOrDefault();
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject((focus ?? initialFocus)?.gameObject);
            if (restore?.Editing == true && focus is InputField editing)
            {
                editing.ActivateInputField();
                editing.caretPosition = Mathf.Min(restore.Caret, editing.text.Length);
                editing.selectionAnchorPosition = Mathf.Min(restore.SelectionAnchor, editing.text.Length);
                editing.selectionFocusPosition = Mathf.Min(restore.SelectionFocus, editing.text.Length);
            }
        }
        void BuildVoiceControls()
        {
            Label("Microphone", 20, Ivory, 36, true);
            voiceChannelLabel = Label(VoiceChannelText(), 14, Muted, 72);
            voiceStatusLabel = Label(Voice?.StatusText ?? "Micro coupé", 15, Muted, 48);
            voiceSpeakerLabel = Label("Aucune voix reçue", 14, Muted, 36);
            voiceMenuButton = Button(Voice?.NeedsActivationRetry == true ?
                "Réessayer l’activation" : Voice?.LocalMicrophoneEnabled == true ?
                "Couper le micro" : "Activer le micro", ToggleVoice, true);
            voiceMenuButton.gameObject.name = "Contrôle du microphone";
            if (screen != Screen.Accessibilité)
                Button("Ouvrir les réglages audio", ShowAccessibility);
            BuildBotDemoChoices();
        }
        void BuildBotDemoChoices()
        {
            var demo = FindFirstObjectByType<PlayableBotDemo>();
            if (demo == null) return;
            Label("Démo avec bots · nouvelle partie", 18, Ivory, 40);
            Button("Essayer le maire", () => demo.RestartScenario("mayor"));
            Button("Essayer le loup-garou", () => demo.RestartScenario("wolf"));
            Button("Essayer la sorcière", () => demo.RestartScenario("witch"));
        }
        string VoiceChannelText()
        {
            var game = Session?.LocalGameView;
            var self = game?.Seats?.FirstOrDefault(seat => seat.PlayerId == game.SelfId);
            var silentNight = game != null && game.Phase != GamePhase.Result &&
                game.ScenePeriod == ScenePeriod.Night && Session?.PublicSnapshot?.SilenceVoiceAtNight == true;
            return game == null || game.Phase == GamePhase.Result ?
                "Canal commun : vous entendez les autres joueurs." : self?.Alive == false && silentNight ?
                "Canal des morts : vous parlez aux morts. Le canal des vivants est coupé cette nuit." :
                self?.Alive == false ?
                "Canal des morts : vous parlez aux morts. Vous entendez aussi les vivants quand leur canal est ouvert." :
                silentNight ? "Canal des vivants : vocal coupé pendant la nuit." :
                "Canal des vivants : les morts peuvent vous entendre ; vous entendez les vivants.";
        }
        static bool IsPrivate(IPAddress ip)
        {
            var bytes = ip.GetAddressBytes();
            return bytes.Length == 4 && (bytes[0] == 10 || bytes[0] == 192 && bytes[1] == 168 ||
                bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31);
        }
        void BuildGameNavigation()
        {
            BuildNavigationSurface();
            var previous = currentContent;
            currentContent = stickyNavigation.transform;
            NavigationButton("Scène", () => Show(Screen.Vue), screen == Screen.Vue);
            NavigationButton("Menu", () => Show(Screen.Partie), screen == Screen.Partie);
            NavigationButton("Chat", OpenDiscussion, screen == Screen.Discussion);
            NavigationButton("Carte", () => Show(Screen.Carte), screen == Screen.Carte);
            NavigationButton("Réglages", ShowAccessibility);
            currentContent = previous;
        }
        void BuildDiscussionNavigation()
        {
            BuildNavigationSurface();
            var previous = currentContent;
            currentContent = stickyNavigation.transform;
            NavigationButton("Salon", () => Show(Screen.Salon), true);
            NavigationButton("Réglages", ShowAccessibility);
            currentContent = previous;
        }
        void NavigationButton(string caption, Action action, bool primary = false)
        {
            var button = Button(caption, action, primary);
            var element = button.GetComponent<LayoutElement>();
            var text = button.GetComponentInChildren<Text>();
            element.minWidth = Mathf.Ceil(text.preferredWidth + 24);
            element.preferredWidth = element.minWidth;
            element.flexibleWidth = 1;
        }
        void BuildNavigationSurface()
        {
            var height = 56 * preferences.TextScale;
            stickyNavigation = new GameObject("Navigation fixe", typeof(RectTransform),
                typeof(Image), typeof(HorizontalLayoutGroup));
            stickyNavigation.transform.SetParent(panelObject.transform, false);
            var rect = stickyNavigation.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0, 1); rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(.5f, 1);
            rect.offsetMin = new Vector2(24, -24 - height);
            rect.offsetMax = new Vector2(-24, -24);
            UiStyle.Surface(stickyNavigation.GetComponent<Image>(), Slate);
            var layout = stickyNavigation.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 6, 6); layout.spacing = 8;
            layout.childControlWidth = true; layout.childControlHeight = true;
            layout.childForceExpandWidth = false; layout.childForceExpandHeight = true;
            panelObject.transform.Find("Viewport").GetComponent<RectTransform>().offsetMax =
                new Vector2(-24, -36 - height);
            BuildPhaseStatus(height);
        }
        void BuildPhaseStatus(float navigationHeight)
        {
            var game = Session?.LocalGameView;
            if (game == null) return;
            var height = 34 * preferences.TextScale;
            stickyPhase = new GameObject("Phase et temps", typeof(RectTransform), typeof(Image));
            stickyPhase.transform.SetParent(panelObject.transform, false);
            var rect = stickyPhase.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0, 1); rect.anchorMax = new Vector2(1, 1);
            rect.offsetMin = new Vector2(24, -36 - navigationHeight - height);
            rect.offsetMax = new Vector2(-24, -36 - navigationHeight);
            UiStyle.Surface(stickyPhase.GetComponent<Image>(), Slate);
            var labelObject = new GameObject("Phase · compte à rebours", typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(stickyPhase.transform, false);
            var textRect = labelObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(12, 0); textRect.offsetMax = new Vector2(-12, 0);
            phaseCountdown = labelObject.GetComponent<Text>();
            UiStyle.Text(phaseCountdown, Mathf.RoundToInt(14 * preferences.TextScale), true,
                TextAnchor.MiddleLeft, Ivory, UiTextRole.Caption);
            panelObject.transform.Find("Viewport").GetComponent<RectTransform>().offsetMax =
                new Vector2(-24, -48 - navigationHeight - height);
            UpdatePhaseCountdown();
        }
        float PhaseStatusReserve => Session?.LocalGameView == null ? 0 :
            12 + 34 * preferences.TextScale;
        void UpdatePhaseCountdown()
        {
            if (phaseCountdown == null) return;
            var game = Session?.LocalGameView;
            if (game == null) { phaseCountdown.text = ""; return; }
            var title = PhaseTitle(game.Phase, game.UpcomingRole);
            if (game.Deadline == double.MaxValue) { phaseCountdown.text = title; return; }
            var remaining = Math.Max(0, game.Deadline - game.ServerNow -
                (Time.realtimeSinceStartupAsDouble - gameViewReceivedAt));
            var seconds = (int)Math.Ceiling(remaining);
            phaseCountdown.text = title + "  ·  " + (seconds / 60).ToString("00") + ":" +
                (seconds % 60).ToString("00");
        }
        void BuildSalon()
        {
            var snapshot = Session?.PublicSnapshot;
            if (snapshot == null) return;
            shownRevision = snapshot.Revision;
            BuildStickyComposition(snapshot);
            BuildSalonActions();
            var factor = canvasObject.GetComponent<CanvasScaler>().scaleFactor;
            var desktop = UnityEngine.Screen.width / Mathf.Max(.1f, factor) - 48 >= 1100;
            if (desktop)
            {
                var row = new GameObject("Présences et invitation", typeof(RectTransform),
                    typeof(HorizontalLayoutGroup), typeof(LayoutElement));
                row.transform.SetParent(contentObject.transform, false);
                row.GetComponent<LayoutElement>().preferredHeight = preferences.TextScale >= 1.5f ? 370 : 400;
                var layout = row.GetComponent<HorizontalLayoutGroup>();
                layout.spacing = 32; layout.childControlWidth = true; layout.childControlHeight = true;
                layout.childForceExpandWidth = true; layout.childForceExpandHeight = true;
                currentContent = ColumnScroll(row.transform, "Présences", 600);
                BuildPresence(snapshot);
                currentContent = ColumnScroll(row.transform, "Invitation et statut", 400);
                BuildInvitationAndLaunch();
                currentContent = contentObject.transform;
            }
            else
            {
                BuildPresence(snapshot); BuildInvitationAndLaunch();
            }
        }
        void BuildSalonActions()
        {
            var height = 52 * preferences.TextScale;
            stickyActions = new GameObject("Actions fixes du salon", typeof(RectTransform),
                typeof(Image), typeof(HorizontalLayoutGroup));
            stickyActions.transform.SetParent(panelObject.transform, false);
            var rect = stickyActions.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0, 0); rect.anchorMax = new Vector2(1, 0);
            rect.pivot = new Vector2(.5f, 0);
            rect.offsetMin = new Vector2(24, 24);
            rect.offsetMax = new Vector2(-24, 24 + height);
            UiStyle.Surface(stickyActions.GetComponent<Image>(), Slate);
            var layout = stickyActions.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(6, 6, 4, 4); layout.spacing = 8;
            layout.childControlWidth = true; layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            var previous = currentContent; currentContent = stickyActions.transform;
            Button("Discussion", OpenDiscussion);
            Button("Scène", () => Show(Screen.Vue));
            Button("Réglages", ShowAccessibility);
            Button(Session.HostInvitation != null ? "Fermer" : "Quitter", LeaveLobby,
                false, Session.HostInvitation != null);
            currentContent = previous;
            panelObject.transform.Find("Viewport").GetComponent<RectTransform>().offsetMin =
                new Vector2(24, 36 + height);
        }
        void BuildStickyComposition(LobbySnapshot snapshot)
        {
            var height = 72 * preferences.TextScale;
            stickyComposition = new GameObject("Composition fixe", typeof(RectTransform), typeof(Image),
                typeof(HorizontalLayoutGroup));
            stickyComposition.transform.SetParent(panelObject.transform, false);
            var rect = stickyComposition.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0, 1); rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(.5f, 1); rect.offsetMin = new Vector2(24, -24 - height);
            rect.offsetMax = new Vector2(-24, -24);
            UiStyle.Surface(stickyComposition.GetComponent<Image>(), Slate);
            var layout = stickyComposition.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 8, 8); layout.spacing = 16;
            layout.childControlHeight = true; layout.childControlWidth = true;
            layout.childForceExpandHeight = false; layout.childForceExpandWidth = false;
            var summary = new GameObject("État et composition", typeof(RectTransform),
                typeof(LayoutElement), typeof(VerticalLayoutGroup));
            summary.transform.SetParent(stickyComposition.transform, false);
            summary.GetComponent<LayoutElement>().flexibleWidth = 1;
            var summaryLayout = summary.GetComponent<VerticalLayoutGroup>();
            summaryLayout.spacing = 4; summaryLayout.childControlHeight = true;
            summaryLayout.childForceExpandHeight = false;
            summaryLayout.childControlWidth = true; summaryLayout.childForceExpandWidth = true;
            var previous = currentContent; currentContent = summary.transform;
            Label("Salon · " + snapshot.Players.Count + "/12 joueurs", 20, Ivory, 30, true);
            Label(string.IsNullOrEmpty(snapshot.CompositionIssue) ? "Prête à lancer" : snapshot.CompositionIssue,
                14, string.IsNullOrEmpty(snapshot.CompositionIssue) ? Amber : ErrorColor, 40);
            currentContent = stickyComposition.transform;
            if (Session.HostInvitation != null)
            {
                var launch = Button(launching ? "Lancement…" : "Lancer la partie", () => TryLaunchGame(),
                    true, unavailable: launching || !string.IsNullOrEmpty(snapshot.CompositionIssue));
                launch.GetComponent<LayoutElement>().preferredWidth = 180 * preferences.TextScale;
                launch.GetComponent<LayoutElement>().preferredHeight = 52 * preferences.TextScale;
            }
            currentContent = previous;
            panelObject.transform.Find("Viewport").GetComponent<RectTransform>().offsetMax =
                new Vector2(-24, -36 - height);
        }
        void BuildChat()
        {
            if (chatPanel == null || Session == null || Session.State != LobbyState.Joined &&
                Session.LocalGameView?.Phase != GamePhase.Result) return;
            var readable = chatPanel.Readable;
            if (readable == ChatChannel.None) return;
            shownChatReadable = readable;
            shownChatSelected = chatPanel.Selected;
            shownChatCanWrite = chatPanel.CanWrite;
            shownChatReadOnlyFeedback = chatPanel.Feedback;
            var previous = currentContent;
            var navHeight = 56 * preferences.TextScale;
            var phaseReserve = PhaseStatusReserve;
            var composerHeight = (chatPanel.CanWrite ? 90 : 116) * preferences.TextScale;
            stickyComposer = new GameObject("Composeur fixe", typeof(RectTransform),
                typeof(Image), typeof(VerticalLayoutGroup));
            stickyComposer.transform.SetParent(panelObject.transform, false);
            var composerRect = stickyComposer.GetComponent<RectTransform>();
            composerRect.anchorMin = new Vector2(0, 1); composerRect.anchorMax = new Vector2(1, 1);
            composerRect.pivot = new Vector2(.5f, 1);
            composerRect.offsetMin = new Vector2(24, -36 - navHeight - phaseReserve - composerHeight);
            composerRect.offsetMax = new Vector2(-24, -36 - navHeight - phaseReserve);
            UiStyle.Surface(stickyComposer.GetComponent<Image>(), Slate);
            var composerLayout = stickyComposer.GetComponent<VerticalLayoutGroup>();
            composerLayout.padding = new RectOffset(12, 12, 8, 8);
            composerLayout.spacing = 4;
            composerLayout.childControlHeight = true; composerLayout.childControlWidth = true;
            composerLayout.childForceExpandHeight = false; composerLayout.childForceExpandWidth = true;
            currentContent = stickyComposer.transform;
            Label("Discussion", 20, Ivory, 30, true);
            currentContent = HorizontalRow("Canaux de discussion", 44 * preferences.TextScale);
            foreach (var channel in new[] { ChatChannel.Common, ChatChannel.Dead,
                ChatChannel.Wolves, ChatChannel.Murmurs })
            {
                if ((readable & channel) != channel) continue;
                var choice = channel;
                var title = channel == ChatChannel.Common ? "Commun" :
                    channel == ChatChannel.Dead ? "Morts" :
                    channel == ChatChannel.Wolves ? "Loups" : "Murmures";
                var selected = chatPanel.Selected == channel;
                var tab = Button(title + (selected ? " ✓" : ""),
                    () => chatPanel.Select(choice));
                tab.GetComponent<LayoutElement>().flexibleWidth = 1;
                if (selected)
                {
                    UiStyle.Surface(tab.GetComponent<Image>(), Charcoal);
                    tab.GetComponentInChildren<Text>().color = Amber;
                }
            }
            currentContent = stickyComposer.transform;
            if (!chatPanel.CanWrite)
                Label(chatPanel.Selected == ChatChannel.Murmurs ? "Murmures · Lecture seule" :
                    chatPanel.Feedback == "Ce canal n'est plus disponible." ?
                    "Ce canal n'est plus disponible. Vous lisez maintenant le Commun." :
                    "Lecture seule · vous pouvez suivre ce canal pendant cette phase.", 14, Muted, 42);
            else
            {
                var footerHeight = (string.IsNullOrEmpty(chatPanel.Feedback) ? 86 : 112) * preferences.TextScale;
                stickyActions = new GameObject("Saisie fixe", typeof(RectTransform),
                    typeof(Image), typeof(VerticalLayoutGroup));
                stickyActions.transform.SetParent(panelObject.transform, false);
                var footerRect = stickyActions.GetComponent<RectTransform>();
                footerRect.anchorMin = new Vector2(0, 0); footerRect.anchorMax = new Vector2(1, 0);
                footerRect.pivot = new Vector2(.5f, 0);
                footerRect.offsetMin = new Vector2(24, 24);
                footerRect.offsetMax = new Vector2(-24, 24 + footerHeight);
                UiStyle.Surface(stickyActions.GetComponent<Image>(), Slate);
                var footerLayout = stickyActions.GetComponent<VerticalLayoutGroup>();
                footerLayout.padding = new RectOffset(12, 12, 8, 8);
                footerLayout.spacing = 2;
                footerLayout.childControlHeight = true; footerLayout.childControlWidth = true;
                footerLayout.childForceExpandHeight = false; footerLayout.childForceExpandWidth = true;
                currentContent = stickyActions.transform;
                currentContent = HorizontalRow("Message et envoi", 50 * preferences.TextScale);
                var field = Input("Votre message", chatPanel.Draft, SetChatDraft, 4096,
                    showCaption: false);
                chatDraftField = field;
                UiStyle.Surface(field.GetComponent<Image>(), Charcoal);
                field.GetComponent<LayoutElement>().flexibleWidth = 1;
                field.onEndEdit.AddListener(_ =>
                { if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame) chatPanel.Send(); });
                chatSendButton = Button(chatPanel.IsPending ? "Envoi…" : "Envoyer",
                    () => chatPanel.Send(), true, unavailable: chatPanel.IsPending);
                chatSendButton.GetComponent<LayoutElement>().preferredWidth = 135 * preferences.TextScale;
                currentContent = stickyActions.transform;
                chatCountLabel = Label(chatPanel.ElementCount + "/240 caractères", 14,
                    chatPanel.ElementCount > 240 ? ErrorColor : Muted, 28);
                chatFeedbackLabel = Label(chatPanel.Feedback, 14, Muted, 28);
                chatFeedbackLabel.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(chatPanel.Feedback));
                panelObject.transform.Find("Viewport").GetComponent<RectTransform>().offsetMin =
                    new Vector2(24, 36 + footerHeight);
            }
            currentContent = previous;
            panelObject.transform.Find("Viewport").GetComponent<RectTransform>().offsetMax =
                new Vector2(-24, -48 - navHeight - phaseReserve - composerHeight);
            Label("Messages récents", 20, Ivory, 38, true);
            var history = new GameObject("Historique du canal", typeof(RectTransform),
                typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            history.transform.SetParent(currentContent, false);
            var layout = history.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 8; layout.childControlHeight = true; layout.childControlWidth = true;
            layout.childForceExpandHeight = false; layout.childForceExpandWidth = true;
            history.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            chatHistoryRoot = history.transform;
            UpdateChatHistory();
        }
        void UpdateChatHistory()
        {
            if (chatPanel == null || chatHistoryRoot == null) return;
            foreach (Transform child in chatHistoryRoot)
            { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            var previous = currentContent;
            currentContent = chatHistoryRoot;
            if (chatPanel.Selected == ChatChannel.Murmurs)
            {
                var murmurs = chatPanel.Murmurs;
                if (murmurs.Count == 0) Label("Aucun murmure reçu pendant ce tour.", 14, Muted, 38);
                foreach (var entry in murmurs.Skip(Math.Max(0, murmurs.Count - 12)))
                    Label("Murmure " + entry.Alias + " : " + entry.Text, 16, Ivory, 44, false, Slate);
            }
            else
            {
                var entries = chatPanel.Entries;
                if (entries.Count == 0) Label("Aucun message pour l'instant.", 14, Muted, 38);
                foreach (var entry in entries.Skip(Math.Max(0, entries.Count - 12)))
                    Label(entry.DisplayName + " : " + entry.Text, 16, Ivory, 44, false, Slate);
            }
            currentContent = previous;
        }
        Transform ColumnScroll(Transform parent, string name, float preferredWidth)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(LayoutElement));
            root.transform.SetParent(parent, false);
            root.GetComponent<LayoutElement>().preferredWidth = preferredWidth;
            root.GetComponent<Image>().color = Slate;
            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
            viewport.transform.SetParent(root.transform, false);
            var vr = viewport.GetComponent<RectTransform>(); vr.anchorMin = Vector2.zero; vr.anchorMax = Vector2.one;
            vr.offsetMin = new Vector2(16, 16); vr.offsetMax = new Vector2(-16, -16);
            viewport.GetComponent<Image>().color = Color.white;
            viewport.GetComponent<Mask>().showMaskGraphic = false;
            var content = new GameObject("Contenu", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            var cr = content.GetComponent<RectTransform>(); cr.anchorMin = new Vector2(0, 1);
            cr.anchorMax = Vector2.one; cr.pivot = new Vector2(.5f, 1); cr.sizeDelta = Vector2.zero;
            var layout = content.GetComponent<VerticalLayoutGroup>(); layout.spacing = 8;
            layout.childControlHeight = true; layout.childControlWidth = true;
            layout.childForceExpandHeight = false; layout.childForceExpandWidth = true;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = root.GetComponent<ScrollRect>(); scroll.content = cr; scroll.viewport = vr;
            scroll.horizontal = false; scroll.vertical = true; scroll.movementType = ScrollRect.MovementType.Clamped;
            var track = new GameObject("Barre", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
            track.transform.SetParent(root.transform, false);
            var tr = track.GetComponent<RectTransform>(); tr.anchorMin = new Vector2(1, 0); tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(-12, 12); tr.offsetMax = new Vector2(-3, -12);
            track.GetComponent<Image>().color = Charcoal;
            var handle = new GameObject("Poignée", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(track.transform, false);
            var hr = handle.GetComponent<RectTransform>(); hr.anchorMin = Vector2.zero; hr.anchorMax = Vector2.one;
            hr.offsetMin = Vector2.zero; hr.offsetMax = Vector2.zero;
            handle.GetComponent<Image>().color = Muted;
            var bar = track.GetComponent<Scrollbar>(); bar.handleRect = hr;
            bar.direction = Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return content.transform;
        }
        void BuildPresence(LobbySnapshot snapshot)
        {
            Label(snapshot.Players.Count + "/12 joueurs présents", 20, Ivory, 46, true);
            connectionStatus = Label(status == "Invitation copiée" ? status : "Connecté", 16, Amber, 34);
            var duplicateCounts = snapshot.Players.GroupBy(p => p.Nickname).ToDictionary(g => g.Key, g => g.Count());
            foreach (var presence in snapshot.Players)
            {
                var name = presence.Nickname;
                if (duplicateCounts[name] > 1) name += " · " + presence.PlayerId.ToString("N").Substring(0, 4);
                Label(name + "  —  Place " + (presence.SeatIndex + 1), 16, Ivory, 40, false, Slate);
            }
            if (snapshot.Players.Count == 1)
            { Label("Vous êtes seul dans le salon", 20, Ivory, 38); Label("Copiez l'invitation pour faire venir vos amis.", 14, Muted, 50); }
            Label(snapshot.Players.Count < 6 ? "En attente de joueurs : " + snapshot.Players.Count + "/6 minimum" :
                "Groupe réuni : " + snapshot.Players.Count + "/12 joueurs", 16, Muted, 40);
        }
        void BuildInvitationAndLaunch()
        {
            var snapshot = Session?.PublicSnapshot;
            var count = snapshot?.Players.Count ?? 0;
            var composition = snapshot?.Composition;
            if (composition != null)
            {
                Label("Composition", 20, Ivory, 36, true);
                Label("Villageois " + composition.Villagers + " · Loups-Garous " + composition.Wolves +
                    " · Voyante " + composition.Seers + " · Sorcière " + composition.Witches +
                    " · Petite Fille " + composition.LittleGirls, 14, Muted, 60);
                Label("Mode · " + (composition.Mode == CompositionMode.Custom ? "Personnalisé" :
                    composition.Mode == CompositionMode.FiveRoles ? "Cinq rôles" : "Villageois et Loups"), 14, Amber, 28);
            }
            Label("Vocal de nuit", 20, Ivory, 36, true);
            Label(snapshot.SilenceVoiceAtNight ? "Vocal de nuit : coupé pour les vivants" :
                "Vocal de nuit : ouvert", 16, Ivory, 42);
            Label("Si activé, les vivants ne pourront ni parler ni s’entendre pendant la nuit. " +
                "Les morts pourront toujours se parler.", 14, Muted, 70);
            if (Session.HostInvitation != null)
            {
                var toggle = Button("Couper le vocal pendant la nuit · " +
                    (snapshot.SilenceVoiceAtNight ? "Activé" : "Désactivé"), () =>
                    {
                        if (Session.TrySetNightVoiceSilence(!Session.PublicSnapshot.SilenceVoiceAtNight)) Refresh();
                    });
                toggle.gameObject.name = "Couper le vocal pendant la nuit";
                toggle.GetComponent<LayoutElement>().preferredHeight = 48 * preferences.TextScale;
            }
            if (Session.HostInvitation != null)
            {
                var presets = HorizontalRow("Modes de composition", 48 * preferences.TextScale);
                var previous = currentContent; currentContent = presets;
                Button("Villageois et Loups", () => ChoosePreset(CompositionMode.VillageAndWolves))
                    .GetComponent<LayoutElement>().flexibleWidth = 1;
                Button("Cinq rôles", () => ChoosePreset(CompositionMode.FiveRoles))
                    .GetComponent<LayoutElement>().flexibleWidth = 1;
                currentContent = previous;
                if (composition != null)
                {
                    CompositionCounter("Villageois", composition.Villagers, 0);
                    CompositionCounter("Loups-Garous", composition.Wolves, 1);
                    CompositionCounter("Voyante", composition.Seers, 2);
                    CompositionCounter("Sorcière", composition.Witches, 3);
                    CompositionCounter("Petite Fille", composition.LittleGirls, 4);
                }
                Label("Invitation", 20, Ivory, 40, true);
                invitationValue = Label(redacted ? "[invitation masquée]" : InvitationPreview(Session.HostInvitation), 14, Muted, 75);
                Button("Copier l'invitation", CopyInvitation);
                if (Session.UsesSteam)
                {
                    Button("Inviter mes amis Steam", () =>
                    {
                        try { SteamOnline.Instance.ShowInviteOverlay(); }
                        catch (Exception error) { fieldError = error.Message; Refresh(); }
                    });
                    Label("Salon privé : vos amis doivent recevoir une invitation Steam. Lancez tous le jeu avant de l’accepter.", 14, Muted, 70);
                    Button(showSteamFriends ? "Masquer mes amis" : "Voir mes amis dans le jeu", () => { showSteamFriends = !showSteamFriends; Refresh(); });
                    if (showSteamFriends)
                    {
                        var friends = SteamOnline.Instance.GetFriends();
                        if (friends.Length == 0) Label("Aucun ami Steam disponible dans cette liste.", 14, Muted, 40);
                        foreach (var friend in friends)
                        {
                            var id = friend.Id;
                            Button("Inviter · " + friend.Name, () =>
                            {
                                fieldError = SteamOnline.Instance.InviteUser(id)
                                    ? "Invitation envoyée. Votre ami doit l’accepter avec le jeu ouvert."
                                    : "L’invitation n’a pas pu être envoyée. Vérifiez votre connexion Steam.";
                                Refresh();
                            });
                        }
                    }
                }
                Label("Partagez-la seulement avec vos invités.", 14, Muted, 40);
            }
            else Label("En attente du lancement par l'hôte", 16, Muted, 52);
            ErrorLabel();
        }
        void ChoosePreset(CompositionMode mode)
        {
            if (Session.TrySetComposition(GameComposition.Preset(Session.PublicSnapshot.Players.Count, mode)))
            { fieldError = ""; Refresh(); }
        }
        void CompositionCounter(string name, int value, int slot)
        {
            var row = HorizontalRow("Nombre de " + name, 46 * preferences.TextScale);
            var previous = currentContent; currentContent = row;
            var label = Label(name + "  " + value, 16, Ivory, 42);
            label.transform.parent.GetComponent<LayoutElement>().flexibleWidth = 1;
            var minus = Button("−", () => ChangeComposition(slot, -1), unavailable: value == 0);
            minus.gameObject.name = "Retirer " + name;
            minus.GetComponent<LayoutElement>().preferredWidth = 48 * preferences.TextScale;
            var plus = Button("+", () => ChangeComposition(slot, 1),
                unavailable: value >= (slot >= 2 ? 1 : 12));
            plus.gameObject.name = "Ajouter " + name;
            plus.GetComponent<LayoutElement>().preferredWidth = 48 * preferences.TextScale;
            currentContent = previous;
        }
        Transform HorizontalRow(string name, float height)
        {
            var row = new GameObject(name, typeof(RectTransform), typeof(LayoutElement),
                typeof(HorizontalLayoutGroup));
            row.transform.SetParent(currentContent, false);
            row.GetComponent<LayoutElement>().preferredHeight = height;
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 8; layout.childControlWidth = true; layout.childControlHeight = true;
            layout.childForceExpandWidth = false; layout.childForceExpandHeight = true;
            return row.transform;
        }
        void ChangeComposition(int slot, int delta)
        {
            var c = Session.PublicSnapshot.Composition;
            var values = new[] { c.Villagers, c.Wolves, c.Seers, c.Witches, c.LittleGirls };
            values[slot] += delta;
            if (Session.TrySetComposition(new GameComposition(values[0], values[1], values[2],
                values[3], values[4], CompositionMode.Custom)))
            { fieldError = ""; Refresh(); }
        }
        void BuildCard()
        {
            var game = Session?.LocalGameView;
            if (game == null) { Label("Carte en attente…", 16, Muted, 50); return; }
            Label("Votre rôle · " + RoleName(game.Role), 20, Ivory, 56, true, Slate);
            Label("Votre camp : " + (game.Camp == GameCamp.Wolves ? "Loups-Garous" : "Village"), 16, Ivory, 55);
            if (game.Role == GameRole.Wolf)
                Label("Autres loups : " + string.Join(", ", game.WolfPartners.Select(p => p.Name)), 16, Ivory, 65);
            if (game.Role == GameRole.Seer)
                Label("Chaque nuit, découvrez le rôle d’un autre joueur vivant. Un seul choix par nuit.",
                    16, Ivory, 60);
            if (game.Role == GameRole.Witch)
                Label("Vous avez une potion de vie et une potion de mort pour la partie. Utilisez au plus une potion par nuit, ou passez.",
                    16, Ivory, 96);
            if (game.Role == GameRole.LittleGirl)
                Label("Pendant le tour des loups, vous pouvez lire leurs murmures sans répondre ni voir qui parle.",
                    16, Ivory, 96);
            Label("Votre place : " + (game.Seats.First(p => p.PlayerId == game.SelfId).SeatIndex + 1), 16, Muted, 44);
            if (game.SeerLastResult != null)
                Button("Voir le résultat", () => { seerResultOpen = true; Show(Screen.Partie); });
            Button("Fermer la carte", () => Show(Screen.Vue), true);
        }
        void BuildGameMenu()
        {
            var game = Session?.LocalGameView;
            if (game == null) return;
            Label((Session.PublicSnapshot?.SilenceVoiceAtNight == true ?
                "Vocal de nuit : coupé pour les vivants" : "Vocal de nuit : ouvert") +
                " · Réglage figé pour cette partie", 14, Muted, 36);
            if (game.Phase == GamePhase.Result) { BuildResult(game); return; }
            if (seerResultOpen && game.SeerLastResult != null)
            {
                var result = game.SeerLastResult;
                var target = game.Seats.FirstOrDefault(s => s.PlayerId == result.TargetId);
                Label("Dernière consultation — Nuit " + result.NightNumber, 20, Ivory, 54, true, Slate);
                Label(redacted ? "Rôle de [cible] : [masqué]" :
                    "Rôle de " + (target?.Name ?? "ce joueur") + " : " + RoleName(result.Role),
                    20, Ivory, 60);
                Button("Fermer le résultat", () => { seerResultOpen = false; Refresh(); }, true);
                return;
            }
            if (game.SeerLastResult != null)
                Button("Voir le résultat", () => { seerResultOpen = true; Refresh(); });
            if (game.Role == GameRole.Witch &&
                (game.Phase == GamePhase.Witch || !string.IsNullOrEmpty(witchFeedback)))
            {
                BuildWitchMenu(game);
                return;
            }
            if (game.CanConsult)
                Label("Visez un autre joueur vivant et cliquez pour consulter son rôle", 16, Ivory, 60);
            else if (game.Role == GameRole.Seer && game.Phase == GamePhase.Seer &&
                game.SeerLastResult == null)
                Label("Vous n’avez consulté personne cette nuit.", 16, Muted, 44);
            Label(game.CanSeeGaze ? "Éveillé" : "Endormi · le tour continue", 16, Muted, 32);
            if (game.CaptainId.HasValue && game.Seats.Any(s => s.PlayerId == game.CaptainId.Value))
            {
                var counts = game.Seats.GroupBy(s => s.Name).ToDictionary(g => g.Key, g => g.Count());
                Label("Capitaine : " + DisplayName(game.Seats.First(s => s.PlayerId == game.CaptainId.Value), counts),
                    16, Ivory, 32);
            }
            if (game.Phase == GamePhase.CaptainSuccession && game.ScenePeriod == ScenePeriod.Night)
            {
                if (game.CanVote)
                {
                    Label("Choisissez un successeur vivant", 20, Ivory, 50, true);
                    if (!string.IsNullOrEmpty(voteFeedback)) Label(voteFeedback, 16, Muted, 44);
                    var duplicateNames = game.Seats.GroupBy(s => s.Name).ToDictionary(g => g.Key, g => g.Count());
                    foreach (var target in game.EligibleTargets)
                    {
                        var seat = game.Seats.First(s => s.PlayerId == target);
                        var id = target;
                        Button("Choisir " + DisplayName(seat, duplicateNames), () => ChooseVote(id),
                            unavailable: pendingVoteCommand != Guid.Empty);
                    }
                }
                else Label("Le Capitaine choisit son successeur. Vous attendez la décision.", 16, Muted, 54);
            }
            else if (game.Phase == GamePhase.CaptainSuccession)
            {
                Label(game.CanVote ? "Visez un personnage vivant pour choisir le successeur." :
                    "Le Capitaine choisit son successeur.", 16, Ivory, 54);
            }
            else if (game.CanObserveVote)
            {
                var publicVote = game.Phase == GamePhase.CaptainElection ||
                    game.Phase == GamePhase.VillageVote || game.Phase == GamePhase.CaptainTieBreak;
                if (!publicVote) Label("Vote des loups", 20, Ivory, 40, true);
                if (publicVote)
                {
                    Label(game.Ballots.Count + " choix reçus", 16, Muted, 32);
                }
                else Label("Choix reçus : " + game.Ballots.Count + " / " +
                    (game.WolfPartners.Count(p => p.Alive && p.Connected) + (game.CanVote ? 1 : 0)), 16, Muted, 42);
                if (game.CanVote)
                    Label("Visez un personnage et cliquez pour choisir ; cliquez encore pour annuler.",
                        16, Ivory, 58);
                else if (publicVote) Label("Vous observez ce vote", 16, Muted, 36);
                if (game.Ballots.Count > 0)
                {
                    Label(publicVote ? "Bulletins publics" : "Choix de la meute", 16, Ivory, 32, true);
                    var duplicateNames = game.Seats.GroupBy(s => s.Name).ToDictionary(g => g.Key, g => g.Count());
                    foreach (var ballot in game.Ballots)
                    {
                        var voter = game.Seats.First(s => s.PlayerId == ballot.VoterId);
                        var target = game.Seats.First(s => s.PlayerId == ballot.TargetId);
                        Label("• " + DisplayName(voter, duplicateNames) + " → " +
                            DisplayName(target, duplicateNames), 16, Ivory, 36);
                    }
                }
            }
            else if (game.IsAsleep) Label("Les décisions de nuit restent privées.", 16, Muted, 42);
            if (game.Role == GameRole.Wolf && game.Seats.First(s => s.PlayerId == game.SelfId).Alive &&
                (game.Phase == GamePhase.RoleTransition && game.UpcomingRole == GamePhase.Witch ||
                 game.Phase == GamePhase.Witch || game.Phase == GamePhase.NightEndTransition || game.Phase == GamePhase.PreDay ||
                    game.Phase == GamePhase.CaptainElection || game.Phase == GamePhase.VillageVote ||
                    game.Phase == GamePhase.CaptainTieBreak))
            {
                var resultName = game.WolfResult.HasValue ?
                    game.Seats.First(s => s.PlayerId == game.WolfResult.Value).Name : null;
                Label(resultName == null ? "Aucune cible retenue par la meute." :
                    "Cible retenue par la meute : " + resultName, 16, Ivory, 48);
            }
            Button("Discussion", OpenDiscussion);
            Button("Quitter la partie", LeaveLobby, false, true);
        }
        void BuildWitchMenu(GameView game)
        {
            var witch = game.Witch;
            if (witch == null) return;
            Label("Potion de vie : " + (witch.LifeAvailable ? "disponible" : "utilisée"), 16, Ivory, 42);
            Label("Potion de mort : " + (witch.DeathAvailable ? "disponible" : "utilisée"), 16, Ivory, 42);
            var victim = witch.WolfVictimId.HasValue ?
                game.Seats.FirstOrDefault(s => s.PlayerId == witch.WolfVictimId.Value) : null;
            var names = game.Seats.GroupBy(s => s.Name).ToDictionary(g => g.Key, g => g.Count());
            Label("Victime des loups : " + (redacted && victim != null ? "[victime masquée]" :
                victim != null ? DisplayName(victim, names) : "aucune"), 16, Ivory, 48);
            if (!string.IsNullOrEmpty(witchFeedback)) Label(witchFeedback, 16, Muted, 62);
            if (witch.CanAct)
            {
                Button("Potion de vie", () => ChoosePotion(GameCommandKind.HealWolfVictim),
                    primary: witch.LifeAvailable && witch.WolfVictimId.HasValue,
                    unavailable: !witch.LifeAvailable || !witch.WolfVictimId.HasValue ||
                        sceneVote?.HasPendingIntent == true);
                if (witch.LifeAvailable && !witch.WolfVictimId.HasValue)
                    Label("Aucune victime des loups à sauver cette nuit.", 14, Muted, 42);
                Button("Potion de mort", () => ChoosePotion(GameCommandKind.PoisonTarget),
                    primary: witch.DeathAvailable && (!witch.LifeAvailable || !witch.WolfVictimId.HasValue),
                    unavailable: !witch.DeathAvailable || sceneVote?.HasPendingIntent == true);
                Button("Passer ce tour", PassWitch,
                    unavailable: sceneVote?.HasPendingIntent == true);
            }
            else Label("Ce tour est terminé. Attendez la prochaine nuit.", 16, Muted, 48);
            Button("Fermer", () => Show(Screen.Vue));
        }
        void BuildResult(GameView game)
        {
            var outcome = game.Outcome == GameOutcome.Village ? "Victoire du Village" :
                game.Outcome == GameOutcome.Wolves ? "Victoire des Loups-Garous" :
                "Égalité : aucun camp ne survit";
            Label(outcome, 20, Ivory, 60, true, Slate);
            if (Session.State == LobbyState.Failed)
                Label("L’hôte s’est déconnecté. Le résultat reçu reste consultable hors ligne.",
                    16, Muted, 70);
            if (Session.HostInvitation != null)
                Button("Retourner au salon", () => Session.TryReturnToLobby(), true);
            else Button("Quitter la partie", LeaveLobby, true, true);
            var duplicates = game.Seats.GroupBy(s => s.Name).ToDictionary(g => g.Key, g => g.Count());
            Label("Gagnants", 20, Ivory, 42, true);
            if (game.WinnerIds.Count == 0) Label("Aucun", 16, Muted, 38);
            foreach (var id in game.WinnerIds)
            {
                var seat = game.Seats.First(s => s.PlayerId == id);
                Label(DisplayName(seat, duplicates) + " · " + RoleName(seat.RevealedRole) + " · " +
                    LifeName(seat), 16, Ivory, 42);
            }
            Label("Survivants", 20, Ivory, 42, true);
            if (game.SurvivorIds.Count == 0) Label("Aucun", 16, Muted, 38);
            foreach (var id in game.SurvivorIds)
            {
                var seat = game.Seats.First(s => s.PlayerId == id);
                Label(DisplayName(seat, duplicates) + " · " + RoleName(seat.RevealedRole) + " · " +
                    LifeName(seat), 16, Ivory, 42);
            }
            Label("Tous les joueurs", 20, Ivory, 42, true);
            foreach (var seat in game.Seats)
                Label(DisplayName(seat, duplicates) + " · " + RoleName(seat.RevealedRole) + " · " +
                    LifeName(seat), 16, Muted, 40);
            Button("Discussion", OpenDiscussion);
        }
        static string RoleName(GameRole? role) => role == GameRole.Wolf ? "Loup-Garou" :
            role == GameRole.Villager ? "Villageois" : role == GameRole.Seer ? "Voyante" :
            role == GameRole.Witch ? "Sorcière" : role == GameRole.LittleGirl ? "Petite Fille" :
            "Rôle inconnu";
        static string LifeName(GameSeat seat) => !seat.Connected ? "Déconnecté" : seat.Alive ? "Vivant" : "Éliminé";
        static string DisplayName(GameSeat seat, Dictionary<string, int> duplicateCounts)
            => duplicateCounts[seat.Name] > 1 ? seat.Name + " · " + seat.PlayerId.ToString("N").Substring(0, 4) : seat.Name;
        static string PhaseTitle(GamePhase phase, GamePhase? upcoming = null)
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
                case GamePhase.Day: return "Jour";
                case GamePhase.CaptainElection: return "Élection du Capitaine";
                case GamePhase.VillageVote: return "Vote du village";
                case GamePhase.CaptainTieBreak: return "Départage du Capitaine";
                case GamePhase.CaptainSuccession: return "Succession du Capitaine";
                default: return "Résultat";
            }
        }
        public static string InvitationPreview(string code)
        { return string.IsNullOrEmpty(code) ? "" : "Code prêt à copier (" + code.Length + " caractères)"; }
        void BuildAccessibility()
        {
            Button("Mouvement réduit : " + (preferences.ReduceMotion ? "Oui" : "Non"),
                () => preferences.SetReduceMotion(!preferences.ReduceMotion), true);
            Button("Contraste renforcé : " + (preferences.HighContrast ? "Oui" : "Non"),
                () => preferences.SetHighContrast(!preferences.HighContrast));
            Label("Taille du texte", 20, Ivory, 42, true);
            var previous = currentContent;
            currentContent = HorizontalRow("Tailles de texte", 52 * preferences.TextScale);
            foreach (var size in new[] { 1f, 1.25f, 1.5f })
            {
                var choice = size;
                Button((int)(size * 100) + "%" + (preferences.TextScale == size ? " ✓" : ""),
                    () => preferences.SetTextScale(choice), preferences.TextScale == size)
                    .GetComponent<LayoutElement>().flexibleWidth = 1;
            }
            currentContent = previous;
            BuildAudioSettings();
            Button("Retour", ReturnFromAccessibility);
        }
        void SetAudioVolume(int value)
        {
            changingAudioVolume = true;
            try { preferences.SetListeningVolume(Mathf.Clamp(value, 0, 100)); }
            finally { changingAudioVolume = false; }
            bootstrap?.VoicePlayback?.SetVolume(preferences.ListeningVolume / 100f);
            if (listeningVolumeLabel != null)
                listeningVolumeLabel.text = "Volume d’écoute : " + preferences.ListeningVolume + " %";
            if (listeningVolumeSlider != null)
                listeningVolumeSlider.SetValueWithoutNotify(preferences.ListeningVolume);
        }
        void BuildAudioSettings()
        {
            Label("Réglages audio", 20, Ivory, 42, true);
            Label("Choisir un microphone", 16, Ivory, 34, true);
            var devices = Voice?.AvailableDevices ?? Array.Empty<string>();
            if (devices.Length == 0)
                Label("Aucun microphone détecté. Branchez-en un, puis actualisez. Vous pouvez continuer à écouter.",
                    14, Muted, 70);
            else
            {
                if (!string.IsNullOrEmpty(preferences.InputDeviceId) &&
                    Array.IndexOf(devices, preferences.InputDeviceId) < 0)
                    Label("Ce microphone n’est plus disponible. Choisissez un autre périphérique.",
                        14, ErrorColor, 58);
                foreach (var choice in devices)
                {
                    var selected = choice;
                    Button(choice + (preferences.InputDeviceId == choice ? " ✓" : ""), () =>
                    {
                        potionGestureBlocked = true; menuGestureBlocked = true;
                        Voice?.SelectDevice(selected);
                        if (Voice == null) preferences.SetInputDevice(selected);
                    }).gameObject.name = "Microphone : " + choice;
                }
            }
            Button("Actualiser les microphones", () => { potionGestureBlocked = true; Refresh(); });
            if (Voice?.NeedsActivationRetry == true)
                Button("Réessayer l’activation", () =>
                { potionGestureBlocked = true; menuGestureBlocked = true;
                  Voice.SetMicrophoneEnabled(true); UpdateVoicePresentation(); });
            if (Voice?.LocalMicrophoneEnabled == true)
                Button("Couper le micro", () =>
                { potionGestureBlocked = true; Voice.SetMicrophoneEnabled(false); UpdateVoicePresentation(); });
            listeningVolumeLabel = Label("Volume d’écoute : " + preferences.ListeningVolume + " %",
                16, Ivory, 38, true);
            var previous = currentContent;
            currentContent = HorizontalRow("Réglage du volume", 48 * preferences.TextScale);
            Button("−", () => SetAudioVolume(preferences.ListeningVolume - 5))
                .GetComponent<LayoutElement>().preferredWidth = 48 * preferences.TextScale;
            var sliderObject = new GameObject("Volume d’écoute", typeof(RectTransform), typeof(Image),
                typeof(Slider), typeof(LayoutElement));
            sliderObject.transform.SetParent(currentContent, false);
            sliderObject.GetComponent<LayoutElement>().flexibleWidth = 1;
            sliderObject.GetComponent<LayoutElement>().preferredHeight = 48 * preferences.TextScale;
            UiStyle.Surface(sliderObject.GetComponent<Image>(), Slate);
            var handle = new GameObject("Poignée du volume", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(sliderObject.transform, false);
            var handleRect = handle.GetComponent<RectTransform>();
            handleRect.anchorMin = new Vector2(0, 0); handleRect.anchorMax = new Vector2(0, 1);
            handleRect.sizeDelta = new Vector2(24 * preferences.TextScale, 0);
            handle.GetComponent<Image>().color = Amber;
            var slider = sliderObject.GetComponent<Slider>();
            listeningVolumeSlider = slider;
            slider.minValue = 0; slider.maxValue = 100; slider.wholeNumbers = true;
            slider.handleRect = handleRect;
            slider.SetValueWithoutNotify(preferences.ListeningVolume);
            slider.onValueChanged.AddListener(value => SetAudioVolume(Mathf.RoundToInt(value)));
            sliderObject.AddComponent<FocusOutline>();
            focusOrder.Add(slider);
            Button("+", () => SetAudioVolume(preferences.ListeningVolume + 5))
                .GetComponent<LayoutElement>().preferredWidth = 48 * preferences.TextScale;
            currentContent = previous;
            Label("Un casque réduit les risques d’écho.", 14, Muted, 40);
            Label("Musique : " + preferences.MusicVolume + " %", 16, Ivory, 40);
            var musicRow = currentContent;
            currentContent = HorizontalRow("Volume musique", 48 * preferences.TextScale);
            AudioVolumeButton("−", () => preferences.SetMusicVolume(preferences.MusicVolume - 5));
            AudioVolumeButton(preferences.MusicVolume == 0 ? "Activer" : "Couper", () => preferences.SetMusicVolume(preferences.MusicVolume == 0 ? 45 : 0));
            AudioVolumeButton("+", () => preferences.SetMusicVolume(preferences.MusicVolume + 5));
            currentContent = musicRow;
            Label("Effets : " + preferences.EffectsVolume + " %", 16, Ivory, 40);
            currentContent = HorizontalRow("Volume effets", 48 * preferences.TextScale);
            AudioVolumeButton("−", () => preferences.SetEffectsVolume(preferences.EffectsVolume - 5));
            AudioVolumeButton(preferences.EffectsVolume == 0 ? "Activer" : "Couper", () => preferences.SetEffectsVolume(preferences.EffectsVolume == 0 ? 65 : 0));
            AudioVolumeButton("+", () => preferences.SetEffectsVolume(preferences.EffectsVolume + 5));
            currentContent = musicRow;
            Label("Ambiance : " + preferences.AmbienceVolume + " %", 16, Ivory, 40);
            currentContent = HorizontalRow("Volume ambiance", 48 * preferences.TextScale);
            AudioVolumeButton("−", () => preferences.SetAmbienceVolume(preferences.AmbienceVolume - 5));
            AudioVolumeButton(preferences.AmbienceVolume == 0 ? "Activer" : "Couper", () => preferences.SetAmbienceVolume(preferences.AmbienceVolume == 0 ? 65 : 0));
            AudioVolumeButton("+", () => preferences.SetAmbienceVolume(preferences.AmbienceVolume + 5));
            currentContent = musicRow;
            Button("Notifications sonores : " + (preferences.NotificationSounds ? "Oui" : "Non"),
                () => preferences.SetNotificationSounds(!preferences.NotificationSounds));
        }
        Button AudioVolumeButton(string caption, Action action)
        {
            var button = Button(caption, action);
            var width = (caption == "−" || caption == "+" ? 48 : 120) * preferences.TextScale;
            var layout = button.GetComponent<LayoutElement>();
            layout.minWidth = width; layout.preferredWidth = width;
            button.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleCenter;
            return button;
        }
        string lastSoundError;
        void ErrorLabel()
        {
            if (!string.IsNullOrEmpty(fieldError))
            {
                if (fieldError != lastSoundError)
                    bootstrap?.GetComponent<Werewolf.Audio.VillageSoundscape>()?.PlayInterfaceCue("error");
                errorLabel = Label(fieldError, 14, ErrorColor, 85);
            }
            lastSoundError = fieldError;
        }
        Text Label(string value, int size, Color color, float height, bool bold = false, Color? background = null)
        {
            var item = new GameObject("Texte", typeof(RectTransform), typeof(LayoutElement));
            item.transform.SetParent(currentContent, false);
            if (background.HasValue)
            { var image = item.AddComponent<Image>(); UiStyle.Surface(image, background.Value); }
            var child = new GameObject("Libellé", typeof(RectTransform), typeof(Text));
            child.transform.SetParent(item.transform, false);
            var rect = child.GetComponent<RectTransform>(); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(background.HasValue ? 12 : 0, 0);
            rect.offsetMax = new Vector2(background.HasValue ? -12 : 0, 0);
            var text = child.GetComponent<Text>(); text.text = value;
            UiStyle.Text(text, Mathf.RoundToInt(size * preferences.TextScale), bold,
                TextAnchor.MiddleLeft, preferences.HighContrast && color == Muted ? Ivory : color,
                size >= 26 ? UiTextRole.Title : size >= 18 ? UiTextRole.Section :
                    size <= 14 ? UiTextRole.Caption : UiTextRole.Body);
            text.verticalOverflow = VerticalWrapMode.Overflow;
            var available = Mathf.Max(120, panelRect.rect.width - 64 - (currentContent != contentObject.transform ? 32 : 0));
            var settings = text.GetGenerationSettings(new Vector2(available, 0));
            var needed = text.cachedTextGeneratorForLayout.GetPreferredHeight(value, settings) / text.pixelsPerUnit;
            var padding = background.HasValue ? 20f : 10f;
            item.GetComponent<LayoutElement>().preferredHeight = Mathf.Max(
                size * preferences.TextScale + padding, needed + padding);
            return text;
        }
        Button Button(string caption, Action action, bool primary = false, bool destructive = false,
            bool unavailable = false)
        {
            var item = new GameObject(caption, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            item.transform.SetParent(currentContent, false);
            item.GetComponent<LayoutElement>().preferredHeight = (primary ? 48 : 44) * preferences.TextScale;
            var image = item.GetComponent<Image>();
            UiStyle.Surface(image, primary ? Amber : Slate);
            var button = item.GetComponent<Button>(); button.onClick.AddListener(() =>
            {
                bootstrap?.GetComponent<Werewolf.Audio.VillageSoundscape>()?.PlayInterfaceCue(
                    caption.StartsWith("Retour", StringComparison.Ordinal) || caption == "Fermer" ? "back" : "click");
                action();
            });
            button.interactable = !unavailable;
            var colors = button.colors; colors.normalColor = Color.white;
            colors.highlightedColor = new Color(.94f, .94f, .94f);
            colors.pressedColor = new Color(.78f, .78f, .78f);
            colors.selectedColor = new Color(1, .91f, .72f);
            colors.disabledColor = Color.white; button.colors = colors;
            var outline = item.AddComponent<Outline>(); outline.effectColor = Amber;
            outline.effectDistance = preferences.HighContrast ? new Vector2(2, -2) : new Vector2(1, -1);
            outline.effectColor = primary ? Ivory : Amber;
            outline.enabled = false; item.AddComponent<FocusOutline>();
            var captionText = new GameObject("Libellé", typeof(RectTransform), typeof(Text));
            captionText.transform.SetParent(item.transform, false);
            var rt = captionText.GetComponent<RectTransform>(); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(12, 0); rt.offsetMax = new Vector2(-12, 0);
            var label = captionText.GetComponent<Text>(); label.text = caption;
            UiStyle.Text(label, Mathf.RoundToInt(16 * preferences.TextScale), primary,
                TextAnchor.MiddleLeft, destructive ? ErrorColor : unavailable ? Muted :
                    primary ? Charcoal : Ivory);
            // Register locally enabled controls even while the parent menu is fading in
            // or consuming its opening gesture. MoveFocus checks the live group later.
            if (button.interactable)
            { focusOrder.Add(button); if (initialFocus == null) initialFocus = button; }
            return button;
        }
        InputField Input(string caption, string value, Action<string> changed, int limit,
            bool secret = false, bool showCaption = true)
        {
            if (showCaption) Label(caption, 14, Ivory, 30, true);
            var item = new GameObject(caption, typeof(RectTransform), typeof(Image), typeof(InputField), typeof(LayoutElement));
            item.transform.SetParent(currentContent, false);
            item.GetComponent<LayoutElement>().preferredHeight = 48 * preferences.TextScale;
            UiStyle.Surface(item.GetComponent<Image>(), Slate);
            var text = new GameObject("Valeur", typeof(RectTransform), typeof(Text));
            text.transform.SetParent(item.transform, false);
            var rt = text.GetComponent<RectTransform>(); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(12, 4); rt.offsetMax = new Vector2(-12, -4);
            var label = text.GetComponent<Text>();
            UiStyle.Text(label, Mathf.RoundToInt(16 * preferences.TextScale), false,
                TextAnchor.MiddleLeft, Ivory);
            var field = item.GetComponent<InputField>(); field.textComponent = label; field.characterLimit = limit;
            if (!showCaption)
            {
                var hint = new GameObject("Indication", typeof(RectTransform), typeof(Text));
                hint.transform.SetParent(item.transform, false);
                var hintRect = hint.GetComponent<RectTransform>();
                hintRect.anchorMin = Vector2.zero; hintRect.anchorMax = Vector2.one;
                hintRect.offsetMin = new Vector2(12, 4); hintRect.offsetMax = new Vector2(-12, -4);
                var hintText = hint.GetComponent<Text>(); hintText.text = caption;
                UiStyle.Text(hintText, Mathf.RoundToInt(16 * preferences.TextScale), false,
                    TextAnchor.MiddleLeft, Muted);
                field.placeholder = hintText;
            }
            field.lineType = InputField.LineType.SingleLine; field.text = value;
            field.onValueChanged.AddListener(v => changed(v));
            if (secret) field.onEndEdit.AddListener(_ =>
            { if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame) BeginJoin(); });
            var outline = item.AddComponent<Outline>(); outline.effectColor = Amber;
            outline.effectDistance = preferences.HighContrast ? new Vector2(2, -2) : new Vector2(1, -1);
            outline.enabled = false; item.AddComponent<FocusOutline>();
            focusOrder.Add(field); if (initialFocus == null) initialFocus = field;
            return field;
        }
        public void Stop()
        {
            if (Session != null) Session.GameViewChanged -= OnGameView;
            if (Session != null) Session.GameResultChanged -= OnGameResult;
            chatPanel?.Dispose(); chatPanel = null;
            if (preferences != null) preferences.Changed -= Refresh;
            operation++; operationToken?.Cancel();
            if (canvasObject != null) Destroy(canvasObject);
            if (voiceHudObject != null) Destroy(voiceHudObject);
            view?.SetMenuOpen(false);
        }
    }
}
