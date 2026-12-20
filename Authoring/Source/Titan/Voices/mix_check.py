"""Run with py mix_check.py after rebuilding cues or changing the reel timing."""
from pathlib import Path
import array, math, re, wave
here=Path(__file__).resolve().parent
game=here.parents[3]/'Assets/ChudSelect'
reel=(here.parent/'reel.py').read_text(encoding="utf8")
compile(reel,'reel.py','exec')
runtime=(game/'Frontend/Match/TitanImpact.cs').read_text(encoding="utf8")
sounds={}
for name in re.findall(r'Resources.Load<AudioClip>\("Titan/(\w+)"\)',runtime):
    path=game/'Resources/Titan'/(name+'.wav')
    assert path.with_suffix('.wav.meta').exists()
    with wave.open(str(path),'rb') as w:
        assert (w.getframerate(),w.getnchannels(),w.getsampwidth())==(32000,2,2)
        sounds[name]=array.array('h',w.readframes(w.getnframes()))
assert len(sounds)==15 and {"Wound","Sever"} <= sounds.keys()
def check(duration,flag):
    mix=array.array('f',[0])*round(64000*duration/60)
    def cue(t,name,gain):
        assert t<=duration and t%2==0
        start=2*round(32000*(t-2)/60)
        for i,v in enumerate(sounds[name][:len(mix)-start]):
            mix[start+i]+=v*gain/32768
    for t in range(2,duration+1,600):cue(t,'Vespers',.15)
    common,branches=reel.split("if '1148 block'")
    catch,slam=branches.split("else:")
    source=common+(catch if flag else slam)
    for t,name,g in re.findall(r"^ *cue\((\d+),'(\w+)',([\d.]+)\)",source,re.M):
        cue(int(t),name,float(g))
    peak=max(map(abs,mix))
    print(duration,len(sounds),'cues, peak %.2f dBFS, RMS %.2f dBFS'%(20*math.log10(peak),10*math.log10(sum(v*v for v in mix)/len(mix))))
    assert .4<peak<.96
check(1298,True)
check(1558,False)
