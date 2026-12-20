"""Assemble 30 fps bridge frames and the shipped isolated sound cues (worker muted)."""
from pathlib import Path
import bpy,sys
project=Path(__file__).resolve().parents[2]
frames=Path(sys.argv[sys.argv.index('--')+1]).resolve()
dest=frames/'Replay.mp4'
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
editor=scene.sequence_editor_create()
r=scene.render
r.resolution_x=1280
r.resolution_y=720
r.resolution_percentage=100
r.use_sequencer=True
r.fps=30
scene.view_settings.view_transform='Standard'
scene.frame_start=1
scene.frame_end=180
sounds=project/'Assets/ChudSelect/Frontend/Match/Resources/Clash'
for i,take in enumerate(['Teeth','Swing','Anvil']):
    start=1+i*60
    images=sorted(frames.glob(take+'-*.png'))
    assert len(images)==60
    clip=editor.strips.new_image(take,str(images[0]),1,start)
    for img in images[1:]:clip.elements.append(img.name)
    clip.frame_final_duration=60
    ping=editor.strips.new_sound('Glint',str(sounds/'Glint.wav'),6,start+[6,2,5][i])
    ping.volume=.55
    sound=project/'Assets/ChudSelect/Frontend/Match/Resources/Clash'/(take+'.wav')
    audio=editor.strips.new_sound(take,str(sound),2+i,start+18)
    audio.volume=.83
r.image_settings.media_type='VIDEO'
r.ffmpeg.format='MPEG4'
r.ffmpeg.codec='H264'
r.ffmpeg.constant_rate_factor='HIGH'
r.ffmpeg.audio_codec='AAC'
r.ffmpeg.audio_bitrate=192
r.filepath=str(dest)
bpy.ops.render.render(animation=True)

