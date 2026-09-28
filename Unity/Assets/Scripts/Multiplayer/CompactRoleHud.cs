using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Werewolf.Game;

namespace Werewolf.Multiplayer
{
    // Personal information only. The server's recipient-specific GameView is the sole data source.
    // Reference: reference-plugin/04 §4 (private role), 02 §Sorcière (one potion per turn).
    public sealed class CompactRoleHud : MonoBehaviour
    {
        LobbySession session;
        LobbyUiPreferences preferences;
        LobbyMenu menu;
        GameView view;
        GameObject canvasObject, cardObject, revealObject, witchObject;
        RectTransform cardRect, revealRect, witchRect;
        Image cardSurface, revealSurface, witchSurface, roleIcon;
        Text roleName, campName, revealTitle, revealCamp, victimLabel, selectedLabel;
        Button lifeButton, deathButton, passButton;
        Text lifeText, deathText, passText;
        Guid revealedGame;
        double revealUntil;
        int lastWidth, lastHeight;
        float lastScale;
        bool pointerState;
        bool chooserWasVisible;

        public bool NeedsPointer => view?.Phase == GamePhase.Witch && view.Witch?.CanAct == true &&
            menu != null && menu.SelectedPotion == null && menu.ScreenName == "Vue";

        public void Initialize(LobbySession source, LobbyUiPreferences settings, LobbyMenu owner)
        {
            if (session != null) session.GameViewChanged -= OnView;
            if (preferences != null) preferences.Changed -= Restyle;
            session = source; preferences = settings; menu = owner;
            if (session != null) session.GameViewChanged += OnView;
            if (preferences != null) preferences.Changed += Restyle;
            if (canvasObject == null) Build();
            Restyle();
            OnView(session?.LocalGameView);
        }

        void Build()
        {
            canvasObject = new GameObject("HUD personnel", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 170;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;

            cardObject = Surface("Carte personnelle", canvasObject.transform, out cardRect, out cardSurface);
            roleIcon = new GameObject("Icône du rôle", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            roleIcon.transform.SetParent(cardRect, false); roleIcon.raycastTarget = false;
            roleName = Label("Rôle personnel", cardRect);
            campName = Label("Camp personnel", cardRect);

            revealObject = Surface("Annonce privée du rôle", canvasObject.transform,
                out revealRect, out revealSurface);
            revealTitle = Label("Annonce du rôle", revealRect);
            revealCamp = Label("Annonce du camp", revealRect);

            witchObject = Surface("Choix privé de la Sorcière", canvasObject.transform,
                out witchRect, out witchSurface);
            victimLabel = Label("Victime des loups", witchRect);
            lifeButton = Action("Potion de vie", witchRect, () => Choose(GameCommandKind.HealWolfVictim), out lifeText);
            deathButton = Action("Potion de mort", witchRect, () => Choose(GameCommandKind.PoisonTarget), out deathText);
            passButton = Action("Passer ce tour", witchRect, () => menu?.PassWitch(), out passText);
            selectedLabel = Label("Potion choisie", witchRect);
        }

        static GameObject Surface(string name, Transform parent, out RectTransform rect, out Image image)
        {
            var result = new GameObject(name, typeof(RectTransform), typeof(Image));
            result.transform.SetParent(parent, false);
            rect = result.GetComponent<RectTransform>(); image = result.GetComponent<Image>();
            image.raycastTarget = false;
            return result;
        }

        static Text Label(string name, Transform parent)
        {
            var result = new GameObject(name, typeof(RectTransform), typeof(Text));
            result.transform.SetParent(parent, false);
            return result.GetComponent<Text>();
        }

        static Button Action(string name, Transform parent, UnityEngine.Events.UnityAction action, out Text label)
        {
            var result = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            result.transform.SetParent(parent, false);
            var button = result.GetComponent<Button>();
            button.onClick.AddListener(action);
            label = Label("Texte " + name, result.transform);
            var rect = label.rectTransform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            return button;
        }

        void Choose(GameCommandKind kind)
        {
            if (view?.Witch?.CanAct != true) return;
            menu?.ChoosePotion(kind);
            Refresh();
        }

        static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor; rect.pivot = pivot;
            rect.anchoredPosition = position; rect.sizeDelta = size;
        }

        void Restyle()
        {
            if (cardRect == null) return;
            var scale = preferences?.TextScale ?? 1f;
            var contrast = preferences?.HighContrast ?? false;
            var surface = UiStyle.Panel(contrast);
            UiStyle.Surface(cardSurface, surface, true);
            revealSurface.color = Color.clear;
            UiStyle.Surface(witchSurface, surface, true);
            var cardWidth = 116 + 70 * (scale - 1);
            var cardHeight = 136 + 110 * (scale - 1);
            Place(cardRect, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -20),
                new Vector2(cardWidth, cardHeight));
            Place(roleIcon.rectTransform, new Vector2(.5f, 1), new Vector2(.5f, 1),
                new Vector2(0, -10), new Vector2(62 * scale, 62 * scale));
            Place(roleName.rectTransform, new Vector2(.5f, 1), new Vector2(.5f, 1),
                new Vector2(0, -72 * scale), new Vector2(cardWidth - 12, 29 * scale));
            Place(campName.rectTransform, new Vector2(.5f, 1), new Vector2(.5f, 1),
                new Vector2(0, -100 * scale), new Vector2(cardWidth - 12, 22 * scale));
            UiStyle.Text(roleName, Mathf.RoundToInt(15 * scale), true, TextAnchor.MiddleCenter,
                role: UiTextRole.Body);
            UiStyle.Text(campName, Mathf.RoundToInt(12 * scale), align: TextAnchor.MiddleCenter,
                color: contrast ? UiStyle.Ivory : UiStyle.Muted, role: UiTextRole.Caption);

            var revealWidth = 360 + 150 * (scale - 1);
            Place(revealRect, new Vector2(.5f, .6f), new Vector2(.5f, .5f), Vector2.zero,
                new Vector2(revealWidth, 88 + 35 * (scale - 1)));
            Place(revealTitle.rectTransform, new Vector2(.5f, 1), new Vector2(.5f, 1),
                new Vector2(0, -10), new Vector2(revealWidth - 20, 39 * scale));
            Place(revealCamp.rectTransform, new Vector2(.5f, 0), new Vector2(.5f, 0),
                new Vector2(0, 9), new Vector2(revealWidth - 20, 28 * scale));
            UiStyle.Text(revealTitle, Mathf.RoundToInt(25 * scale), true, TextAnchor.MiddleCenter,
                role: UiTextRole.Title);
            UiStyle.Text(revealCamp, Mathf.RoundToInt(16 * scale), align: TextAnchor.MiddleCenter,
                color: UiStyle.Amber, role: UiTextRole.Body);
            AddTextShadow(revealTitle);
            AddTextShadow(revealCamp);

            var width = Mathf.Min(480 + 240 * (scale - 1), 790);
            var height = 88 + 46 * (scale - 1);
            Place(witchRect, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 28),
                new Vector2(width, height));
            Place(victimLabel.rectTransform, new Vector2(.5f, 1), new Vector2(.5f, 1),
                new Vector2(0, -7), new Vector2(width - 24, 25 * scale));
            UiStyle.Text(victimLabel, Mathf.RoundToInt(14 * scale), true, TextAnchor.MiddleCenter,
                role: UiTextRole.Caption);
            var gap = 7f;
            var buttonWidth = (width - 32 - gap * 2) / 3;
            var buttons = new[] { lifeButton, deathButton, passButton };
            var labels = new[] { lifeText, deathText, passText };
            for (var i = 0; i < buttons.Length; i++)
            {
                var x = -width / 2 + 16 + i * (buttonWidth + gap);
                Place(buttons[i].GetComponent<RectTransform>(), new Vector2(.5f, 0),
                    new Vector2(0, 0), new Vector2(x, 10), new Vector2(buttonWidth, 38 * scale));
                UiStyle.Surface(buttons[i].GetComponent<Image>(),
                    i == 2 ? UiStyle.Slate : new Color(.24f, .31f, .32f, 1));
                UiStyle.Text(labels[i], Mathf.RoundToInt(14 * scale), true,
                    TextAnchor.MiddleCenter, role: UiTextRole.Body);
                buttons[i].targetGraphic = buttons[i].GetComponent<Image>();
                var colors = buttons[i].colors;
                colors.normalColor = Color.white; colors.highlightedColor = new Color(1f, .86f, .64f);
                colors.pressedColor = UiStyle.Amber; colors.disabledColor = new Color(.6f, .6f, .6f, .6f);
                buttons[i].colors = colors;
            }
            Place(selectedLabel.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                Vector2.zero, new Vector2(width - 20, 42 * scale));
            UiStyle.Text(selectedLabel, Mathf.RoundToInt(16 * scale), true, TextAnchor.MiddleCenter,
                color: UiStyle.Amber, role: UiTextRole.Body);
            lastWidth = Screen.width; lastHeight = Screen.height; lastScale = scale;
            Refresh();
        }

        void OnView(GameView next)
        {
            var newGame = next != null && next.GameId != revealedGame;
            view = next;
            if (newGame)
            {
                revealedGame = next.GameId;
                // A reconnect in a later phase should not replay the original assignment.
                revealUntil = next.Phase == GamePhase.FirstNight ?
                    Time.realtimeSinceStartupAsDouble + 4 : 0;
            }
            Refresh();
        }

        void Refresh()
        {
            if (cardObject == null) return;
            var visible = view != null && (menu == null || menu.ScreenName == "Vue");
            cardObject.SetActive(visible);
            revealObject.SetActive(visible && Time.realtimeSinceStartupAsDouble < revealUntil);
            var choosing = visible && view.Phase == GamePhase.Witch && view.Witch?.CanAct == true &&
                menu?.SelectedPotion == null;
            witchObject.SetActive(choosing);
            if (!visible) return;
            var name = RoleName(view.Role);
            var camp = view.Camp == GameCamp.Wolves ? "Loups" : "Village";
            roleName.text = name;
            campName.text = camp;
            roleIcon.sprite = Icon(view.Role);
            roleIcon.color = view.Role == GameRole.Wolf ? UiStyle.Error : UiStyle.Amber;
            revealTitle.text = "Vous êtes " + name;
            revealCamp.text = "Vous gagnez avec " + (view.Camp == GameCamp.Wolves ? "les Loups" : "le Village");
            if (!choosing) return;
            var witch = view.Witch;
            string victim = null;
            if (witch.WolfVictimId.HasValue && view.Seats != null)
                foreach (var seat in view.Seats)
                    if (seat.PlayerId == witch.WolfVictimId.Value) { victim = seat.Name; break; }
            victimLabel.text = victim != null ? "Victime des loups : " + victim :
                "Aucune victime des loups à sauver";
            lifeButton.gameObject.SetActive(true);
            deathButton.gameObject.SetActive(true);
            passButton.gameObject.SetActive(true);
            selectedLabel.gameObject.SetActive(false);
            lifeButton.interactable = witch.LifeAvailable && witch.WolfVictimId.HasValue;
            deathButton.interactable = witch.DeathAvailable;
            lifeText.text = witch.LifeAvailable ? "Vie" : "Vie épuisée";
            deathText.text = witch.DeathAvailable ? "Mort" : "Mort épuisée";
            passText.text = "Passer";
        }

        static void AddTextShadow(Text label)
        {
            var shadow = label.GetComponent<Shadow>();
            if (shadow == null) shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, .85f);
            shadow.effectDistance = new Vector2(1, -2);
        }

        static string RoleName(GameRole role)
        {
            switch (role)
            {
                case GameRole.Wolf: return "Loup-Garou";
                case GameRole.Seer: return "Voyante";
                case GameRole.Witch: return "Sorcière";
                case GameRole.LittleGirl: return "Petite Fille";
                default: return "Villageois";
            }
        }

        // Five tiny original silhouettes, built locally once. Text always names the role as well.
        static readonly Sprite[] icons = new Sprite[5];
        static Sprite Icon(GameRole role)
        {
            var index = Mathf.Clamp((int)role - 1, 0, 4);
            if (icons[index] != null) return icons[index];
            const int n = 64;
            var pixels = new Color32[n * n];
            void Dot(int x, int y, int r)
            {
                for (var a = -r; a <= r; a++) for (var b = -r; b <= r; b++)
                    if (a * a + b * b <= r * r && x + a >= 0 && x + a < n && y + b >= 0 && y + b < n)
                        pixels[(y + b) * n + x + a] = Color.white;
            }
            void Line(int x0, int y0, int x1, int y1, int r = 2)
            {
                var steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
                for (var i = 0; i <= steps; i++)
                    Dot(Mathf.RoundToInt(Mathf.Lerp(x0, x1, i / (float)Mathf.Max(1, steps))),
                        Mathf.RoundToInt(Mathf.Lerp(y0, y1, i / (float)Mathf.Max(1, steps))), r);
            }
            switch (role)
            {
                case GameRole.Wolf:
                    Line(10, 14, 17, 51); Line(17, 51, 28, 39); Line(28, 39, 36, 39);
                    Line(36, 39, 47, 51); Line(47, 51, 54, 14); Line(54, 14, 43, 8);
                    Line(43, 8, 21, 8); Line(21, 8, 10, 14); Dot(24, 26, 3); Dot(40, 26, 3);
                    break;
                case GameRole.Seer:
                    Line(6, 32, 19, 43); Line(19, 43, 32, 47); Line(32, 47, 45, 43);
                    Line(45, 43, 58, 32); Line(6, 32, 19, 21); Line(19, 21, 32, 17);
                    Line(32, 17, 45, 21); Line(45, 21, 58, 32); Dot(32, 32, 8);
                    break;
                case GameRole.Witch:
                    Line(5, 17, 59, 17, 3); Line(14, 20, 48, 20, 2);
                    Line(19, 21, 30, 50); Line(30, 50, 38, 55);
                    Line(38, 55, 40, 48); Line(40, 48, 45, 21);
                    Line(23, 29, 43, 29, 2); Dot(32, 29, 3); break;
                case GameRole.LittleGirl:
                    Line(20, 13, 44, 13); Line(20, 13, 23, 40); Line(44, 13, 41, 40);
                    Line(23, 40, 41, 40); Line(32, 40, 32, 48); Dot(32, 51, 4); break;
                default:
                    Line(10, 29, 32, 48); Line(32, 48, 54, 29); Line(17, 32, 17, 12);
                    Line(47, 32, 47, 12); Line(17, 12, 47, 12); Line(28, 12, 28, 28);
                    Line(36, 12, 36, 28); break;
            }
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false)
            { name = "Icône rôle " + role, filterMode = FilterMode.Bilinear,
              hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixels32(pixels); texture.Apply(false, true);
            icons[index] = Sprite.Create(texture, new Rect(0, 0, n, n),
                new Vector2(.5f, .5f), 100);
            icons[index].hideFlags = HideFlags.HideAndDontSave;
            return icons[index];
        }

        void Update()
        {
            if (view == null)
            {
                if (pointerState) { pointerState = false; menu?.SetHudPointer(false); }
                chooserWasVisible = false;
                return;
            }
            if (lastWidth != Screen.width || lastHeight != Screen.height ||
                !Mathf.Approximately(lastScale, preferences?.TextScale ?? 1)) Restyle();
            Refresh();
            var nextPointer = NeedsPointer;
            if (pointerState != nextPointer)
            { pointerState = nextPointer; menu?.SetHudPointer(nextPointer); }
            if (nextPointer && menu?.ChatEditing != true && EventSystem.current != null &&
                (!chooserWasVisible || EventSystem.current.currentSelectedGameObject == null) &&
                !(EventSystem.current.currentSelectedGameObject?.GetComponent<InputField>() is InputField))
                EventSystem.current.SetSelectedGameObject(
                    lifeButton.interactable ? lifeButton.gameObject :
                    deathButton.interactable ? deathButton.gameObject : passButton.gameObject);
            chooserWasVisible = nextPointer;
        }

        void OnDestroy()
        {
            if (session != null) session.GameViewChanged -= OnView;
            if (preferences != null) preferences.Changed -= Restyle;
            if (pointerState) menu?.SetHudPointer(false);
        }
    }
}
