"""Blender -b --factory-startup -P Authoring/Source/Titan/reel.py -- Library/<take>
Use the actual Unity frames, with an offline cue mix because the worker is muted.
"""
import bpy,sys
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
fx=assets/'Resources/Titan'
def cue(key,name,gain):
    path=fx/(name+'.wav')
    strip=seq.strips.new_sound(name,str(path),len(seq.strips)+1,ticks.index(key)+1)
    strip.volume=gain
# Procession take. The muted worker exports pixels only, so contacts are spotted by frame.
for t in range(2,ticks[-1]+1,600):cue(t,'Vespers',.15)
cue(390,'Toll',.23)
cue(472,'Bedrock',.42)
cue(474,'Rooks',.2)
cue(558,'Toll',.32)
cue(600,'Undertow',.18)
cue(672,'Bedrock',.33)
cue(706,'Toll',.32)
cue(856,'Downdraft',.35)
cue(884,'Downdraft',.28)
cue(900,'Avalanche',.34)
cue(900,'Sundering',.78)
cue(912,'Bedrock',.19)
cue(1054,'Downdraft',.35)
cue(1082,'Downdraft',.28)
cue(1088,'Undertow',.18)
cue(1098,'Bedrock',.34)
if '1148 block' in (take/'timeline.txt').read_text(encoding='utf-8-sig'):
    cue(1098,'Strain',.3)
    cue(1098,'Pincer',.41)
    cue(1258,'Pincer',.41)
else:
    cue(1098,'Sundering',.60)
    cue(1098,'Avalanche',.23)
    cue(1172,'Pincer',.41)
    cue(1308,'Downdraft',.31)
    cue(1336,'Downdraft',.27)
    cue(1352,'Sundering',.63)
    cue(1352,'Bedrock',.29)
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
