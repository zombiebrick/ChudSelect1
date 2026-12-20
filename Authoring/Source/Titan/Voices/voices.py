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
def finish(name,peak):
    # Sparse cathedral early reflections, followed by diffusion.
    for i in range(24):
        delay=.041+.021*i+rnd.random()*.018
        d=int(rate*delay)
        a=.112*exp(-delay*5)*rnd.choice((-1,1))
        c=channels[i%2]
        wet=channels[1-i%2]
        for j in range(d,len(c)):c[j]+=wet[j-d]*a
    buf=array.array('h')
    top=max(max(abs(v) for v in c) for c in channels)
    for j,(l,r) in enumerate(zip(*channels)):
        edge=min(1,j/256,(len(channels[0])-1-j)/1024)
        for v in (l,r):buf.append(round(32767*peak*edge*tanh(v*1.46/top)))
    path=out/(name+'.wav')
    with wave.open(str(path),'wb') as w:
        w.setparams((2,2,rate,0,'NONE',''))
        w.writeframes(buf.tobytes())
    with wave.open(str(path),'rb') as w:
        assert w.readframes(w.getnframes())==buf.tobytes()
        assert w.getnchannels()==2 and w.getframerate()==rate
    rms=sqrt(sum(v*v for v in buf)/len(buf))/32767
    assert .005<rms<.35 and max(map(abs,buf))<31000 and not any(buf[-2:])
    results[name]=dict(seconds=len(buf)/(2*rate),rms_db=round(20*log10(rms),2),peak_db=round(20*log10(max(map(abs,buf))/32767),2))
begin(2.95,31)
for bird in range(8):
    pan=rnd.uniform(-.88,.88)
    start=rnd.uniform(0,.64)
    for beat in range(9):
        t=start+beat*(.103+.003*bird)
        layer(t,.073,780,230,.55,.017,21,260,pan*.8,0,.18)
        layer(t+.008,.063,3290,1120,.24,.01,28,970,pan)
    if bird<5:
        f=rnd.uniform(1170,1910)
        for i in range(2):
            layer(start+.17+i*.22,.21,f*1.33,f,.097,.035,3,0,pan,29,.06)
            layer(start+.17+i*.22,.16,f*2.66,f*2,.046,.025,6,0,pan,29,.06)
finish('Rooks',.63)
begin(4.84,54)
for pan in (-.47,.49):
    for f,w,a in [(73,34,1),(207,72,.53),(435,155,.33),(1180,458,.103)]:
        layer(0,2.17,f*.68,f*1.3,a,1.47,.32,w,pan,5,.07)
        layer(1.94,2.81,f*1.32,f*.55,a,.24,.8,w,pan,9,.09)
for k in range(1,9):
    layer(1.79,2.75,62*k,32*k,.37/k,.58,.64,0,0,14,.043)
finish('Undertow',.79)
begin(1.85,92)
for f,w,g in [(54,31,1),(131,63,.6),(330,117,.66),(1290,310,.24),(2670,610,.08)]:
    layer(0,.56,f*.42,1.4*f,g,.42,.11,w,.13)
    layer(.41,1.16,1.4*f,.47*f,g,.045,3.5,w,-.12)
for t in (.12,.25,.34):
    layer(t,.22,580,191,.37,.004,31,134)
finish('Scissor',.8)
begin(1.92,73)
for f in (89,131,225,461):
    layer(.005,.89,f,f*.42,88/f,.006,4.7,0,0,0,.08)
for i in range(17):
    f=rnd.uniform(230,2640)
    layer(rnd.random()**3*.94,.75,f,f*.61,.33,.004,11,190,rnd.uniform(-.72,.72))
layer(.02,1.75,89,37,1.4,.04,1.78,35)
finish('Bedrock',.89)
begin(1.8,134)
for i in range(12):
    t=i*.063+rnd.random()*.024
    layer(t,.45,130+i*8,199+i*9,.33,.009,7,18,rnd.uniform(-.4,.4),22,.09)
    layer(t,.12,560+i*19,270,.21,.003,23,220)
for f in (70,137,218,375):
    layer(0,1.27,f,f*1.31,.46*70/f,.44,.65,0,0,17,.055)
layer(.77,.89,139,54,1,.038,3,76)
finish('Strain',.78)
print(results)
(here/'audit.json').write_text(json.dumps(results,indent=2))
