"""Verify the authored Sloan audio assets and render an offline listening reel."""
from pathlib import Path
import hashlib
import wave
import numpy as np

root=Path(__file__).resolve().parents[3]
source=root/'Assets/ChudSelect/Champions/pickle/Resources'
out=root/'Docs/Champions/pickle/Previews/SwordSounds.wav'
out.parent.mkdir(parents=True,exist_ok=True)
rate=44100
sounds={}
hashes=set()
guids=set()
for path in sorted(source.rglob('*.wav')):
    if not path.stem.startswith(('Briar','Stillgrove')) and path.parent.name!='BriarAudio':continue
    meta=path.with_suffix('.wav.meta').read_text()
    guid=next(line for line in meta.splitlines() if line.startswith('guid: '))
    assert guid not in guids
    guids.add(guid)
    with wave.open(str(path),'rb') as wav:
        assert wav.getparams()[:3]==(1,2,rate)
        raw=wav.readframes(wav.getnframes())
    digest=hashlib.sha256(raw).hexdigest()
    assert digest not in hashes,path
    hashes.add(digest)
    pcm=np.frombuffer(raw,dtype='<i2')/32768.
    db=10*np.log10(np.mean(pcm*pcm))
    assert -33<db<-9 and np.max(np.abs(pcm))<.92,(path,db)
    if path.stem in ('BriarDrag','BriarSoil'):
        seam=abs(pcm[0]-pcm[-1])
        assert seam<.12 and seam<np.percentile(abs(np.diff(pcm)),99.9)
        print(path.stem,'loop seam',round(seam,5))
    else:
        assert abs(pcm[0])+abs(pcm[-1])<.002,path
    if path.stem.startswith(('Hit','Miss','BriarContact','BriarFracture')):
        # No stationary overtone should dominate the decay of a basalt swing.
        tail=pcm[int(.09*rate):]
        power=abs(np.fft.rfft(tail*np.hanning(len(tail))))**2
        freq=np.fft.rfftfreq(len(tail),1/rate)
        audible=power[(freq>400)&(freq<9000)]
        assert audible.max()/audible.sum()<.05,(path,audible.max()/audible.sum())
    sounds[path.stem]=pcm

assert len(sounds)>=36
assert len(sounds['StillgroveChime'])==3*rate
print('Verified',len(hashes),'distinct WAVs and import GUIDs')
mix=np.zeros(round(14.1*rate))
def cue(at,name,gain):
    pos=round(at*rate)
    v=sounds[name]*gain
    mix[pos:pos+len(v)]+=v

# Soil into stone with a soft-edged surface transition.
for name,dirt in [('BriarSoil',True),('BriarDrag',False)]:
    t=np.arange(len(sounds[name]))/rate
    edge=np.minimum(np.clip(t/.11,0,1),np.clip((2.54-t)/.2,0,1))
    u=np.clip((t-.94)/.53,0,1)
    cue(.05,name,.43*edge*np.sqrt(1-u if dirt else u))
for variant,at in [(1,2.86),(3,3.57),(6,4.34)]:
    cue(at,f'Miss{variant:02}',.39)
    cue(at+.14,f'Hit{variant:02}',.6)
    cue(at+.14,'BriarContact',.49)
cue(5.41,'StillgroveChime',.70)
for at in [8.72,9.12,9.45,9.73]:cue(at,'BriarStep',.38)
cue(9.89,'BriarRise',.56)
cue(10.43,'BriarFracture',.82)
cue(10.43,'BriarQuake',.57)
cue(11.57,'BriarRecall',.82)
mix=.91*np.tanh(mix*1.32)
with wave.open(str(out),'wb') as wav:
    wav.setparams((1,2,rate,0,'NONE',''))
    wav.writeframes(np.rint(mix*32767).astype('<i2').tobytes())
print('Preview',out,'peak',round(20*np.log10(abs(mix).max()),2),'dBFS')
