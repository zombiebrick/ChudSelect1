"""Original stereo field beds and jump foley. Run with Blender bundled Python."""
import numpy as np, wave
from pathlib import Path
root=Path(__file__).resolve().parents[3]/'Assets/ChudSelect/Resources'
rng=np.random.default_rng(710)
sr=24000
pi=np.pi
def clock(s):return np.arange(round(sr*s))/sr
def write(key,x):
    with wave.open(str(root/('Grove'+key+'.wav')),'wb') as w:
        w.setparams((1 if x.ndim==1 else 2,2,sr,0,'NONE',''))
        w.writeframes(np.asarray(x*(28100/np.max(abs(x))),dtype='<i2').tobytes())
def air(t,lo,hi):
    f=np.fft.rfftfreq(len(t),1/sr)
    y=np.fft.irfft(np.fft.rfft(rng.normal(size=len(t)))*np.exp(-(f/hi)**2-(lo/(f+.01))**2),n=len(t))
    return y/y.std()
t=clock(17)
def canopy(a):
    sway=2*pi*t/17
    return air(t,90,410)*(.62+.21*np.sin(sway*3+a)) + air(t,600,3800)*(.26+.13*np.cos(sway*5+a)+.06*np.sin(sway*15))
write('Wind',np.stack([canopy(0),canopy(.55)],1))
for insect,dur in [(False,23),(True,19)]:
    out=np.zeros((sr*dur,2))
    for start in (np.arange(.3,dur-1.3,.87) if insect else [.2,2.4,6,11.3,13.2,18.8,21]):
        side=rng.uniform(.1,.9)
        amp=rng.uniform(.22,.85)*np.sqrt([side,1-side])
        f=rng.uniform(3900,4750) if insect else rng.uniform(1430,2610)
        for j in range(rng.integers(3,8) if insect else rng.integers(2,5)):
            t=clock(.062 if insect else rng.uniform(.075,.245))
            u=t/t[-1]
            hz=f*(1+.016*np.sin(t*315) if insect else rng.uniform(.89,1.15)+rng.uniform(-.21,.32)*u+.18*np.sin(pi*u)+.02*np.sin(141*t))
            phase=2*pi*np.cumsum(hz)/sr
            call=(np.sin(phase)+.1*np.sin(phase*2))*np.sin(u*pi)**2
            i=int(start*sr)
            out[i:i+len(t)]+=call[:,None]*amp
            start+=t[-1]+rng.uniform(.018,.051)
    write('Wildlife' if insect else 'Birds',out)
for land in (True,False):
    t=clock(.51)
    x=.6*air(t,110,520)*np.exp(-16*t)+.3*air(t,600,5000)*np.exp(-26*t)
    x+=np.sin(2*pi*(57*t-.8*np.exp(-t*80)))*np.exp(-10*t)*(1 if land else .44)
    x+=air(t,540,2400)*.17*np.exp(-((t-.105)/.06)**2)
    write('Land' if land else 'Jump',x*(1-np.exp(-620*t))*np.minimum(1,(.51-t)*15))
