using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using Werewolf.Multiplayer;

namespace Werewolf.Phase01
{
    // Offline visual evidence only. Recorded speech drives the same energy envelope;
    // actual microphone/network routing is verified separately by the voice/TLS tests.
    public sealed class AvatarSocialEvidence : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (Environment.GetCommandLineArgs().Contains("--qa-social"))
                new GameObject("Avatar social evidence").AddComponent<AvatarSocialEvidence>();
        }
        IEnumerator Start()
        {
            yield return null; yield return null;
            Application.runInBackground=true;
            var args=Environment.GetCommandLineArgs();
            bool mouthOnly=args.Contains("--qa-mouth");
            bool wolfPreview=args.Contains("--qa-wolf");
            var directory=args[Array.IndexOf(args,"--qa-motion-dir")+1];
            var pcmBytes=File.ReadAllBytes(args[Array.IndexOf(args,"--qa-speech-pcm")+1]);
            var pcm=new short[pcmBytes.Length/2]; Buffer.BlockCopy(pcmBytes,0,pcm,0,pcmBytes.Length);
            Directory.CreateDirectory(directory);
            var ring=FindFirstObjectByType<SeatRing>();
            var preview=FindFirstObjectByType<PreviewControls>();
            if(preview!=null){preview.ShutdownUi();preview.enabled=false;}
            var view=FindFirstObjectByType<SeatedView>(); if(view!=null)view.enabled=false;
            FindFirstObjectByType<LightingPreview>()?.TransitionTo(LightMoment.Day,0);
            var target=ring.Seats[1].Avatar;
            var motion=target.GetComponent<StandingMotion>();motion.PreviewAttention=false;motion.SetLook(0,0);
            var expression=target.GetComponent<AvatarExpression>();
            var anchor=target.transform.parent;
            if(wolfPreview)
            {
                var wolf=Instantiate(Resources.Load<GameObject>("StandingWolf"),anchor);
                if(!wolf.AddComponent<WolfMotionRetarget>().Configure(target))
                    throw new InvalidOperationException("Wolf motion binding failed");
                foreach(var renderer in target.GetComponentsInChildren<Renderer>())renderer.forceRenderingOff=true;
            }
            var camera=Camera.main;camera.cullingMask=(camera.cullingMask|(1<<8))&~(1<<9);
            Screen.SetResolution(1280,720,FullScreenMode.Windowed);
            yield return null; yield return null; yield return new WaitForEndOfFrame();
            Time.captureFramerate=24;
            for(int frame=0;frame<576;frame++)
            {
                float time=frame/24f;
                if(wolfPreview)
                {
                    // Exercise planted turns in both directions, then return for gestures.
                    if(frame==5*24)motion.SetLook(90,8);
                    if(frame==8*24)motion.SetLook(-75,-5);
                    if(frame==11*24)motion.SetLook(0,0);
                }
                int offset=(int)((time-(mouthOnly?8:1))*16000); double energy=0;int count=0;
                for(int i=Math.Max(0,offset);offset>=0&&i<Math.Min(pcm.Length,offset+667);i++) {energy+=(double)pcm[i]*pcm[i];count++;}
                float level=VoiceSpeechEnvelope.FromEnergy(energy,count);
                if(mouthOnly && time<8) level=time<2?0:time<4?.5f:time<6?1:0;
                if(mouthOnly && time>=18) level=time<22?1:0;
                expression.SetSpeech(level);
                if(!mouthOnly && frame==(wolfPreview?15:12)*24)expression.PlayGesture(GestureKind.Point,0,0);
                if(!mouthOnly && frame==(wolfPreview?18:15)*24)expression.PlayGesture(GestureKind.Nod,0,0);
                if(!mouthOnly && frame==(wolfPreview?21:18)*24)expression.PlayGesture(GestureKind.Shake,0,0);
                if(!mouthOnly && !wolfPreview && frame==21*24)expression.PlayGesture(GestureKind.Point,25,5);
                bool close=time<(wolfPreview?5:11);
                var eye=anchor.position+anchor.forward*(close?1.2f:2.8f)+anchor.right*(close?.15f:1.2f)+Vector3.up*(close?1.64f:1.3f);
                var focus=anchor.position+Vector3.up*(close?1.6f:1.15f);
                if(wolfPreview)
                {
                    eye=anchor.position+anchor.forward*(close?1.65f:3.6f)+anchor.right*(close?.25f:1.0f)+Vector3.up*(close?1.94f:1.3f);
                    focus=anchor.position+Vector3.up*(close?1.86f:1.08f);
                }
                if(mouthOnly)
                {
                    float side=time<18?.03f:time<20?.40f:.65f;
                    eye=anchor.position+anchor.forward*(time<18?.78f:.65f)+anchor.right*side+Vector3.up*1.63f;
                    focus=anchor.position+Vector3.up*1.59f;
                }
                camera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));camera.fieldOfView=mouthOnly?30:close?34:43;
                yield return new WaitForEndOfFrame();
                var texture=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(directory,$"frame-{frame:D4}.png"),texture.EncodeToPNG());Destroy(texture);
            }
            Time.captureFramerate=0;
            expression.SetSpeech(0);
            File.WriteAllText(Path.Combine(directory,"result.txt"),mouthOnly?"Unity Player 24s/24fps. Closed, half, open, closed, recorded synthetic speech, three-quarter opening. Real imported mouth geometry. Not a human microphone/network test.":"Unity Player 24s/24fps. Recorded synthetic French speech energy; offline scripted gestures. Not a human microphone/network test.");
            Debug.Log("SOCIAL_MOVIE_COMPLETE="+directory);
        }
    }
}
