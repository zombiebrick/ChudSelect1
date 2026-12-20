from pathlib import Path
import aud,wave,numpy as np
folder=Path(__file__).resolve().parent
for key in ('Blip2','Crunch'):
    x=aud.Sound.file(str(folder/'Foley'/(key+'.mp3'))).resample(44100,True).data().mean(axis=1)
    print(key,len(x)/44100,np.where(abs(x)>.12*max(abs(x)))[0][0]/44100)
    with wave.open(str(folder/(key+'.wav')),'wb') as w:
        w.setparams((1,2,44100,0,'NONE',''))
        w.writeframes((x*31000/max(abs(x))).astype('<i2').tobytes())
