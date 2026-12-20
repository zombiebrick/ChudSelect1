"""Crick original mono foley. Publish with Blender -b -noaudio and Kenney CC0 field packs. Audit with NumPy. Default audits disk, --publish rebuilds."""
import sys
import wave
from pathlib import Path
import numpy as np

ROOT = Path(__file__).resolve().parents[3] / 'Assets/ChudSelect/Champions/kaiser/Resources/Kaiser'
SR = 48000
TAU = np.pi * 2
NAMES = 'tread drive sweep strike alloy ward fault divine drain'.split()


def band(size, lo, hi):
    # Random phase pressure with rounded shoulders.
    f = np.fft.rfftfreq(size, 1/SR)
    shape = 1/np.sqrt((1+(lo/(f+.01))**6)*(1+(f/hi)**8))
    v = np.fft.irfft(np.fft.rfft(r.normal(size=size))*shape, n=size)
    return v / v.std()


def fade(t, a):
    return 1-np.exp(-t/a)


def render(name, seconds, seed):
    global r
    r = np.random.default_rng(seed)
    t = np.arange(round(SR*seconds))/SR
    x = np.zeros_like(t)
    rand = r.uniform

    def put(d, v):
        i = round(d*SR)
        n = min(len(x)-i,len(v))
        if n > 0:
            x[i:i+n] += v[:n]

    def grit(d,g,lo,hi,tail,a=.0008):
        u = t[:round((7*tail+3*a)*SR)]
        put(d,g*band(len(u),lo,hi)*fade(u,a)*np.exp(-u/tail))

    def shards(d,g,count,spread,base):
        for i in range(count):
            p = rand()**1.6
            h = base*rand(.5,2)
            grit(d+p*spread,g*rand(.3,1)/(1+2*p),h,h*rand(1.3,3),rand(.002,.013))

    def field(key, delay, gain, rate=1, low=45, high=6500, reverse=False):
        import aud
        pack = 'impact-sounds' if '_' in key else 'rpg-audio'
        path = Path(__file__).resolve().parents[1]/'pickle'/'Field'/pack/'Audio'/(key+'.ogg')
        s = aud.Sound.file(str(path))
        raw = s.data().mean(axis=1)
        if reverse:
            raw = raw[::-1]
        pos = np.arange(0,len(raw)-1,s.specs[0]*rate/SR)
        y = np.interp(pos,np.arange(len(raw)),raw)
        n = 2*len(y)
        f = np.fft.rfftfreq(n,1/SR)
        eq = 1/np.sqrt((1+(low/(f+.01))**6)*(1+(f/high)**6))
        y = np.fft.irfft(np.fft.rfft(y,n)*eq,n)[:len(y)]
        y *= np.minimum(1,np.arange(len(y))/80)*np.minimum(1,np.arange(len(y))[::-1]/300)
        if delay<0:
            y = y[round(-delay*SR):]
        put(max(0,delay),gain*y/max(abs(y)))

    def swell(center,width,g,lo,hi):
        put(0,g*band(len(t),lo,hi)*np.exp(-((t-center)/width)**2))

    room,decay = .042,.06
    if name in ('tread','drive'):
        run = name=='drive'
        speed = 1.19 if run else 1
        field('footstep09' if run else 'footstep01',0,.79,.81*speed,58,3900)
        field('footstep_grass_003' if run else 'footstep_grass_001',.022,.36,.72*speed,190,4900)
        field('impactSoft_heavy_002' if run else 'impactSoft_heavy_004',.018,.66 if run else .72,.67,40,285)
        # Heel strike into a low, falling boot resonance, then the plate seats.
        u = np.maximum(t-.009,0)
        x += (.21 if run else .31)*np.sin(TAU*(u*(68 if run else 60)+.95*fade(u,.021)))*fade(u,.003)*np.exp(-u*17)
        field('impactSoft_medium_001',.067/speed,.22,.61,100,580)
        field('cloth3' if run else 'cloth4',-.01,.32,.98*speed,110,4700)
        field('handleSmallLeather2',.082/speed,.19,1.05*speed,190,3300)
        field('footstep_grass_002',.182/speed,.14,.67*speed,480,5400)
        swell(.128/speed,.055,.036,490,3800)
        room = .012
    elif name=='sweep':
        field('cloth4',-.012,.32,1.02,120,2100)
        field('cloth2',.024,.39,.82,93,1300)
        for center,width,g,lo,hi in [(.103,.065,.076,160,640),(.173,.05,.2,80,430),
                                     (.184,.043,.09,430,2200),(.227,.076,.13,48,170)]:
            swell(center,width,g,lo,hi)
    elif name=='strike':
        field('impactPunch_heavy_003',-.013,1,.85,48,4000)
        field('impactPunch_medium_001',-.009,.48,1.09,390,6200)
        field('dropLeather',-.087,.47,.85,146,2600)
        field('impactSoft_heavy_001',.022,.61,.6,39,340)
        grit(.009,.084,260,1700,.03)
        room = .09
    elif name=='alloy':
        field('handleSmallLeather',-.049,.74,.83,120,3000)
        field('clothBelt2',-.015,.58,1.18,160,2100)
        field('impactSoft_medium_001',.016,.44,.88,75,440)
    elif name=='ward':
        field('cloth1',-.055,.59,.8,85,2900)
        field('dropLeather',-.085,.76,.84,60,1300)
        swell(.106,.086,.157,70,280)
        swell(.182,.12,.048,380,1600)
        room,decay = .12,.108
    elif name=='fault':
        field('impactPunch_heavy_002',-.012,.94,.76,52,3000)
        field('impactSoft_heavy_003',.013,1,.48,35,490)
        field('chop',-.035,.51,.64,160,3200)
        for i,d in enumerate([.008,.052,.113,.204,.322]):
            field('impactMining_00'+str(i),d,.59/(1+.53*i),rand(.37,.62),185,1900)
            grit(d,.29/(1+.6*i),44,206,.143,.009)
            shards(d,.148/(1+.42*i),22,.3,750)
        grit(.012,.41,34,112,.32,.044)
        grit(.104,.12,110,460,.29,.064)
        shards(.19,.121,70,.94,1100)
        room,decay = .22,.17
    elif name=='divine':
        # Soft pressure release, a diffuse vowel in the air above it.
        field('cloth3',-.042,.59,.63,90,2550)
        field('impactSoft_heavy_000',.003,.72,.68,52,590)
        swell(.071,.054,.21,72,310)
        swell(.129,.096,.086,300,1480)
        swell(.169,.123,.031,1550,4900)
        for f in [340,530,780,1120,2050]:
            swell(.197,.183,.028,f*.88,f*1.12)
        for f in (220,330,440):
            for _ in range(5):
                y = np.sin(TAU*rand(.985,1.015)*f*t+rand(0,TAU))
                put(0,.011*y*fade(t,.078)*np.exp(-(t/.34)**2))
        room,decay = .2,.132
    elif name=='drain':
        # A single inhalation folds into the palm.
        field('cloth1',.035,.39,.72,155,2300,True)
        field('cloth4',.265,.41,.67,235,3200,True)
        field('handleSmallLeather2',.671,.51,1.04,105,2300)
        grit(.006,.138,92,530,.081,.007)
        for lo,hi,g in [(68,181,.17),(331,780,.091),(950,3300,.046)]:
            y = band(len(t),lo,hi)
            u = t*.62+.53*t**2
            env = fade(t,.166)*np.exp(-((t-.735)/.49)**2)*np.clip((.811-t)/.08,0,1)
            put(0,g*np.interp(u,t,y)*env)
        field('impactSoft_heavy_004',.776,.74,.65,55,440)
        room,decay = .153,.09
    # Scattered early reflections and a darker diffuse return, mono compatible.
    ir = band(len(t),135,2650)*np.exp(-t/decay)*fade(np.maximum(t-.018,0),.016)
    ir /= np.linalg.norm(ir)
    n = 2*len(x)
    x += room*np.fft.irfft(np.fft.rfft(x,n)*np.fft.rfft(ir,n),n)[:len(t)]
    x = np.tanh(x*({'fault':.54,'divine':.61,'strike':.91}.get(name,1.1)))
    f = np.fft.rfftfreq(n,1/SR)
    x = np.fft.irfft(np.fft.rfft(x,n)/np.sqrt(1+(34/(f+.001))**8),n)[:len(t)]
    x *= np.minimum(1,t/.0006)*np.minimum(1,(t[-1]-t)/.046)
    window = np.minimum(1,t/.004)*np.minimum(1,(t[-1]-t)/.046)
    x -= window*x.sum()/window.sum()
    return x/np.max(abs(x))


def audit(path):
    with wave.open(str(path)) as w:
        assert w.getsampwidth()==2 and w.getnchannels()==1
        sr = w.getframerate()
        x = np.frombuffer(w.readframes(w.getnframes()),'<i2')/32768.
    power = abs(np.fft.rfft(x))**2
    freq = np.fft.rfftfreq(len(x),1/sr)
    db = lambda a: round(float(20*np.log10(1e-10+a)),1)
    rms = lambda a: np.sqrt(np.mean(a*a))
    print(path.stem, sr, round(len(x)/sr,3), db(max(abs(x))),db(rms(x[:sr//5])),
          round(float(100*power[freq>1000].sum()/power.sum()),1),
          db(rms(x[-sr//100:])),round(float(x.mean()),5))


    peak4 = max(abs(np.fft.irfft(np.fft.rfft(x),4*len(x))*4))
    assert sr == SR and peak4 < .9 and abs(x.mean()) < .0001
    assert x[0] == x[-1] == 0 and db(rms(x[-sr//100:])) < -50
    return x


def overlaps(clips):
    for name, gain in [('strike',.65),('fault',.72)]:
        for lead in (13,14,15):
            mix = np.zeros(3*SR)
            for delay, clip, volume in [(0,'sweep',.48),(lead,name,gain)]:
                start = delay*(SR//60)
                mix[start:start+len(clips[clip])] += volume*clips[clip]
            peak = max(abs(mix))
            print(name,lead,'ticks peak',round(float(peak),4))
            assert peak < .9


if __name__=='__main__':
    clips = {}
    print('cue Hz seconds peakDB rms200DB >1k% last10msDB DC')
    for i,name in enumerate(NAMES):
        path = ROOT/(name+'.wav')
        if '--publish' in sys.argv or ('--boots' in sys.argv and i<2):
            signal = render(name,[.43,.35,.45,.54,.44,.67,1.68,.92,1.3][i],4126+i)
            peak = [.66,.63,.67,.83,.36,.49,.85,.56,.64][i]
            assert np.isfinite(signal).all() and abs(signal.mean())<.001
            with wave.open(str(path),'wb') as w:
                w.setparams((1,2,SR,0,'NONE',''))
                w.writeframes(np.rint(signal*peak*32767).astype('<i2').tobytes())
        clips[name] = audit(path)
    overlaps(clips)
