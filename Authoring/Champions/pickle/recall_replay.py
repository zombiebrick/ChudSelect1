"""Assemble the 60 Hz RecallCheck review at 30 fps, with offline cues."""
from pathlib import Path
import bpy
root=Path(__file__).resolve().parents[3]
d=root/'Library/BriarReview/Library'
assert 'errors 0 PASS' in (d/'Recall.result').read_text()
s=bpy.context.scene
s.render.resolution_x=960
s.render.resolution_y=540
s.render.resolution_percentage=100
s.render.fps=30
s.frame_start=1
s.view_settings.view_transform='Standard'
ed=s.sequence_editor_create()
for tick in range(2,840,2):
    p=d/f'Recall{tick}.png'
    assert p.exists()
    ed.strips.new_image(p.stem,str(p),1,tick//2).frame_final_duration=1
s.frame_end=419
s.render.image_settings.media_type='VIDEO'
s.render.ffmpeg.format='MPEG4'
s.render.ffmpeg.codec='H264'
s.render.ffmpeg.audio_codec='AAC'
s.render.ffmpeg.constant_rate_factor='HIGH'

sounds=[(20,'BriarContact'),(50,'BriarContact'),(84,'BriarContact'),(119,'BriarContact'),(149,'BriarContact'),
        (198,'BriarSoil'),(372,'BriarStep'),(387,'BriarStep'),(401,'BriarStep'),(416,'BriarStep'),
        (430,'BriarStep'),(444,'BriarStep'),(456,'BriarStep'),(469,'BriarStep'),(482,'BriarStep'),
        (520,'BriarFracture'),(546,'BriarPull'),(574,'BriarQuake'),(581,'BriarPull'),(626,'BriarQuake'),
        (636,'BriarRise'),(675,'BriarFracture'),(675,'BriarQuake'),(710,'BriarRecall')]
for n,tick in enumerate([20,50,84,119,149],1):
    sounds.extend([(tick-8,f'BriarAudio/Miss{n:02}'),(tick,f'BriarAudio/Hit{n:02}')])
for channel,(tick,name) in enumerate(sounds,2):
    p=root/'Assets/ChudSelect/Champions/pickle/Resources'/f'{name}.wav'
    strip=ed.strips.new_sound(name,str(p),channel,tick//2)
    strip.volume=.29 if name in ('BriarStep','BriarSoil') else .8 if name=='BriarRecall' else .52
    if name=='BriarSoil':strip.frame_final_duration=min(72,strip.frame_final_duration)
s.render.filepath=str(root/'Docs/Champions/pickle/Previews/Recall.mp4')
bpy.ops.render.render(animation=True)
