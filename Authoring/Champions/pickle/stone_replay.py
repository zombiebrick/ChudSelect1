"""Assemble the 60 Hz StoneCheck review at 30 fps, with offline cues."""
from pathlib import Path
import bpy
root=Path(__file__).resolve().parents[3]
d=root/'Library/BriarReview/Library'
assert 'errors 0 PASS' in (d/'Stone.result').read_text()
s=bpy.context.scene
s.render.resolution_x=960
s.render.resolution_y=540
s.render.resolution_percentage=100
s.render.fps=30
s.frame_start=1
s.view_settings.view_transform='Standard'
ed=s.sequence_editor_create()
for tick in range(2,740,2):
    p=d/f'Stone{tick}.png'
    assert p.exists()
    ed.strips.new_image(p.stem,str(p),1,tick//2).frame_final_duration=1
s.frame_end=369
s.render.image_settings.media_type='VIDEO'
s.render.ffmpeg.format='MPEG4'
s.render.ffmpeg.codec='H264'
s.render.ffmpeg.audio_codec='AAC'
s.render.ffmpeg.constant_rate_factor='HIGH'
sounds=[(68,'Sweep'),(78,'Plant'),(107,'Sweep'),(118,'Sweep'),(176,'Quake'),(177,'Fracture'),
    (216,'Sweep'),(246,'Sweep'),(280,'Sweep'),(500,'Fracture'),(526,'Pull'),(554,'Fracture'),
    (554,'Quake'),(561,'Pull'),(606,'Quake'),(616,'Rise'),(646,'Pull'),(655,'Fracture'),(655,'Quake'),(707,'Pull'),(714,'Fracture')]
for channel,(tick,name) in enumerate(sounds,2):
    p=root/'Assets/ChudSelect/Champions/pickle/Resources'/f'Briar{name}.wav'
    ed.strips.new_sound(name,str(p),channel,tick//2).volume=.55
s.render.filepath=str(root/'Docs/Champions/pickle/Previews/Stonecast.mp4')
bpy.ops.render.render(animation=True)