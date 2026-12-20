"""Run in Blender 5.3, background mode. Render the three 1.25 s in-world weapon clashes."""
from pathlib import Path
import wave
import aud
import numpy as np

project=Path(__file__).resolve().parents[2]
assets=project/'Assets/ChudSelect'
out=assets/'Frontend/Match/Resources/Clash'
sources={'guard':'Champions/pickle/Resources/BriarAudio/Bank04','rat':'Champions/rat/Resources/DanielFoley','iron':'Frontend/Match/Resources/ParishFoley',
         'king':'Champions/kaiser/Resources/Kaiser','hit':'Resources/RatAudio'}
rate=48000
contact=.14*1.25
release=.77*1.25
surges=np.array([.31,.49,.66])*1.25
n=int(rate*1.25)
time=np.arange(n)/rate

def place(x,start,gain,pan=0):
    i=round(start*rate)
    size=min(n-i,len(x))
    stereo[i:i+size]+=x[:size,None]*gain*np.sqrt([1-pan,1+pan])

def layer(group,file,start,gain,pitch=1,pan=0):
    path=assets/sources[group]/file
    x=aud.Sound(str(path)).resample(rate,True).rechannel(1).data().ravel()
    x=x/max(.01,np.max(abs(x)))
    place(np.interp(np.arange(0,len(x),pitch),np.arange(len(x)),x),start,gain,pan)

for index,label in enumerate(['Teeth','Swing','Anvil']):
    stereo=np.zeros((n,2))
    rng=np.random.default_rng(254+index)
    bite=index==0
    heavy=index==2
    # Reverse the attack's own iron tail into a short pocket of silence.
    data=aud.Sound(str(assets/sources['iron']/'Iron.wav')).resample(rate,True).rechannel(1).data().ravel()
    place(data[:round(.142*rate)][::-1],.003,.17,-.2)
    layer('rat','draw.wav',0,.21,.87,.13)
    if bite:
        layer('rat','rasp.wav',.02,.20,1.04,.31)
        layer('rat','bite.wav',contact,.64,.94)
        layer('hit','snap.mp3',contact+.018,.36,1.1,.12)
    else:
        layer('king','sweep.wav',.006,.30,.72 if heavy else .89,.29)
        layer('king','strike.wav',contact,.41,.72 if heavy else .91)
    layer('iron','Iron.wav',contact,.42,1.13 if bite else .82)
    layer('hit','imp_deep.mp3',contact+.009,.56 if heavy else .36,.92)
    # Pan the guard left and the opposing effort right. First the defender
    # braces, then the attacker bears down before one last push back.
    layer('guard','Effort.wav',surges[0]-.075,.30,.87,-.44)
    if bite:
        layer('rat','rasp2.wav',surges[1]-.105,.32,.80,.48)
    else:
        layer('guard','Heave.wav',surges[1]-.17,.31,1.19 if heavy else 1.35,.48)
    layer('guard','Stretch.wav',surges[2]-.155,.21,1.25,-.36)
    # A friction bed with irregular stick-slip. The blade's high overtones
    # bend under pressure as each scrape travels across the contact patch.
    drag=aud.Sound(str(assets/sources['guard']/'Drag.wav')).resample(rate,True).rechannel(1).data().ravel()
    pressure=sum(np.exp(-((time-s)/.095)**2) for s in surges)
    friction=np.clip((time-contact-.045)/.14,0,1)*np.clip((release-time)/.05,0,1)
    rate_curve=46+pressure*45+11*np.sin(28*time)+rng.normal(0,7,n)
    phase=np.cumsum(rate_curve)*2*np.pi/rate
    catch=np.clip(.5+.52*np.sin(phase),0,1)**3
    pressure=friction*(.20+.65*pressure+.12*np.sin(time*29))
    grind=pressure*(.42+.58*catch)
    place(drag[:n]/np.max(abs(drag))*grind[:len(drag)],0,.32,-.17)
    for harmonic,hz in enumerate([515,1367,2780]):
        hz*=[1.24,1,.85][index]
        motion=hz*(1+.048*pressure+.011*np.sin(time*41))
        ring=np.sin(np.cumsum(motion)*2*np.pi/rate+catch*.47)
        place(ring*grind,0,.055/(1+.5*harmonic),(-1)**harmonic*.25)
    for s in surges:
        for _ in range(9):
            k=np.arange(3200)/rate
            hz=rng.uniform(1250,4400)
            place(np.sin(k*2*np.pi*hz)*np.exp(-k*84),s+rng.uniform(0,.08),.042,rng.uniform(-.5,.5))
    layer('iron','Iron.wav',release+.014,.19,1.72,.16)
    layer('iron','Iron.wav',release,.32,1.31,-.15)
    layer('hit','imp_med.mp3',release,.24,1.08)
    # Fast descending chest transient and an inharmonic steel resonance.
    t=time[:rate]
    pitch=[79,68,54][index]
    fundamental=pitch*t+3.4*(1-np.exp(-43*t))
    place(np.sin(2*np.pi*fundamental)*np.exp(-12*t),contact,.51 if heavy else .39)
    for j,ratio in enumerate([1,1.435,2.31,3.28,4.76]):
        hz=[820,615,436][index]*ratio
        tone=np.sin(2*np.pi*hz*t)*np.exp(-(4+j)*t)
        place(tone,contact+.006,.112/(1+j*.4),(-1)**j*.25)
    for i in range(10):
        hz=rng.uniform(1350,4200)
        chip=np.sin(hz*2*np.pi*t)*np.exp(-rng.uniform(29,73)*t)
        place(chip,contact+rng.uniform(.10,.55),.037,rng.uniform(-.72,.72))
    layer('hit','swish_soft.mp3',release+.01,.25,1.02,.28)
    for dt,level in [(.037,.14),(.081,.11),(.164,.056)]:
        delay=int(dt*rate)
        stereo[delay:]+=level*stereo[:-delay,::-1]
    stereo*=np.minimum(1,np.minimum(time/.006,(1.25-time)/.16))[:,None]
    stereo=np.tanh(stereo*1.52)
    stereo*=.72/np.max(abs(stereo))
    peak=np.argmax(np.max(abs(stereo),axis=1))/rate
    regions=[(0,contact),(contact,.45),(.45,release),(release,1.25)]
    levels=[round(10*np.log10(np.mean(stereo[round(a*rate):round(b*rate)]**2)),2) for a,b in regions]
    print('RMS approach / impact / grind / release',levels)
    assert contact<=peak<=contact+.13 and np.isfinite(stereo).all()
    assert levels[1]==max(levels) and min(levels[2:])>-32
    print(label,'peak time',round(peak,4),'peak dBFS',round(20*np.log10(np.max(abs(stereo))),2),
          'RMS dBFS',round(10*np.log10(np.mean(stereo**2)),2))
    with wave.open(str(out/(label+'.wav')),'wb') as file:
        file.setparams((2,2,rate,0,'NONE','NONE'))
        file.writeframes((stereo*32767).astype('<i2').tobytes())

