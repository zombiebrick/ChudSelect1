"""Assemble Unity Play frames and an offline cue mix. Run after FILM_SLOAN."""
from pathlib import Path
import bpy

root = Path(__file__).resolve().parents[3]
folder = root / 'Library/AramReview/Library'
assert 'Grown' in (folder/'Aram.result').read_text()
scene = bpy.context.scene
scene.render.resolution_x, scene.render.resolution_y = 1280,720
scene.render.resolution_percentage = 100
scene.render.fps = 30

scene.frame_start,scene.frame_end=1,454
scene.view_settings.view_transform='Standard'
ed=scene.sequence_editor_create()
for i in range(scene.frame_end):
    path=folder/f'AramAwake{i:03}.png'
    assert path.is_file(),path
    if i==0:
        strip=ed.strips.new_image('Warden',str(path),1,1,fit_method='FIT')
    else:
        strip.elements.append(path.name)
strip.frame_final_duration=scene.frame_end
audio=root/'Authoring/Build/pickle'
sounds=root/'Assets/ChudSelect/Champions/pickle/Resources/BriarAudio'
def cue(path,frame,level):
    assert path.exists(),path
    ed.strips.new_sound(path.stem,str(path),len(ed.strips)+1,frame+1).volume=level
cue(audio/'WardenRitual.wav',0,.94)
cue(audio/'WardenReturn.wav',330,.91)
cue(root/'Assets/ChudSelect/Resources/GroveWind.wav',0,.12)
for first,index in [(211,1),(244,2)]:
    cue(sounds/'WardenLimb.wav',first,.28)
    cue(sounds/'WardenSwing.wav',first+9,.4)
    cue(sounds/f'WardenFist{index}.wav',first+15,.77)
cue(sounds/'WardenLimb.wav',277,.45)
cue(sounds/'WardenSwing.wav',293,.56)
cue(sounds/'WardenBreak.wav',300,.82)
scene.render.ffmpeg.audio_codec='AAC'
scene.render.image_settings.media_type='VIDEO'
scene.render.ffmpeg.format='MPEG4'
scene.render.ffmpeg.codec='H264'
scene.render.ffmpeg.constant_rate_factor='HIGH'
scene.render.filepath=str(root/'Docs/Champions/pickle/Previews/WardenRitual.mp4')
bpy.ops.render.render(animation=True)
