using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Werewolf.Multiplayer;

namespace Werewolf.Phase01
{
    public sealed class PreviewControls : MonoBehaviour
    {
        [SerializeField] SeatRing ring;
        [SerializeField] SeatedView view;
        [SerializeField] LightingPreview lighting;
        GameObject canvas, settings, pause;
        Button firstSettings, firstPause;
        Text countLabel, momentLabel, durationLabel;
        float textScale = 1f;
        float transitionDurationSeconds = 5f;
        public SeatRing Ring => ring;
        public SeatedView View => view;
        public bool SettingsOpen => settings != null && settings.activeSelf;
        public bool PauseOpen => pause != null && pause.activeSelf;
        public float TextScale => textScale;
        public float TransitionDurationSeconds => transitionDurationSeconds;
        public LightMoment SelectedMoment => lighting != null ? lighting.TargetMoment : LightMoment.Day;

        public void Configure(SeatRing seatRing, SeatedView seatedView) { ring = seatRing; view = seatedView; }
        public void Configure(SeatRing seatRing, SeatedView seatedView, LightingPreview lightingPreview)
        { ring = seatRing; view = seatedView; lighting = lightingPreview; }
        public void SetTextScale(float scale)
        {
            if (float.IsNaN(scale) || float.IsInfinity(scale)) return;
            var next = Mathf.Clamp(scale, 1f, 1.5f);
            if (Mathf.Approximately(next, textScale)) return;
            var wasSettingsOpen = SettingsOpen;
            var wasPauseOpen = PauseOpen;
            textScale = next;
            if (canvas == null) return;
            canvas.SetActive(false);
            Destroy(canvas);
            canvas = null; settings = null; pause = null;
            firstSettings = null; firstPause = null;
            BuildUi();
            if (wasSettingsOpen) ShowSettings();
            else if (wasPauseOpen) ShowPause();
        }
        public void ShutdownUi()
        {
            if (canvas != null) Destroy(canvas);
            canvas = null; settings = null; pause = null;
            // The multiplayer UI reuses this EventSystem when switching during Editor PlayMode.
        }

        void Start()
        {
            if (ring == null) ring = FindFirstObjectByType<SeatRing>();
            if (view == null) view = FindFirstObjectByType<SeatedView>();
            if (lighting == null) lighting = FindFirstObjectByType<LightingPreview>();
            BuildUi();
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.f1Key.wasPressedThisFrame)
            {
                if (SettingsOpen) Resume(); else ShowSettings();
            }
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (SettingsOpen || PauseOpen) Resume(); else ShowPause();
            }
            if ((SettingsOpen || PauseOpen) && keyboard.tabKey.wasPressedThisFrame)
            {
                var selected = EventSystem.current?.currentSelectedGameObject;
                var buttons = (SettingsOpen ? settings : pause).GetComponentsInChildren<Button>();
                var index = System.Array.FindIndex(buttons, b => b.gameObject == selected);
                var direction = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed ? -1 : 1;
                if (buttons.Length > 0) EventSystem.current.SetSelectedGameObject(
                    buttons[(index + direction + buttons.Length) % buttons.Length].gameObject);
            }
        }

        public bool TrySetCount(int count)
        {
            if (ring == null || !ring.Configure(count)) return false;
            if (countLabel != null) countLabel.text = "Effectif : " + count;
            return true;
        }
        public bool TrySetDuration(float seconds)
        {
            if (seconds != 2f && seconds != 5f && seconds != 10f) return false;
            transitionDurationSeconds = seconds;
            RefreshLightingLabels();
            return true;
        }
        public bool TrySetMoment(LightMoment moment)
        {
            if (moment != LightMoment.Day && moment != LightMoment.Night) return false;
            if (lighting == null) lighting = FindFirstObjectByType<LightingPreview>();
            if (lighting == null) return false;
            lighting.TransitionTo(moment, transitionDurationSeconds);
            RefreshLightingLabels();
            return true;
        }
        void RefreshLightingLabels()
        {
            if (momentLabel != null)
                momentLabel.text = "Lumière : " + (SelectedMoment == LightMoment.Day ? "Jour" : "Nuit");
            if (durationLabel != null)
                durationLabel.text = "Durée de transition : " + transitionDurationSeconds.ToString("0") + " s";
        }

        public void ShowSettings()
        {
            if (settings == null) BuildUi();
            if (countLabel != null && ring != null) countLabel.text = "Effectif : " + ring.Count;
            RefreshLightingLabels();
            settings.SetActive(true); pause.SetActive(false);
            view?.SetMenuOpen(true);
            EventSystem.current?.SetSelectedGameObject(firstSettings.gameObject);
        }

        public void ShowPause()
        {
            if (pause == null) BuildUi();
            pause.SetActive(true); settings.SetActive(false);
            view?.SetMenuOpen(true);
            EventSystem.current?.SetSelectedGameObject(firstPause.gameObject);
        }

        public void Resume()
        {
            if (settings != null) settings.SetActive(false);
            if (pause != null) pause.SetActive(false);
            EventSystem.current?.SetSelectedGameObject(null);
            view?.SetMenuOpen(false);
            view?.TryRecapturePointer();
        }

        void BuildUi()
        {
            if (canvas != null) return;
            if (EventSystem.current == null)
            {
                var events = new GameObject("MenuEventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(transform, false);
            }
            canvas = new GameObject("PreviewCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform, false);
            var cv = canvas.GetComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceOverlay;
            cv.sortingOrder = 100;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            settings = Panel("Réglages de test");
            var s = textScale;
            countLabel = Label(settings.transform, "Effectif : 6", 20, new Vector2(0, 138 + 120 * (s - 1)));
            for (var count = 6; count <= 12; count++)
            {
                var n = count;
                var button = MakeButton(settings.transform, count.ToString(),
                    new Vector2((count - 9) * 82, 78 + 74 * (s - 1)), () => TrySetCount(n), 70);
                if (firstSettings == null) firstSettings = button;
            }
            momentLabel = Label(settings.transform, "Lumière : Jour", 20,
                new Vector2(0, 6 + 54 * (s - 1)));
            MakeButton(settings.transform, "Jour", new Vector2(-116, -50 + 34 * (s - 1)),
                () => TrySetMoment(LightMoment.Day), 204);
            MakeButton(settings.transform, "Nuit", new Vector2(116, -50 + 34 * (s - 1)),
                () => TrySetMoment(LightMoment.Night), 204);
            durationLabel = Label(settings.transform, "Durée de transition : 5 s", 20,
                new Vector2(0, -117 - 4 * (s - 1)));
            MakeButton(settings.transform, "2 s", new Vector2(-152, -173 - 32 * (s - 1)),
                () => TrySetDuration(2), 122);
            MakeButton(settings.transform, "5 s", new Vector2(0, -173 - 32 * (s - 1)),
                () => TrySetDuration(5), 122);
            MakeButton(settings.transform, "10 s", new Vector2(152, -173 - 32 * (s - 1)),
                () => TrySetDuration(10), 122);
            MakeButton(settings.transform, "Fermer", new Vector2(0, -234 - 92 * (s - 1)), Resume, 204);
            pause = Panel("Pause");
            firstPause = MakeButton(pause.transform, "Reprendre", new Vector2(0, 20), Resume);
            MakeButton(pause.transform, "Quitter", new Vector2(0, -55 - 50 * (s - 1)), Application.Quit);
            settings.SetActive(false);
            pause.SetActive(false);
            RefreshLightingLabels();
        }

        GameObject Panel(string title)
        {
            var panel = new GameObject(title, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvas.transform, false);
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            var testSettings = title == "Réglages de test";
            rect.sizeDelta = testSettings ? new Vector2(680, 540 + 280 * (textScale - 1)) :
                new Vector2(580, 300 + 120 * (textScale - 1));
            UiStyle.Surface(panel.GetComponent<Image>(), UiStyle.Panel(false), true);
            Label(panel.transform, title, 28, new Vector2(0,
                testSettings ? 210 + 100 * (textScale - 1) : 125));
            return panel;
        }

        static Text Label(Transform parent, string value, int size, Vector2 position)
        {
            var go = new GameObject(value, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = position;
            var scale = parent.GetComponentInParent<PreviewControls>()?.TextScale ?? 1f;
            rect.sizeDelta = new Vector2(520, 44 * scale);
            var text = go.GetComponent<Text>();
            text.text = value;
            UiStyle.Text(text, Mathf.RoundToInt(size * scale), true, TextAnchor.MiddleCenter, UiStyle.Ivory,
                size >= 28 ? UiTextRole.Title : UiTextRole.Section);
            return text;
        }

        static Button MakeButton(Transform parent, string label, Vector2 position,
            UnityEngine.Events.UnityAction action, float width = 210)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = position;
            var scale = parent.GetComponentInParent<PreviewControls>()?.TextScale ?? 1f;
            rect.sizeDelta = new Vector2(width, 52 * scale);
            UiStyle.Surface(go.GetComponent<Image>(), UiStyle.Slate);
            var button = go.GetComponent<Button>();
            button.onClick.AddListener(action);
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(1f, .92f, .68f, 1f);
            outline.effectDistance = new Vector2(3, -3);
            outline.enabled = false;
            go.AddComponent<FocusOutline>();
            var colors = button.colors;
            colors.selectedColor = UiStyle.Amber;
            colors.highlightedColor = new Color(.85f, .66f, .37f);
            button.colors = colors;
            Label(go.transform, label, 20, Vector2.zero).rectTransform.sizeDelta = rect.sizeDelta;
            return button;
        }
    }

    public sealed class FocusOutline : MonoBehaviour, ISelectHandler, IDeselectHandler
    {
        Outline outline;
        void Awake() { outline = GetComponent<Outline>(); }
        public void OnSelect(BaseEventData data) { if (outline != null) outline.enabled = true; }
        public void OnDeselect(BaseEventData data) { if (outline != null) outline.enabled = false; }
    }
}
