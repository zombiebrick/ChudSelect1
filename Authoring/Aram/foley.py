"""Bake the parish sound set at 44.1 kHz using the local Daniel stems and NumPy."""
import wave
import numpy as np
from pathlib import Path
root=Path(__file__).resolve().parents[2]/'Assets/ChudSelect'
out=root/'Frontend/Match/Resources/ParishFoley'
out.mkdir(exist_ok=True)
rng=np.random.default_rng(893)
rate=44100
t=np.arange(rate*2)/rate
def start():
    global x
    x=np.zeros_like(t)
def put(time,y,gain):
    k=int(rate*time)
    x[k:k+len(y)]+=y[:len(x)-k]*gain
def filtered(y,low,high):
    f=np.fft.rfftfreq(len(y),1/rate)
    return np.fft.irfft(np.fft.rfft(y)/np.sqrt((1+(f/high)**6)*(1+(low/(f+.01))**6)),len(y))
def stem(name,time,speed,gain,cut=3800):
    with wave.open(str(root/'Champions/rat/Resources/DanielFoley'/(name+'.wav'))) as src:
        y=np.frombuffer(src.readframes(src.getnframes()),'<i2').astype(float)
    y=filtered(np.interp(np.arange(0,len(y),speed),np.arange(len(y)),y),50,cut)
    put(time,y/max(abs(y)),gain)
def metal(time,base,gain,life):
    for i,r in enumerate([.5,1,1.011,1.207,1.515,2.033,2.683,3.711,4.17]):
        a=[.61,1,.45,.42,.46,.42,.25,.19,.14][i]
        put(time,np.sin(6.283185*t*base*r+rng.uniform(0,6))*np.exp(-t*(1+.36*r)/life)*(1-np.exp(-t*1600)),gain*a)
def air(time,low,high,gain,decay,attack=.003):
    y=filtered(rng.normal(size=len(t)),low,high)
    put(time,y/y.std()*np.exp(-t/decay)*(1-np.exp(-t/attack)),gain)
def save(name,duration,space,peak=.82):
    # Short, irregular stone reflections followed by a diffuse, damped tail.
    ir=filtered(rng.normal(size=len(t)),110,2100)*np.exp(-t/.23)*(1-np.exp(-t/.065))
    ir/=np.linalg.norm(ir)
    for k,a in [(1580,.45),(2483,-.36),(3671,.27),(4973,-.19)]:ir[k]+=a
    size=len(t)*2
    wet=np.fft.irfft(np.fft.rfft(x,size)*np.fft.rfft(ir,size),size)[:len(t)]
    y=filtered(x+wet*space,39,7300)[:int(rate*duration)]
    y=np.tanh(1.65*y/max(abs(y)))*np.clip(t[:len(y)]*1200,0,1)*np.clip((duration-t[:len(y)])*10,0,1)
    with wave.open(str(out/(name+'.wav')),'wb') as dst:
        dst.setparams((1,2,rate,0,'NONE',''))
        dst.writeframes((y*peak*32767/max(abs(y))).astype('<i2').tobytes())
start()
stem('packet',0,.68,.43)
stem('contact',.027,.56,.81)
for k,p,g in [(.036,1890,.15),(.063,2340,.11),(.129,1672,.14),(.148,1711,.081),(.231,2107,.044)]:
    metal(k,p,g,.075)
    air(k,780,5400,g,.009)
save('Purse',.62,.13,.67)
start()
stem('crack',0,.61,.91)
metal(.012,378,.37,.52)
air(0,310,2700,.31,.042)
save('Tocsin',1.35,.39)
start()
stem('collapse',0,.75,.81)
stem('contact',.016,.57,1)
air(.016,58,439,.55,.16)
air(.005,590,4900,.36,.068)
metal(.019,154,.19,.21)
save('Bombard',1.25,.47)
start()
stem('draw',0,.74,.52)
stem('upheaval',.055,.77,.67)
metal(.134,219,.21,.63)
air(.018,370,2600,.12,.3,.09)
save('Vow',1.75,.57)
start()
stem('packet',0,.79,.63)
stem('draw',.025,.9,.36)
air(.023,180,960,.19,.073)
save('Ledger',.6,.1)
start()
stem('contact',0,.72,.92,1800)
air(.002,610,2600,.2,.021)
save('Latch',.27,.11)
start()
stem('contact',0,.82,.84)
stem('crack',.013,.91,.54)
air(.004,270,2300,.15,.054)
metal(.003,478,.073,.11)
save('Iron',.49,.21)

