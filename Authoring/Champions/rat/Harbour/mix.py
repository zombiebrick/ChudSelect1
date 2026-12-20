"""Rebuild Daniel's foley from CC0 recordings and the project's effects."""
import aud, numpy as np, wave, zipfile
from pathlib import Path
src=Path(__file__).resolve().parent/'Foley'
assets=src.parents[4]/'Assets/ChudSelect'
dst=assets/'Champions/rat/Resources/DanielFoley'
S=44100
rng=np.random.default_rng(724)
def read(p):
    a=aud.Sound.file(str(p)).resample(S,True).data()
    x=a.mean(axis=1).astype(float)
    return x/max(abs(x))
with zipfile.ZipFile(next(src.glob('*.zip'))) as z:
    for i in range(1,11):
        (src/f'{i}.ogg').write_bytes(z.read(f'sword - StarNinjas/sword.{i}.ogg'))
def norm(x):
    return x/np.max(abs(x))
def cut(x,a,b,speed=1):
    return np.interp(np.arange(int(a*S),min(len(x),int(b*S)),speed),np.arange(len(x)),x)
def put(x,y,start=0,gain=1,fade=.015):
    i=int(start*S)
    y=y[:len(x)-i]
    w=np.minimum(1,np.arange(len(y))/(S*fade))
    x[i:i+len(y)]+=gain*norm(y)*w*w[::-1]
def save(name,x):
    x=x-x.mean()
    y=.88*norm(np.tanh(norm(x)*1.65))
    assert np.isfinite(y).all()
    print(name,round(np.std(y),3),round(abs(y[0]-y[-1]),5))
    with wave.open(str(dst/(name+'.wav')),'wb') as f:
        f.setparams((1,2,S,0,'NONE',''))
        f.writeframes((y*32767).astype('<i2').tobytes())
def fx(k):return read(assets/'Resources/RatAudio'/(k+'.mp3'))
sw=fx('swish_hard')
for i in range(1,11):
    a=read(src/f'{i}.ogg')
    onset=np.where(abs(a)>.15)[0][0]/S
    x=np.zeros(int(.84*S))
    put(x,cut(sw,0,.35,1+i*.035),0,.36)
    put(x,cut(a,max(0,onset-.04),onset+.32,.88+i*.021),.032,1,.005)
    t=np.arange(len(x)-int(.104*S))/S
    # Short inharmonic ring with a descending attack.
    f=1060+41*i
    ring=sum(np.sin(np.pi*2*f*r*(t-.006*np.exp(-45*t)))*np.exp(-t*(7+r*2))/r for r in (1,1.018,1.74,2.81,4.16))
    put(x,ring,.104,.26,.004)
    save('edge'+str(i),x)
earth=read(src/'dig_underground_1.mp3')
stone=read(src/'shovel_0.ogg')
for out in (False,True):
    x=np.zeros(int(S*(1.48 if out else .82)))
    put(x,cut(fx('imp_deep'),0,1,.79 if out else .98),.018,.96,.005)
    put(x,cut(earth,.36,1.47,.91)[::1 if out else -1],0,.66)
    if out:put(x,cut(fx('boom_med'),0,1,.74),.052,.68)
    for j in range(19):
        put(x,cut(stone,0,.22,rng.uniform(.54,1.45)),.006+j**1.5*(.015 if out else .008),.52/(1+j*.28),.002)
    save('upheaval' if out else 'collapse',x)
# Fold preroll over the end so that the underground bed loops mid-grain.
x=np.zeros(S*5)
for i in range(10):
    put(x,cut(earth,.22,1.48,rng.uniform(.68,1.16))[::(-1)**i],i*.4,.8,.18)
    put(x,cut(fx('rumble'),0,1.6,.86),i*.4,.48,.24)
x[-S:]+=x[:S]
loop=x[S:]
loop[-128:]+=np.linspace(0,1,128)*(loop[0]-loop[-1])
save('tunnel',loop)
breath=read(next(src.glob('*.wav')))
freq=np.fft.rfftfreq(len(breath),1/S)
breath=np.fft.irfft(np.fft.rfft(breath)*np.clip((freq-190)/200,0,1),n=len(breath))
for key,a,b,rate in [('draw',.54,1.19,.81),('rasp',1.61,3.14,.745),('rasp2',.53,1.62,.69)]:
    x=cut(breath,a,b,rate)
    t=np.arange(len(x))/S
    # Rattle follows the recorded air pressure.
    env=np.sqrt(np.convolve(x*x,np.ones(600)/600,'same'))
    if key!='draw':
        phase=np.cumsum(2*np.pi*(92+6*np.sin(9*t)+rng.normal(0,32,len(x)))/S)
        x=x*(1+.19*np.sin(phase))+.26*env*sum(np.sin(n*phase) for n in (2,3,5,7))
    w=np.minimum(1,t/.082)
    save(key,x*w*w[::-1])

# C pack and wheel, close transients with a band-limited paper texture.
def layer(duration,*parts):
    x=np.zeros(round(S*duration))
    for name,start,speed,level in parts:
        a=fx(name)
        onset=np.flatnonzero(abs(a)>.12)[0]/S
        put(x,cut(a,max(0,onset-.004),len(a)/S,speed),start,level,.002)
    return x
def hiss(length,lo,hi):
    f=np.fft.rfftfreq(length,1/S)
    return norm(np.fft.irfft(np.fft.rfft(rng.normal(size=length))*np.minimum(1,f/lo)**2/(1+(f/hi)**4),n=length))
x=layer(.43,('shutter',.169,1.15,.45),('clack',.213,1.58,.47))
t=np.arange(len(x))/S
for start,length in [(0,.15),(.22,.19)]:
    env=np.sin(np.pi*np.clip((t-start)/length,0,1))**2
    x+=hiss(len(x),1500,7100)*env*(.3+.11*np.sin(174*t)+.13*np.sin(281*t))
save('packet',x)
save('wheel',layer(.155,('scissors',0,1.69,.68),('snap',.023,1.21,1),('clack',.061,1.68,.46)))
save('contact',layer(.34,('k_hit',0,.85,.78),('imp_med',.012,1.14,1),('wood',.028,1.5,.53)))
# Freesound 816237 (CC0) and 15405 (CC BY 4.0), see DanielFoley credits.
crunch=read(src/'Crunch.mp3')
blip=read(src/'Blip2.mp3')
x=layer(.52,('imp_heavy_firm',0,.8,.62),('imp_deep',.009,1.14,.65))
t=np.arange(len(x))/S
# Pitch fall and a tight doubled fracture rather than a trailing chew.
x+=.7*np.sin(2*np.pi*(56*t+5.3*(1-np.exp(-29*t))))*np.exp(-17*t)*np.minimum(1,t/.003)
put(x,cut(crunch,.008,.235,.91),0,1,.001)
put(x,cut(blip,0,.145,.61),.004,.59,.001)
save('bite',x)
x=np.zeros(round(.47*S))
t=np.arange(len(x))/S
put(x,cut(crunch,.008,.205,.66),0,1,.001)
state=rng.bit_generator.state
x+=hiss(len(x),1750,6300)*np.sin(np.pi*t/.47)**2*(.29+.09*np.sin(128*t))
for i in range(6):
    put(x,cut(blip,0,.043,.42+i*.11),.085+i*.044,.16-i*.021,.002)
save('crack',x)
rng.bit_generator.state=state
proof=np.zeros(round(.68*S))
for key,at,gain in [('bite',0,1),('crack',.024,.68)]:
    put(proof,read(dst/(key+'.wav')),at,gain,.001)
with wave.open(str(src.parent/'Chomp.wav'),'wb') as f:
    f.setparams((1,2,S,0,'NONE',''))
    f.writeframes((norm(proof)*30400).astype('<i2').tobytes())
# Channel pulls into a two-second crescendo, then a downbeat and a seamless pulse.
x=layer(2,('riser',0,.75,.48),('rwhoosh',.88,.73,.66))
t=np.arange(len(x))/S
x+=hiss(len(x),480,3600)*(.1+.58*(t/2)**3)
x+=np.sin(2*np.pi*(55*t+18*t*t))*(.08+.14*t)
put(x,cut(breath,.52,1.19,.46),.08,.58,.09)
save('vacuum',x*np.minimum(1,t/.03)*np.minimum(1,(2-t)/.036))
save('surge',layer(1.29,('boom_med',0,.91,.91),('imp_deep',.014,.81,1),('glass',.051,.89,.48),('whoosh_med',.086,.57,.73)))
x=np.zeros(S*2)
t=np.arange(len(x))/S
for at in (0,.5,1,1.5):
    put(x,fx('imp_deep')[:int(.31*S)],at,.64,.017)
    put(x,cut(fx('k_step'),0,.15,.89),at+.15,.22)
x+=hiss(len(x),135,940)*(.23+.16*np.cos(4*np.pi*t))
x+=.07*np.sin(2*np.pi*73*t+1.5*np.sin(4*np.pi*t))
x[-64:]+=np.linspace(0,1,64)*(x[0]-x[-1])
save('pulse',x)

# Dry A/B proof. Whiff, contact, full Q, C, R and release.
reel=np.zeros(S*11)
assert len(list(dst.glob('*.wav')))==24
for name,when,gain in [('edge5',0,.64),('edge2',.88,.64),('contact',.92,.86),
    ('bite',1.86,.85),('crack',1.884,.58),('packet',2.86,.61),('wheel',3.65,.6),
    ('wheel',3.86,.66),('draw',4.19,.65),('vacuum',5.52,.74),('surge',7.52,.95),
    ('pulse',7.67,.32),('collapse',9.72,.56)]:
    with wave.open(str(dst/(name+'.wav'))) as f:
        assert f.getframerate()==S and f.getnchannels()==1
        y=np.frombuffer(f.readframes(f.getnframes()),dtype='<i2')/32768.
    if name=='pulse':assert y[0]==y[-1]
    put(reel,y,when,gain,.002)
with wave.open(str(src.parent/'Feedback.wav'),'wb') as f:
    f.setparams((1,2,S,0,'NONE',''))
    f.writeframes((norm(reel)*30400).astype('<i2').tobytes())
