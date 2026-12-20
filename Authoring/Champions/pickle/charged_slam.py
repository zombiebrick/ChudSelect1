"""Render one replaceable, dry charged-auto impact from the project's stone and bass sources."""
from pathlib import Path
import aud, wave, numpy as np
base=Path(__file__).resolve().parents[3]/'Assets/ChudSelect'
out=base/'Champions/pickle/Resources/BriarAudio/ChargedSlam.wav'
rate=48000
t=np.arange(72000)/rate
mix=np.zeros_like(t)
for name,gain,pitch,delay in [
    ('Champions/pickle/Resources/BriarContact.wav',.35,.72,.0),
    ('Champions/rat/Resources/DanielFoley/collapse.wav',.47,.77,.013),
    ('Resources/RatAudio/imp_deep.mp3',.6,.74,.006),
    ('Champions/pickle/Resources/BriarFracture.wav',.18,.67,.065)]:
    x=aud.Sound(str(base/name)).resample(rate,True).cache().data().mean(axis=1)
    x=x[np.argmax(abs(x)>.025):]
    mix+=gain*np.interp((t-delay)*pitch*rate,np.arange(len(x)),x,left=0,right=0)
mix+=.29*np.sin(2*np.pi*(42*t-.95*np.exp(-t*85)))*np.exp(-8*t)
mix=np.tanh(mix*1.48)*np.minimum(1,t*1500)*np.clip((1.5-t)*3,0,1)
with wave.open(str(out),'wb') as w:
    w.setparams((1,2,rate,0,'NONE',''))
    w.writeframes(np.asarray(mix*29200/np.max(abs(mix)),dtype='<i2').tobytes())
print(out)
