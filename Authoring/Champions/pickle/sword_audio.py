"""Blender -b -P sword_audio.py. Layer supplied project Foley for Sloan's sword.

All offsets are in seconds relative to pickup, release or collision. Keep these
separate so the game can omit a hit on a miss and vary the F6 selection.
"""
from pathlib import Path
from functools import lru_cache
import hashlib
import uuid
import wave
import aud
import numpy as np

ASSETS = Path(__file__).resolve().parents[3] / 'Assets'
OUT = ASSETS / 'ChudSelect/Champions/pickle/Resources/BriarAudio'
SR = 44100

# F6 order. Weight, air speed and dry impact decay in seconds.
SCORES = [
    (.71,.63,.068), (.86,.74,.053), (.75,.68,.057), (.93,.82,.045),
    (.61,.51,.082), (.67,.58,.072), (.98,.88,.04), (.64,.57,.076),
    (.88,.78,.051), (.72,.60,.064)
]


@lru_cache(None)
def take(name):
    path = ASSETS / f'ChudSelect/Resources/RatAudio/{name}.mp3'
    source = aud.Sound(str(path))
    data = source.data().mean(axis=1).astype(float)
    return data, source.specs[0]


class Mix:
    def __init__(self, length):
        self.x = np.zeros(round(length*SR))

    def lay(self, name, at, pitch, gain, low=50, high=6600, start=0, span=1, fade=.001):
        samples, rate = take(name)
        offset = start*rate
        n = min(round(span*SR), int((len(samples)-offset)*SR/(pitch*rate)))
        t = np.arange(n)/SR
        y = np.interp(offset+t*pitch*rate, np.arange(len(samples)), samples)
        # Leave a little silence on either side of the filter to avoid wrapping
        # a transient back into the tail of a grain.
        f = np.fft.rfftfreq(n+1024, 1/SR)
        curve = (1-np.exp(-(f/low)**4))/(1+(f/high)**6)
        y = np.fft.irfft(np.fft.rfft(y,n+1024)*curve,n+1024)[:n]
        y *= np.minimum(1,t/fade)*np.minimum(1,(t[-1]-t)/min(.036,t[-1]*.34))
        y *= gain/max(np.max(abs(y)),.001)
        i = round(at*SR)
        dst = self.x[i:i+n]
        dst += y[:len(dst)]

    def finish(self, peak):
        x = self.x
        x -= x.mean()
        x[-2205:] *= np.linspace(1,0,2205)
        x[0] = 0
        x = np.tanh(1.36*x/max(abs(x)))
        return np.rint(x*(peak*32767/np.max(abs(x)))).astype('<i2')


def grit(mix, seed, hz, shape, gain):
    # Gravel friction from many tiny contacts with no pitched resonance.
    rng = np.random.default_rng(seed)
    count = len(mix.x)
    f = np.fft.rfftfreq(count,1/SR)
    response = (1-np.exp(-(f/(hz*.22))**2))/(1+(f/hz)**3)
    grains = rng.standard_normal(count)*(rng.random(count)<.12)
    layer = np.fft.irfft(np.fft.rfft(grains)*response,n=count)
    mix.x += gain*shape*layer/(4*layer.std())


def pickup(number):
    mix = Mix(.42)
    t = np.arange(len(mix.x))/SR
    # One sustained drag, increasing resistance then a quick clean release.
    rng = np.random.default_rng(237+number)
    envelope = np.sin(np.pi*t/.42)**1.25*np.exp(-2*t)
    envelope *= np.interp(t,np.linspace(0,.42,30),rng.uniform(.54,1.,30))
    grit(mix,100+number,530,envelope,.88)
    grit(mix,200+number,2700,envelope,.34)
    mix.lay('rumble_short',0,.9+.1*number,.24,51,265,.089,.4,.092)
    return mix.finish(.63)


def ground(number):
    mix = Mix(.56)
    pitch = (.79,.88,.67)[number-1]
    t = np.arange(len(mix.x))/SR
    mix.lay('imp_heavy_firm',0,pitch,.78,68,1180,fade=.0005)
    mix.lay('imp_deep',.003,1.34*pitch,.62,39,152)
    mix.x *= np.exp(-t/.155)
    grit(mix,300+number,830,np.exp(-t/.085),.68)
    grit(mix,400+number,3400,np.exp(-t/.034),.36)
    return mix.finish(.83)


def pair(number, hit):
    stone, speed, decay = SCORES[number-1]
    mix = Mix(.35 if hit else .46)
    t = np.arange(len(mix.x))/SR
    if hit:
        mix.lay('imp_heavy_firm',0,stone*1.12,.76,95,2050,fade=.0003)
        mix.lay('imp_med',.003,stone*.65,.35,170,2450)
        mix.x *= np.exp(-t/(decay*1.64))
        grit(mix,500+number,2350,np.exp(-t/decay),.73)
        grit(mix,600+number,4800,np.exp(-t/.019),.35)
    else:
        mix.lay('whoosh_slow',0,speed,.48,52,265,.338-.117*speed,.42,.064)
        mix.lay('swish_soft',.115-.064/speed,speed,.09,185,2400)
        gust = np.exp(-((t-.125)/(.041+decay*.53))**2)
        grit(mix,700+number,310,gust,.43)
        grit(mix,800+number,1800,np.exp(-((t-.136)/.115)**2),.25)
    return mix.finish(.79 if hit else .72)


def meta(asset, template):
    dest = Path(str(asset)+'.meta')
    if dest.exists():return
    guid = uuid.uuid5(uuid.NAMESPACE_URL,'ChudSelect/BriarAudio/'+asset.name).hex
    lines = Path(str(template)+'.meta').read_text().splitlines()
    lines[1]='guid: '+guid
    lines=[s.replace('compressionFormat: 1','compressionFormat: 0') for s in lines]
    dest.write_text('\n'.join(lines)+'\n',encoding='utf8')


def main():
    seen = set()
    for kind, count, render in [('Lift',3,pickup), ('Ground',3,ground),
                                ('Miss',10,lambda i:pair(i,False)), ('Hit',10,lambda i:pair(i,True))]:
        for i in range(1,count+1):
            pcm = render(i)
            path = OUT/f'{kind}{i:02}.wav'
            meta(path,OUT.parent/'BriarStrike.wav')
            with wave.open(str(path),'wb') as writer:
                writer.setparams((1,2,SR,0,'NONE','not compressed'))
                writer.writeframes(pcm.tobytes())
            with wave.open(str(path),'rb') as reader:
                assert reader.getparams()[:4]==(1,2,SR,len(pcm))
                raw = reader.readframes(len(pcm))
                assert raw==pcm.tobytes()
            seen.add(hashlib.sha256(raw).digest())
            x = pcm.astype(float)/32768
            db = 10*np.log10(np.mean(x*x))
            print(path.name,round(db,1),'dB RMS, peak at',round(np.argmax(abs(x))/SR,3))
            assert -38<db<-9 and abs(x.mean())<.002 and x[0]==x[-1]==0
            assert .55<abs(x).max()<.9
    assert len(seen)==26
    print('Verified 26 unique mono WAVs')


if __name__=='__main__': main()




