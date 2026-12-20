"""Assemble Unity Play frames and an offline cue mix. Run after FILM_SHOWCASE."""
from pathlib import Path
import bpy

root = Path(__file__).resolve().parents[3]
folder = root / 'Library/AramReview/Library'
assert 'Showcase PASS' in (folder/'Aram.result').read_text()
scene = bpy.context.scene
scene.render.resolution_x, scene.render.resolution_y = 1280,720
scene.render.resolution_percentage = 100
scene.render.fps = 30

# Cut six seconds of stationary idle. Leave the last three seconds
# in real time so the final heartbeat and blade release remain in sync.
frames=list(range(839))+list(range(1019,1248))
scene.frame_start,scene.frame_end=1,len(frames)
scene.view_settings.view_transform='Standard'
ed=scene.sequence_editor_create()
for i in frames:
    path=folder/f'AramAwakeShow{i:03}.png'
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

# Audition cut. Forest bank 05 throughout, with new Warden
# soundscape on the transformation, and bank 5 during combat.
def bank(name,frame,level):
    # Preserve headroom when the impact and its debris overlap.
    if name.startswith(('Ground','Fist')) or name in ('Charged','Crush','Tear','Fracture','Quake','Break','Pierce','Emerge','Rupture','Pulse'):
        level*=.54
    cue(sounds/'Bank05'/(name+'.wav'),frame,level)
for idx,f in enumerate((20,54,88),1):
    bank('Lift'+str(idx),f-15,.32)
    bank('Effort',f-8,.38)
    cue(sounds/'Miss05.wav',f-6,.47)
    cue(sounds/'Hit05.wav',f,.25)
    bank('Marker',f,.18)
    bank('Ground'+str(idx),f+6,.45)
bank('Rise',121,.34)
bank('Heart',122,.58)
bank('Effort',186,.29)
bank('Charged',193,.78)
bank('Tear',193,.47)
bank('Marker',193,.36)
bank('Pull',200,.43)
for j in range(6):bank('Fracture',210+2*j,.26)
bank('Quake',209,.65)
bank('Ward',252,.48)
bank('Warning',312,.52)
bank('Rupture',342,.67)
bank('Pulse',342,.41)
bank('Jump',268,.45)
bank('Land',290,.39)
bank('Jump',333,.45)
bank('Land',355,.39)
for tick,key,gain in [(12,'Lever',.62),(45,'Swing',.43),(55,'Pierce',.88),(62,'Heart',.56),
        (65,'Bark',.43),(83,'Heart',.51),(95,'Bind',.52),(104,'Heart',.62),(127,'Limb',.4),
        (140,'Fist1',.64),(144,'Heave',.72),(160,'Heart',.53),(175,'Break',.81),(181,'Emerge',.62)]:
    bank(key,372+round(tick*198/216),gain)
for j,f in enumerate((581,591,599,608,616,625,631,638,644)):
    bank('Step'+str(j%3+1),f,.43 if j%2==0 else .29)
for f,key in [(651,'Fist1'),(685,'Break'),(733,'Fist3'),(789,'Break')]:
    bank('Limb',f,.35)
    bank('Swing',f+9,.39)
    bank(key,f+{651:15,685:24,733:34,789:22}[f],.73)
for f in (840,870,900):bank('Heart',f,.48)
bank('Recall',930,.86)
for f in (0,350,700):cue(root/'Assets/ChudSelect/Resources/GroveWind.wav',f,.08)
scene.render.ffmpeg.audio_codec='AAC'
scene.render.image_settings.media_type='VIDEO'
scene.render.ffmpeg.format='MPEG4'
scene.render.ffmpeg.codec='H264'
scene.render.ffmpeg.constant_rate_factor='HIGH'
scene.render.filepath=str(root/'Docs/Champions/pickle/Previews/SloanWildfall.mp4')
bpy.ops.render.render(animation=True)

