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
scene.frame_start,scene.frame_end = 1,254
scene.view_settings.view_transform = 'Standard'
ed = scene.sequence_editor_create()
for prefix,offset,count in [('Ward',0,113),('Ritual',113,141)]:
    for i in range(count):
        path = folder / f'{prefix}Take{i:03}.png'
        assert path.exists(), path
        if i==0:
            strip = ed.strips.new_image(prefix,str(path),1,offset+1,fit_method='FIT')
        else:
            strip.elements.append(path.name)
    strip.frame_final_duration=count
# Offline cue preview. The background editor has no audio device.
assets=root/'Assets/ChudSelect'
audio=assets/'Champions/pickle/Resources'
def cue(name,tick,gain):
    if name.startswith('Grove'):path=assets/'Resources'/f'{name}.wav'
    elif name.startswith(('Lift','Miss','Ground')):path=audio/'BriarAudio'/f'{name}.wav'
    elif name=='Bass':path=assets/'Resources/RatAudio/imp_deep.mp3'
    else:path=audio/f'Briar{name}.wav'
    assert path.exists(),path
    ed.strips.new_sound(name,str(path),len(ed.strips),1+round(tick/2)).volume=gain
for name,gain in [('Wind',.21),('Birds',.085),('Wildlife',.032)]:cue('Grove'+name,0,gain)

cue('Bloom',0,.42)
cue('Rise',120,.44)
cue('Fracture',180,.65)
cue('Quake',180,.41)
for age,name,gain in [(32,'Miss01',.35),(44,'Plant',.53),(44,'Bass',.42),
                      (51,'Heart',.56),(73,'Heart',.5),(92,'Heart',.6),
                      (93,'Rise',.41),(111,'Fracture',.5),(144,'Quake',.64),
                      (144,'Bass',.43),(159,'Pull',.42),(163,'Heart',.58),
                      (184,'Bloom',.62)]:
    cue(name,226+round(age*276/216),gain)
scene.render.ffmpeg.audio_codec='AAC'
scene.render.image_settings.media_type = 'VIDEO'
scene.render.ffmpeg.format = 'MPEG4'
scene.render.ffmpeg.codec = 'H264'
scene.render.ffmpeg.constant_rate_factor = 'HIGH'
scene.render.filepath = str(root / 'Docs/Champions/pickle/Previews/SloanAwakening.mp4')
bpy.ops.render.render(animation=True)


