"""Original deterministic synthesized sketch; no external samples or paid services."""
from pathlib import Path
import math, random, wave, array, json
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'Unity/Assets/Resources/Audio'
SR=22050
rng=random.Random(290926)
pi=math.pi

def blank(sec): return array.array('f',[0])*int(sec*SR)
def note(a,at,f,dur,gain,pluck=True):
    start=int(at*SR); n=int(dur*SR)
    for j in range(n):
        t=j/SR
        env=(1-math.exp(-t/(.012 if pluck else .8)))*math.exp(-t/(dur*.24 if pluck else dur*.8))
        env*=min(1,(dur-t)/.35)
        tone=(math.sin(2*pi*f*t)+.22*math.sin(2*pi*f*2.003*t)+.075*math.sin(2*pi*f*3.002*t))
        a[(start+j)%len(a)]+=gain*env*tone

def write(name,a,loop=True):
    # Remove DC; periodic material and a short symmetric seam taper prevent loop clicks.
    mean=sum(a)/len(a)
    for i in range(len(a)): a[i]-=mean
    fade=int(SR*(.025 if loop else .06))
    for i in range(fade):
        k=.5-.5*math.cos(pi*i/fade); a[i]*=k; a[-i-1]*=k
    peak=max(abs(x) for x in a); scale=min(1,.78/max(peak,1e-6))
    pcm=array.array('h',(int(max(-1,min(1,x*scale))*32767) for x in a))
    with wave.open(str(OUT/(name+'.wav')),'wb') as w:
        w.setparams((1,2,SR,0,'NONE','not compressed')); w.writeframes(pcm.tobytes())
    return {'seconds':round(len(a)/SR,2),'peak':round(peak*scale,4),
            'rms':round(math.sqrt(sum(x*x for x in a)/len(a))*scale,4),
            'seam':round(abs(pcm[0]-pcm[-1])/32768,6)}
assets={}; data={}
for name in ['wind','fire']:
    a=blank(24); lo=0.; fast=0.
    for i in range(len(a)):
        t=i/SR; v=rng.uniform(-1,1);lo+=.007*(v-lo);fast+=.17*(v-fast)
        a[i]=(lo*1.5 if name=='wind' else .12*fast+.65*lo)*(.65+.2*math.sin(2*pi*t/24)+.1*math.sin(2*pi*t/8))
    if name=='fire':
        for _ in range(85):
            start=rng.randrange(len(a));dur=rng.uniform(.008,.08); gain=rng.uniform(.012,.065)
            for j in range(int(dur*SR)):
                a[(start+j)%len(a)]+=gain*rng.uniform(-1,1)*math.exp(-j/(dur*SR*.18))
    data[name]=a;assets[name]=write(name,a)
for name in ['day','night']:
    a=blank(32)
    for k in range(14 if name=='day' else 65):
        start=int(rng.uniform(0,31)*SR); dur=rng.uniform(.12,.45);f=rng.uniform(1500,2600) if name=='day' else rng.uniform(3100,3900)
        for j in range(int(dur*SR)):
            t=j/SR;u=t/dur; env=math.sin(pi*u)**2
            chirp=math.sin(2*pi*(f*t+(.5*900/dur*t*t if name=='day' else 25*math.sin(2*pi*30*t)/(2*pi*30))))
            a[(start+j)%len(a)]+=(.055 if name=='day' else .018)*env*chirp
    data[name]=a;assets[name]=write(name,a)
for name in ['music-day','music-night']:
    a=blank(48);night=name.endswith('night')
    # Sparse original D-modal phrase; sustained fifths leave room for conversation.
    for at,root in [(0,146.832),(12,130.813),(24,164.814),(36,110.)]:
        for f,g in [(root,.045),(root*1.5,.022),(root*2,.013)]: note(a,at,f,15,g,False)
    pitches=[293.665,349.228,440,391.995,329.628,293.665,261.626,329.628,440,349.228,293.665,220]
    for k,f in enumerate(pitches):
        if night and k%3==1:continue
        note(a,k*4+.5,f*(.5 if night else 1),4.5,.065 if night else .095)
        note(a,k*4+.72,f*(.5 if night else 1),3,.013)
    data[name]=a;assets[name]=write(name,a)
for name,freqs in [('vote',[360]),('power',[587.33,880]),('dawn',[293.665,440,587.33]),('dusk',[293.665,220]),('start',[220,293.665,440]),('death',[146.832,138.591])]:
    a=blank(.32 if name=='vote' else 2.5)
    for k,f in enumerate(freqs):note(a,.02+k*.16,f,.25 if name=='vote' else 1.8,.09)
    assets[name]=write(name,a,False)

def grain(a,at,dur,gain,brightness=.15):
    """Short deterministic, filtered noise for physical textures."""
    low=0.; start=int(at*SR); count=min(int(dur*SR),len(a)-start)
    for j in range(max(0,count)):
        t=j/SR; white=rng.uniform(-1,1);low+=brightness*(white-low)
        env=(1-math.exp(-t/.003))*math.exp(-t/(dur*.36))*min(1,(dur-t)/.025)
        a[start+j]+=gain*env*low

def cue(name,duration,tones=(),noise=()):
    a=blank(duration)
    for at,f,length,gain in tones:note(a,at,f,length,gain)
    for at,length,gain,brightness in noise:grain(a,at,length,gain,brightness)
    assets[name]=write(name,a,False)
    return a

# UI and role cues stay dry and mono. Runtime recipient permissions decide who hears
# them: reference-plugin/04 §§5,8–10 forbids audible clues to secret selections.
cue('vote-change',.48,[(.02,392,.27,.078),(.16,523.25,.27,.065)])
cue('vote-cancel',.48,[(.02,523.25,.25,.073),(.17,349.23,.24,.066)])
cue('turn',1.3,[(.03,349.23,.77,.055),(.34,440,.76,.061),(.68,523.25,.57,.05)])
cue('warning',.85,[(.02,311.13,.34,.105),(.34,311.13,.35,.105)])
cue('seer',1.65,[(.04,392,.85,.055),(.32,587.33,.85,.060),(.63,783.99,.75,.052)],[(.13,.55,.013,.14)])
cue('potion-life',1.67,[(.10,329.63,.78,.055),(.42,493.88,.82,.059),(.78,659.25,.71,.055)],[(.02,.82,.022,.11)])
cue('potion-death',1.67,[(.08,329.63,.78,.065),(.42,246.94,.85,.070),(.81,164.81,.70,.067)],[(.01,.85,.035,.2)])
cue('mayor',2.2,[(.03,196,1.45,.065),(.34,293.66,1.35,.072),(.70,392,1.25,.070),(1.07,587.33,1.05,.06)])
cue('victory',3.8,[(.03,293.66,1.6,.065),(.41,369.99,1.6,.067),(.80,440,1.6,.069),(1.20,587.33,1.8,.073),(1.60,740,1.7,.064),(2.0,880,1.65,.058)])
cue('defeat',3.4,[(.04,293.66,1.6,.066),(.46,261.63,1.6,.067),(.88,220,1.7,.071),(1.35,164.81,1.7,.076),(1.82,146.83,1.4,.062)])
cue('draw',2.9,[(.04,220,1.3,.054),(.49,329.63,1.25,.058),(.94,440,1.35,.055),(1.42,329.63,1.2,.050)])
cue('join',.65,[(.02,392,.35,.075),(.23,587.33,.34,.071)])
cue('leave',.65,[(.02,493.88,.35,.069),(.23,329.63,.34,.066)])
cue('message',.50,[(.02,698.46,.25,.043),(.16,880,.24,.038)])
cue('click',.20,[(.01,523.25,.12,.04)],[(.005,.10,.095,.39)])
cue('back',.30,[(.01,440,.19,.052),(.12,329.63,.17,.050)])
cue('error',.53,[(.01,233.08,.34,.085),(.19,220,.30,.078)])
cue('mic-on',.45,[(.02,440,.23,.045),(.16,659.25,.23,.043)])
cue('mic-off',.45,[(.02,659.25,.23,.043),(.16,440,.23,.045)])
cue('channel',.62,[(.02,493.88,.32,.051),(.18,739.99,.32,.047)])
cue('creak',1.0,[(.04,160,.76,.071),(.20,175,.65,.044)],[(.01,.83,.070,.055)])
cue('rustle',.66,noise=[(.01,.54,.13,.09),(.15,.42,.08,.18)])
cue('step',.45,[(.012,98,.24,.11)],[(.008,.35,.17,.1)])
preview=blank(42)
for i in range(len(preview)):
    t=i/SR;n=max(0,min(1,(t-19)/6));duck= .35 if 9<t<13 else 1
    preview[i]=.35*data['fire'][i%len(data['fire'])]+.17*data['wind'][i%len(data['wind'])]+.25*((1-n)*data['day'][i%len(data['day'])]+n*data['night'][i%len(data['night'])])+duck*.32*((1-n)*data['music-day'][i%len(data['music-day'])]+n*data['music-night'][i%len(data['music-night'])])
for name,at in [('start',.35),('join',5.6),('vote-change',14.8),
                ('vote-cancel',16.2),('dusk',20),('seer',28.3),
                ('potion-life',32),('warning',37.3),('dawn',39.2)]:
    with wave.open(str(OUT/(name+'.wav')),'rb') as source:
        pcm=array.array('h');pcm.frombytes(source.readframes(source.getnframes()))
    first=int(at*SR)
    for j,sample in enumerate(pcm):
        if first+j<len(preview):preview[first+j]+=.36*sample/32767
# Listening preview gain only; the shipped WAV levels remain headroom-safe.
for i in range(len(preview)):preview[i]*=5
old=OUT; OUT=ROOT/'art/audio';OUT.mkdir(parents=True,exist_ok=True);write('soundscape-preview',preview,False);OUT=old
(ROOT/'art/audio/asset-report.json').write_text(json.dumps(assets,indent=2)+'\n')
print(json.dumps(assets,indent=2))
