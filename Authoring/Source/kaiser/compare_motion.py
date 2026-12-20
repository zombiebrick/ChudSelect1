"""Compare two Unity reels at 60 Hz, followed by the same samples at half speed."""
import bpy,sys
from pathlib import Path
old,new=map(Path,sys.argv[-2:])
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
seq=sc.sequence_editor_create()
r=sc.render
r.resolution_x=1760
r.resolution_y=720
r.resolution_percentage=100
r.fps=60
r.use_sequencer=True
sc.view_settings.view_transform='Standard'
indices=list(range(417))
indices+=list(i for i in range(417) for _ in range(2))
sc.frame_start=1
sc.frame_end=len(indices)
def title(label,channel,lo,hi,x,y):
 s=seq.strips.new_effect(label,'TEXT',channel=channel,frame_start=lo,length=hi-lo)
 s.text=label;s.font_size=29;s.location=(x,y);s.use_shadow=True
 s.color=(1,.96,.82,1)
for i,take in enumerate((old,new)):
 frames=[take/f'{n:03d}.png' for n in indices]
 assert all(f.exists() for f in frames)
 strip=seq.strips.new_image(take.name,str(frames[0].resolve()),i+1,1)
 for f in frames[1:]:strip.elements.append(f.name)
 strip.frame_final_duration=len(indices)
 strip.crop.min_x=201;strip.crop.max_x=201
 strip.transform.offset_x=440*(2*i-1)
 title(('BEFORE','REVISED')[i],i+3,1,len(indices)+1,.25+.5*i,.056)
title('1×',6,1,418,.5,.056)
title('0.5×',6,418,len(indices)+1,.5,.056)
r.image_settings.media_type='VIDEO'
r.ffmpeg.format='MPEG4'
r.ffmpeg.codec='H264'
r.ffmpeg.constant_rate_factor='HIGH'
r.ffmpeg.audio_codec='NONE'
r.filepath=str((new/'Comparison.mp4').resolve())
bpy.ops.render.render(animation=True)
m=bpy.data.movieclips.load(r.filepath)
assert m.frame_duration==1251 and m.fps==60
print('PASS 1251 frames')
