import bpy,aud,sys,numpy as np
from pathlib import Path
p=Path(sys.argv[-1]).resolve()
movie=bpy.data.movieclips.load(str(p))
print('video size',list(movie.size),'frames',movie.frame_duration,'fps',movie.fps)
assert list(movie.size)==[1280,720] and movie.frame_duration in (180,216,225) and movie.fps==30
interval=movie.frame_duration//3*1600
a=aud.Sound(str(p)).resample(48000,True).data()
assert np.isfinite(a).all() and a.shape[1]==2 and abs(len(a)-interval*3)<2880
for i in range(3):
    clip=a[interval*i:interval*(i+1)]
    peak=np.abs(clip).max()
    time=np.abs(clip).max(axis=1).argmax()/48000
    print(i,round(20*np.log10(peak),2),time)
    if movie.frame_duration==180:
        onset=[6,2,5][i]*1600
        assert np.max(np.abs(clip[onset:onset+4800]))>.1
    elif movie.frame_duration==225:
        onset=[13,2,5][i]*1600
        assert np.max(np.abs(clip[onset:onset+4800]))>.1
        time-=.1
    assert .72<time<.84 and peak<1
