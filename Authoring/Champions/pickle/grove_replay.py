"""Compile the muted isolated review with the corresponding offline cues."""
from pathlib import Path
import bpy
root=Path(__file__).resolve().parents[3]
capture=root/'Library/BriarReview/Library'
assert 'errors 0 PASS' in (capture/'Grove.result').read_text()
s=bpy.context.scene
s.render.resolution_x=960
s.render.resolution_y=540
s.render.resolution_percentage=100
s.render.fps=30
s.frame_start=1
s.view_settings.view_transform='Standard'
ed=s.sequence_editor_create()
frames=[*range(2,766,2),*range(1576,1910,2)]
grove_count=len(frames)
frames.extend(range(1422,1732,2))
frames.extend(range(446,626,2))
frames.extend(range(1244,1418,2))
for j,n in enumerate(frames,1):
    kind='Grove' if j<=grove_count else 'Root'
    p=capture/f'{kind}{n}.png'
    assert p.exists(),p
    ed.strips.new_image(p.stem,str(p),1,j).frame_final_duration=1
s.frame_end=len(frames)
s.render.image_settings.media_type='VIDEO'
s.render.ffmpeg.format='MPEG4'
s.render.ffmpeg.codec='H264'
s.render.ffmpeg.audio_codec='AAC'
s.render.ffmpeg.constant_rate_factor='HIGH'
beats=[(24,'StillgroveChime',.85),(306,'BriarPlant',.66),(381,'BriarRise',.7),(487,'BriarBloom',.62),
    (568,'BriarFracture',.65),(643,'BriarFracture',.9),(643,'BriarQuake',.58),
    (680,'BriarPull',.6),(725,'BriarQuake',.43),(725,'BriarFracture',.79),(1629,'BriarPlant',.61),
    (1635,'BriarRise',.6),(1676,'BriarBloom',.52)]
for n in [315,364,414,464]:beats.append((n,'BriarHeart',.66))
for i,(n,label,volume) in enumerate(beats,2):
    p=root/'Assets/ChudSelect/Champions/pickle/Resources'/f'{label}.wav'
    ed.strips.new_sound(label,str(p),i,round((n-(810 if n>764 else 0))/2)).volume=volume
for i,(tick,name) in enumerate([(1492,'Plant'),(1596,'Quake'),(1633,'Sweep'),(1640,'Contact'),(1663,'Sweep'),(1670,'Contact'),(1697,'Sweep'),(1704,'Contact')]):
    p=root/'Assets/ChudSelect/Champions/pickle/Resources'/f'Briar{name}.wav'
    ed.strips.new_sound(name,str(p),42+i,grove_count+1+(tick-1422)//2).volume=.57
grove_count+=155
for tick,name in [(466,'Sweep'),(487,'Plant'),(488,'Pull'),(508,'Heart'),(524,'Bloom'),(569,'Rise'),(594,'Sweep'),(1276,'Quake'),(1386,'Quake')]:
    n=grove_count+1+(tick-446)//2 if tick<626 else grove_count+91+(tick-1244)//2
    p=root/'Assets/ChudSelect/Champions/pickle/Resources'/f'Briar{name}.wav'
    ed.strips.new_sound(name,str(p),20+tick%19,n).volume=.44
s.render.filepath=str(root/'Docs/Champions/pickle/Previews/Stillgrove.mp4')
bpy.ops.render.render(animation=True)