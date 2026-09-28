using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Werewolf.Game;

namespace Werewolf.Multiplayer
{
    // reference-plugin/01 §Capitaine and 04 §2: night succession does not wake the dead captain.
    // A small selector provides the already-public names without revealing any sleeping avatar.
    public sealed class CompactSuccessionHud : MonoBehaviour
    {
        LobbySession session; LobbyUiPreferences prefs; LobbyMenu menu;
        GameObject root; RectTransform panel; Text title, caption;
        Button previous, choose, next; Guid candidate; bool wasOpen;
        public void Initialize(LobbySession source,LobbyUiPreferences settings,LobbyMenu owner)
        {
            session=source;prefs=settings;menu=owner;
            root=new GameObject("Succession nocturne compacte",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            root.transform.SetParent(transform,false);
            var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=170;
            var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1280,720);scaler.matchWidthOrHeight=.5f;
            panel=new GameObject("Choix du successeur",typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();
            panel.SetParent(root.transform,false);panel.anchorMin=panel.anchorMax=new Vector2(.5f,0);panel.pivot=new Vector2(.5f,0);panel.anchoredPosition=new Vector2(0,24);
            title=Label(panel);title.text="Choisissez votre successeur";
            previous=Button("Précédent",()=>Cycle(-1));choose=Button("Choisir",Submit);next=Button("Suivant",()=>Cycle(1));
            caption=choose.GetComponentInChildren<Text>();root.SetActive(false);
        }
        static Text Label(Transform parent)
        {
            var text=new GameObject("Texte",typeof(RectTransform),typeof(Text)).GetComponent<Text>();text.transform.SetParent(parent,false);return text;
        }
        Button Button(string name,UnityEngine.Events.UnityAction action)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(panel,false);
            var button=go.GetComponent<Button>();button.targetGraphic=go.GetComponent<Image>();button.onClick.AddListener(action);
            var text=Label(go.transform);text.text=name;var r=text.rectTransform;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=new Vector2(6,0);r.offsetMax=new Vector2(-6,0);
            return button;
        }
        void Cycle(int direction)
        {
            var ids=session.LocalGameView?.EligibleTargets;if(ids==null||ids.Count==0)return;
            var index=Array.IndexOf(ids.ToArray(),candidate);candidate=ids[(Mathf.Max(0,index)+direction+ids.Count)%ids.Count];
        }
        void Submit()
        { var v=session.LocalGameView;if(v?.Phase==GamePhase.CaptainSuccession&&v.CanVote&&v.EligibleTargets.Contains(candidate))session.TryVote(candidate,out _); }
        void Update()
        {
            var v=session?.LocalGameView;
            var open=v?.Phase==GamePhase.CaptainSuccession&&v.ScenePeriod==ScenePeriod.Night&&v.CanVote&&menu.ScreenName=="Vue";
            if(open!=wasOpen){wasOpen=open;root.SetActive(open);menu.SetSuccessionPointer(open);}
            if(!open)return;
            if(!v.EligibleTargets.Contains(candidate))candidate=v.EligibleTargets.FirstOrDefault();
            var scale=prefs.TextScale;var width=400*scale;panel.sizeDelta=new Vector2(width,90*scale);
            UiStyle.Surface(panel.GetComponent<Image>(),UiStyle.Panel(prefs.HighContrast));
            title.rectTransform.anchorMin=title.rectTransform.anchorMax=new Vector2(.5f,1);title.rectTransform.pivot=new Vector2(.5f,1);
            title.rectTransform.anchoredPosition=new Vector2(0,-7*scale);title.rectTransform.sizeDelta=new Vector2(width-20,28*scale);
            UiStyle.Text(title,Mathf.RoundToInt(16*scale),true,TextAnchor.MiddleCenter);
            var buttons=new[]{previous,choose,next};
            for(var i=0;i<3;i++)
            {
                var button=buttons[i];var r=button.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(0,0);r.pivot=Vector2.zero;
                r.anchoredPosition=new Vector2((10+i*130)*scale,10*scale);r.sizeDelta=new Vector2(120*scale,38*scale);
                UiStyle.Surface(button.GetComponent<Image>(),UiStyle.Slate);
                UiStyle.Text(button.GetComponentInChildren<Text>(),Mathf.RoundToInt(14*scale),i==1,TextAnchor.MiddleCenter);
            }
            caption.text=v.Seats.FirstOrDefault(s=>s.PlayerId==candidate)?.Name??"Aucun vivant";choose.interactable=candidate!=Guid.Empty;
            if(!menu.ChatEditing&&EventSystem.current!=null&&EventSystem.current.currentSelectedGameObject==null)
                EventSystem.current.SetSelectedGameObject(choose.gameObject);
        }
        void OnDestroy(){if(wasOpen)menu?.SetSuccessionPointer(false);}
    }
}
