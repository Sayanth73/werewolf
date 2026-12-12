using System;
using System.Collections.Generic;
using UnityEngine;
using Werewolf.Game;
using Werewolf.Multiplayer;
using Werewolf.Phase01;

namespace Werewolf.Audio
{
    // Plugin04 §§1–5,8: no avatar sound at night, even for a visible ally.
    [DefaultExecutionOrder(200)]
    public sealed class AvatarFoley : MonoBehaviour
    {
        sealed class Emitter
        {
            public SeatInstance seat; public StandingMotion motion; public AudioSource source;
            public Guid id; public int steps; public float lastSound = -10;
        }
        readonly Dictionary<SeatInstance, Emitter> emitters = new Dictionary<SeatInstance, Emitter>();
        readonly List<SeatInstance> stale = new List<SeatInstance>();
        LobbySession session; SeatRing ring; LobbyUiPreferences settings;
        AudioClip step, rustle;
        public void Initialize(LobbySession value, SeatRing seats, LobbyUiPreferences preferences)
        {
            session=value; ring=seats; settings=preferences;
            step=Resources.Load<AudioClip>("Audio/step"); rustle=Resources.Load<AudioClip>("Audio/rustle");
            session.GameViewChanged+=PermissionsChanged; session.GestureReceived+=Gesture;
        }
        public static bool Allowed(GameView view, Guid id)
        {
            if(view==null)return true; // Public lobby only; caller checks Joined.
            if(view.ScenePeriod!=ScenePeriod.Day || !view.CanSeeGaze)return false;
            bool visible=id==view.SelfId;
            foreach(var player in view.VisiblePlayerIds)if(player==id)visible=true;
            if(!visible)return false;
            foreach(var seat in view.Seats)if(seat.PlayerId==id)return seat.Alive && seat.Connected;
            return false;
        }
        bool Allowed(Emitter item) => session.State==LobbyState.Joined && item.seat!=null &&
            item.seat.Avatar!=null && item.seat.Avatar.activeInHierarchy && Allowed(session.LocalGameView,item.id);
        void PermissionsChanged(GameView _) { foreach(var item in emitters.Values)if(!Allowed(item) && item.source!=null)item.source.Stop(); }
        void Gesture(LobbySession.GestureSample sample)
        { foreach(var item in emitters.Values)if(item.id==sample.PlayerId)Play(item,rustle,.10f); }
        void Play(Emitter item, AudioClip clip, float gain)
        {
            if(!isActiveAndEnabled || item.source==null || !Allowed(item) || clip==null || settings.EffectsVolume==0 || Time.unscaledTime-item.lastSound<.3f)return;
            item.lastSound=Time.unscaledTime; item.source.pitch=UnityEngine.Random.Range(.94f,1.06f);
            item.source.PlayOneShot(clip,gain);
        }
        void LateUpdate()
        {
            if(ring==null || session==null)return;
            stale.Clear();
            foreach(var pair in emitters)if(pair.Key==null || !ContainsSeat(pair.Key))stale.Add(pair.Key);
            foreach(var seat in stale){var source=emitters[seat].source;if(source!=null)Destroy(source.gameObject);emitters.Remove(seat);}
            foreach(var seat in ring.Seats)
            {
                if(seat==null || seat.Avatar==null)continue;
                if(!emitters.TryGetValue(seat,out var item))
                {
                    if(!Guid.TryParse(seat.PlayerId,out var id))continue;
                    var motion=seat.Avatar.GetComponent<StandingMotion>();
                    var go=new GameObject("Avatar foley");go.transform.SetParent(seat.transform,false);
                    var source=go.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=1;
                    source.dopplerLevel=0;source.rolloffMode=AudioRolloffMode.Linear;source.minDistance=2;source.maxDistance=18;source.priority=220;source.volume=settings.EffectsVolume/100f;
                    item=new Emitter{seat=seat,motion=motion,source=source,id=id,steps=motion?.CompletedSteps??0};emitters.Add(seat,item);
                }
                item.source.volume=settings.EffectsVolume/100f;
                var steps=item.motion?.CompletedSteps??0;
                if(!Allowed(item))item.source.Stop();
                else if(steps>item.steps)Play(item,step,.18f);
                item.steps=steps; // Consume hidden steps too; never replay a backlog on waking.
            }
        }
        bool ContainsSeat(SeatInstance seat){foreach(var current in ring.Seats)if(current==seat)return true;return false;}
        void OnDisable(){foreach(var item in emitters.Values)if(item.source!=null)item.source.Stop();}
        void OnDestroy()
        {
            if(session!=null){session.GameViewChanged-=PermissionsChanged;session.GestureReceived-=Gesture;}
            foreach(var item in emitters.Values)if(item.source!=null)Destroy(item.source.gameObject);
        }
    }
}
