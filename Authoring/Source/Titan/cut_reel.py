"""Blender -b --factory-startup -P Authoring/Source/Titan/cut_reel.py -- Library/CutFilm
Offline effects mix for muted Unity camera captures, two gameplay excerpts.
"""
from pathlib import Path
import bpy,sys
take=Path(sys.argv[-1]).resolve()
fx=Path(__file__).resolve().parents[3]/'Assets/ChudSelect/Resources/Titan'
frames=sorted(take.glob('[0-9][0-9][0-9][0-9].png'))
ticks=[int(f.stem) for f in frames]
assert ticks[0]==154 and ticks[-1]==646 and len(frames)==161 and all(y-x in (2,3) or (x,y)==(289,459) for x,y in zip(ticks,ticks[1:])),ticks
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
editor=scene.sequence_editor_create()
r=scene.render
r.resolution_x=1280
r.resolution_y=720
r.resolution_percentage=100
r.fps=30
r.use_sequencer=True
scene.view_settings.view_transform='Standard'
scene.frame_start=1
scene.frame_end=len(frames)
strip=editor.strips.new_image('Jade Vein',str(frames[0]),1,1)
for f in frames[1:]:strip.elements.append(f.name)
strip.frame_final_duration=len(frames)
def cue(t,name,gain):
    k=min(range(len(ticks)),key=lambda i:abs(ticks[i]-t))
    sound=editor.strips.new_sound(name,str(fx/(name+'.wav')),len(editor.strips)+1,k+1)
    sound.volume=gain
cue(154,'Vespers',.13)
for t in (195,237):
    cue(t,'Carapace',.39)
    cue(t,'Wound',.26)
cue(490,'Downdraft',.16)
cue(505,'Bedrock',.18)
cue(515,'Carapace',.31)
cue(515,'Sever',.55)
cue(570,'Bedrock',.25)
cue(594,'Sundering',.57)
cue(594,'Avalanche',.18)
r.image_settings.media_type='VIDEO'
r.ffmpeg.format='MPEG4'
r.ffmpeg.codec='H264'
r.ffmpeg.constant_rate_factor='HIGH'
r.ffmpeg.audio_codec='AAC'
r.filepath=str(take/'Sever.mp4')
bpy.ops.render.render(animation=True)
movie=bpy.data.movieclips.load(r.filepath)
assert movie.frame_duration==len(frames) and movie.fps==30
print('PASS',len(frames),'frames at 30fps')
