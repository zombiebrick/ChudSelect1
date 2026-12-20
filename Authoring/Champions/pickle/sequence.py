import bpy
import sys
import struct
from pathlib import Path
root=Path(__file__).resolve().parents[3]
capture=root/'Library'
if '--review' in sys.argv:
    capture=capture/'BriarReview'/'Library'
s=bpy.context.scene
s.render.resolution_x=960
s.render.resolution_y=540
s.render.resolution_percentage=100
s.render.fps=30
s.frame_start=1
# Hold the opening portrait at half speed, then play at real speed until the replay.
shots=[('Root',n,2 if n<62 else 1) for n in range(32,624,2)]
hud='Hud' if '--hud' in sys.argv else 'Root'
shots.extend((hud if 850<=n<=900 or n>=1058 else 'Root',n,1) for n in range(624,1140,2))
shots.extend(('Root',n,1) for n in range(1140,1310,2))
shots.extend(('FrontRoot',n,2) for n in range(232,622,2))
s.frame_end=sum(duration for _,_,duration in shots)
s.view_settings.view_transform='Standard'
ed=s.sequence_editor_create()
i=1
for camera,n,duration in shots:
    frame=capture/f'{camera}{n}.png'
    assert frame.exists()
    strip=ed.strips.new_image(frame.stem,str(frame),1,i)
    if camera=='Hud':
        with frame.open('rb') as png:
            png.seek(16)
            width,height=struct.unpack('>II',png.read(8))
        strip.transform.scale_x=strip.transform.scale_y=min(960/width,540/height)
    strip.frame_final_duration=duration
    i+=duration
s.render.image_settings.media_type='VIDEO'
s.render.ffmpeg.format='MPEG4'
s.render.ffmpeg.codec='H264'
s.render.ffmpeg.audio_codec='AAC'
# Reference mix using the simulation clock. No dummy hit sounds for misses.
cues=[(129,'Drag',.2),(237,'Audio/Miss03',.34),(267,'Audio/Miss05',.34),(301,'Audio/Miss08',.34),
      (399,'Audio/Miss04',.57),(408,'Audio/Hit01',.69),(434,'Audio/Miss09',.57),(445,'Audio/Miss07',.47),
      (466,'Audio/Miss10',.68),(487,'Plant',.55),(488,'Pull',.72),(502,'Quake',.75),
      (488,'Rise',.5),(502,'Bloom',.85),(594,'Quake',.85),(624,'Drag',.2),(732,'Drag',.24),
      (906,'Audio/Miss02',.68),(927,'Plant',.55),(928,'Heart',.35),(961,'Heart',.43),
      (988,'Heart',.51),(1009,'Heart',.59),(1027,'Heart',.59),(1041,'Heart',.65),(1048,'Pull',.72),(1062,'Quake',.75),
      (1048,'Rise',.50),(1086,'Bloom',.85),(1147,'Audio/Miss06',.34),(1157,'Audio/Miss04',.46),(1166,'Quake',.65),
      (1178,'Audio/Miss03',.38),(1213,'Audio/Miss08',.58),(1276,'Quake',.85)]
for channel,(tick,name,gain) in enumerate(cues,2):
    sound=root/'Assets/ChudSelect/Champions/pickle/Resources'/('Briar'+name+'.wav')
    for frame in [round(tick/2)]+([655+tick-232] if 232<=tick<622 else []):
        cue=ed.strips.new_sound(name,str(sound),channel,frame)
        cue.volume=gain
        if name=='Drag':
            cue.frame_final_duration=min(cue.frame_duration,({129:55,624:108,732:40}[tick])//2)
            cue.keyframe_insert(data_path="volume",frame=cue.frame_final_end-4)
            cue.volume=0
            cue.keyframe_insert(data_path="volume",frame=cue.frame_final_end)
s.render.ffmpeg.constant_rate_factor='HIGH'
s.render.filepath=str(root/'Docs/Champions/pickle/Previews/Hollow.mp4')
bpy.ops.render.render(animation=True)


