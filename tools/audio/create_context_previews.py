"""Listening montages from shipped WAVs, preserving v02 default gain ratios.
No game assets changed. Spatial attenuation/panning deliberately not emulated.
Plugin04 §8: private cues are separate listening examples, not public ambience.
"""
from pathlib import Path
import array, wave, math, json, subprocess, shutil, zipfile
ROOT=Path(__file__).resolve().parents[2]
SRC=ROOT/'Unity/Assets/Resources/Audio'
OUT=ROOT/'art/audio/extraits-v02';OUT.mkdir(parents=True,exist_ok=True)
SR=22050
def read(p):
    with wave.open(str(p),'rb') as w:
        assert w.getnchannels()==1 and w.getsampwidth()==2 and w.getframerate()==SR
        a=array.array('h');a.frombytes(w.readframes(w.getnframes()))
        return array.array('f',(x/32768 for x in a))
sounds={p.stem:read(p) for p in SRC.glob('*.wav')}
# (name, seconds, night fraction or transition, events)
clips=[
('01-village-jour',24,0,[(5,'step'),(8,'rustle'),(15,'creak'),(20,'step')]),
('02-village-nuit',18,1,[]),
('03-debut-et-transitions',24,'transition',[(2,'start'),(8,'dusk'),(17,'dawn')]),
('04-votes-et-maire',27,0,[(2,'turn'),(6,'vote'),(9,'vote-change'),(12,'vote-cancel'),(17,'warning'),(22,'mayor')]),
('05-pouvoirs-prives',22,1,[(3,'seer'),(10,'potion-life'),(17,'potion-death')]),
('06-salon-et-menus',22,0,[(2,'click'),(5,'back'),(8,'error'),(12,'join'),(17,'leave')]),
('07-vocal-et-messages',20,1,[(2,'mic-on'),(6,'channel'),(11,'message'),(16,'mic-off')]),
('08-mort-et-fins-alternatives',28,0,[(2,'death'),(8,'victory'),(15,'defeat'),(22,'draw')]),
('09-ancien-effet-generique',8,1,[(3,'power')]),
]
used=set();report=[]
for name,seconds,mode,events in clips:
    mix=array.array('f',[0])*int(seconds*SR)
    for i in range(len(mix)):
        t=i/SR
        n=(max(0,min(1,(t-8)/4))*(1-max(0,min(1,(t-17)/4)))) if mode=='transition' else mode
        # Runtime default ambience65%, music45%; no voice ducking in these voiceless clips.
        sample=.65*(.35*sounds['fire'][i%len(sounds['fire'])]+.17*sounds['wind'][i%len(sounds['wind'])]+.25*((1-n)*sounds['day'][i%len(sounds['day'])]+n*sounds['night'][i%len(sounds['night'])]))
        sample+=.45*.55*((1-n)*sounds['music-day'][i%len(sounds['music-day'])]+n*sounds['music-night'][i%len(sounds['music-night'])])
        mix[i]=sample
    used.update(['fire','wind','day','night','music-day','music-night'])
    for at,cue in events:
        used.add(cue)
        gain=.65*({'click':.32,'back':.32,'error':.32,'step':.18,'rustle':.10,'creak':.12}.get(cue,.45))
        start=int(at*SR)
        for j,x in enumerate(sounds[cue]):
            if start+j<len(mix):mix[start+j]+=x*gain
    # Presentation fades only at clip boundaries; no normalization or loudness boost.
    fade=int(.3*SR)
    for i in range(fade):
        gain=.5-.5*math.cos(math.pi*i/fade);mix[i]*=gain;mix[-1-i]*=gain
    peak=max(abs(x) for x in mix);assert peak<1
    pcm=array.array('h',(round(x*32767) for x in mix))
    wav=OUT/(name+'.wav')
    with wave.open(str(wav),'wb') as w:
        w.setparams((1,2,SR,0,'NONE','not compressed'));w.writeframes(pcm.tobytes())
    subprocess.run([shutil.which('ffmpeg'),'-y','-v','error','-i',str(wav),'-codec:a','libmp3lame','-qscale:a','2',str(OUT/(name+'.mp3'))],check=True)
    report.append({'file':name+'.mp3','seconds':seconds,'peak':peak,'events':[{'second':at,'sound':cue} for at,cue in events]})
assert used==set(sounds),(set(sounds)-used,used-set(sounds))
(OUT/'manifest.json').write_text(json.dumps({'asset_count':len(sounds),'clips':report},indent=2)+'\n')
lines=['# Extraits en ambiance — v02','',
'Montages hors Unity à partir des 35 WAV du jeu. Ratios des volumes par défaut : ambiance65%, effets65%, musique45%. Aucun rehaussement ni normalisation séparée. Le feu est présenté de face ; la spatialisation et la distance du vrai Player ne sont pas reproduites. Pas de voix humaine ni simulation de microphone.',
'', 'Les pouvoirs et notifications privés sont des exemples du point de vue de leur destinataire (référence plugin04 §8). Les trois pouvoirs et les trois fins sont des alternatives juxtaposées pour écoute, pas une séquence réelle de règles. Le dernier extrait présente power.wav, conservé depuis v01 mais remplacé par les effets spécifiques en v02.', '']
for c in report:
    lines+=['## '+c['file']+' — '+str(c['seconds'])+' s','',', '.join(str(e['second'])+'s : '+e['sound'] for e in c['events']) or 'Ambiance seule, sans action.', '']
(OUT/'ECOUTE.md').write_text('\n'.join(lines)+'\n')
with zipfile.ZipFile(OUT/'tous-les-extraits.zip','w',zipfile.ZIP_DEFLATED) as z:
    for p in sorted(OUT.glob('*.mp3')):z.write(p,p.name)
    z.write(OUT/'ECOUTE.md','ECOUTE.md');z.write(OUT/'manifest.json','manifest.json')
print(json.dumps({'clips':len(report),'covered_assets':len(used),'duration_seconds':sum(c['seconds'] for c in report),'maximum_peak':max(c['peak'] for c in report),'output':str(OUT)},indent=2))
