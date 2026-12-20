"""Blender -b --factory-startup -P Authoring/Source/Titan/reel.py -- Library/<take>
Use the actual Unity frames, with an offline cue mix because the worker is muted.
"""
import bpy,sys,math,wave,struct
from pathlib import Path
take=Path(sys.argv[-1]).resolve()
assets=Path(__file__).resolve().parents[3]/'Assets'/'ChudSelect'
frames=sorted(take.glob('[0-9][0-9][0-9][0-9].png'))
ticks=[int(f.stem) for f in frames]
assert ticks==list(range(2,ticks[-1]+1,2)) and ticks[-1]>=1298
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
cue(390,take/'bell.wav',.23)
cue(472,fx/'imp_deep.mp3',.37)
cue(474,assets/'Resources/Titan/Rooks.wav',.2)
cue(558,take/'bell.wav',.32)
cue(600,assets/'Resources/Titan/Undertow.wav',.18)
cue(672,assets/'Resources/Titan/Bedrock.wav',.33)
cue(706,take/'bell.wav',.32)
cue(856,fx/'rwhoosh.mp3',.35)
cue(900,fx/'imp_deep.mp3',.62)
cue(900,assets/'Champions/rat/Resources/DanielFoley/crack.wav',.29)
cue(906,fx/'glass.mp3',.22)
cue(1054,fx/'rwhoosh.mp3',.31)
cue(1098,assets/'Frontend/Match/Resources/Clash/Anvil.wav',.64)
cue(1098,assets/'Resources/Titan/Strain.wav',.3)
cue(1154,fx/'whoosh_med.mp3',.21)
cue(1258,fx/'swish_soft.mp3',.18)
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
