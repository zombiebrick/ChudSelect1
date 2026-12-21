import sys, pathlib
import os
os.chdir(pathlib.Path(__file__).resolve().parents[2]/'Library/Vox')
sys.path.insert(0,str(pathlib.Path('libs').resolve()))
from voicevox_core.blocking import VoiceModelFile,Onnxruntime,Synthesizer,OpenJtalk
o=Onnxruntime.load_once(filename=str(pathlib.Path('voicevox_onnxruntime-win-x64-1.17.3/lib/voicevox_onnxruntime.dll').resolve()))
s=Synthesizer(o,OpenJtalk("open_jtalk_dic_utf_8-1.11"),acceleration_mode="CPU",cpu_num_threads=3)
with VoiceModelFile.open('0.vvm') as v:s.load_voice_model(v)
import wave,io,math,array
folder=pathlib.Path('../../Assets/ChudSelect/Champions/zombiebrick/Resources/ZombieBrick/FX')
folder.mkdir(parents=True,exist_ok=True)
rate=24000
def load(data):
 with wave.open(io.BytesIO(data),'rb') as f:
  assert f.getframerate()==rate and f.getnchannels()==1
  return array.array('h',f.readframes(f.getnframes()))
def write(name,pcm):
 with wave.open(str(folder/(name+'.wav')),'wb') as f:
  f.setparams((1,2,rate,0,'NONE','none'))
  f.writeframes(pcm.tobytes())
def silence(t):return array.array('h',[0])*int(rate*t)
# VOICEVOX:春日部つむぎ / style 8. Keep the original audition's pitch direction.
for index,line in enumerate(['ブリーーック！','ストーム！','いっくよ！ブリックサーフ！','カワイイ、ブリックマンサー！','ブリックストーム！','ピクルスタイム！','集まれ、レンガ！','にゃんにゃん、アタック！','ただいま！']):
 q=s.create_audio_query(line,8)
 q.speed_scale=[1.0,1.1,1.22,1.16,1.28,1.18,1.22,1.2,1.15][index]
 q.intonation_scale=[1.12,1.18,1.2][min(index,2)]
 q.pre_phoneme_length=[.07,.02,.1][index] if index<3 else .045
 q.post_phoneme_length=[.035,.36,.15][index] if index<3 else .12
 mm=q.accent_phrases[0].moras
 if index==0:
  base=mm[1].pitch
  for i,m in enumerate(mm[1:-2]):
   t=i/2
   m.vowel_length=.45
   m.pitch=base+.08+.28*t-.07*math.sin(t*math.pi*3)-.16*t**10
  mm[-1].vowel_length=.064
  mm[-2].vowel_length=.055
 if index==1:
  mm[1].pitch+=.17
  mm[2].pitch+=.08
  mm[2].vowel_length=.24
  mm[3].vowel_length=.12
 clip=load(s.synthesis(q,8))
 gain=[.75,.92,.84][min(index,2)]*32760/max(map(abs,clip))
 clip=array.array('h',(round(x*gain) for x in clip))
 if index==0:
  # Contiguous onset, phase-matched sustain and a separate consonant on release.
  start=19900
  end=min(range(23200,25300),key=lambda j:sum((clip[start+k]-clip[j+k])**2 for k in range(-360,180,4)))
  loop=clip[start:end]
  for j in range(480):
   x=j/480
   loop[j-480]=round((1-x)*loop[j-480]+x*clip[start+j-480])
  write('ChanRise',clip[:start])
  write('ChanHold',loop)
  tail=clip[-4100:]
  for j in range(200):tail[j]=round(tail[j]*j/200)
 elif index==1:write('ChanStorm',tail+clip)
 elif index==2:write('ChanSurf',clip)
 else:write('Chan'+str(index-3),clip)
