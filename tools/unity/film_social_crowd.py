#!/usr/bin/env python3
"""Capture the opt-in offline social build; mix the same local voice timeline."""
import argparse,array,subprocess,time,wave
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
p=argparse.ArgumentParser();p.add_argument('--build-dir',type=Path,required=True);a=p.parse_args()
out=ROOT/'artifacts/art/social-crowd-v01/player';out.mkdir(parents=True,exist_ok=True)
frames=out/'frames';frames.mkdir(exist_ok=False)
mix=array.array('h',[0])*(33*16000)
for i in range(6):
 with wave.open(str(ROOT/f'Unity/Assets/Resources/SocialDemoVoices/voice-{i}.wav')) as w:
  assert w.getframerate()==16000 and w.getnchannels()==1 and w.getsampwidth()==2
  samples=array.array('h',w.readframes(w.getnframes()))
 start=int(i*5.5*16000)
 for j,v in enumerate(samples):mix[start+j]=int(v*.85)
with wave.open(str(out/'dialogue.wav'),'wb') as w:
 w.setnchannels(1);w.setsampwidth(2);w.setframerate(16000);w.writeframes(mix.tobytes())
exe=a.build_dir.resolve()/'WerewolfPhase01.app/Contents/MacOS/WerewolfPhase01'
log=out/'player.log'
proc=subprocess.Popen([str(exe),'-logFile',str(log),'-screen-fullscreen','0','-screen-width','1280','-screen-height','720','--crowd-capture',str(frames)],cwd=ROOT)
try:
 deadline=time.monotonic()+300
 while time.monotonic()<deadline:
  text=log.read_text(errors='replace') if log.exists() else ''
  if 'SOCIAL_CROWD_CAPTURE_COMPLETE' in text:break
  if proc.poll() is not None or 'Exception:' in text or 'SOCIAL_DEMO_' in text:raise RuntimeError(str(log))
  time.sleep(.5)
 else:raise TimeoutError(str(log))
 assert len(list(frames.glob('frame-*.png')))==792
 subprocess.run(['ffmpeg','-y','-loglevel','error','-framerate','24','-i',str(frames/'frame-%04d.png'),'-i',str(out/'dialogue.wav'),'-c:v','libx264','-crf','19','-pix_fmt','yuv420p','-c:a','aac','-t','33','-movflags','+faststart',str(out/'six-personnages-en-vie.mp4')],check=True)
 print(out/'six-personnages-en-vie.mp4')
finally:
 if proc.poll() is None:proc.terminate();proc.wait(timeout=10)
