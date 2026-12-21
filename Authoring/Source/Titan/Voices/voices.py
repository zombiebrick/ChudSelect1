"""Rebuild the Holy Crick original sound cues with py -3.12 voices.py."""
from pathlib import Path
import random, wave, array, json
from math import pi, sin, cos, exp, sqrt, log10, tanh
here=Path(__file__).resolve().parent
out=here.parents[3]/'Assets/ChudSelect/Resources/Titan'
rate=32000
tau=2*pi
results={}
def begin(length,seed):
    global channels,rnd
    channels=[[0.] * int(rate*length) for _ in range(2)]
    rnd=random.Random(seed)
def layer(start,dur,f0,f1,gain,attack,decay,spread=0,pan=0,trem=0,vib=0):
    # Swept modal oscillator or resonant filtered noise with random excitation.
    phase=rnd.random()*tau
    x=y=0
    r=exp(-pi*spread/rate)
    for n in range(int(dur*rate)):
        t=n/rate
        j=int(start*rate)+n
        if j>=len(channels[0]):break
        freq=f0*(f1/f0)**(t/dur)*(1+vib*sin(t*tau*5.2+sin(t*10)))
        step=tau*freq/rate
        if spread:
            z=rnd.uniform(-1,1)+2*r*cos(step)*x-r*r*y
            y,x=x,z
            v=z*sin(step)*sqrt(1-r*r)
        else:
            phase+=step
            v=sin(phase)
        v*=gain*min(1,t/attack)**1.2*exp(-decay*t)*min(1,(dur-t)/(dur*.24))
        if trem:v*=.66+.34*sin(tau*trem*t+sin(t*5.7))
        channels[0][j]+=v*sqrt(1-pan)
        channels[1][j]+=v*sqrt(1+pan)
def finish(name,peak,loop=False):
    # Sparse cathedral early reflections, followed by diffusion.
    for i in range(24):
        delay=.041+.021*i+rnd.random()*.018
        d=int(rate*delay)
        a=.112*exp(-delay*5)*rnd.choice((-1,1))
        c=channels[i%2]
        wet=channels[1-i%2]
        for j in range(0 if loop else d,len(c)):c[j]+=wet[j-d]*a
    buf=array.array('h')
    top=max(max(abs(v) for v in c) for c in channels)
    for j,(l,r) in enumerate(zip(*channels)):
        edge=1 if loop else min(1,j/256,(len(channels[0])-1-j)/1024)
        for v in (l,r):buf.append(round(32767*peak*edge*tanh(v*1.46/top)))
    path=out/(name+'.wav')
    with wave.open(str(path),'wb') as w:
        w.setparams((2,2,rate,0,'NONE',''))
        w.writeframes(buf.tobytes())
    with wave.open(str(path),'rb') as w:
        assert w.readframes(w.getnframes())==buf.tobytes()
        assert w.getnchannels()==2 and w.getframerate()==rate
    rms=sqrt(sum(v*v for v in buf)/len(buf))/32767
    assert .005<rms<.35 and max(map(abs,buf))<31000 and (loop or not any(buf[-2:]))
    if loop:
        assert max(abs(buf[i]-buf[i-2]) for i in (0,1))<1250
    meta=path.with_suffix('.wav.meta')
    if not meta.exists():
        import uuid
        template=(out/'Strain.wav.meta').read_text(encoding="utf8").splitlines()
        template[1]='guid: '+uuid.uuid4().hex
        meta.write_text(chr(10).join(template)+chr(10))
    results[name]=dict(seconds=len(buf)/(2*rate),rms_db=round(20*log10(rms),2),peak_db=round(20*log10(max(map(abs,buf))/32767),2))
# Loopable low choir, moving sea wind and an answering distant horn.
begin(12,881)
for pan in (-.68,.68):
    for f,g in [(49,.55),(73.4,.29),(98,.32),(146.8,.18),(207.65,.12),(294,.08)]:
        layer(0,12,f,f*1.003,g,1.4,0,0,pan,.11+f/880,.0015)
    for f in (94,213,460,980):
        layer(0,12,f*.7,f*1.2,54/f,1.9,0,f*.46,pan,.19)
for i in range(1,7):
    layer(3,6,55*i,49*i,.42/i,1.78,.23,0,.26,1.5,.005)
# Fold tails onto the next downbeat before the reflections.
for c in channels:
    for j in range(2*rate):
        c[j]+=c[10*rate+j]
    del c[10*rate:]
finish('Vespers',.72,loop=True)

begin(6,221)
for f,g in [(83,1),(166,.74),(167.1,.52),(202,.39),(249,.31),(347,.26),(452,.13),(832,.07)]:
    layer(0,6,f,f,g,.018,.51+f/310,0,rnd.uniform(-.32,.32))
layer(0,1,450,145,.46,.006,9,280)
finish('Toll',.74)

begin(3.8,87)
for pan in [-.65,.65]:
    for f in (134,310,940):
        layer(0,3.6,f*.5,f,88/f,.83,.59,f*.32,pan,2.2)
    for i in range(1,12):
        layer(.39,3.13,39*i,26*i,.72/i,.52,.6,4,pan,12,.055)
finish('Rooks',.77)

begin(5,55)
for i in range(1,10):
    layer(.15,4.6,46*i,32*i,.57/i,.96,.39,0,0,15,.051)
for f in (71,192,333,864):
    for pan in (-.55,.55):
        layer(0,4.7,f*1.4,f*.72,91/f,1.4,.45,.38*f,pan,6,.04)
finish('Undertow',.82)

for name,d in [('Scissor',.47),('Downdraft',.73)]:
    begin(d+.55,int(100*d))
    for f in (95,220,435,1000,2200):
        for pan in [-.6,.6]:
            layer(0,d,f*.43,f*1.42,(90/f)**.66,d*.84,.04,.42*f,pan)
            layer(d*.81,.54,f*1.4,f*.35,(85/f)**.65,.05,7,.39*f,-pan)
    finish(name,.86)

for name,size in [('Bedrock',1),('Avalanche',3),('Sundering',4)]:
    begin(size+.35,74*size)
    for f in (88,156,309):
        layer(0,.19,f*1.65,f*.39,135/f,.006,15,0)
        layer(.018,size,f*.75,f*.44,110/f,.036,6/size,9)
    for pan in (-.5,.5):
        for f in (68,143,360,790,1740):
            layer(0,size,f,f*.56,(78/f)**.61,.012,7/size,f*.48,pan)
    if size>1:
        for i in range(42):
            t=.045+rnd.random()**2*(size*.63)
            f=rnd.uniform(118,1150)
            layer(t,.42,f,f*.66,.62*exp(-1.6*t),.007,16,.26*f,rnd.uniform(-.91,.91))
    finish(name,.94)

begin(2,149)
for i in range(1,8):
    layer(0,1.83,73*i,107*i,.84/i,.17,1.2,6,0,12,.04)
layer(0,1.87,179,76,1,.029,1.65,55)
finish('Strain',.83)

# Dry chitin fracture. Avoid sustained pitched modes competing with the weapon.
for name,seed,scale in [('Carapace',147,1.),('Pincer',225,1.18),('Brood',307,1.53)]:
    begin(.32/scale,seed)
    layer(0,.23/scale,155*scale,46*scale,1.15,.004,19*scale,90*scale)
    layer(.003,.16/scale,560*scale,121,.82,.002,32*scale,430)
    layer(.004,.066,3960,830,.91,.002,64,2300)
    # Successively smaller chips, scattered in time and stereo.
    for i in range(14):
        t=.008+rnd.random()**2*.116/scale
        f=rnd.uniform(1000,5900)
        layer(t,rnd.uniform(.012,.047),f,f*.61,.47*exp(-18*t),
              .0006,85,f*.42,rnd.uniform(-.62,.62))
    finish(name,.84)
print(results)
(here/'audit.json').write_text(json.dumps(results,indent=2),newline=chr(10))
