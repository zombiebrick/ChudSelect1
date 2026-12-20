"""Render mono close-mic layers and the offline 396-tick film mix with Blender -b -P."""
import aud, json, uuid, wave, sys
from pathlib import Path
from functools import lru_cache
import numpy as np

project=Path(__file__).resolve().parents[3]
assets=project/'Assets/ChudSelect'
bank=assets/'Champions/pickle/Resources'
out=bank/'BriarAudio'
build=project/'Authoring/Build/pickle'
build.mkdir(parents=True,exist_ok=True)
sr=48000
rand=np.random.default_rng(21903)
r=rand.uniform
def clock(d):return np.arange(round(sr*d))/sr
def place(sec,x):
    i=round(sr*sec)
    target=mix[i:i+len(x)]
    target+=x[:len(target)]
def write(path,x):
    assert np.isfinite(x).all() and abs(x).max()<1
    with wave.open(str(path),'wb') as file:
        file.setparams((1,2,sr,0,'NONE',''))
        file.writeframes((x*32767).astype('<i2').tobytes())
@lru_cache(None)
def read(key):
    if key.startswith('Briar'):path=bank/(key+'.wav')
    elif key.startswith('D/'):path=assets/'Champions/rat/Resources/DanielFoley'/(key[2:]+'.wav')
    else:path=assets/'Resources/RatAudio'/(key+'.mp3')
    raw=aud.Sound(str(path)).resample(sr,True).cache().data().mean(axis=1).astype(float)
    raw/=np.max(abs(raw))
    return raw[max(0,np.argmax(abs(raw)>.043)-72):]
def pitch(x,speed):
    t=np.arange(0,len(x)-1,speed)
    return np.interp(t,np.arange(len(x)),x)
def layer(key,sec,amp,speed=1,limit=None):
    x=pitch(read(key),speed)
    if limit:x=x[:int(limit*sr)]
    ramp=np.arange(len(x))
    place(sec,amp*x*np.minimum(1,ramp/32)*np.minimum(1,ramp[::-1]/920))
def body(sec,base,level,tail):
    t=clock(tail)
    for m,c in [(1,1),(1.97,.38),(3.21,.19),(5.11,.084)]:
        angle=2*np.pi*base*m*(t+.027*(1-np.exp(-72*t)))
        place(sec,c*level*np.sin(angle)*np.exp(-t/tail*(5+m))*(1-np.exp(-460*t)))
def tension(start,span,rate,amp):
    # Slipping wood fibres excite differently pitched cavities. Staggered
    # fractures accelerate under load without repeating a constant loop.
    for ratio,level in [(1,.71),(1.52,.32),(3.17,.16)]:
        elapsed=0
        while elapsed<span:
            u=elapsed/span
            f=rate*ratio*r(.96,1.04)*(1+.22*u)
            loud=(.16+.84*np.sin(np.pi*u)**.7)*level*amp*r(.39,1)
            t=clock(.114)
            wavelet=np.sin(2*np.pi*f*t)*(1-np.exp(-t*2200))*np.exp(-t*r(48,99))
            place(start+elapsed,wavelet*loud)
            elapsed+=r(.009,.036)*(1.16-.71*u)
    for i in range(int(14*span)+2):
        sec=r(.02,.97)*span
        layer('snap' if i%3 else 'wood',start+sec,amp*r(.21,.58),r(.43,1.06),r(.018,.09))
def save(name):
    global mix
    dry=mix.copy()
    for delay,amount in [(.037,.11),(.064,-.072),(.093,.059),(.143,.048),(.242,-.033)]:
        place(delay,dry*amount)
    t=np.arange(len(mix))/sr
    mix=np.tanh(mix*1.32)*np.minimum(1,t*1250)*np.minimum(1,t[::-1]*7)
    mix*=.81/np.max(abs(mix))
    path=out/('Warden'+name+'.wav')
    write(path,mix)
    meta=Path(str(path)+'.meta')
    if not meta.exists():
        text=(out/'ChargedSlam.wav.meta').read_text().splitlines()
        text[1]='guid: '+uuid.uuid5(uuid.NAMESPACE_URL,'ChudSelect/BriarAudio/Warden'+name).hex
        meta.write_text('\n'.join(text)+'\n')
    clips[name]=mix.copy()
    print(name,len(mix)/sr,round(20*np.log10(np.sqrt(np.mean(mix**2))),1),'dB RMS')
def start(duration):
    global mix
    mix=np.zeros(round(duration*sr))
clips={}
# The falling blade gathers speed in the gap between the last snapped
# branch and the earth strike. Leave space after the strike for the heave.
def render_return():
    start(3.12)
    tension(.018,.37,132,.145)
    knee=24/60
    layer('wood',knee,.29,.49)
    layer('D/collapse',knee+.019,.25,.66,.24)
    body(knee,51,.21,.51)
    draw=56/60
    layer('D/draw',draw,.34,.73,.26)
    layer('D/rasp',draw+.019,.27,.86,.212)
    layer('D/crack',70/60,.31,.62,.16)
    tension(draw-.05,.25,194,.127)
    for frame,rate in [(72,.73),(82,.87),(90,.54)]:
        layer('snap',frame/60,.27,rate,.145)
        layer('wood',frame/60+.009,.18,rate*.8,.183)
    layer('whoosh_med',92/60,.24,.94,.35)
    layer('swish_hard',106/60,.27,1.14,.164)
    plant=116/60
    layer('BriarPlant',plant,.51,.72,.39)
    layer('imp_heavy_firm',plant,.62,.84,.31)
    layer('imp_deep',plant+.009,.58,.69)
    layer('D/collapse',plant+.012,.34,.72,.25)
    body(plant,49,.45,.84)
    layer('BriarSoil',plant+.037,.24,.8,.225)
    heave=151/60
    tension(plant+.23,.26,107,.095)
    tension(heave-.105,.21,159,.121)
    layer('wood',heave,.41,.63,.18)
    layer('BriarPull',heave+.005,.38,.94,.39)
    layer('D/draw',heave+.017,.38,1.07,.29)
    layer('BriarSoil',heave+.032,.24,1.12,.31)
    layer('swish_soft',heave+.062,.24,.86,.27)
    body(heave,81,.23,.41)
    save('Return')
    write(build/'WardenReturn.wav',clips['Return']*.86)

rng_state=rand.bit_generator.state
render_return()
rand.bit_generator.state=rng_state
if '--return-only' in sys.argv:sys.exit(0)
start(1.4)
layer('D/draw',0,.34,.58)
layer('BriarDrag',.1,.25,.69,.85)
layer('stretch',.31,.26,.58)
layer('whoosh_slow',.46,.29,.72)
tension(.08,.94,187,.14)
save('Lever')
start(1.16)
layer('D/crack',0,.41,.73)
layer('D/bite',.014,.42,.61)
layer('imp_heavy_firm',.009,.7,.84)
layer('wood',.025,.52,.53)
layer('D/rasp2',.072,.21,.66)
body(.012,56,.44,.79)
tension(.093,.28,170,.13)
save('Pierce')
start(1.38)
layer('D/rasp',0,.24,.67)
layer('stretch',.1,.31,.81)
layer('BriarSoil',.18,.21,.83,.88)
tension(.017,.51,234,.16)
tension(.44,.64,151,.21)
save('Bark')
start(1.35)
layer('rumble_short',0,.23,.74)
layer('D/collapse',.16,.29,.64)
layer('wood',.07,.31,.44)
layer('D/crack',.59,.28,.55)
tension(0,.94,117,.24)
tension(.48,.58,212,.12)
save('Bind')
start(.91)
layer('stretch',0,.28,.58)
layer('swish_soft',.14,.19,.61)
layer('BriarPull',.23,.23,.68)
tension(.035,.65,136,.23)
save('Limb')
start(1.27)
layer('D/tunnel',0,.38,.59)
layer('BriarSoil',.06,.24,.61,.86)
layer('D/collapse',.19,.31,.59)
layer('BriarCrack',.38,.19,.66)
layer('wood',.64,.27,.45)
tension(.037,.79,111,.24)
save('Heave')
start(1.59)
layer('rumble',0,.26,.79)
layer('BriarPull',.04,.16,.46)
layer('D/collapse',.13,.28,.39)
layer('wood',.28,.31,.54)
layer('BriarPull',.47,.28,.54)
layer('BriarBloom',.64,.16,.58)
tension(.04,.68,92,.21)
tension(.48,.55,128,.18)
save('Rise')
start(.47)
layer('whoosh_med',0,.39,.8)
layer('swish_hard',.04,.56,.63)
layer('D/rasp2',.07,.16,.72)
tension(0,.19,185,.13)
save('Swing')
for i in range(3):
    start(1.16)
    layer('imp_heavy_firm',0,.57,.62+i*.059)
    layer('wood',.009,.54,.46+i*.051)
    layer('D/crack',.024,.28,.57+i*.093)
    layer('imp_deep',.029,.48,.74-i*.062)
    layer('D/collapse',.048,.21,.87-i*.11)
    body(.007,51+i*3,.42,.97)
    tension(.083,.37,178-i*21,.116)
    save('Fist'+str(i+1))
    start(.71)
    layer('k_step',0,.44,.61+i*.078)
    layer('wood',.013,.37,.71-i*.084)
    layer('BriarStep',.019,.39,1.03-i*.085)
    layer('D/rasp2',.062,.12,.83+i*.08,.27)
    body(.006,62-i*5,.36,.54)
    tension(.017,.22,167-i*16,.13)
    save('Step'+str(i+1))
start(1.62)
layer('imp_heavy_firm',0,.57,.59)
layer('imp_deep',.013,.72,.64)
layer('BriarFracture',.021,.31,.56)
layer('D/collapse',.063,.52,.53)
layer('wood',.1,.32,.49)
layer('rumble_short',.11,.32,.52)
body(.008,43,.54,1.34)
tension(.12,.71,113,.16)
save('Break')
# Canonical poses, cue keys, dry gain and pitch in the default F6 map.
cues=[(12,'Lever',.62,1),(45,'Swing',.43,1.1),(55,'Pierce',.88,1),
      (62,'Heart',.56,1),(65,'Bark',.43,1),(83,'Heart',.51,.96),
      (95,'Bind',.52,.94),(104,'Heart',.62,.89),(115,'Limb',.51,1),
      (127,'Limb',.4,.84),(140,'Fist1',.64,.92),(144,'Heave',.72,1),
      (160,'Heart',.53,.86),(175,'Break',.81,1),(181,'Rise',.62,1),
      (205,'Fist3',.53,.86)]
clips['Heart']=aud.Sound(str(bank/'BriarHeart.wav')).resample(sr,True).cache().data().mean(axis=1)
start(396/60+1.35)
manifest=[]
for pose,key,volume,speed in cues:
    place(np.ceil(pose*396/216)/60,pitch(clips[key],speed)*volume)
    manifest.append([pose,'BriarHeart.wav' if key=='Heart' else 'BriarAudio/Warden'+key+'.wav',volume,speed])
(build/'WardenCues.json').write_text(json.dumps(manifest,indent=2))
print('Ritual peak',np.max(abs(mix)))
mix*=min(1,.93/np.max(abs(mix)))
write(build/'WardenRitual.wav',mix)
start(7.2)
for i in range(5):place(.08+.47*i,clips['Step'+str(1+i%3)]*.42)
for i in range(3):
    place(2.58+i*.86,clips['Swing']*.42)
    place(2.81+i*.86,clips['Fist'+str(i+1)]*.78)
place(5.08,clips['Limb']*.59)
place(5.84,clips['Break']*.87)
write(build/'WardenActions.wav',mix)






