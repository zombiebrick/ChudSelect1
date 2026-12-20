# Authored time slices from the CC0 recordings listed in Source/pickle/Foundry.
# Loaded by forest_foley.py inside Blender. Time is in seconds at the source.
from functools import lru_cache
import aud
import numpy as np
from pathlib import Path

RATE=32000
folder=Path(__file__).resolve().parents[2]/'Source/pickle/Foundry'
@lru_cache(None)
def field(id):
    a=aud.Sound(str(folder/(str(id)+'.mp3'))).resample(RATE,True).cache().data().mean(axis=1).astype(float)
    return a

def perform(key,bank,mix,sample,band,r,rate):
    # Preserve the material differences of the ten banks. Separate the
    # attack, body and falling grit so a contact doesn't become a loud click.
    speed=.64+rate*.43
    material=('Mining','Plank_medium','Wood_heavy','Plate_heavy','Soft_heavy',
              'Mining','Glass_heavy','Punch_heavy','Metal_medium','Wood_heavy')[bank]
    stone=(.65,.36,.21,.25,.42,.82,.25,.12,.28,.58)[bank]
    steel=(.34,.23,.12,.6,.14,.27,.66,.12,.57,.26)[bank]
    def take(id,offset,when,level,pitch,duration,lo=45,hi=9800,attack=.001,tail=.035,peak=None):
        raw=field(id)
        p=offset*RATE+np.arange(round(RATE*duration))*pitch
        v=np.interp(p,np.arange(len(raw)),raw,right=0)
        v=band(v,lo,hi)
        v/=max(np.max(np.abs(v)),1e-6)
        if peak is not None:
            # Align the loudest 5ms window. Retain actual acceleration before it.
            energy=np.convolve(v*v,np.ones(160),mode='same')
            shift=int(peak*RATE)-np.argmax(energy)
            if shift<0:v=v[-shift:]
            else:when+=shift/RATE
        mix(when,v,level,attack,tail)
    def mass(when,level,ratio=1):
        take(218889,1.83,when,level,.59*speed*ratio,.94,33,1250,peak=.024)
    def grit(when,level,duration,ratio=1):
        take(567249,.12+bank*.18,when,level,.59*speed*ratio,duration,75,5300,.007,.12)
        take(569735,.68+bank*.31,when+.036,level*.55,1.06*ratio,duration*.86,620,11200,.004,.11)
    def edge(when,level,pitch=1):
        take(844255,.061,when,level,.61*speed*pitch,.44,600,8600,peak=.012)
    if key=='Miss':
        # Released seven or eight ticks before contact. Two different passes
        # through air crest before the hit, with no hard strike baked in.
        take(59992,0,0,1,.41*speed,.52,50,2400,.016,.12,.093)
        take(60006,0,0,.74,.69*speed,.33,360,9200,.022,.085,.106)
        take(60006,0,0,.62,.29*speed,.49,48,620,.009,.18,.124)
    elif key.startswith('Lift'):
        j=int(key[-1])-1
        sample('cloth4',.002,.37,.58+j*.07,.27)
        take(567249,.97+.31*j,.024,.53,.48*speed,.36,75,1450,.027,.08)
        take(569735,1.3+j,.017,.34,.65,.34,140,3400,.004,.11)
    elif key=='Effort':
        # Different takes from the same performer.
        start=(3.82,1.94,.45,5.24,8.91,3.82,1.94,5.24,.45,8.91)[bank]
        take(511023,start,0,.79,.86*speed,.35,78,5500,.009,.065,.102)
    elif key=='Hit':
        sample('Punch_heavy',0,.93,.63*speed,.29)
        sample('chop',.004,.76,.8*speed,.23)
        grit(.012,.42,.31)
        sample(material if material!='Mining' else 'Punch_medium',.009,.42,.78*speed,.32)
        if bank in (3,6,8):edge(.015,.22)
    elif key=='Marker':
        # Audible edge only on confirmed contacts.
        take(567249,.54,0,.65,1.12*speed,.128,750,7500,.001,.039,.012)
        sample('Punch_medium',0,.83,1.05,.127)
    elif key=='Charged':
        mass(0,1,.83+rate*.17)
        take(567249,.26,.001,.73,.51*speed,.7,70,5350,peak=.009)
        if bank in (3,6,8):edge(.017,steel,.81)
        take(60006,0,.03,.72,.21*speed,.79,60,3300,.014,.29,.081)
        mass(.089,.46,.78)
        sample(material if material!='Mining' else 'Punch_heavy',.014,.76,.54*speed,.42)
        if bank in (1,2,9):sample('chop',.071,.49,.59,.47)
        elif bank in (3,6,8):take(592023,2.88,.045,.29,.63,.89,570,4700,.003,.25)
        grit(.064,stone*.56,.82+stone*.64)
        take(218889,2.14,.26,.14,.48,1.34,60,1500,.09,.3)
    elif key=='Tear':
        # Closely spaced transients fall away behind the 15-tick crest.
        for tick in (0,4,9,14):
            take(567249,r(.08,2.4),tick/60,.76-tick*.016,r(.55,.9),.14,110,5100,.003,.055)
        take(60006,0,.01,.51,.42,.36,70,1700,.022,.1,.145)
    elif key.startswith('Ground'):
        j=int(key[-1])-1
        take(567249,.54+.18*j,0,.72,.71*speed,.26,135,6100,peak=.008)
        take(60006,0,.008,.47,.31*speed,.38,70,2300,.004,.15,.057)
        mass(.002,.76,.96+j*.05)
        grit(.037,.32,.45,.85+j*.14)
    elif key=='Weight':
        mass(0,.88)
    elif key=='Crush':
        take(567249,.72,0,.9,.65*speed,.31,65,5500,peak=.01)
        grit(.024,.56,.51)
    elif key=='Contact':
        take(567249,.36,0,.84,.68*speed,.42,55,3200,peak=.011)
        mass(.014,.67,.89)
    elif key in ('Fault','Fracture'):
        grit(0,.7,.245 if key=='Fault' else .56)
        sample('chop',.003,.37,.69*speed,.22)
    elif key=='Rise':
        grit(.066,.26,.81,.67)
        take(59992,0,.16,.37,.25,.9,60,1250,.14,.19,.51)
        take(60006,0,.02,.42,.29*speed,.81,45,870,.1,.18,.31)
        sample('cloth4',.008,.25,.54,.65)
    elif key=='Bind':
        sample('chop',.012,.61,.54*speed,.4)
        grit(.01,.43,.56,.67)
        mass(.051,.67,.76)
    elif key=='Heart':
        mass(0,.86,.78)
        sample('dropLeather',.099,.24,.82,.29)
    elif key=='Drag':
        take(569735,1.1,0,.7,.51*speed,1.8,190,6400,.023,.063)
        take(567249,1.32,0,.6,.49,1.8,90,2350,.04,.12)
    elif key in ('Crack','Firm'):
        if key=='Crack':
            sample('chop',0,.63,.71*speed,.24)
            take(844255,.09,.004,.34,.82,.22,550,6700,peak=.01)
        else:
            sample('Punch_heavy',0,.67,.57,.38)
            take(767041,.01,.018,.45,.7,.29,70,2100,peak=.012)
    else:
        return False
    return True

