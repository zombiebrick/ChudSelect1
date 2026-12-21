"""12 fps Game View capture. Restore only the submitted track and authored bell in the offline edit."""
import bpy,sys
from pathlib import Path
take=Path(sys.argv[-1]).resolve()
frames=sorted(take.glob('????.png'))
assert len(frames)==120
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
seq=scene.sequence_editor_create()
r=scene.render
r.resolution_x=1280;r.resolution_y=720;r.resolution_percentage=100
r.fps=12;r.use_sequencer=True
scene.view_settings.view_transform='Standard'
scene.frame_start=1;scene.frame_end=len(frames)
clip=seq.strips.new_image('Ben',str(frames[0]),1,1)
for item in frames[1:]:clip.elements.append(item.name)
clip.frame_final_duration=len(frames)
clip.transform.scale_x=clip.transform.scale_y=1280/clip.elements[0].orig_width
sounds=Path(__file__).resolve().parents[3]/'Assets/ChudSelect/Champions/burger/Resources/Ben'
for channel,(file,at,gain) in enumerate([('Maximum.mp3',16,.5),('Toll.wav',49,.83)],2):
 track=seq.strips.new_sound(file,str(sounds/file),channel,at)
 track.volume=gain
r.image_settings.media_type='VIDEO'
r.ffmpeg.format='MPEG4';r.ffmpeg.codec='H264'
r.ffmpeg.constant_rate_factor='HIGH';r.ffmpeg.audio_codec='AAC'
r.filepath=str(take/'Showtime.mp4')
bpy.ops.render.render(animation=True)
movie=bpy.data.movieclips.load(r.filepath)
assert movie.frame_duration==120 and movie.fps==12
print('PASS 120 frames at 12 fps')
