"""Blender -b --factory-startup -P Authoring/Source/Titan/reel.py -- Library/<take>
Use the actual Unity frames, with an offline cue mix because the worker is muted.
"""
import bpy,sys,math,wave,struct
from pathlib import Path
take=Path(sys.argv[-1]).resolve()
assets=Path(__file__).resolve().parents[3]/'Assets'/'ChudSelect'
frames=sorted(take.glob('[0-9][0-9][0-9][0-9].png'))
ticks=[int(f.stem) for f in frames]
ride=ticks[0]==212
if ride:
    assert ticks==list(range(212,571,2))+list(range(680,1225,2))
else:
    assert ticks[:292]==list(range(158,423,2))+list(range(500,661,2))+list(range(886,1041,2))
    if len(ticks)>292:assert ticks[292:]==list(range(1042,1987,2))
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
seq=s.sequence_editor_create()
r=s.render
r.resolution_x=1280
r.resolution_y=720
r.resolution_percentage=100
r.fps=30
r.use_sequencer=True
s.view_settings.view_transform='Standard'
s.frame_start=1
s.frame_end=len(frames)
clip=seq.strips.new_image('Hunt',str(frames[0]),1,1)
for f in frames[1:]:clip.elements.append(f.name)
clip.frame_final_duration=len(frames)
with wave.open(str(take/'bell.wav'),'wb') as bell:
    bell.setparams((1,2,22050,0,'NONE',''))
    samples=[]
    for i in range(4*22050):
        t=i/22050
        v=sum(gain*math.sin(2*math.pi*f*t)*math.exp(-d*t) for gain,f,d in
              [(.19,132,.86),(.28,263,.86),(.12,264.3,.86),(.17,317,1.7),(.11,397,1.7),(.12,531,4.7),(.09,749,4.7)])
        samples.append(int(v*min(1,t*200,(4-t)*3)*25000))
    bell.writeframes(struct.pack('<%dh'%len(samples),*samples))
def cue(key,path,gain):
    strip=seq.strips.new_sound(path.stem,str(path),len(seq.strips)+1,ticks.index(key)+1)
    strip.volume=gain
fx=assets/'Resources/RatAudio'
if ride:
    cue(346,take/'bell.wav',.49)
    cue(406,fx/'rumble.mp3',.19)
    cue(496,fx/'rwhoosh.mp3',.23)
    cue(540,fx/'imp_deep.mp3',.58)
    cue(540,assets/'Champions/rat/Resources/DanielFoley/crack.wav',.32)
    cue(546,fx/'glass.mp3',.22)
    cue(694,fx/'rwhoosh.mp3',.21)
    cue(738,assets/'Frontend/Match/Resources/Clash/Anvil.wav',.63)
    cue(794,fx/'whoosh_med.mp3',.21)
    cue(840,fx/'whoosh_slow.mp3',.28)
    cue(876,fx/'rumble_short.mp3',.17)
    cue(928,take/'bell.wav',.2)
    cue(940,fx/'glass.mp3',.29)
    cue(940,fx/'imp_deep.mp3',.49)
    cue(996,fx/'rwhoosh.mp3',.32)
    cue(1032,fx/'whoosh_med.mp3',.19)
    cue(1068,fx/'imp_med.mp3',.29)
    cue(1142,fx/'rwhoosh.mp3',.25)
    cue(1186,fx/'imp_deep.mp3',.71)
    cue(1186,assets/'Champions/rat/Resources/DanielFoley/crack.wav',.32)
    cue(1198,fx/'rumble_short.mp3',.28)
else:
    cue(166,take/'bell.wav',.52)
    cue(360,fx/'imp_deep.mp3',.54)
    cue(360,assets/'Champions/rat/Resources/DanielFoley/crack.wav',.28)
    cue(364,fx/'glass.mp3',.15)
    for tick in (360,558,940):
        cue(tick-44,fx/'rwhoosh.mp3',.18)
        if tick>360:
            cue(tick,assets/'Frontend/Match/Resources/Clash/Anvil.wav',.65)
            cue(tick+56,fx/'rwhoosh.mp3',.17)
    if len(ticks)>292:
        # Extended Daniel take. Cue timing follows the captured guard and destruction beats.
        for tick in (1322,1678):
            cue(tick-44,fx/'rwhoosh.mp3',.18)
            cue(tick,assets/'Frontend/Match/Resources/Clash/Anvil.wav',.52)
            cue(tick+56,fx/'whoosh_med.mp3',.17)
        for tick in (1422,1766):
            cue(tick,fx/'imp_deep.mp3',.42)
            cue(tick+6,assets/'Champions/rat/Resources/DanielFoley/crack.wav',.23)
            cue(tick+18,fx/'glass.mp3',.14)
            cue(tick+34,fx/'rumble_short.mp3',.28)
        for tick in (1054,1090,1142,1178,1424,1464,1518,1560,1770,1810,1852):
            cue(tick-8,fx/'swish_soft.mp3',.14)
            cue(tick,fx/'imp_med.mp3',.19)
        cue(1858,take/'bell.wav',.43)
r.image_settings.media_type='VIDEO'
r.ffmpeg.format='MPEG4'
r.ffmpeg.codec='H264'
r.ffmpeg.constant_rate_factor='HIGH'
r.ffmpeg.audio_codec='AAC'
r.filepath=str(take/'Hunt.mp4')
bpy.ops.render.render(animation=True)
movie=bpy.data.movieclips.load(r.filepath)
assert movie.frame_duration==len(frames) and movie.fps==30
print('PASS',len(frames),'frames at 30fps')
