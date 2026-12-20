"""Encode the actual Unity movement test at its 60 Hz simulation pace."""
from pathlib import Path
import bpy

root = Path(__file__).resolve().parents[3]
folder = root / 'Library/AramReview/Library'
assert 'AirWhirl' in (folder / 'Aram.result').read_text()
scene = bpy.context.scene
scene.render.resolution_x, scene.render.resolution_y = 896, 504
scene.render.resolution_percentage = 100
scene.render.fps = 30
scene.frame_start, scene.frame_end = 1, 176
scene.view_settings.view_transform = 'Standard'
ed = scene.sequence_editor_create()
for i in range(scene.frame_end):
    image = folder / f'AramWhirl{i*2}.png'
    assert image.exists(), image
    ed.strips.new_image(image.stem, str(image), 1, i+1).frame_final_duration = 1
# Offline cue preview. The background editor has no audio device.
assets=root/'Assets/ChudSelect'
audio=assets/'Champions/pickle/Resources'
def cue(name,tick,gain):
    if name.startswith('Grove'):path=assets/'Resources'/f'{name}.wav'
    elif name.startswith(('Lift','Miss','Ground')):path=audio/'BriarAudio'/f'{name}.wav'
    elif name=='Bass':path=assets/'Resources/RatAudio/imp_deep.mp3'
    else:path=audio/f'Briar{name}.wav'
    assert path.exists(),path
    ed.strips.new_sound(name,str(path),len(ed.strips)-scene.frame_end+2,1+round(tick/2)).volume=gain
for name,gain in [('Wind',.21),('Birds',.085),('Wildlife',.032)]:cue('Grove'+name,0,gain)
cue('GroveJump',42,.34)
cue('GroveLand',85,.47)
cue('Miss01',87,.48)
cue('Miss01',109,.32)
cue('Miss01',118,.43)
cue('Lift02',151,.26)
cue('Miss01',163,.48)
cue('Miss01',188,.34)
cue('Contact',195,.38)
for i in range(3):cue('Fracture',195+i*4,.13)
cue('Lift01',218,.26)
cue('Miss01',240,.48)
cue('Rise',270,.36)
cue('Heart',270,.58)
cue('Miss01',311,.54)
cue('Quake',318,.58)
cue('Bass',318,.48)
cue('Fracture',318,.48)
scene.render.ffmpeg.audio_codec='AAC'
scene.render.image_settings.media_type = 'VIDEO'
scene.render.ffmpeg.format = 'MPEG4'
scene.render.ffmpeg.codec = 'H264'
scene.render.ffmpeg.constant_rate_factor = 'HIGH'
scene.render.filepath = str(root / 'Docs/Champions/pickle/Previews/SloanMomentum.mp4')
bpy.ops.render.render(animation=True)
