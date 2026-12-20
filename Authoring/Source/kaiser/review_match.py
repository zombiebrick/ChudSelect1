"""Build a 60 fps review with sample-aligned cues from the muted worker captures."""
import bpy,sys,aud
from pathlib import Path
assets=Path(__file__).resolve().parents[3]/'Assets/ChudSelect/Champions'
audio=assets/'kaiser/Resources/Kaiser'
take=Path(sys.argv[-1]).resolve()
frames=sorted(take.glob('???.png'))
assert len(frames)==567
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
seq=scene.sequence_editor_create()
r=scene.render
r.resolution_x=1280
r.resolution_y=720
r.resolution_percentage=100
r.fps=60
r.use_sequencer=True
scene.view_settings.view_transform='Standard'
scene.frame_start=1
scene.frame_end=len(frames)
clip=seq.strips.new_image('Match',str(frames[0]),1,1)
for item in frames[1:]:clip.elements.append(item.name)
clip.frame_final_duration=len(frames)
def cue(name,frame,volume):
    file=audio/(name+'.wav')
    if name=='floor':
        file=take/'floor.wav'
        sound=aud.Sound(str(assets/'pickle/Resources/BriarFracture.wav')).pitch(.73)
        sound.write(str(file),48000,aud.CHANNELS_STEREO,aud.FORMAT_S16,aud.CONTAINER_WAV,aud.CODEC_PCM,0,4096)
    strip=seq.strips.new_sound(name,str(file),len(seq.strips)+1,frame+1)
    strip.volume=volume*.70
cue('sweep',60,.72)
cue('strike',69,.64)
cue('floor',69,.83)
hits=list(map(int,(take/"hits.txt").read_text().split()))
assert len(hits)==3,hits
for i,hit in enumerate(hits):
    cue('sweep',hit-(8 if i==2 else 9),.52)
    cue('strike',hit,.51 if i==2 else .35)
for n in (282,294,306,317,328,388):
    cue('tread' if n<306 else 'drive',n,.5)
cue('sweep',424,.64)
cue('strike',445,.55)
cue('alloy',445,.94)
cue('ward',494,.64)
r.image_settings.media_type='VIDEO'
r.ffmpeg.format='MPEG4'
r.ffmpeg.codec='H264'
r.ffmpeg.constant_rate_factor='HIGH'
r.ffmpeg.audio_codec='AAC'
r.filepath=str(take/'Crick.mp4')
bpy.ops.render.render(animation=True)
movie=bpy.data.movieclips.load(r.filepath)
assert movie.frame_duration==567 and movie.fps==60
print('PASS 567 frames at 60 fps')
