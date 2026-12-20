"""Deterministic close-mic Foley for the basalt greatsword. Run with Blender -b -P."""
from pathlib import Path
import wave, uuid
import numpy as np

out = Path(__file__).resolve().parents[3] / 'Assets/ChudSelect/Champions/pickle/Resources'
rate = 44100
rng = np.random.default_rng(8729)
r = rng.uniform


def signal(length):
    return np.zeros(round(length*rate))


def lay(time, samples):
    start = round(time*rate)
    target = mix[start:start+len(samples)]
    target += samples[:len(target)]


def texture(time, gain, center, decay, attack=.001, width=.75):
    # Resonant grains with independent bandwidth, onset and decay.
    t = np.arange(round(5*decay*rate))/rate
    f = np.fft.rfftfreq(t.size, 1/rate)
    band = np.exp(-.5*((f-center)/(width*center))**2)*np.minimum(f/center,1)
    raw = np.fft.irfft(np.fft.rfft(rng.normal(size=t.size))*band,n=t.size)
    lay(time, gain*raw/raw.std()*np.exp(-t/decay)*(1-np.exp(-t/attack)))


def knock(time,gain,freq,decay,drop):
    t = np.arange(round(6*decay*rate))/rate
    phase = 2*np.pi*freq*(t+drop*.021*(1-np.exp(-t/.021)))
    lay(time,gain*np.sin(phase)*np.exp(-t/decay)*(1-np.exp(-t/.0006)))


def crack(time,gain,pitch=1):
    texture(time,.42*gain,2290*pitch,.013)
    for f,amp,tail in [(244,.81,.044),(457,.39,.031),(1060,.32,.018),(1680,.2,.021)]:
        texture(time,gain*amp,pitch*f,tail,.00055,.46)


def grit(time, span, density, gain):
    for dt in r(0,span,density):
        amp = gain*np.exp(-dt*2/span)*r(.4,1)
        texture(time+dt,amp,r(1350,5800),r(.002,.013),.0003)
        texture(time+dt,amp*1.2,r(410,1630),r(.002,.014),.0004,.41)


def save(name,loop=False,peak=26000):
    # Early stone reflections and a soft limiter, leaving headroom for layering.
    dry = mix.copy()
    for offset,vol in [(.026,.12),(.051,.092),(.077,.065),(.101,.035)]:
        lay(offset, dry*vol)
    wavelet = np.tanh(mix*.92)
    if loop:
        n=round(.2*rate)
        a=np.linspace(0,np.pi/2,n)
        wavelet[:n]=wavelet[-n:]*np.cos(a)+wavelet[:n]*np.sin(a)
        wavelet=wavelet[:-n]
    else:
        wavelet[-1100:] *= np.linspace(1,0,1100)
        wavelet[:32] *= np.linspace(0,1,32)
    assert np.isfinite(wavelet).all()
    audio = np.round(wavelet/np.max(np.abs(wavelet))*peak).astype('<i2')
    assert 1000 < np.max(np.abs(audio)) < 30000
    if loop: assert abs(int(audio[0])-int(audio[-1]))<4000
    print(name, len(audio)/rate, 'RMS dB',20*np.log10(np.linalg.norm(audio/32768)/np.sqrt(len(audio))))
    meta=out/(name+'.wav.meta')
    if not meta.exists():
        lines=(out/'BriarDrag.wav.meta').read_text().splitlines()
        lines[1]='guid: '+uuid.uuid5(uuid.NAMESPACE_URL,'ChudSelect/BriarAudio/'+name).hex
        meta.write_text('\n'.join(lines)+'\n')
    with wave.open(str(out/(name+'.wav')), 'wb') as wav:
        wav.setparams((1,2,rate,0,'NONE','not compressed'))
        wav.writeframes(audio.tobytes())


mix = signal(.51)
crack(.002,.76)
knock(.004,1.1,79,.089,1.82)
texture(.007,.55,265,.063)
crack(.022,.51,.67)
texture(.024,.18,1140,.055)
grit(.035,.258,24,.19)
knock(.016,.64,111,.107,.55)
texture(.014,.29,371,.067,.006)
save('BriarStrike')

mix = signal(1.34)
crack(.003,.91,.66)
knock(.007,1.22,46,.248,2.56)
texture(.001,.82,151,.17,.008)
texture(.04,.5,64,.333,.045)
for dt in [.02,.054,.109,.178,.307]:
    crack(dt,.66*np.exp(-dt*5),r(.46,.87))
    texture(dt,.31*np.exp(-dt*4),610,.084)
grit(.009,.89,122,.192)
knock(.018,.76,94,.13,.46)
for dt in [.11,.168,.244,.44]:
    texture(dt,.19,320,.06,.01)
save('BriarQuake')

mix = signal(.84)
texture(0,.35,910,.039,.005)
knock(.011,1.28,61,.104,2.02)
crack(.012,.94,.8)
texture(.029,.66,182,.105)
crack(.06,.52,.72)
knock(.064,.38,358,.08,.04)
grit(.017,.52,70,.22)
knock(.042,.57,148,.083,.39)
save('BriarPlant')

mix = signal(.423)
texture(0,.38,512,.082,.014)
texture(.042,.33,1740,.054,.013)
for dt in [.006,.033,.055,.068,.078]:
    crack(dt,.23+dt*3,.67+dt*5)
knock(.083,.76,127,.048,.71)
grit(.081,.178,34,.181)
texture(.095,.17,3510,.069)
for j in range(10):
    texture(.012+j*.014,.24,2900*.81**j,.037,.006,.32)
crack(.14,.44,.68)
save('BriarPull')

# Basalt over paving. An uneven low grind under short catches and grit scattering.
mix=signal(2.86)
for dt in np.arange(0,2.85,.033):
    pressure=.8+.16*np.sin(dt*14.7)+.097*np.sin(dt*33.9)
    texture(dt,pressure*r(.11,.25),r(87,217),.083,.013)
    texture(dt,pressure*r(.046,.109),r(430,1170),.074,.012,.47)
    texture(dt,r(.015,.038),r(1800,3360),.059,.011)
    grit(dt,.064,4,.083)
for dt in r(.035,2.81,23):
    texture(dt,r(.19,.48),r(128,303),.033,.002,.41)
    texture(dt,.21,1010,.017)
save('BriarDrag',True)

# Soil drag. Muted root breaks, short clods, dry leaf rustle and soft churn.
mix=signal(3.14)
for dt in np.arange(0,3.13,.035):
    pressure=.63+.21*np.sin(dt*11.8)+.09*np.sin(dt*41.7)
    texture(dt,pressure*r(.12,.33),r(123,289),.072,.018)
    texture(dt,pressure*r(.014,.092),r(820,1530),.063,.014)
    texture(dt,pressure*r(.044,.093),r(2900,4900),.03,.01)
for dt in r(.01,3.11,51):
    texture(dt,r(.1,.33),r(159,458),r(.006,.033),.002,.67)
    for off in r(.001,.037,5):
        texture(dt+off,r(.04,.11),r(1350,5200),.004,.001)
save('BriarSoil',True)

# Double valve and woody pulse, leaving space for the next beat.
mix=signal(.34)
for dt,f,g in [(0,63,.91),(.133,86,.64)]:
    knock(dt,g,f,.051,.7)
    knock(dt,g*.35,f*1.92,.041,.29)
    texture(dt,g*.41,127,.039,.008)
    texture(dt+.012,g*.10,343,.025)
save('BriarHeart')

def rush(duration,low,high):
    for t in np.linspace(0,1,17):
        gain=np.sin(t*np.pi)**1.7
        hz=low*(high/low)**t
        texture(duration*t,.37*gain,hz,.059,.014,.43)
        texture(duration*t,.07*gain,5.3*hz,.026,.006,.79)
mix=signal(.51)
rush(.217,748,74)
knock(.091,.39,71,.07,2.24)
grit(.11,.21,26,.072)
save('BriarSweep')

mix=signal(.62)
for dt in [0,.014,.036,.052,.097]:
    crack(dt,.68*np.exp(-dt*10),r(.62,1.36))
knock(.009,.82,98,.087,.75)
texture(.022,.42,234,.126,.015)
grit(.047,.33,45,.17)
save('BriarCrack')

mix=signal(.58)
rush(.41,83,894)
for dt in [.01,.085,.13,.17,.226,.26,.28,.293]:
    crack(dt,.19,.43+dt*2)
grit(.2,.192,50,.13)
save('BriarRise')

mix=signal(1.82)
knock(.004,1.5,51,.27,3.1)
knock(.013,.88,118,.138,.37)
texture(.01,.82,152,.19,.004)
for dt in [.002,.026,.043,.108,.172,.31,.39]:
    crack(dt,.91*np.exp(-dt*4.8),r(.5,.93))
grit(.01,.82,152,.19)
for dt in [.114,.169,.24,.372]:
    texture(dt,.23,r(176,480),.29,.048,.41)
    texture(dt,.061,1860,.242,.029)
save('BriarBloom')

mix=signal(.46)
knock(.003,.83,60,.071,1.65)
texture(.002,.66,130,.065,.004)
texture(.015,.34,443,.044)
texture(.009,.18,1720,.027)
for dt in [.012,.045,.081]:
    crack(dt,.33*np.exp(-dt*16),r(.42,.71))
grit(.033,.25,25,.16)
save('BriarStep',peak=22800)

# R exit, aligned to 60 Hz simulation time. The first roots unwind,
# then the ground swells from frame 36 to 78. A rising jet of debris
# follows the blade. At frame 101 a tight contact cuts through the tail.
mix=signal(2.33)
for dt in np.arange(0,.69,.055):
    texture(dt,.16,r(234,541),.088,.013)
    texture(dt,.051,r(1350,3760),.059,.01)
for dt in [.018,.112,.23,.47]:
    crack(dt,.22,r(.36,.78))
for f in range(36,78,2):
    u=(f-36)/42
    texture(f/60,.13+.39*u,51+41*u,.077,.016,.57)
    texture(f/60,.04+.15*u,190+166*u,.064,.021)
    grit(f/60,.048,3,.05+.11*u)
burst=78/60
knock(burst,1.39,54,.192,2.46)
texture(burst,.79,130,.142,.001)
texture(burst,.53,525,.056,.002)
texture(burst,.36,3200,.023,.001)
grit(burst,.71,103,.27)
for dt in [.005,.026,.074,.133]:
    crack(burst+dt,.72*np.exp(-dt*9),r(.49,1.16))
for dt in np.linspace(0,.31,12):
    texture(burst+dt,.24,132*2**(dt*9),.048,.017,.6)
catch=101/60
knock(catch,1.1,85,.072,1.45)
crack(catch,.95,.93)
texture(catch+.025,.31,270,.052)
grit(catch+.015,.24,33,.124)
save('BriarRecall')

