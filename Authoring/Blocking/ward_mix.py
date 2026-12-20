"""Run in Blender after clash_mix.py. Preserve the exact sword masters."""
from pathlib import Path
import numpy as np
import wave

out=Path(__file__).resolve().parents[2]/'Assets/ChudSelect/Frontend/Match/Resources/Clash'
rate=48000
contact=.175
release=.9625
for label in ['Teeth','Swing','Anvil']:
    with wave.open(str(out/(label+'.wav')),'rb') as src:
        assert src.getparams()[:4]==(2,2,rate,60000)
        raw=np.frombuffer(src.readframes(60000),dtype='<i2').reshape(-1,2)/32768.
    time=np.arange(len(raw))/rate
    # Keep the physical low end and transients, damp the metal and rasp.
    smooth=np.column_stack([np.convolve(track,np.hanning(49)/24,'same') for track in raw.T])
    body=smooth+.32*(raw-smooth)
    phase=np.maximum(time-contact,0)
    free=np.maximum(time-release,0)
    surges=sum(np.exp(-((time-1.25*t)/.087)**2) for t in [.31,.49,.66])
    envelope=(1-np.exp(-phase*170))*(.42+.58*np.exp(-phase*7)+.19*surges)*np.exp(-free*17)
    # Glassy fifths stretch under pressure, resolve up an octave on release.
    for i,(hz,volume) in enumerate([(293.66,.082),(440,.052),(587.33,.061),(1174.66,.034),(1760,.018)]):
        for ch in range(2):
            pitch=hz*(1+(ch-.5)*.005-.012*surges)
            tone=np.sin(2*np.pi*np.cumsum(pitch)/rate+i)
            bell=np.sin(2*np.pi*free*hz*2)
            body[:,ch]+=volume*(envelope*tone+bell*np.exp(-free*9))
    # A short diffuse reflection trails each pulse. No circular wrap.
    for delay in [.024,.053,.101]:
        offset=round(delay*rate)
        body[offset:]+=body[:-offset,::-1]*.076
    body*=np.clip((1.25-time)/.072,0,1)[:,None]
    body*=.72/np.max(abs(body))
    peak=np.argmax(np.max(abs(body),axis=1))/rate
    rms=10*np.log10(np.mean(body**2))
    assert contact<=peak<contact+.14 and np.isfinite(body).all() and -21<rms<-14
    print(label,round(peak,4),'s',round(rms,2),'dBFS RMS')
    with wave.open(str(out/('Ward'+label+'.wav')),'wb') as target:
        target.setparams((2,2,rate,0,'NONE','NONE'))
        target.writeframes((body*32767).astype('<i2').tobytes())
