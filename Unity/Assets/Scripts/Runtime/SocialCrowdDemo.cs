using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using Werewolf.Multiplayer;

namespace Werewolf.Phase01
{
    // Explicit offline art demo only. Ref04 §§1–2,5,8: fixed stations and no
    // role/voice permission changes in actual matches. Synthetic local voices.
    public sealed class SocialCrowdDemo : MonoBehaviour
    {
        public static bool Enabled {
            get {
#if WEREWOLF_SOCIAL_DEMO
                return true;
#else
                return false;
#endif
            }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install() {
            if(!Enabled)return;
            Application.runInBackground=true;
            Debug.Log("SOCIAL_CROWD_INSTALL");
            new GameObject("Offline social crowd demo").AddComponent<SocialCrowdDemo>();
        }
        SeatRing ring;
        AvatarExpression[] expressions;
        StandingMotion[] motions;
        AudioSource[] sources;
        AudioClip[] clips;
        float[][] samples;
        Camera cameraView;
        int lastTurn=-1;
        float epoch;
        string capture;
        bool ready;
        SeatedView playerView;
        AvatarExpression localBody;
        public bool Interactive { get; set; }
        public bool EnableMicrophone { get; set; } = true;
        public bool Ready => ready;
        public SeatedView PlayerView => playerView;
        public int ActiveSpeaker { get; private set; } = -1;
        public GestureKind LastPlayerGesture { get; private set; }
        readonly int[] speakers={1,4,2,5,3,0};
        const float Slot=5.5f;

        IEnumerator Start()
        {
#if WEREWOLF_SOCIAL_PLAYABLE
            Interactive=true;
#endif
            Debug.Log("SOCIAL_CROWD_START");
            yield return null; yield return null;
            ring=FindFirstObjectByType<SeatRing>();
            if(ring==null || !ring.Configure(6)) { Debug.LogError("SOCIAL_DEMO_NO_RING"); yield break; }
            yield return null;
            var preview=FindFirstObjectByType<PreviewControls>();
            if(preview!=null){preview.ShutdownUi();preview.enabled=false;}
            var view=FindFirstObjectByType<SeatedView>();playerView=view;
            if(view!=null)view.enabled=Interactive;
            cameraView=Camera.main;
            cameraView.cullingMask=Interactive?(cameraView.cullingMask|(1<<9))&~(1<<8)
                :(cameraView.cullingMask|(1<<8))&~(1<<9);
            if(Interactive)
            {
                cameraView.fieldOfView=60;
                // The scene already has an elevated ViewPivot. Put the eye height
                // on that pivot only, otherwise the standing offset is added twice.
                view.transform.localPosition=new Vector3(0,1.63f,.10f);
                cameraView.transform.localPosition=Vector3.zero;
                view.SetMenuOpen(false);view.SetOrientation(0,0);view.SetInputCaptured(true);
                localBody=ring.Seats[0].transform.Find("LocalBody")?.GetComponent<AvatarExpression>();
            }
            else { Cursor.lockState=CursorLockMode.None;Cursor.visible=false; }
            Application.runInBackground=true;
            expressions=new AvatarExpression[6];motions=new StandingMotion[6];sources=new AudioSource[6];
            clips=new AudioClip[6];samples=new float[6][];
            for(int i=0;i<6;i++)
            {
                var avatar=ring.Seats[i].Avatar;
                motions[i]=avatar.GetComponent<StandingMotion>() ?? avatar.AddComponent<StandingMotion>();
                motions[i].Configure("crowd-demo-"+i,Interactive && i==0?view:null);
                motions[i].PreviewAttention=false;
                expressions[i]=avatar.GetComponent<AvatarExpression>() ?? avatar.AddComponent<AvatarExpression>();
                sources[i]=avatar.AddComponent<AudioSource>();
                sources[i].playOnAwake=false;sources[i].spatialBlend=.65f;
                sources[i].minDistance=2;sources[i].maxDistance=16;sources[i].rolloffMode=AudioRolloffMode.Linear;
                clips[i]=Resources.Load<AudioClip>("SocialDemoVoices/voice-"+i);
                if(clips[i]==null || clips[i].length<1 || clips[i].length>=Slot){Debug.LogError("SOCIAL_DEMO_INVALID_VOICE="+i);yield break;}
                clips[i].LoadAudioData();
                float deadline=Time.realtimeSinceStartup+10;
                while(clips[i].loadState==AudioDataLoadState.Loading && Time.realtimeSinceStartup<deadline)yield return null;
                if(clips[i].loadState!=AudioDataLoadState.Loaded){Debug.LogError("SOCIAL_DEMO_AUDIO_LOAD_FAILED="+i);yield break;}
                samples[i]=new float[clips[i].samples*clips[i].channels];
                if(!clips[i].GetData(samples[i],0)){Debug.LogError("SOCIAL_DEMO_UNREADABLE_VOICE="+i);yield break;}
            }
            FindFirstObjectByType<LightingPreview>()?.TransitionTo(LightMoment.Day,0);
            var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"--crowd-capture");
            if(at>=0 && at+1<args.Length)capture=args[at+1];
            epoch=Time.time;ready=true;
            Debug.Log("SOCIAL_CROWD_READY actors=6 synthetic=true offline=true");
            if(Interactive && EnableMicrophone)gameObject.AddComponent<SocialDemoMicrophone>().Configure(expressions[0],localBody);
            if(Interactive)Debug.Log("SOCIAL_PLAYABLE_READY local=0 bots=5 gestures=P/Y/N look=mouse escape=release");
            if(capture!=null)
            {
                Directory.CreateDirectory(capture);Screen.SetResolution(1280,720,FullScreenMode.Windowed);
                yield return null;yield return new WaitForEndOfFrame();
                Time.captureFramerate=24;epoch=Time.time;
                for(int frame=0;frame<792;frame++)
                {
                    Tick(frame/24f,true);
                    yield return new WaitForEndOfFrame();
                    if(frame%24==0)Debug.Log("CROWD_SPEECH t="+(frame/24f)+" levels="+string.Join(",",expressions.Select(e=>e.MouthOpening.ToString("F2")))+" bound="+string.Join(",",expressions.Select(e=>e.HasMouth)));
                    var image=ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(capture,$"frame-{frame:D4}.png"),image.EncodeToPNG());Destroy(image);
                }
                Time.captureFramerate=0;Debug.Log("SOCIAL_CROWD_CAPTURE_COMPLETE");Application.Quit();
            }
        }
        void Update()
        {
            var keys=Keyboard.current;
            if(keys?.escapeKey.wasPressedThisFrame==true)
            {
                if(Interactive)playerView?.SetInputCaptured(false);
                else Application.Quit();
                return;
            }
            if(ready && Interactive && playerView.InputCaptured && keys!=null)
            {
                var gesture=keys.pKey.wasPressedThisFrame?GestureKind.Point:
                    keys.yKey.wasPressedThisFrame?GestureKind.Nod:keys.nKey.wasPressedThisFrame?GestureKind.Shake:0;
                if(gesture!=0)TryPlayerGesture(gesture);
            }
            if(ready && capture==null)Tick(Time.time-epoch,false);
        }
        public bool TryPlayerGesture(GestureKind gesture)
        {
            if(!ready || !Interactive || !playerView.InputCaptured || gesture<GestureKind.Point || gesture>GestureKind.Shake)return false;
            expressions[0].PlayGesture(gesture,playerView.Yaw,playerView.Pitch);
            localBody?.PlayGesture(gesture,playerView.Yaw,playerView.Pitch);
            LastPlayerGesture=gesture;
            Debug.Log("SOCIAL_PLAYER_GESTURE="+gesture+" yaw="+playerView.Yaw+" pitch="+playerView.Pitch);
            return true;
        }
        void Tick(float elapsed,bool recording)
        {
            float t=elapsed%(Slot*6);
            int turn=Mathf.FloorToInt(t/Slot),speaker=speakers[turn];float within=t-turn*Slot;
            if(Interactive && speaker==0)speaker=1;
            ActiveSpeaker=speaker;
            if(turn!=lastTurn)
            {
                for(int i=0;i<6;i++){sources[i].Stop();if(!Interactive || i!=0)expressions[i].SetSpeech(0);}
                sources[speaker].clip=clips[turn];sources[speaker].Play();
                expressions[speaker].PlayGesture(turn%2==0?GestureKind.Point:GestureKind.Nod,turn%2==0?35:-20,0);
                int listener=(speaker+2)%6;
                if(!Interactive || listener!=0)expressions[listener].PlayGesture(turn%3==0?GestureKind.Shake:GestureKind.Nod,0,0);
                lastTurn=turn;
            }
            for(int i=0;i<6;i++)
            {
                if(Interactive && i==0)continue;
                var anchor=ring.Seats[i].transform;
                Vector3 target=ring.Seats[speaker].transform.position+Vector3.up*1.58f;
                if(i==speaker)target=ring.Seats[(speaker+2+turn%2)%6].transform.position+Vector3.up*1.58f;
                var direction=anchor.InverseTransformDirection(target-(anchor.position+Vector3.up*1.6f));
                float yaw=Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg;
                motions[i].SetLook(Mathf.Clamp(yaw+Mathf.Sin(elapsed*.7f+i)*4,-80,80),Mathf.Sin(elapsed*.45f+i)*3);
                float level=0;
                if(i==speaker && within<clips[turn].length)
                {
                    int offset=recording?(int)(within*clips[turn].frequency):sources[i].timeSamples;
                    double energy=0;int count=0;
                    for(int n=offset;n<Math.Min(samples[turn].Length,offset+667);n++)
                    {double v=samples[turn][n]*32767;energy+=v*v;count++;}
                    level=VoiceSpeechEnvelope.FromEnergy(energy,count);
                }
                expressions[i].SetSpeech(level);
            }
            if(Interactive)return; // The real SeatedView owns the camera and player gaze.
            // Alternating overview and conversational shots, entirely automatic.
            var focusAnchor=ring.Seats[speaker].transform;
            bool wide=turn==0 || turn==3;
            Vector3 focus=wide?Vector3.up:focusAnchor.position+Vector3.up*1.56f;
            Vector3 eye=wide?new Vector3(Mathf.Sin(elapsed*.035f)*7.3f,3.0f,-Mathf.Cos(elapsed*.035f)*7.3f)
                :focusAnchor.position+focusAnchor.forward*1.9f+focusAnchor.right*.55f+Vector3.up*1.68f;
            float blend=elapsed<.05f?1:1-Mathf.Exp(-3*Time.deltaTime);
            cameraView.transform.position=Vector3.Lerp(cameraView.transform.position,eye,blend);
            cameraView.transform.rotation=Quaternion.Slerp(cameraView.transform.rotation,Quaternion.LookRotation(focus-cameraView.transform.position),blend);
            cameraView.fieldOfView=Mathf.Lerp(cameraView.fieldOfView,wide?53:40,blend);
        }
        void OnDisable()
        {
            if(expressions!=null)foreach(var item in expressions)if(item!=null)item.Clear();
            if(sources!=null)foreach(var item in sources)if(item!=null)item.Stop();
            Cursor.visible=true;
        }
    }
}
