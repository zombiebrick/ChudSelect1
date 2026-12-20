"""Encode the optional Unity Earthbreaker review with a separately timed Foley mix."""
from pathlib import Path
import bpy
root=Path(__file__).resolve().parents[3]
folder=root/'Library/AramReview/Library'
assert 'Earthbreaker Upheaval' in (folder/'Aram.result').read_text()
s=bpy.context.scene
s.render.resolution_x,s.render.resolution_y=896,504
s.render.resolution_percentage=100
s.render.fps=30
s.frame_start,s.frame_end=1,142
s.view_settings.view_transform='Standard'
ed=s.sequence_editor_create()
for i in range(142):
    p=folder/f'AramReel{i:03}.png'
    assert p.exists(),p
    ed.strips.new_image(p.stem,str(p),1,i+1).frame_final_duration=1
assets=root/'Assets/ChudSelect'
audio=assets/'Champions/pickle/Resources'
# Reproduce the runtime exertion envelope at the two register centres.
from struct import unpack, pack
import wave
with (audio/'BriarForms.bytes').open('rb') as stream:
    def size():return unpack('<i',stream.read(4))[0]
    for bone in range(size()):
        stream.seek(stream.read(1)[0]+4,1)
        for stride in (12,16,12):stream.seek(stride*size(),1)
    stream.seek(size(),1)
    pcm=stream.read(size())
samples=unpack(f'<{len(pcm)//2}h',pcm)
energy=peak=start=0
for i,value in enumerate(samples):
    energy+=value**2
    if i>=3840:energy-=samples[i-3840]**2
    if i>=3839 and energy>peak:peak,start=energy,i-3839
def smooth(x):
    x=min(1,max(0,x))
    return x*x*(3-2*x)
gain=min(4,7864/(peak/3840)**.5)
voice=[int(max(-32767,min(32767,v*gain))*smooth(i/420)*smooth((3839-i)/2100))
       for i,v in enumerate(samples[start:start+3840])]
for label,rate in [('Low',15840),('High',19680)]:
    with wave.open(str(folder/f'{label}.wav'),'wb') as clip:
        clip.setparams((1,2,rate,0,'NONE','NONE'))
        clip.writeframes(pack('<3840h',*voice))
channel=2
def cue(name,tick,gain):
    global channel
    path={'Bass':assets/'Resources/RatAudio/imp_deep.mp3','SoilHit':assets/'Champions/rat/Resources/DanielFoley/collapse.wav'}.get(name,audio/f'Briar{name}.wav')
    if name in ('High','Low'):path=folder/f'{name}.wav'
    if name.startswith(('Lift','Ground','Miss')):path=audio/'BriarAudio'/f'{name}.wav'
    assert path.exists(),path
    ed.strips.new_sound(name,str(path),channel,1+round(tick/2)).volume=gain
    channel+=1
for motion,tick in enumerate((0,66),1):
    cue(f'Lift{motion:02}',tick+12,.26)
    cue(f'Miss{motion:02}',tick+34,.48)
    cue(f'Ground{motion:02}',tick+54,.58)
for tick in (203,240):
    cue('Low',tick-9,.7)
    cue('Sweep',tick-7,.27)
    cue('Contact',tick,.4)
    cue('Bass',tick,.46)
    cue('SoilHit',tick,.34)
cue('Rise',147,.3)
cue('Pull',221,.31)
for j in range(1,6):cue('Fracture',240+j*4,.12)
s.render.image_settings.media_type='VIDEO'
s.render.ffmpeg.format='MPEG4'
s.render.ffmpeg.codec='H264'
s.render.ffmpeg.audio_codec='AAC'
s.render.ffmpeg.constant_rate_factor='HIGH'
s.render.filepath=str(root/'Docs/Champions/pickle/Previews/Earthbreaker.mp4')
bpy.ops.render.render(animation=True)
