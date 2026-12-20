"""Build a 30 fps review with sample-aligned cues from the muted worker captures."""
import bpy,sys,wave
from pathlib import Path
assets=Path(__file__).resolve().parents[3]/'Assets/ChudSelect/Champions'
audio=assets/'kaiser/Resources/Kaiser'
take=Path(sys.argv[-1]).resolve()
frames=sorted(take.glob('[0-9][0-9][0-9].png'))
drop=len(frames)==342
follow=len(frames) in (104,232,300)
click=len(frames)==199
assert click or drop or follow or len(frames)==494
start=0 if drop or follow or click else 262
frames=frames[start:254] if len(frames)==300 else frames[start:]
duration=len(frames)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
seq=scene.sequence_editor_create()
r=scene.render
r.resolution_x=1280
r.resolution_y=720
r.resolution_percentage=100
r.fps=30
r.use_sequencer=True
scene.view_settings.view_transform='Standard'
scene.frame_start=1
scene.frame_end=len(frames)
clip=seq.strips.new_image('Match',str(frames[0]),1,1)
for item in frames[1:]:clip.elements.append(item.name)
clip.frame_final_duration=len(frames)
keys=[]
for line in (take/'cues.txt').read_text().splitlines():
    _,tick,key,gain,pitch=line.split()
    keys.append(key)
    frame=(int(tick)-(346 if drop else 1042 if follow else 36))//2+1-start
    if frame<1 or frame>duration:continue
    path=audio/(key+'.wav')
    if float(pitch)!=1:
        with wave.open(str(path),'rb') as source:
            path=take/f'{key}-{tick}.wav'
            with wave.open(str(path),'wb') as dest:
                dest.setparams(source.getparams())
                dest.setframerate(round(source.getframerate()*float(pitch)))
                dest.writeframes(source.readframes(source.getnframes()))
    strip=seq.strips.new_sound(key,str(path),len(seq.strips)+1,frame)
    strip.volume=float(gain)*(.73 if drop else .51)
if drop:
    assert keys.count('drop')==1 and keys.count('kick')==3,keys
elif click:
    assert keys.count("strike")==4 and "fault" in keys,keys
elif duration==104:
    assert keys.count("sip")==1 and "sweep" in keys and "strike" in keys,keys
else:
    assert all(k in keys for k in ('tread','drive','sip')),keys
r.image_settings.media_type='VIDEO'
r.ffmpeg.format='MPEG4'
r.ffmpeg.codec='H264'
r.ffmpeg.constant_rate_factor='HIGH'
r.ffmpeg.audio_codec='AAC'
r.filepath=str(take/'Crick.mp4')
bpy.ops.render.render(animation=True)
movie=bpy.data.movieclips.load(r.filepath)
assert movie.frame_duration==duration and movie.fps==30
print('PASS',duration,'frames at 30 fps')




