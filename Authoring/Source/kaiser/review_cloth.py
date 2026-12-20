"""Build a 30 fps review of idle and mantle movement from the muted worker captures."""
import bpy,sys,aud
from pathlib import Path
take=Path(sys.argv[-1]).resolve()
frames=sorted(take.glob('???.png'))
assert len(frames)==360
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
seq=scene.sequence_editor_create()
r=scene.render
r.resolution_x=1280
r.resolution_y=720
r.resolution_percentage=100
r.fps=30
r.use_sequencer=True
scene.view_settings.view_transform='Standard'
scene.frame_start=1
scene.frame_end=len(frames)
clip=seq.strips.new_image('Match',str(frames[0]),1,1)
for item in frames[1:]:clip.elements.append(item.name)
clip.frame_final_duration=len(frames)
r.image_settings.media_type='VIDEO'
r.ffmpeg.format='MPEG4'
r.ffmpeg.codec='H264'
r.ffmpeg.constant_rate_factor='HIGH'
r.ffmpeg.audio_codec='NONE'
r.filepath=str(take/'Mantle.mp4')
bpy.ops.render.render(animation=True)
movie=bpy.data.movieclips.load(r.filepath)
assert movie.frame_duration==360 and movie.fps==30
print('PASS 360 frames at 30 fps')


