"""Blender Python. Layer a falling boot resonance with delayed, detuned plate chatter."""
import numpy as np, wave
from pathlib import Path
rng=np.random.default_rng(2019)
for name,f in [('tread',67),('drive',48),('alloy',91)]:
 t=np.arange(24000)/48000
 x=np.sin(2*np.pi*(t*f+1.1*(1-np.exp(-54*t))))*np.exp(-19*t)
 x+=.16*rng.normal(size=len(t))*np.exp(-68*t)
 for i,delay in enumerate([.007,.041,.062]):
  u=np.maximum(0,t-delay)
  for k in [397,593,1017,1603,2861,4263]:
   x+=.125*np.sin(2*np.pi*k*u*rng.uniform(.94,1.06))*np.exp(-u*(14+k*.009))/(1+i*.47)
 x*=np.minimum(1,t*850)*np.minimum(1,(.5-t)*40)
 with wave.open(str(Path(__file__).parent/(name+'.wav')),'wb') as w:
  w.setparams((1,2,48000,0,'NONE',''))
  w.writeframes((np.tanh(x)*29200).astype('<i2').tobytes())
