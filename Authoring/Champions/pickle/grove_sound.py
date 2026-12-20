"""Three-second Stillgrove ambience. Render with Blender's bundled Python."""
from pathlib import Path
import numpy as np
import wave

rate=44100
rng=np.random.default_rng(183455)
t=np.arange(3*rate)/rate
tau=2*np.pi

def band(freq, width):
    hz=np.fft.rfftfreq(t.size,1/rate)
    shape=np.exp(-.5*((hz-freq)/width)**2)*np.minimum(hz/90,1)
    data=np.fft.irfft(np.fft.rfft(rng.normal(size=t.size))*shape)
    return data/data.std()

# Wind under a canopy. Low gusts move through the crown first.
gust=.71+.19*np.sin(4.8*t)+.12*np.sin(7.3*t-.9)
v=.135*gust*band(212,143)+.071*np.roll(gust,4900)*band(690,408)
v+=.048*band(2740,1530)*np.clip(.28+.42*band(3.1,1.7)+.3*gust,0,1)
# A continuous breath with close beating overtones. No struck notes.
phase=tau*(112*t+.057*np.sin(3.25*t)+.011*np.sin(17*t))
breath=.86+.11*np.sin(3*t)+.03*band(5,1.7)
v+=breath*(.19*np.sin(phase)+.121*np.sin(phase*2)+.071*np.sin(phase*3.009))
v+=.069*np.sin(phase*2.017-.63)*np.sqrt(np.sin(np.pi*t/3).clip(0,1))
# Two different bird calls. Each bends continuously in pitch, with a faint
# delayed reflection and a breathy attack instead of a quantized melody.
def bird(start,length,pitches,gain):
    i=round(start*rate)
    n=round(length*rate)
    u=np.arange(n)/n
    freq=np.interp(u,np.linspace(0,1,len(pitches)),pitches)
    freq*=1+.011*np.sin(tau*length*28*u)+rng.normal(0,.006,n)
    p=tau*np.cumsum(freq)/rate
    chirp=gain*np.sin(np.pi*u)**1.3*(np.sin(p)+.079*np.sin(2.01*p))
    for lag,level in [(0,1),(.038,.19),(.097,.068)]:
        j=i+round(lag*rate)
        v[j:j+n]+=chirp*level

bird(.32,.17,[2130,2640,2890,2270,1860],.12)
bird(.536,.096,[2070,2530,2360,2100],.092)
bird(1.61,.21,[1670,2440,1790,2410,1540],.09)
for j in range(4):
    bird(1.89+.081*j,.065,[2050-j*75,1750-j*58,1580-j*92],.071-j*.01)
bird(2.48,.13,[2560,3020,2600,2220],.059)
v*=np.sin(np.pi*.5*np.clip(t/.22,0,1))**2*np.sin(np.pi*.5*np.clip((3-t)/.35,0,1))**2
pcm=np.rint(24200*np.tanh(1.4*v)).astype('<i2')
assert pcm[0]==pcm[-1]==0 and np.max(np.abs(pcm))<25000
with wave.open(str(Path(__file__).resolve().parents[3]/'Assets/ChudSelect/Champions/pickle/Resources/StillgroveChime.wav'),'wb') as stream:
    stream.setparams((1,2,rate,0,'NONE',''))
    stream.writeframes(pcm.tobytes())
print('Stillgrove',len(pcm)/rate,'s RMS',10*np.log10(np.mean((pcm/32768.)**2)))
