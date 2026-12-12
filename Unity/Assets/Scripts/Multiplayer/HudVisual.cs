using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Werewolf.Multiplayer
{
    // Visual translation of the approved HUD plates, with no gameplay/permission state.
    public static class HudVisual
    {
        public static readonly Color Ivory = new Color(.96f,.92f,.85f);
        public static readonly Color Gold = new Color(1f,.69f,.25f);
        static Sprite frame, selectedFrame, solidFrame, fade, microphone, microphoneActive;
        static readonly Dictionary<string,Sprite> icons = new Dictionary<string,Sprite>();
        public static void Text(Text text,int size,bool bold=false,TextAnchor align=TextAnchor.MiddleLeft,Color? color=null)
        {
            UiStyle.Text(text,size,bold,align,color??Ivory,UiTextRole.Body);
            text.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            text.lineSpacing=1.08f;
            var outline=text.GetComponent<Outline>();if(outline!=null)Object.Destroy(outline);
            var shadow=text.GetComponent<Shadow>()??text.gameObject.AddComponent<Shadow>();
            shadow.effectColor=new Color(0,0,0,.55f);shadow.effectDistance=new Vector2(0,-1);
        }
        public static Sprite Icon(string key)
        {
            if(icons.TryGetValue(key,out var existing))return existing;
            var texture=Resources.Load<Texture2D>("HudIllustrations/"+key);
            if(texture==null)return null;
            var sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100);
            icons[key]=sprite;return sprite;
        }
        public static void Frame(Image image,bool highContrast=false,bool selected=false)
        {
            if(frame==null)frame=MakeFrame(false,false);
            if(selectedFrame==null)selectedFrame=MakeFrame(true,false);
            if(solidFrame==null)solidFrame=MakeFrame(false,true);
            image.sprite=selected?selectedFrame:highContrast?solidFrame:frame;
            image.type=Image.Type.Sliced;image.color=Color.white;
        }
        static Sprite MakeFrame(bool selected,bool solid)
        {
            const int n=96;const float radius=18;
            var texture=new Texture2D(n,n,TextureFormat.RGBA32,false){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color[n*n];
            for(var y=0;y<n;y++)for(var x=0;x<n;x++)
            {
                var q=new Vector2(Mathf.Abs(x+.5f-n*.5f)-(n*.5f-radius),Mathf.Abs(y+.5f-n*.5f)-(n*.5f-radius));
                var d=new Vector2(Mathf.Max(q.x,0),Mathf.Max(q.y,0)).magnitude+Mathf.Min(Mathf.Max(q.x,q.y),0)-radius;
                var coverage=Mathf.Clamp01(-d);
                var edge=Mathf.Clamp01((selected?2f:1.15f)+d);
                var fill=Color.Lerp(new Color(.10f,.085f,.075f,solid?1:.88f),new Color(.20f,.175f,.155f,solid?1:.85f),y/(float)n);
                var rim=selected?Gold:new Color(.69f,.58f,.43f,.72f);
                var c=Color.Lerp(fill,rim,edge);c.a*=coverage;pixels[y*n+x]=c;
            }
            texture.SetPixels(pixels);texture.Apply(false,true);
            return Sprite.Create(texture,new Rect(0,0,n,n),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(20,20,20,20));
        }
        public static Image AddFade(Transform parent)
        {
            if(fade==null)
            {
                const int n=64;var t=new Texture2D(n,n,TextureFormat.RGBA32,false){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                var p=new Color[n*n];for(var y=0;y<n;y++)for(var x=0;x<n;x++)p[y*n+x]=new Color(.035f,.025f,.018f,.62f*Mathf.Pow(1-x/(float)n,.7f)*Mathf.Pow(1-y/(float)n,.65f));
                t.SetPixels(p);t.Apply(false,true);fade=Sprite.Create(t,new Rect(0,0,n,n),Vector2.zero,100);
            }
            var obj=new GameObject("Ombre douce du fil",typeof(RectTransform),typeof(Image));obj.transform.SetParent(parent,false);obj.transform.SetAsFirstSibling();
            var image=obj.GetComponent<Image>();image.sprite=fade;image.raycastTarget=false;
            var r=image.rectTransform;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=new Vector2(-32,-24);r.offsetMax=new Vector2(32,10);
            return image;
        }
        public static Sprite Microphone => MicrophoneIcon(true);
        public static Sprite MicrophoneIcon(bool muted)
        {
                if(muted && microphone!=null)return microphone;
                if(!muted && microphoneActive!=null)return microphoneActive;
                const int n=64;var t=new Texture2D(n,n,TextureFormat.RGBA32,false);var p=new Color[n*n];
                void Dot(float x,float y,float r){for(var j=0;j<n;j++)for(var i=0;i<n;i++)if(Vector2.Distance(new Vector2(i,j),new Vector2(x,y))<=r)p[j*n+i]=Color.white;}
                void Line(float ax,float ay,float bx,float by){for(var k=0;k<=80;k++)Dot(Mathf.Lerp(ax,bx,k/80f),Mathf.Lerp(ay,by,k/80f),1.35f);}
                Line(27,30,27,49);Line(39,30,39,49);for(var k=0;k<=32;k++){var a=k*Mathf.PI/32;Dot(33+6*Mathf.Cos(a),49+6*Mathf.Sin(a),1.3f);Dot(33+6*Mathf.Cos(a),30-6*Mathf.Sin(a),1.3f);}
                Line(21,37,21,29);Line(45,37,45,29);for(var k=0;k<=40;k++){var a=k*Mathf.PI/40;Dot(33+12*Mathf.Cos(a),29-12*Mathf.Sin(a),1.3f);}Line(33,17,33,8);Line(25,7,41,7);if(muted)Line(13,55,51,8);
                t.SetPixels(p);t.Apply(false,true);var result=Sprite.Create(t,new Rect(0,0,n,n),new Vector2(.5f,.5f),100);if(muted)microphone=result;else microphoneActive=result;return result;
        }
    }
}
