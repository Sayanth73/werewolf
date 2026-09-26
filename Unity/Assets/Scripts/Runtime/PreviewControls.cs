using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Werewolf.Phase01
{
    public sealed class PreviewControls : MonoBehaviour
    {
        [SerializeField] SeatRing ring;
        [SerializeField] SeatedView view;
        GameObject canvas, settings, pause;
        Button firstSettings, firstPause;
        Text countLabel;
        public SeatRing Ring => ring;
        public SeatedView View => view;
        public bool SettingsOpen => settings != null && settings.activeSelf;
        public bool PauseOpen => pause != null && pause.activeSelf;

        public void Configure(SeatRing seatRing, SeatedView seatedView) { ring = seatRing; view = seatedView; }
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
                if (buttons.Length > 0) EventSystem.current.SetSelectedGameObject(buttons[(index + 1) % buttons.Length].gameObject);
            }
        }

        public bool TrySetCount(int count)
        {
            if (ring == null || !ring.Configure(count)) return false;
            if (countLabel != null) countLabel.text = "Effectif : " + count;
            return true;
        }

        public void ShowSettings()
        {
            if (settings == null) BuildUi();
            if (countLabel != null && ring != null) countLabel.text = "Effectif : " + ring.Count;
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
            countLabel = Label(settings.transform, "Effectif : 6", 20, new Vector2(0, 90));
            for (var count = 6; count <= 12; count++)
            {
                var n = count;
                var button = MakeButton(settings.transform, count.ToString(), new Vector2((count - 9) * 70, 20), () => TrySetCount(n));
                if (firstSettings == null) firstSettings = button;
            }
            MakeButton(settings.transform, "Fermer", new Vector2(0, -75), Resume);
            pause = Panel("Pause");
            firstPause = MakeButton(pause.transform, "Reprendre", new Vector2(0, 20), Resume);
            MakeButton(pause.transform, "Quitter", new Vector2(0, -55), Application.Quit);
            settings.SetActive(false);
            pause.SetActive(false);
        }

        GameObject Panel(string title)
        {
            var panel = new GameObject(title, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvas.transform, false);
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(580, 300);
            panel.GetComponent<Image>().color = new Color(.055f, .065f, .075f, .95f);
            Label(panel.transform, title, 28, new Vector2(0, 125));
            return panel;
        }

        static Text Label(Transform parent, string value, int size, Vector2 position)
        {
            var go = new GameObject(value, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(520, 44);
            var text = go.GetComponent<Text>();
            text.text = value;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            return text;
        }

        static Button MakeButton(Transform parent, string label, Vector2 position, UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = label.Length > 2 ? new Vector2(210, 52) : new Vector2(60, 52);
            go.GetComponent<Image>().color = new Color(.16f, .22f, .25f, 1);
            var button = go.GetComponent<Button>();
            button.onClick.AddListener(action);
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(1f, .92f, .68f, 1f);
            outline.effectDistance = new Vector2(3, -3);
            outline.enabled = false;
            go.AddComponent<FocusOutline>();
            var colors = button.colors;
            colors.selectedColor = new Color(.96f, .69f, .28f);
            colors.highlightedColor = new Color(.75f, .56f, .25f);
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
