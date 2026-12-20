"""Sloan Foley. blender -b --factory-startup --python-exit-code 1 -P Authoring/Champions/pickle/forest_foley.py [-- --publish --sword-only]
Omit --sword-only for a full rebuild. Foundry sample URLs and licenses are in
Authoring/Source/pickle/Foundry/SOURCES.txt. forge.py cuts the recordings.
CC0 Kenney sources in Authoring/Source/pickle/Field:
https://kenney.nl/assets/impact-sounds and https://kenney.nl/assets/rpg-audio
No legacy renders, ripped game audio or shared clips enter this mix.
"""
from pathlib import Path
import numpy as np, aud, json, sys, uuid, wave, shutil, hashlib
from functools import lru_cache

root=Path(__file__).resolve().parents[3]
sys.path.insert(0,str(Path(__file__).resolve().parent))
import forge
res=root/'Assets/ChudSelect/Champions/pickle/Resources'
audio=res/'BriarAudio'
output=root/'Authoring/Build/pickle/Forest'
output.mkdir(exist_ok=True,parents=True)
src={p.stem:p for p in (root/'Authoring/Source/pickle/Field').rglob('*.ogg')}
sr=32000
pi=np.pi
def unit(x):return x/max(abs(x).max(),1e-7)
def clock(n):return np.arange(n)/sr
def filterband(x,lo,hi):
    n=1<<(len(x)+511).bit_length()
    f=np.fft.rfftfreq(n,1/sr)
    return np.fft.irfft(np.fft.rfft(x,n)*(1-np.exp(-(f/lo)**4))/(1+(f/hi)**6),n)[:len(x)]
@lru_cache(None)
def load(name):
    v=aud.Sound(str(src[name])).resample(sr,True).cache().data().mean(axis=1).astype(float)
    v=unit(v)
    return v[max(0,np.argmax(abs(v)>.064)-24):]
# Material identities and resonant modes for F6 presets.
profiles=[
('Basalt','Mining','Plate_heavy','concrete',.77,65,7800,.14),
('Fieldstone','Plank_medium','Metal_medium','wood',.95,91,8600,.08),
('Mossfall','Wood_heavy','Wood_medium','grass',.72,76,4800,.17),
('Slate','Plate_heavy','Bell_heavy','concrete',.87,103,10700,.11),
('Boulder','Soft_heavy','Metal_heavy','snow',.59,47,4600,.24),
('Quarry','Mining','Plank_medium','concrete',.66,63,7000,.165),
('Flint','Glass_heavy','Tin_medium','wood',1.08,135,12500,.06),
('Undertow','Punch_heavy','Glass_light','snow',.55,54,3200,.27),
('Tempest','Metal_medium','Glass_medium','grass',.99,72,9950,.19),
('Cliff','Wood_heavy','Plate_medium','concrete',.64,58,6000,.35)]
dur=dict(Drag=1.8,Soil=1.8,Effort=.35,Jump=.42,Land=.49,Charged=1.64,Crush=.57,Weight=.36,Contact=.47,Fault=.26,Fracture=.61,Quake=1.18,Ready=.42,Plant=.69,Pull=.64,Heart=.52,Rise=1.34,Bloom=.92,Ward=.96,Warning=.82,Rupture=1.04,Pulse=.65,Grove=1.32,Cast=.51,Stretch=.53,Air=.37,Crack=.31,Firm=.41,Lever=.89,Pierce=.79,Bark=.73,Bind=1.06,Limb=.53,Heave=1.05,Emerge=1.56,Swing=.51,Break=1.19,Recall=4.37,Marker=.134,Tear=.39,Miss=.53,Hit=.48)
for k,seconds in dict(Step=.74,Fist=.78,Walk=.35,Run=.32,Lift=.41,Ground=.54).items():
    for i in range(3):dur[k+str(i+1)]=seconds
forgedKeys=set()
def render(key,idx):
    name,rock,metal,surface,rate,pitch,high,echo=profiles[idx]
    rng=np.random.default_rng(704+idx*80+list(dur).index(key))
    r=rng.uniform
    n=round(dur[key]*sr)
    x=np.zeros(n)
    t=clock(n)
    def mix(at,v,gain,fade=.0009,tail=.016):
        i=round(at*sr)
        v=v[:max(0,n-i)]
        if len(v)<10:return
        a=clock(len(v))
        x[i:i+len(v)]+=gain*v*np.minimum(1,a/fade)*np.minimum(1,a[::-1]/tail)
    def sample(material,at,gain,speed=1,d=.4,fade=.0007,rev=False):
        base=material if material in src else ('footstep_'+material if material in ('wood','grass','carpet','snow','concrete') else 'impact'+material)+'_00'+str(rng.integers(5))
        raw=load(base)
        v=np.interp(np.arange(round(sr*d))*speed*r(.945,1.059),np.arange(len(raw)),raw,right=0)
        if rev:v=v[::-1]
        mix(at,v,gain,fade,min(.083,d*.28))
    def mode(at,gain,hz,d,sweep=1.5):
        u=clock(round(d*sr))
        phase=2*pi*hz*(u+sweep*.024*(1-np.exp(-u/.024)))
        mix(at,(np.sin(phase)+.29*np.sin(phase*2.04))*np.exp(-4.8*u/d),gain,.002)
    def gust(at,gain,d,lo,hi,peak=.42):
        u=clock(round(d*sr))
        env=np.exp(-((u/d-peak)/np.where(u/d<peak,.24,.31))**2)
        mix(at,unit(filterband(rng.normal(size=len(u)),lo,hi))*env,gain)
    def dust(at,gain,count,d=.31):
        for i in range(count):
            a=r()**1.45
            sample([rock,'Mining','grass','Wood_light'][i%4],at+d*a,gain*(1-a)*r(.52,1),r(.52,1.44),r(.026,.089))
    def struck(at,gain,weight=1):
        sample(rock,at,gain,rate/weight)
        sample(metal,at+.009,.55*gain,rate*.74,.28)
        sample('Punch_heavy',at+.004,gain*.61,.67/weight)
        mode(at+.006,.61*gain,pitch/weight,.43*weight)
        gust(at,.45*gain,.23,140,2900,.11)
    def splinter(a,g):
        sample('chop',a,g,rate*.77,.29)
        sample('Plank_medium',a+.017,.6*g,.64,.19)
        dust(a+.023,.32*g,6,.135)
    forged=forge.perform(key,idx,mix,sample,filterband,r,rate)
    if forged:forgedKeys.add(key)
    elif key=='Recall':
        sample('creak1',0,.58,.52,1.32)
        gust(0,.43,.78,80,440)
        struck(.5,.72,1.44)
        for f in [56,72]:splinter(f/60,.78)
        gust(.93,.63,.92,50,800,.62)
        struck(96/60,1,1.36)
        dust(1.61,.37,18,.84)
        sample('Metal_heavy',111/60,.88,.82)
        struck(111/60,.88)
        sample('creak3',142/60,.58,.59,.93)
        sample('drawKnife2',2.54,.57,.51,.45)
        gust(3.07,.48,.57,144,650)
        sample('drawKnife3',209/60,.73,.66)
        splinter(209/60,.69)
        mode(3.49,.37,pitch,.47)
    elif key in ('Drag','Soil'):
        soil=key=='Soil'
        for j in range(56):
            sample(('grass' if soil else 'Mining') if j%2 else surface,r(0,1.79),r(.18,.54),r(.44,1.03),r(.058,.23),.017)
        for j in range(8):
            gust(j*.23,.48,.49,120,2100 if soil else 4600)
            if not soil: sample('drawKnife2',j*.22,.24,r(.49,.66),.36,.04)
    elif key.startswith(('Walk','Run')) or key in ('Jump','Land'):
        run=key.startswith('Run')
        jump=key=='Jump'
        at=.008 if not jump else .066
        sample(surface,at,1,rate*(1.13 if run else 1))
        sample('cloth'+str(rng.integers(1,5)),.012,.41,.9,.23)
        sample('dropLeather',.022,.42,.79,.21)
        sample('beltHandle1',.045,.23,rate,.16)
        mode(at,.26 if not run else .42,121,.173)
        if jump:gust(0,.56,.34,117,1590)
        if key=='Land':struck(.009,.72);dust(.04,.25,6)
    elif key=='Effort':
        # Short, breath-driven voiced exhale with a sliding glottal pitch.
        phase=2*pi*np.cumsum(103+56*np.sin(13*t)+rng.normal(0,6,n))/sr
        burst=np.exp(-((t-.113)/.078)**2)
        for f in (572,1180,2470):
            v=sum(np.sin(i*phase)*np.exp(-((i*121-f)/140)**2) for i in range(1,24))
            mix(.01,unit(v)*burst,.34*870/f)
        gust(0,.64,.32,360,2100)
    elif key.startswith('Lift') or key in ('Miss','Swing','Cast','Air','Jump','Lever','Pull'):
        heft=key in ('Miss','Swing','Cast')
        if heft:
            gust(0,1.15,.435,55,520,.35)
            gust(.056,.69,.28,440,4200,.49)
            mode(.132,.26,pitch*1.73,.205)
            sample('knifeSlice2',.055,.34,rate*.75,.26)
            sample('cloth4',0,.37,.76)
        else:
            sample('creak2',0,.54,rate,.32)
            sample('clothBelt',.017,.77,.91)
            sample('drawKnife1',.044,.37,rate,.26)
            gust(.012,.67,dur[key]*.88,180,1130,.61)
            if key in ('Lever','Pull'):splinter(.27,.54)
    elif key in ('Ward','Bloom','Grove','Warning','Ready','Rise'):
        sample('Glass_medium',0,.17,rate,.29)
        gust(0,.66,dur[key],177,1850,.51)
        for j,ratio in enumerate((1,1.505,2.01,3.18)):
            delay=(.13 if key=='Warning' else .045)*j
            mode(delay,.15/(1+j),ratio*(220+idx*7),dur[key],0)
            sample('Bell_heavy',delay,.12/(1+j),rate*.66,dur[key]*.61,.04,True)
        if key=='Rise':sample('creak3',.02,.52,.53,.71)
    elif key=='Heart':
        for a,h in [(0,63),(.188,54)]:mode(a,.78,h,.25);sample('Soft_heavy',a,.47,.69,.19)
    elif key in ('Stretch','Bind','Heave','Bark','Limb'):
        sample('creak'+str(rng.integers(1,4)),0,.75,rate*.76,dur[key])
        for i in range(3):splinter(.03+i*dur[key]*.25,r(.2,.43))
        gust(0,.44,dur[key],80,840)
    elif key=='Marker':
        sample('metalClick',0,.72,1.25,.083)
        sample('Punch_medium',.004,.6,1,.108)
        mode(.001,.25,992,.042,.31)
    else:
        massive=key in ('Charged','Quake','Break','Rupture','Emerge')
        struck(0,.89,1.34 if massive else 1)
        if massive:
            gust(.009,.53,.92,38,410,.23)
            mode(.097,.49,48,.71,.38)
            dust(.06,.49,32,.79)
            splinter(.091,.53)
            if key=='Charged':sample('Plate_heavy',.012,.71,.57,.52)
            if key=='Rupture':sample('Glass_heavy',.023,.58,.78,.59)
        elif key in ('Hit','Pierce','Crack','Contact') or key.startswith('Fist'):
            sample('Punch_heavy',.005,.74,.58)
            sample('knifeSlice',.017,.41,.64,.25)
            splinter(.021,.54)
        elif key.startswith('Step'):
            sample(surface,0,.91,.58)
            mode(.021,.61,48,.49)
            dust(.053,.23,8)
        else:
            dust(.013,.39,11,.24)
            if key in ('Tear','Fault','Fracture'):splinter(.022,.58)
    # Shared short diffuse reflections, then DC protection, soft limiting and endpoint fades.
    dry=x.copy()
    for i in range(13):
        offset=int(sr*(.022+r()**2*echo))
        if offset<n:x[offset:]+=dry[:-offset]*(.049*echo/.14)*r(-1,1)
    x=filterband(x,32,high)
    x=np.tanh(x*(.72 if forged else 1.26))
    if key in ('Drag','Soil'):
        width=round(sr*.087)
        f=np.sin(np.linspace(0,pi/2,width))**2
        x[:width]=x[:width]*f+x[-width:]*(1-f)
        x=x[:-width]
        ramp=np.sin(np.linspace(0,pi/2,41))**2
        x[:41]*=ramp
        x[-41:]*=ramp[::-1]
    else:x*=np.minimum(1,t/.001)*np.minimum(1,t[::-1]/.045)
    return unit(x)*(.72 if key.startswith(('Walk','Run')) else .79)

def save(path,x):
    path.parent.mkdir(exist_ok=True,parents=True)
    with wave.open(str(path),'wb') as w:
        w.setparams((1,2,sr,0,'NONE',''))
        w.writeframes(np.rint(x*32767).astype('<i2').tobytes())
stats={}
sounds={}
for i,p in enumerate(profiles):
    for key in dur:
        x=render(key,i)
        rms=float(np.sqrt(np.mean(x*x)))
        assert .004<rms<.41 and abs(x[0]-x[-1])<.14,(key,i,rms,x[0],x[-1])
        path=Path(f'{key}{i+1:02}.wav' if key in ('Hit','Miss') else f'Bank{i+1:02}/{key}.wav')
        save(output/path,x)
        digest=hashlib.sha256((output/path).read_bytes()).hexdigest()
        assert digest not in stats
        stats[digest]=[str(path),round(rms,4),len(x)]
        sounds[i,key]=x
    print(p[0],len(stats),flush=True)
(output/'audit.json').write_text(json.dumps(stats,indent=2))
save(output/'Slams.wav',np.concatenate([sounds[i,'Charged'] for i in range(10)]))
demo=np.zeros(14*sr)
for a,k,v in [(0,'Walk1',.46),(.48,'Walk2',.46),(.95,'Run1',.56),(1.24,'Run2',.56),(1.56,'Jump',.6),(2.11,'Land',.68),(2.3,'Drag',.28),(2.55,'Lift1',.48),(2.83,'Miss',.74),(3.07,'Hit',.68),(3.07,'Marker',.29),(3.15,'Ground1',.65),(3.75,'Rise',.48),(4.79,'Charged',.92),(5.03,'Tear',.44),(6.3,'Ward',.48),(7.19,'Warning',.49),(8.04,'Rupture',.74),(9.43,'Recall',.95)]:
    y=sounds[0,k];j=round(a*sr)
    demo[j:j+len(y)]+=y*v
save(output/'Forest.wav',unit(demo)*.88)
if '--publish' not in sys.argv:sys.exit(0)
template=(audio/'Hit01.wav.meta').read_text()
def meta(path,folder=False):
    m=Path(str(path)+'.meta')
    if m.exists():return
    text=(audio/'Bank02.meta').read_text() if folder else template
    lines=text.splitlines()
    lines[1]='guid: '+uuid.uuid5(uuid.NAMESPACE_URL,'ChudSelect/'+path.relative_to(res).as_posix()).hex
    m.write_text('\n'.join(lines)+'\n')
backup=root/'Library/SloanPrior'
def install(source,target):
    if target.is_file():
        if source.read_bytes()==target.read_bytes():return
        old=backup/target.relative_to(res)
        if not old.exists():
            old.parent.mkdir(parents=True,exist_ok=True)
            shutil.copy2(target,old)
    target.parent.mkdir(exist_ok=True,parents=True)
    meta(target.parent,True)
    shutil.copyfile(source,target)
    meta(target)
def selected(key):return '--sword-only' not in sys.argv or key in forgedKeys
for name,_,_ in stats.values():
    stem=Path(name).stem
    if selected(stem.rstrip('0123456789') if stem.startswith(('Hit','Miss')) else stem):install(output/name,audio/name)
# Legacy paths still used by editor checks, wave foley and older serialized assets.
for f in list(audio.glob('*.wav'))+list(res.glob('*.wav')):
    key=f.stem
    if key.startswith(('Hit','Miss')):continue
    key=key.replace('Briar','').replace('Warden','').replace('Ground0','Ground').replace('Lift0','Lift')
    key={'Strike':'Hit','Step':'Walk1','StillgroveChime':'Grove','ChargedSlam':'Charged','Return':'Recall','Recall':'Pull','Rise':'Emerge' if f.stem=='WardenRise' else 'Rise'}.get(key,key)
    if key in dur and selected(key):install(output/('Hit01.wav' if key=='Hit' else f'Bank01/{key}.wav'),f)
print('Published', sorted(forgedKeys) if '--sword-only' in sys.argv else len(stats))

