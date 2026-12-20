"""Render Sloan's alternate F6 banks with Blender -b -P. Basalt keeps live user-replaceable originals.
Pass -- --publish to install only after auditing all renders. Paths are project-local.
"""
import aud, numpy as np
import hashlib,json,sys,uuid,wave,struct
from pathlib import Path
from functools import lru_cache
root=Path(__file__).resolve().parents[3]
game=root/'Assets/ChudSelect'
res=game/'Champions/pickle/Resources'
audio=res/'BriarAudio'
output=root/'Authoring/Build/pickle/Banks'
output.mkdir(parents=True,exist_ok=True)
sr=32000
# Original project recordings per family: impact, debris, air, tension, movement.
# The equivalent first palette is the existing Basalt bank.
banks=[
 ('Fieldstone','imp_med','clack','swish_soft','D/draw','k_step',92,.91,6300,.052),
 ('Mossfall','wood','D/packet','D/vacuum','stretch','BriarSoil',79,.74,3700,.083),
 ('Slate Splitter','E/impact_metal02','D/crack','swish_hard','D/rasp2','scissors',137,.92,9400,.036),
 ('Boulder','boom_med','D/collapse','whoosh_slow','rumble_short','imp_deep',46,.63,2500,.165),
 ('Quarry','D/upheaval','BriarFracture','D/rasp','BriarDrag','D/tunnel',71,.81,4700,.119),
 ('Flint','snap','glass','swish','shutter','D/edge3',158,1.09,10500,.028),
 ('Undertow','E/explosion_liquid2','D/tunnel','rwhoosh','E/explosion_gas','BriarPull',58,.64,3100,.185),
 ('Tempest','E/explosion_storm','E/explosion_lightning','whoosh_med','riser','swish_hard',107,1.04,8100,.083),
 ('Cliff Face','imp_heavy_firm','BriarQuake','D/edge8','D/collapse','wood',51,.69,5300,.147)]
sources=dict(Drag='BriarDrag',Soil='BriarSoil',Effort='voice',Jump='GroveJump',Land='GroveLand',
    Charged='A/ChargedSlam',Crush='D/collapse',Weight='imp_deep',Contact='BriarContact',
    Fault='BriarFracture',Fracture='BriarFracture',Quake='BriarQuake',Ready='shutter',
    Plant='BriarPlant',Pull='BriarPull',Heart='BriarHeart',Rise='BriarRise',Bloom='BriarBloom',
    Ward='BriarBloom',Warning='BriarRise',Rupture='BriarFracture',Pulse='BriarQuake',
    Grove='StillgroveChime',Cast='BriarSweep',Stretch='stretch',Air='swish_soft',Crack='BriarCrack',Firm='imp_med')
for key in ('Lever','Pierce','Bark','Bind','Limb','Heave','Emerge','Swing','Break','Recall'):
    sources[key]='A/Warden'+{'Emerge':'Rise','Recall':'Return'}.get(key,key)
for i in range(1,4):
    for name in ('Step','Fist'):sources[name+str(i)]='A/Warden'+name+str(i)
    for name in ('Ground','Lift'):sources[name+str(i)]='A/'+name+'0'+str(i)
def voice():
    # Extract the same uncompressed call as BriarRig.ReadLink. Retain only
    # non-verbal stressed syllables for the attack efforts.
    with (res/'BriarForms.bytes').open('rb') as f:
        def count():return struct.unpack('<i',f.read(4))[0]
        for _ in range(count()):
            n=f.read(1)[0];assert n<128
            f.seek(n+4,1)
            for stride in (12,16,12):f.seek(count()*stride,1)
        f.seek(count(),1)
        pcm=np.frombuffer(f.read(count()),'<i2').astype(float)/32768
        return np.interp(np.arange(0,len(pcm),24000/sr),np.arange(len(pcm)),pcm)
@lru_cache(None)
def take(key):
    if key=='voice':return voice()
    if key.startswith('A/'):path=audio/(key[2:]+'.wav')
    elif key.startswith('D/'):path=game/'Champions/rat/Resources/DanielFoley'/(key[2:]+'.wav')
    elif key.startswith('E/'):path=root/'Assets/Epic Toon FX/Sound'/('etfx_'+key[2:]+'.wav')
    elif key.startswith('Grove'):path=game/'Resources'/(key+'.wav')
    elif key.startswith(('Briar','Stillgrove')):path=res/(key+'.wav')
    else:path=game/'Resources/RatAudio'/(key+'.mp3')
    x=aud.Sound(str(path)).resample(sr,True).cache().data().mean(axis=1).astype(float)
    assert np.max(abs(x))>.001,path
    return x
def unit(x):return x/max(.0001,abs(x).max())
def cut(x,offset,n,speed):
    return np.interp(offset+np.arange(n)*speed,np.arange(len(x)),x,left=0,right=0)
def foley(key,bank,idx):
    name,hit,grit,air,wood,step,freq,speed,high,tail=bank
    rnd=np.random.default_rng(idx*551+int.from_bytes(hashlib.sha1(key.encode()).digest()[:4],'little'))
    r=rnd.uniform
    src=take(sources[key])
    n=len(src)
    if key=='Effort':n=round(.16*sr)
    t=np.arange(n)/sr
    x=np.zeros(n)
    signature=idx*.25+r(0,.6)
    def add(sample,at,level,tune=1,dur=.4,fade=.002,skip=0):
        y=take(sample)
        offset=max(0,np.argmax(abs(y)>.045*np.max(abs(y)))-46)+skip*sr
        i=round(at*sr)
        size=min(round(sr*dur),n-i)
        if size<5:return
        tt=t[:size]
        envelope=np.minimum(1,tt/fade)*np.minimum(1,tt[::-1]/min(.042,dur*.3))
        layer=cut(y,offset,size,tune*r(.93,1.06))
        x[i:i+size]+=level*unit(layer)*envelope
    def thump(at,level,scale=1):
        offset=t-at
        age=np.maximum(0,offset)
        f=freq*scale
        phase=2*np.pi*f*(age+.012*(1-np.exp(-age*128)))
        x[:]+=level*(np.sin(phase)+.29*np.sin(phase*2.27))*np.exp(-age/tail)*(1-np.exp(-age*1400))
    speed*=r(.925,1.075)
    # Each hit retains a quiet identifying transient from the original while
    # material layers supply the body, crack, resonance and scattering grit.
    if key in ('Drag','Soil'):
        f=np.fft.rfftfreq(n,1/sr)
        grains=rnd.normal(size=n)*(rnd.random(n)<r(.02,.28))
        response=1/(1+(f/(high*(.69 if key=='Drag' else .36)))**4)*(1-np.exp(-(f/180)**2))
        x+=unit(np.fft.irfft(np.fft.rfft(grains)*response,n))*.51
        x+=unit(np.roll(src,int(r(0,n))))*.21
        for j in range(18):
            add(step if j%3 else grit,r(0,t[-1]-.12),r(.08,.27),speed*r(.8,1.6),r(.035,.118),.012,r(0,.026))
        x*=.84+.16*np.cos(2*np.pi*t/t[-1]*(3+idx)+signature)
    elif key=='Effort':
        w=round(.149*sr)
        energy=np.cumsum(src**2)
        energy=energy[w:]-energy[:-w]
        choices=np.flatnonzero(energy>.62*energy.max())
        at=choices[round((idx-1)*(len(choices)-1)/8)]
        x+=unit(cut(src,at,n,.94+r(-.09,.09)))*.63
        add(air,0,.18,.8,.147,.028)
        x*=np.sin(np.pi*t/t[-1])**1.3
    elif key=='Recall':
        x+=unit(src)*.48
        for when,amp in [(24,.34),(70,.31),(116,.69),(151,.41)]:
            add(hit if when!=70 else wood,when/60,amp,speed,.28)
            add(grit,when/60+.026,amp*.46,speed*1.25,.21)
            thump(when/60,amp*.53)
        add(air,.82,.28,speed,.31,.047)
    elif key=='Heart':
        x+=unit(src)*.46
        for at in (0,.14):
            thump(at,.42,.62)
            add(step,at,.17,speed*.62,.106,.01)
    elif key in ('Lever','Bark','Bind','Limb','Heave','Emerge','Pull','Stretch','Rise','Bloom','Ward','Warning','Grove'):
        x+=unit(src)*(.39 if key!='Grove' else .49)
        if key in ('Grove','Bloom','Ward','Warning','Rise'):
            # Shield and warning breathe in from the high register. Save the
            # woody attacks for tree movement so cues remain distinguishable.
            add(air,0,.47,speed*1.34,min(1.2,t[-1]),.047)
            add(wood,t[-1]*.23,.25,speed*1.28,.53,.053)
        elif key in ('Lever','Pull','Stretch'):
            add(step,0,.34,speed*.84,.23,.009)
            add(air,t[-1]*.13,.46,speed,min(.82,t[-1]*.68),.014)
        else:
            add(wood,0,.52,speed,min(1.29,t[-1]),.02)
            add(air,t[-1]*.29,.38,speed*.81,min(.98,t[-1]*.65),.033)
        if key in ('Heave','Emerge','Bind'):thump(.036,.32,.8)
        for j in range(max(2,int(10*t[-1]))):
            add(step if j%2 else grit,r(.02,t[-1]*.77),r(.042,.21),speed*r(.7,1.7),r(.029,.155),.006)
        if key in ('Warning','Ready','Ward','Rise','Bloom','Grove'):
            # The colour of the warning follows the resonating material.
            x+=np.sin(2*np.pi*(freq*2.1*t+freq*.43*t*t))*.092*np.sin(np.pi*t/t[-1])**2
    elif key.startswith('Lift') or key in ('Swing','Cast','Air','Jump'):
        x+=unit(src)*.21
        add(air,.006,.62,speed,t[-1],.025)
        add(wood,.019,.31,speed*1.14,t[-1]*.7,.022)
        add(step,t[-1]*.23,.27,speed,t[-1]*.62,.008)
        if key=='Jump':thump(0,.27)
    else:
        moving=key.startswith('Step') or key=='Land'
        heavy=key in ('Charged','Break','Quake','Pulse','Rupture','Crush') or key.startswith('Fist')
        x+=unit(src)*(.42 if key in ('Ready','Pierce','Plant') else .32)
        add(step if moving else hit,0,.76,speed*(.84 if heavy else 1),.55 if heavy else .26,.0008)
        add(grit,.008,.49,speed,.31 if heavy else .15)
        thump(.005,.52 if heavy else .36,.78 if heavy else 1)
        if key=='Charged':
            add('D/upheaval',.032,.36,speed*.72,.61)
            thump(.081,.44,.54)
        if heavy:
            add(wood,.046,.31,speed*.67,.62,.025)
            add('imp_deep',.016,.39,speed,.68)
        for _ in range(7 if heavy else 3):
            add(grit,r(.02,.17),r(.08,.22),speed*r(.62,1.69),r(.025,.114),.003,r(0,.032))
    # Spectral rolloff and the spacing of early reflections distinguish
    # dry field recordings from larger spaces. Do not retime the return.
    for lag,gain in [(tail*.6,.13),(tail*1.48,-.078),(tail*2.31,.047)]:
        samples=round(lag*sr)
        if samples<n:x[samples:]+=gain*x[:-samples]
    size=1<<(n+512).bit_length()
    f=np.fft.rfftfreq(size,1/sr)
    x=np.fft.irfft(np.fft.rfft(x,size)*(1-np.exp(-(f/27)**4))/(1+(f/high)**5),size)[:n]
    x=np.tanh(x*1.4)
    if key in ('Drag','Soil'):
        # Crossfade the tail around the loop splice.
        w=round(sr*.073)
        weight=np.sin(np.linspace(0,np.pi/2,w))**2
        x[:w]=x[:w]*weight+x[-w:]*(1-weight)
        x=x[:-w]
    else:x*=np.minimum(1,t/.001)*np.minimum(1,t[::-1]/min(.07,t[-1]*.18))
    assert np.max(abs(x))>.003 and np.isfinite(x).all(),(name,key)
    peak=np.clip(np.max(abs(src)),.41,.86)
    return unit(x)*peak

template=(audio/'Hit01.wav.meta').read_text()
def metadata(path,folder=False):
    target=Path(str(path)+'.meta')
    if target.exists():return
    ident=uuid.uuid5(uuid.NAMESPACE_URL,'ChudSelect/'+path.relative_to(audio).as_posix()).hex
    body=(res/'BriarAudio.meta').read_text() if folder else template
    lines=body.splitlines()
    lines[1]='guid: '+ident
    target.write_text('\n'.join(lines)+'\n')
all_files={}
stats={}
for idx,bank in enumerate(banks,1):
    folder='Bank%02d'%(idx+1)
    for key in sources:
        x=foley(key,bank,idx)
        pcm=np.rint(x*32767).astype('<i2').tobytes()
        digest=hashlib.sha256(pcm).hexdigest()
        assert digest not in stats
        stats[digest]=[folder,key,len(x),float(np.mean(x*x)**.5)]
        all_files[(folder,key)]=pcm
    print(folder,len(sources),bank[0])
for (folder,key),pcm in all_files.items():
    dest=(audio if '--publish' in sys.argv else output)/folder
    dest.mkdir(exist_ok=True)
    filename=dest/(key+'.wav')
    if '--publish' in sys.argv:metadata(dest,True);metadata(filename)
    with wave.open(str(filename),'wb') as w:
        w.setparams((1,2,sr,0,'NONE',''));w.writeframes(pcm)
(output/'audit.json').write_text(json.dumps(stats,indent=2))
for key in ('Charged','Limb','Fist1','Effort','Ward','Recall'):
    with wave.open(str(output/(key+'-compare.wav')),'wb') as w:
        w.setparams((1,2,sr,0,'NONE',''))
        for i in range(1,10):
            w.writeframes(all_files[('Bank%02d'%(i+1),key)])
            w.writeframes(bytes(round(.19*sr)*2))
print(len(stats),'distinct renders')
