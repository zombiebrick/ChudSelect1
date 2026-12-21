"""Assemble paused 60 Hz worker capture and the isolated matching game cues at 30 fps."""
import bpy,sys
from pathlib import Path
take=Path(sys.argv[-1]).resolve()
frames=sorted(take.glob('????.png'))
assert len(frames)==210
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
seq=scene.sequence_editor_create()
r=scene.render
r.resolution_x=1280;r.resolution_y=720;r.resolution_percentage=100
r.fps=30;r.use_sequencer=True
scene.view_settings.view_transform='Standard'
scene.frame_start=1;scene.frame_end=len(frames)
clip=seq.strips.new_image('Supper',str(frames[0]),1,1)
for item in frames[1:]:clip.elements.append(item.name)
clip.frame_final_duration=len(frames)
sounds=Path(__file__).resolve().parents[3]/'Assets/ChudSelect/Champions/burger/Resources/Ben'
cues=[('Devour',16,.76),('Skid',22,.34),('Skid',125,.34),('Skid',158,.34)]
for i in range(4):cues.append(('Tommy'+str(i%3),172+9*i,.52))
for channel,(file,at,gain) in enumerate(cues,2):
 track=seq.strips.new_sound(file,str(sounds/(file+'.wav')),channel,at)
 track.volume=gain
r.image_settings.media_type='VIDEO'
r.ffmpeg.format='MPEG4';r.ffmpeg.codec='H264'
r.ffmpeg.constant_rate_factor='HIGH';r.ffmpeg.audio_codec='AAC'
r.filepath=str(take/'Supper.mp4')
bpy.ops.render.render(animation=True)
movie=bpy.data.movieclips.load(r.filepath)
assert movie.frame_duration==210 and movie.fps==30
print('PASS 210 frames at 30 fps')
