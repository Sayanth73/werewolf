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
        Image lifeIcon, deathIcon;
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
            lifeIcon = Illustration("Illustration vie", lifeButton.transform, "life");
            deathIcon = Illustration("Illustration mort", deathButton.transform, "death");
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

        static Image Illustration(string name, Transform parent, string key)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);
            var image=go.GetComponent<Image>();image.raycastTarget=false;image.preserveAspect=true;image.sprite=HudVisual.Icon(key);return image;
        }
        void Restyle()
        {
            if(cardRect==null)return;
            var scale=preferences?.TextScale??1f;
            var contrast=preferences?.HighContrast??false;
            HudVisual.Frame(cardSurface,contrast);
            revealSurface.color=Color.clear;witchSurface.color=Color.clear;
            var cardWidth=104*scale;var cardHeight=124*scale;
            Place(cardRect,new Vector2(1,1),new Vector2(1,1),new Vector2(-22,-16),new Vector2(cardWidth,cardHeight));
            Place(roleIcon.rectTransform,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-8),new Vector2(84*scale,84*scale));
            roleIcon.preserveAspect=true;
            Place(roleName.rectTransform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,8),new Vector2(cardWidth-8,24*scale));
            HudVisual.Text(roleName,Mathf.RoundToInt(16*scale),false,TextAnchor.MiddleCenter);
            campName.gameObject.SetActive(false);
            var revealWidth=440+160*(scale-1);
            Place(revealRect,new Vector2(.5f,.6f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(revealWidth,100*scale));
            Place(revealTitle.rectTransform,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-8),new Vector2(revealWidth,44*scale));
            Place(revealCamp.rectTransform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,10),new Vector2(revealWidth,28*scale));
            HudVisual.Text(revealTitle,Mathf.RoundToInt(30*scale),false,TextAnchor.MiddleCenter);
            HudVisual.Text(revealCamp,Mathf.RoundToInt(16*scale),false,TextAnchor.MiddleCenter,HudVisual.Gold);
            var width=300+228*(scale-1);var h=60*scale;var buttonWidth=(width-10)/2;
            Place(witchRect,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,46),new Vector2(width,h));
            Place(victimLabel.rectTransform,new Vector2(.5f,1),new Vector2(.5f,0),new Vector2(0,5),new Vector2(width+40,26*scale));
            HudVisual.Text(victimLabel,Mathf.RoundToInt(14*scale),false,TextAnchor.MiddleCenter,HudVisual.Gold);
            for(var i=0;i<2;i++)
            {
                var button=i==0?lifeButton:deathButton;var label=i==0?lifeText:deathText;var icon=i==0?lifeIcon:deathIcon;
                Place(button.GetComponent<RectTransform>(),Vector2.zero,Vector2.zero,new Vector2(i*(buttonWidth+10),0),new Vector2(buttonWidth,h));
                HudVisual.Frame(button.GetComponent<Image>(),contrast);
                Place(icon.rectTransform,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(5,0),new Vector2(53*scale,53*scale));
                label.rectTransform.anchorMin=Vector2.zero;label.rectTransform.anchorMax=Vector2.one;
                label.rectTransform.offsetMin=new Vector2(57*scale,0);label.rectTransform.offsetMax=new Vector2(-5,0);
                HudVisual.Text(label,Mathf.RoundToInt(16*scale),false,TextAnchor.MiddleCenter);
                button.targetGraphic=button.GetComponent<Image>();
                var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(1.15f,1.08f,.95f);colors.selectedColor=colors.highlightedColor;colors.pressedColor=new Color(.85f,.75f,.62f);colors.disabledColor=new Color(.7f,.7f,.7f,.8f);button.colors=colors;
            }
            Place(passButton.GetComponent<RectTransform>(),new Vector2(1,.5f),new Vector2(0,.5f),new Vector2(14,0),new Vector2(68*scale,40*scale));
            passButton.GetComponent<Image>().color=Color.clear;passButton.targetGraphic=passText;
            HudVisual.Text(passText,Mathf.RoundToInt(14*scale),false,TextAnchor.MiddleCenter,new Color(.80f,.75f,.67f));
            selectedLabel.gameObject.SetActive(false);
            lastWidth=Screen.width;lastHeight=Screen.height;lastScale=scale;Refresh();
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
            var witchActive = visible && view.Phase == GamePhase.Witch && view.Witch?.CanAct == true;
            witchObject.SetActive(witchActive);
            if (!visible) return;
            var name = RoleName(view.Role);
            var camp = view.Camp == GameCamp.Wolves ? "Loups" : "Village";
            roleName.text = name;
            campName.text = camp;
            roleIcon.sprite = HudVisual.Icon(view.Role == GameRole.Witch ? "witch" : view.Role == GameRole.Wolf ? "wolf" : view.Role == GameRole.Seer ? "seer" : view.Role == GameRole.LittleGirl ? "girl" : "villager");
            roleIcon.color = Color.white;
            revealTitle.text = "Vous êtes " + name;
            revealCamp.text = "Vous gagnez avec " + (view.Camp == GameCamp.Wolves ? "les Loups" : "le Village");
            if (!witchActive) return;
            var witch = view.Witch;
            string victim = null;
            if (witch.WolfVictimId.HasValue && view.Seats != null)
                foreach (var seat in view.Seats)
                    if (seat.PlayerId == witch.WolfVictimId.Value) { victim = seat.Name; break; }
            victimLabel.text = menu?.SelectedPotion == GameCommandKind.HealWolfVictim ? "Potion de vie sélectionnée" :
                menu?.SelectedPotion == GameCommandKind.PoisonTarget ? "Potion de mort sélectionnée" : "Choisissez une potion";
            HudVisual.Frame(lifeButton.GetComponent<Image>(),preferences?.HighContrast??false,menu?.SelectedPotion==GameCommandKind.HealWolfVictim);
            HudVisual.Frame(deathButton.GetComponent<Image>(),preferences?.HighContrast??false,menu?.SelectedPotion==GameCommandKind.PoisonTarget);
            lifeButton.gameObject.SetActive(true);
            deathButton.gameObject.SetActive(true);
            passButton.gameObject.SetActive(choosing);
            selectedLabel.gameObject.SetActive(false);
            lifeButton.interactable = choosing && witch.LifeAvailable && witch.WolfVictimId.HasValue;
            deathButton.interactable = choosing && witch.DeathAvailable;
            lifeText.text = witch.LifeAvailable ? "Vie · 1" : "Vie · 0";
            deathText.text = witch.DeathAvailable ? "Mort · 1" : "Mort · 0";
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
