"""Muted Blender authoring. Pass the user supplied hardstyle mp3 after --."""
from pathlib import Path
import aud, numpy as np, sys, wave
root=Path(__file__).resolve().parents[3]/'Assets/ChudSelect/Champions/kaiser/Resources/Kaiser'
music=aud.Sound.file(sys.argv[sys.argv.index('--')+1])
sr=int(music.specs[0])
assert sr==48000
mono=music.data().mean(axis=1).astype(float)
period=60/145
start=round(11.041*sr)
hits=[start+round((2.2+i*period)*sr) for i in range(8)]
for i,n in enumerate(hits):
    # Detect the attack within 1 ms on the second difference (treble click).
    energy=np.mean(np.diff(mono[n-96:n+96].reshape(4,48),n=2,axis=1)**2,axis=1)
    assert max(energy[2:])>4*max(energy[:2])
    print(i+1,round((n-start)/sr,6),round((n-start)*60/sr))

def clip(name,x,peak,attack,release):
    t=np.arange(len(x))/sr
    env=np.sin(np.minimum(1,t/attack)*np.pi/2)**2*np.sin(np.minimum(1,t[::-1]/release)*np.pi/2)**2
    x=(x-np.average(x,weights=env))*env
    x=x*(peak/np.max(abs(x)))
    pcm=np.rint(x*32767).astype('<i2')
    assert pcm[0]==pcm[-1]==0 and abs(pcm.mean())<1 and np.isfinite(x).all()
    print(name,len(pcm),round(20*np.log10(peak),2),round(10*np.log10(np.mean(x*x)),2))
    with wave.open(str(root/(name+'.wav')),'wb') as w:
        w.setparams((1,2,sr,0,'NONE',''))
        w.writeframes(pcm.tobytes())

clip('drop',mono[start:start+round(5.50*sr)],.76,.042,.30)
# Keep common percussion, suppress non-repeating musical phrases and cut before the offbeat hat.
drums=np.median([mono[n-24:n-24+9600] for n in hits],axis=0)
assert np.max(abs(drums))>.4
clip('kick',drums,.86,.0005,.080)
