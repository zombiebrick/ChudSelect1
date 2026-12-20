"""Bounce a short double steel pick in Blender's Python, 48 kHz mono."""
from pathlib import Path
import wave
import numpy as np

out=Path(__file__).resolve().parents[2]/'Assets/ChudSelect/Frontend/Match/Resources/Clash/Glint.wav'
t=np.arange(6240)/48000
mix=np.zeros_like(t)
rng=np.random.default_rng(2917)
for delay,base,amp in [(0,1210,.72),(.023,1775,1)]:
    x=np.maximum(0,t-delay)
    attack=1-np.exp(-x*1600)
    for ratio,level,decay in [(1,.55,36),(1.47,.29,45),(2.19,.14,57),(3.17,.09,76)]:
        phase=2*np.pi*base*ratio*(x-.0011*(1-np.exp(-100*x)))
        mix+=amp*level*attack*np.sin(phase)*np.exp(-decay*x)
    noise=np.diff(rng.normal(size=len(t)+1))
    mix+=amp*.16*attack*noise*np.exp(-220*x)
mix*=np.minimum(1,(.13-t)/.022)
mix*=.78/max(abs(mix))
assert np.isfinite(mix).all() and .05<np.sqrt(np.mean(mix**2))<.25
with wave.open(str(out),'wb') as f:
    f.setparams((1,2,48000,0,'NONE','NONE'))
    f.writeframes((32767*mix).astype('<i2').tobytes())
print('Glint 130 ms',len(mix),'samples',max(abs(mix)))
