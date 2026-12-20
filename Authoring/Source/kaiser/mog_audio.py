"""Rebuild the two original Crick consumable sounds without loading or playing media.
Use Blender's bundled python and NumPy. Run from any directory.
"""
from pathlib import Path
import wave
import numpy as np

base=Path(__file__).resolve().parents[3]/'Assets/ChudSelect/Champions/kaiser/Resources/Kaiser'
sr=48000
tau=np.pi*2
rng=np.random.default_rng(192102)
r=rng.uniform

class Track:
 def __init__(self,seconds):
  self.t=np.arange(round(seconds*sr))/sr
  self.bus=np.zeros_like(self.t)
 def add(self,start,wave):
  p=round(sr*start)
  n=min(len(wave),len(self.bus)-p)
  if n>0:self.bus[p:p+n]+=wave[:n]
 def mode(self,start,f,g,tail,attack=.00045,bend=0,rate=.018):
  t=self.t[:round((7*tail+attack)*sr)]
  phase=f*t+bend*rate*(1-np.exp(-t/rate))
  self.add(start,g*np.sin(tau*phase)*(1-np.exp(-t/attack))*np.exp(-t/tail))
 def noise(self,start,lo,hi,g,tail,attack=.0006):
  t=self.t[:round((6*tail+attack)*sr)]
  f=np.fft.rfftfreq(len(t),1/sr)
  w=np.fft.irfft(np.fft.rfft(rng.normal(size=len(t)))/np.sqrt((1+(lo/(f+.1))**6)*(1+(f/hi)**8)),len(t))
  self.add(start,g*w/w.std()*(1-np.exp(-t/attack))*np.exp(-t/tail))
 def room(self,level,decay):
  t=self.t[:int(sr*decay*6)]
  ir=rng.normal(size=len(t))*np.exp(-t/decay)
  ir[:round(.019*sr)]=0
  n=2*len(self.t)
  self.bus+=level*np.fft.irfft(np.fft.rfft(self.bus,n)*np.fft.rfft(ir/np.linalg.norm(ir),n),n)[:len(self.bus)]
 def write(self,key):
  x=np.tanh(self.bus*1.45)
  fade=np.minimum(1,self.t/.003)*np.minimum(1,self.t[::-1]/.105)
  x*=fade
  x-=fade*x.sum()/fade.sum()
  x*=.819/max(abs(np.fft.irfft(np.fft.rfft(x),4*len(x))*4))
  raw=np.rint(32767*x).astype('<i2')
  with wave.open(str(base/(key+'.wav')),'wb') as w:
   w.setparams((1,2,sr,len(raw),'NONE','NONE'));w.writeframes(raw.tobytes())
  y=raw.astype(float)/32768
  db=lambda z:round(float(20*np.log10(np.sqrt(np.mean(z*z))+1e-10)),1)
  print(key,len(raw),'frames',db(y),'dB RMS, 200ms windows',list(map(db,np.split(y,round(len(raw)/(sr*.2))))))
  assert y[0]==y[-1]==0 and abs(y.mean())<.0001 and db(y[-sr//100:])<-50

def drink():
 x=Track(3.2)
 # Gauntlet on lacquered aluminium, fingernail lifting the tab.
 x.noise(.297,320,1500,.074,.061,.019)
 for start,level in [(.407,.24),(.585,.165),(.663,.413),(.699,.64)]:
  x.noise(start,1400,9400,.56*level,.004)
  for f,amp,tail in [(625,.55,.011),(1928,.38,.033),(3425,.23,.021),(5489,.11,.014)]:
   x.mode(start,f,amp*level,tail,bend=104)
 # Pressure release precedes the E impact at 800 ms. Leave a notch around it.
 x.mode(.691,276,.72,.032,bend=740,rate=.008)
 x.mode(.696,119,.43,.032,bend=101,rate=.014)
 x.noise(.686,380,3800,.33,.019)
 x.noise(.692,3200,9900,.229,.067,.004)
 x.noise(.882,4300,10000,.075,.245,.074)
 for _ in range(194):
  t=.708+r()**1.38*.73
  f=r(2340,8970)
  x.mode(t,f,r(.018,.084),r(.0009,.0033),.00012,-.19*f,.0009)
 # A falling cavity resonance, ascending liquid bubbles and throat movement.
 for i,t in enumerate([1.288,1.478,1.661,1.828,2.024,2.163]):
  g=[.66,.99,.72,1,.83,.57][i]
  x.mode(t,334-21*i,.32*g,.053,.004,191,.021)
  x.mode(t+.023,119,.34*g,.072,.016,-47,.042)
  x.noise(t+.006,240,1130,.145*g,.056,.007)
  for _ in range(9):
   f=r(460,1720)
   x.mode(t+r(.006,.087),f,r(.043,.115)*g,r(.008,.024),.0013,-.5*f,.009)
 x.noise(2.246,470,3700,.057,.113,.038)
 # Thin wall buckling in three clusters, then the outward flick.
 for t,g in [(2.618,.47),(2.725,1),(2.834,.81),(2.888,.43)]:
  x.mode(t,161,.485*g,.029,bend=368,rate=.011)
  x.noise(t,490,5700,.229*g,.022)
  for _ in range(14):
   dt=t+r()**1.7*.068
   x.mode(dt,r(746,4738),r(.058,.186)*g,r(.003,.014),.00025,r(-380,1060),.003)
   x.noise(dt,2180,9660,.089*g,.002)
 x.noise(2.948,390,2900,.126,.045,.021)
 x.mode(3.015,1536,.114,.047,bend=210)
 x.room(.083,.082)
 x.write('sip')

def divine():
 x=Track(4)
 hz=lambda note:440*2**((note-69)/12)
 # Two measures at 120 bpm. Bass, a bowed fifth and hammered glass.
 for t,n,g in [(0,38,.89),(.746,33,.62),(1,34,.86),(1.754,41,.46),(2,31,.79),(2.501,33,.67),(3,38,1)]:
  f=hz(n)
  for m,a in [(1,.41),(2,.16),(3,.079),(5,.038)]:
   x.mode(t,m*f,a*g,.319,.009,bend=.126*f*m,rate=.042)
  x.mode(t,49,.54*g,.099,.002,132,.022)
  x.noise(t,950,6900,.097*g,.011)
 for t,chord in [(0,[50,57,60,65]),(1,[46,53,57,62]),(2,[43,50,58,65]),(2.5,[45,52,61,67]),(3,[50,57,64,65])]:
  for j,n in enumerate(chord):
   for detune in [.996,1.004]:
    x.mode(t+j*.018,hz(n)*detune,.073,.323,.069)
 for i,(t,n) in enumerate([(0,74),(.25,81),(.625,84),(.875,88),(1,89),(1.375,86),(1.75,81),(2,82),(2.25,77),(2.5,85),(2.75,88),(3,86),(3.123,93),(3.245,98)]):
  for ratio,g,tail in [(1,.158,.28),(2.012,.072,.172),(2.997,.038,.267),(5.08,.019,.082)]:
   x.mode(t,hz(n)*ratio,g,tail,.002,bend=-3.2,rate=.005)
  x.noise(t,4820,12900,.029,.03)
 for t in [.496,1.5,2.485,3]:
  x.noise(t,910,4210,.114,.066)
  x.noise(t+.017,3800,10500,.058,.041)
  x.mode(t,196,.168,.032,bend=87)
 x.room(.188,.225)
 x.write('flex')

if __name__=='__main__':
 drink()
 divine()

