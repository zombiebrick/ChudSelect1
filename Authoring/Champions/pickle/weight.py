from pathlib import Path
src=(Path(__file__).parent/'review_forms.py').read_text()
exec(src.split('def contact():')[0])
from mathutils import Euler
from math import pi,sin,cos,tau,radians,sqrt
loc=[Matrix(v) for v in pose(341,local=True)]
def world(L):
    W=L.copy()
    for i in reversed(range(len(W))):
        if parents[i]>=0:W[i]=W[parents[i]]@W[i]
    return W
orig=world(loc)
ix=names.index

V=Vector
def R(x,y,z):
    return Euler(tuple(map(radians,(x,y,z))),'ZXY').to_matrix().to_4x4()
def T(x):return Matrix.Translation(V(x))
def ik(W,a,b,c,target,pole):
    origin=W[a].translation
    d=target-origin
    l=max(.001,d.length)
    d.normalize()
    first=loc[b].translation
    second=loc[c].translation
    h=first.length;k=second.length
    x=(l*l+h*h-k*k)/(2*l)
    mid=origin+d*x+(pole-d*d.dot(pole)).normalized()*sqrt(max(.0001,h*h-x*x))
    for parent,j,joint,start in [(a,b,mid,origin),(b,c,target,mid)]:
        vec=joint-start
        aim=(orig[parent].to_3x3()@loc[j].translation).rotation_difference(vec)
        W[parent]=(aim.to_matrix().to_4x4()@orig[parent]);W[parent].translation=start
        W[j]=orig[j].copy();W[j].translation=joint

def curve(t,keys):
    for (s,*a),(e,*b) in zip(keys,keys[1:]):
        if t<=e:
            u=(t-s)/(e-s);u=u*u*(3-2*u)
            return [x+(y-x)*u for x,y in zip(a,b)]
    return keys[-1][1:]
# Frame, trunk lean/twist/roll, compression, shoulder to grip vector, blade heading/elevation/roll
base=(9,16,-6,.061, .29,-.47,-.34, 155,-22,86)
lift=(34,27,-15,.255, .30,-.59,-.26, 146,-13,57)
brace=(-18,28,-10,.045, .17,.60,.37, 44,116,48)
strike=(47,-16,-9,.275, .12,-.46,.57, -3,-17,77)
follow=(35,-31,-10,.226, .25,-.54,.51, -29,-14,28)
keysQ=[(0,*base),(12,*lift),(19,22,48,-22,.212,.49,-.18,-.15,119,-25,8),
 (27,-8,40,-18,.115,.48,.41,.16,86,35,23),(34,*brace),(37,-9,16,-8,.06,.15,.63,.39,13,95,75),
 (42,*strike),(46,*strike),(55,*follow),
 (63,6,-40,8,.095,.45,.16,.32,-61,41,43),
 (70,-24,-22,6,.014,.24,.56,.32,-37,121,68),
 (74,-12,-7,3,.035,.08,.64,.42,-10,92,82),
 (79,55,12,5,.30,.09,-.4,.58,0,-17,85),
 (82,51,15,6,.293,.09,-.42,.56,3,-17,81),
 (89,27,-18,-9,.191,.46,-.25,.38,-26,-7,23),
 (96,14,72,-11,.137,.37,-.14,.48,52,1,6),
 (104,9,234,-8,.1,.3,-.11,.51,219,5,4),
 (112,20,360,-5,.143,.2,.03,.57,360,0,4),
 (119,33,403,-12,.21,.25,-.19,.51,410,-9,26),
 (128,20,375,-9,.155,.32,-.18,.41,387,-6,30),
 (137,12,355,-4,.109,.26,.03,.51,360,1,35),
 (141,20,364,-9,.189,.24,-.19,.49,369,-9,45),
 (145,16,401,-14,.144,.51,-.42,-.05,478,-21,26),
 (147,9,376,-6,*base[3:7],515,-22,86)]
keysE=keysQ
keysQ=keysQ[:9]+[
 (62,20,-58,5,.173,.45,-.16,.32,-84,6,12),
 (71,13,131,-9,.104,.24,-.14,.41,115,3,1),
 (79,19,370,-5,.146,.33,-.21,.47,360,1,3),
 (87,28,413,-16,.201,.29,-.36,.4,436,-8,28),
 (94,32,396,-11,.216,.49,-.36,.34,454,-7,47),
 (101,43,385,-15,.289,.43,-.4,.21,462,15,53),
 (109,-14,381,-11,.03,.22,.48,.37,418,74,72),
 (114,-19,372,-4,.086,.13,.55,.32,382,102,84),
 (118,28,358,2,.14,.1,-.05,.47,360,-40,89),
 (124,43,346,7,.186,.18,-.42,.52,356,-82,92),
 (129,56,342,4,.32,.29,-.51,.48,355,-87,89),
 (134,33,354,-7,.206,.18,-.42,.53,365,-70,86),
 (140,13,375,-11,.118,.26,-.34,.54,396,-23,70),
 (147,9,376,-6,*base[3:7],515,-22,86)]
# Grounded two-hand finisher. Match the outgoing spiral, load behind
# the shoulder, then force the tip down through the forward contact.
keysS=keysQ[:14]+[
 (101,34,409,-12,.266,.41,-.31,.28,473,8,49),
 (110,6,402,-18,.141,.24,.33,.41,440,52,66),
 (118,-23,382,-7,.052,.10,.56,.43,381,117,83),
 (121,-15,376,-3,.062,.12,.57,.39,374,107,87),
 (124,19,366,-2,.143,.09,.18,.45,366,51,89),
 (126,46,360,-4,.252,.08,-.31,.51,360,-23,90),
 (129,56,348,2,.31,.10,-.42,.47,358,-25,88),
 (135,38,352,-5,.216,.14,-.43,.46,365,-19,86),
 (140,31,378,-9,.167,.21,-.39,.42,391,-11,73),
 (147,9,376,-6,*base[3:7],515,-22,86)]
# One continuous 107-tick phrase. Cut only after interpolation; both tangents
# and grip sockets then survive the boundaries at 29, 61, and the repeat.
# tick, lean, turn, roll, sink, hand height, blade yaw/elevation/roll, hip x/z/yaw
phrase=[
 (0,19,32,-12,.17,-.32,94,-11,14,.075,-.05,21),
 (6,6,49,-16,.12,.08,112,21,15,.126,-.1,19),
 (9,11,24,-11,.11,.04,73,19,13,.015,-.016,0),
 (12,23,-15,-4,.16,-.23,0,3,8,-.090,.103,-19),
 (16,30,-51,6,.21,-.36,-66,-9,3,-.14,.117,-28),
 (21,26,-72,16,.189,-.24,-111,2,4,-.17,.067,-36),
 (26,8,-69,17,.092,.06,-137,24,26,-.14,-.018,-24),
 (30,3,-57,15,.115,.155,-144,37,39,-.071,-.11,-12),
 (34,13,-44,6,.201,-.039,-122,20,20,-.029,-.129,0),
 (38,24,-25,-1,.233,-.39,-84,-5,-14,.018,-.033,9),
 (42,17,14,-5,.14,-.21,0,1,-12,.097,.093,21),
 (46,6,52,-12,.091,.075,70,22,-4,.127,.064,30),
 # Roll the second cut over the shoulder. The pelvis starts unwinding
 # while the blade is still travelling outward, then drives the descent.
 (51,-4,70,-18,.086,.23,117,38,12,.155,.011,34),
 (56,1,77,-19,.119,.215,143,32,25,.148,-.063,30),
 (61,9,72,-16,.161,.13,152,25,40,.112,-.117,19),
 (66,10,58,-14,.172,.163,138,35,51,.05,-.15,8),
 (71,1,43,-11,.132,.325,104,59,66,-.005,-.143,1),
 (76,-14,31,-7,.061,.565,57,89,77,-.041,-.088,-9),
 (78,-15,24,-4,.042,.59,35,91,81,-.06,-.043,-17),
 (80,-7,13,-2,.059,.463,17,71,84,-.083,.017,-25),
 (82,12,-1,-1,.124,.092,6,32,85,-.103,.089,-31),
 (84,34,-17,-3,.212,-.39,0,-17,84,-.12,.136,-34),
 (87,41,-28,-7,.255,-.43,-12,-17,78,-.133,.154,-29),
 (91,38,-24,-11,.247,-.45,-10,-16,64,-.099,.123,-13),
 (96,31,-7,-13,.216,-.44,14,-14,39,-.033,.076,4),
 (102,25,17,-12,.19,-.397,59,-13,21,.033,.007,16)]
def swing(name,t):
    j=int(name[-1])-1
    tick=[0,29,61][j]+[29,32,46][j]*t
    knots=[(phrase[-1][0]-107,*phrase[-1][1:]),*phrase,
           (107,*phrase[0][1:]),(113,*phrase[1][1:])]
    i=next(i for i in range(1,len(knots)-2) if tick<=knots[i+1][0])
    a,b,c,d=knots[i-1:i+3]
    span=c[0]-b[0];u=(tick-b[0])/span
    def spline(k):
        m=(c[k]-a[k])/(c[0]-a[0])
        n=(d[k]-b[k])/(d[0]-b[0])
        return b[k]+(c[k]-b[k])*u*u*(3-2*u)+span*u*(1-u)*((1-u)*m-u*n)
    # Reuse the momentum at phrase boundaries but keep basic cuts in front
    # of the shoulder. Reserve full-body rotations for Rootbreaker.
    pitch,yaw,roll,drop,gy,az,el,tw,x,z,turn=[spline(k) for k in range(1,len(b))]
    return (12+(pitch-12)*.8,yaw*.77,roll*.68,.14+(drop-.14)*.7,
            gy,az*.76,el,tw,x*.69,z*.72,turn*.71)
def key(name,t):
    # Preserve angular velocity through takeoff and through the throw.
    if (name in ('Heave','Slam') and t>=87) or (name=='Tether' and t>=112):
        keys=keysQ if name=='Heave' else keysS if name=='Slam' else keysE
        knots=keys+[(154,*keys[-1][1:])]
        i=next(i for i in range(1,len(keys)-1) if t<=keys[i+1][0])
        a,b,c,d=knots[i-1:i+3]
        span=c[0]-b[0];u=(t-b[0])/span
        def tangent(a,b,c):
            l,r=b-a,c-b
            return 2*l*r/(l+r) if l*r>0 else 0
        def smooth(k):
            m=2*tangent(a[k],b[k],c[k])/(c[0]-a[0])
            n=2*tangent(b[k],c[k],d[k])/(d[0]-b[0])
            return b[k]+(c[k]-b[k])*u*u*(3-2*u)+span*u*(1-u)*((1-u)*m-u*n)
        return tuple(smooth(k) for k in range(1,len(b)))
    if name=='Heave':return curve(t,keysQ)
    if name=='Tether':return curve(t,keysE)
    if name=='Leap':
        return curve(t,[(0,*base),(6,-7,18,-11,-.035,.27,-.5,-.38,163,-24,81),
          (15,20,29,-8,.016,.31,-.26,-.46,146,-10,64),
          (23,38,14,2,.053,.45,.04,-.37,131,9,58),
          (30,32,14,-9,.133,.34,-.31,-.38,151,-10,77),
          (34,43,15,-12,.263,.27,-.48,-.4,162,-16,88),(45,*base)])
    if name.startswith('Chop'):
        pitch,yaw,roll,drop,gy,az,el,tw,*_=swing(name,t)
        return pitch,yaw,roll,drop,0,gy,0,az,el,tw
    return base
def frame(name,t):
    tether=name=='Tether'
    if name=='Slam':t+=94
    if tether:t+=89
    W=[v.copy() for v in orig]
    pitch,yaw,roll,crouch,gx,gy,gz,az,el,tw=key(name,t)
    drift=sway=0
    w=0
    cycle=name in ['Walk','Haul']
    idle=name=='Rest'
    jumping=name=='Leap'
    run=name=='Haul'
    if idle:
        w=t*tau/300
        breath=sin(2*w-.34)+.24*sin(4*w)
        look=sin(w)**7
        pitch+=4*breath-4*look
        yaw+=7*sin(w)+10*look
        roll+=5*sin(w+.31)
        drift=.09*sin(w+.8)
        crouch+=.043*breath+.018*cos(w)
        gy+=.05*sin(w*2-1)
        az+=5*sin(w-.72)
    elif cycle:
        w=t*tau/60
        # Each planted heel takes load before a delayed one-handed pull.
        beat=2*w-pi
        press=cos(beat-.7)
        effort=sin(beat-.94)
        drift=.013*sin(w-.35)
        if run:
            # Every fourth stride, take up the slack, lift and re-seat both hands.
            load=max(0,cos(w*.25-1.10))**9
            heave=max(0,cos(w*.25-1.79))**10
            settle=max(0,cos(w*.25-2.30))**12
            pitch=45+3*press+5*load-10*heave+3*settle
            yaw=39+4*sin(w-.28)+6*load-8*heave
            roll=-5+2*sin(w+.36)+5*heave
            crouch=.085+.035*press+.04*load-.034*heave
            az=141+3*sin(w-.56)+4*load-7*heave
            tw=87+2*cos(w)
        else:
            # Draw a single straight furrow. Drive from the loaded shoulder
            # instead of pivoting the whole torso left and right.
            drift=.005*sin(w-.35)
            pitch=23+3.4*press
            yaw=10+2.8*sin(w-.31)-2*effort
            roll=-2.6-.85*sin(w-.66)
            crouch=.075+.024*press
            gy=-.442+.055*effort
            gz=-.396+.089*sin(beat-1.26)
            gx=.16-.011*sin(w)
            az=179+.7*sin(w-.91)
            tw=89+.7*cos(w-.74)
    def ease(x):
        x=max(0,min(1,x));return x*x*(3-2*x)
    strike=name.startswith('Chop') or name in ('Heave','Slam') or tether
    catch=load=pivot=lag=hipz=impulse=0
    if run:catch=1
    if strike:
        heavy=name in ('Heave','Slam') or tether
        u=t if heavy else t*40
        beat=42 if heavy else 20 if name=='Chop3' else 16
        catch=ease(u/(10 if heavy else 6))*ease(((147 if heavy else 40)-u)/(9 if heavy else 8))
        load=ease(u/7)*ease(((147 if heavy else 40)-u)/6)
        beats=([42,79] if tether else [42,126]) if heavy else [beat]
        impulse=sum(math.exp(-((u-hit-1.7)/3.15)**2) for hit in beats)
        lag=sum(18*math.exp(-((u-hit+1)/3.3)**2)-11*math.exp(-((u-hit-4)/3.1)**2) for hit in beats)
        if heavy:
            pivot,drift,hipz,extra=curve(u,[
                (0,0,0,0,0),(11,18,.14,-.105,.041),(21,11,.105,-.09,.035),
                (32,-6,-.11,-.131,.016),(38,-15,-.115,.01,.061),
                (43,-28,-.12,.181,.107),(51,-20,-.093,.175,.036),(60,23,.076,.018,.12),
                (71,-16,-.059,-.112,.024),(80,22,.113,.166,.071),(89,-8,-.11,.06,.009),
                (103,232,.041,-.066,.049),(112,370,-.08,.151,.052),
                (120,390,-.121,.166,.079),(129,366,-.045,.079,.051),
                (137,348,.069,-.059,.043),(143,384,.15,.012,.093),(147,360,0,0,0)])
            # No pause when the edge passes behind the thrower's back.
            if tether and 89<=u<=112:
                v=(u-89)/23
                az=-26+386*v*v*(2.5-1.5*v)
                yaw=-18+378*v*v*(2.7-1.7*v)
                pivot=-8+378*v*v*(3-2*v)
            if not tether and u>=55:
                pivot,drift,hipz,extra=curve(u,[
                    (55,-4,-.018,.11,.072),(62,-30,-.108,-.05,.032),
                    (79,379,.096,.109,.056),(89,393,.09,.034,.039),
                    (101,378,.04,-.108,.045),(112,361,-.04,.021,.003),
                    (126,345,-.02,.039,.047),(137,377,.034,-.051,.032),(147,360,0,0,0)])
                if 62<=u<=79:
                    v=(u-62)/17
                    az=-84+444*v*v*(2.35-1.35*v)
                    yaw=-58+428*v*v*(2.6-1.6*v)
                    pivot=-30+409*v*v*(2.85-1.85*v)
            crouch+=extra
        else:
            catch=1
            # Let compression peak just after real contact, irrespective of clip length.
            beat=(12,13,23)[int(name[-1])-1]
            elapsed=t*(29,32,46)[int(name[-1])-1]
            impulse=math.exp(-((elapsed-beat-1.6)/3.15)**2)*load
            lag=load*(16*math.exp(-((elapsed-beat+1)/3.3)**2)-10*math.exp(-((elapsed-beat-4)/3.1)**2))
            drift,hipz,pivot=swing(name,t)[-3:]
            crouch+=.055*impulse
            pitch+=5*impulse
        roll+=load*(3*sin(u*.32)-8*impulse) if heavy else -4*impulse
    # Lean in the travel plane before rotating the shoulders for a trailing grip.
    trunk=R(pitch,0,roll)@R(0,yaw,0) if run else R(pitch,yaw,roll)
    pelvic=R(0,pivot,0)
    W[27]=T((drift,1.48-crouch+sway,0))@trunk
    W[27].translation+=trunk@V((0,.45,0))-V((0,.45,0))+V((0,hipz,0))
    if strike:
        W[27].translation.y+=.29*(1-cos(radians(pitch)))
        size=1-.044*impulse+.019*max(0,-pitch/31)*load
        W[27]@=Matrix.Diagonal((size,size,size,1))
    for side,a,b,c in [(1,33,31,29),(-1,39,37,35)]:
        h=V((side*.2+drift*.59,.88-crouch+sway,0))
        if name=='Walk':h.x=side*.159+drift
        if strike:h=V((drift,.88-crouch,hipz))+pelvic@V((.20*side,0,0))
        W[a].translation=h
        step=lift=toe=0
        if cycle:
            ph=w+(pi if side<0 else 0)
            step=(.56 if run else .32)*sin(ph)
            lift=(.33 if run else .087)*max(0,cos(ph))**2
            toe=36*max(0,cos(ph))*max(0,-sin(ph)*2)
        if jumping:
            f=sin(pi*min(t/31,1))
            lift=f*(.31+.09*side*cos(t*pi/30))
            step=f*side*.41*cos((t-8)*pi/23);toe=f*(31-16*side)
        ankle=V((h.x+side*.04,.11+lift+sway+.19*sin(radians(toe)),step-.08*side))
        axis=0
        if strike:
            front=-side
            anchor=V((.24*side,.11,-.08*side))
            foot=V((.32*side,.11,front*.27))
            start=0 if front==1 else 4
            end=147 if heavy else 40
            contact=ease((u-start)/4)*ease((end-u-start)/4)
            if not heavy:
                contact=1
                foot=V((.31*side,.11,front*.165))
            ankle=anchor.lerp(foot,contact)
            ankle.y+=.12*sin(pi*contact)
            axis=side*contact*15
            if not heavy:
                clock=(0,29,61)[int(name[-1])-1]+elapsed
                # A support-foot turn followed by a staggered replant.
                for begin,end in ([(16,31),(67,81)] if side>0 else [(33,47),(86,104)]):
                    f=ease((clock-begin)/(end-begin))
                    rise=sin(pi*f)**2
                    ankle.y+=.11*rise
                    ankle.z+=.14*rise
                    ankle.x+=side*.072*rise
                    toe+=18*rise
                axis+=pivot*.61
            if heavy:
                turn=ease((u-(88 if side<0 else 96))/17) if tether else ease((u-(61 if side<0 else 67))/15)
                ankle=R(0,360*turn,0)@ankle
                ankle.y+=.215*sin(pi*turn)**2
                axis+=360*turn+22*sin(pi*turn)
                if name=='Heave' and u>=101:
                    tuck=ease((u-101)/11)*ease((126-u)/8)
                    ankle.y+=tuck*(.28+.09*side)
                    ankle.z+=side*.24*tuck
                    toe+=tuck*(25-18*side)
                    pin=ease((u-114)/11)*ease((141-u)/10)
                    ankle=ankle.lerp(V((side*.109,.11,-.025*side)),pin)
        ik(W,a,b,c,ankle,R(0,pivot,0)@V((.13*side,0,1)))
        W[c]=T(ankle)@R(toe,axis+side*8,0)
    for a,b,c in [(7,6,4),(14,13,11)]:
        W[a]=W[27]@loc[a]
        if a==7:
            grip=W[a].translation+R(0,yaw,0)@V((gx,gy,gz))
            if run:
                grip=W[27].translation+V((.33+.021*sin(w),-.346+.035*effort-.05*load+.125*heave,-.058+.082*heave-.055*load))
            if strike:
                height=max(-.48,min(.66,gy+.07))
                radius=.57-.30*max(0,height)-.075*impulse
                lead=R(0,yaw,0)
                offset=V((.09+.13*sin(radians(az-yaw)),height,radius))
                destination=W[27].translation+lead@offset
                destination.y=max(.765,destination.y)
                grip=grip.lerp(destination,catch)
            if idle or cycle:el=-math.degrees(math.asin((grip.y-.04)/2.83))
            else:el=max(el,-math.degrees(math.asin(min(.999,(grip.y-.038)/2.83))))
            # The long corner is on local -X, rotate that edge down to kiss the turf.
            tilt=.439*sin(radians(tw))
            contact=math.degrees(math.atan2(tilt,2.83)+math.asin((.04-grip.y)/sqrt(2.83**2+tilt**2)))
            if name=='Heave' and 116<=t<=139:el=key(name,t)[8]
            elif cycle or idle or name=='Heave' and 42<=t<=49 or name=='Slam' and 126<=t<=135:el=contact
            else:el=max(contact,el)
            rot=R(-el,az,tw)
            W[2]=T(grip)@rot
            ik(W,a,b,c,grip-rot.to_3x3()@V((.011,.041,.054)),R(0,yaw,0)@V((.8,-1,-.5)))
            W[c]=W[2]@T((-.011,-.041,-.054))
        else:

            target=W[a].translation+R(0,yaw,0)@V((-.28-.21*abs(sin(w)),-.38+.33*sin(w),.17+(.52*sin(w+.45) if cycle else .09*cos(w))))
            if cycle and not run:
                target=W[a].translation+R(0,yaw,0)@V((-.115,-.456+.09*sin(w),.158+.316*sin(w-.25)))
            elif tether:
                stretch=ease((t-112)/8)*ease((135-t)/7)
                target=W[a].translation+R(0,yaw,0)@V((-.19,-.29-.12*stretch,.27-.64*stretch))
                catch*=1-stretch
            elif jumping:
                f=sin(pi*min(t/31,1))
                target+=V((-.21*f,.53*f*cos((t-5)*pi/27),.25*f))
            # Palm centroid lies against the near radial face of the grip.
            axis=W[2].to_quaternion()@Quaternion((0,0,1),pi)
            wrist=Quaternion(R(25,yaw,10).to_quaternion()).slerp(axis,catch)
            palm=W[2]@V((.053,.035,-.319))
            target=target.lerp(palm-wrist@V((-.013,.035,.052)),catch)
            ik(W,a,b,c,target,R(0,yaw,0)@V((-.9,-1,-.45)))
            W[c]=T(target)@wrist.to_matrix().to_4x4()
    L=[m.copy() for m in loc]
    for i in [2,4,6,7,11,13,14,27,29,31,33,35,37,39]:
        L[i]=W[parents[i]].inverted()@W[i]
    L[17]=loc[17]@R(-pitch*.24+5*sin(2*w-.71),5*sin(w),-roll*.54+3*cos(w-.57))
    if cycle or jumping:
        neck=T((0,.18,.018))
        L[26]=neck@R(-pitch*.66+3*sin(2*w-.88),-yaw*.61,-roll*.57)@neck.inverted()@loc[26]
    if strike:
        # The new head is Portrait. Lead the next cut with the eyes and damp torso roll.
        nod=R(-pitch*.38-lag*.29,-yaw*.53 if not heavy else -.21*(yaw-pivot),-roll*.48)
        neck=T((0,.18,.018))
        L[26]=neck@nod@neck.inverted()@loc[26]
        stretch=.105*impulse+.016*lag/12
        L[17]=loc[17]@R(-pitch*.35-lag,-.21*(yaw-pivot),-roll*.68+lag*.42)@Matrix.Diagonal((1+stretch*.5,1-stretch,1+stretch*.5,1))
    return L

def kneel(t):
    # World-space anchors keep the planted wrist, foot and stone still
    # while the torso exhales and loads the rear leg for extraction.
    W=[m.copy() for m in orig]
    pitch,yaw,roll,y,z,x=curve(t,[
        (0,-8,-11,-5,.81,-.07,-.035),(4,-13,-17,-7,.84,-.08,-.025),
        (8,12,-9,4,.72,-.03,.032),(12,43,6,12,.49,.01,.015),
        (15,56,9,14,.45,.018,-.005),(21,47,7,11,.475,.01,.008),
        (26,50,6,12,.46,.016,-.01),(31,42,3,10,.5,.03,.026),
        (34,48,2,7,.478,.05,.05),(39,15,-16,-4,.737,.022,.066),
        (42,-9,-25,-11,.838,-.02,.046),(46,2,-6,-8,.77,0,.042),
        (53,9,16,-6,.819,0,.04)])
    trunk=R(pitch,yaw,roll)
    pelvis=V((x,y,z))
    W[27]=T(pelvis+trunk@V((0,.6,0)))@trunk
    def smooth(k):return curve(t,k)
    plant,=smooth([(0,0),(12,1),(34,1),(48,0)])
    for s,a,b,c in [(1,33,31,29),(-1,39,37,35)]:
        W[a].translation=pelvis+V((.194*s,0,0))
        ankle=V((.24*s,.11,-.08*s)).lerp(
            V((.34,.11,.40)) if s>0 else V((-.258,.277,-.318)),plant)
        ankle.y+=.113*sin(pi*plant)
        ik(W,a,b,c,ankle,V((.18*s,0,1)))
        W[c]=T(ankle)@R(67*plant if s<0 else 0,12*s,0)
    gx,gy,gz,tilt,az,tw=smooth([
        (0,.52,2.08,.32,42,9,71),(4,.46,2.14,.31,39,9,71),
        (8,.54,1.82,.73,59,9,71),(12,.50,1.24,.84,90,9,71),
        (33,.50,1.24,.84,90,9,71),(36,.50,1.37,.815,88,9,71),
        (41,.68,1.94,.47,41,20,71),(45,.94,1.55,.18,25,65,54),
        (49,.95,1.02,-.19,11,125,66),(53,.70,.88,-.48,8,155,86)])
    W[2]=T((gx,gy,gz))@R(tilt,az,tw)
    hand=W[2]@T((-.011,-.041,-.054))
    W[7]=W[27]@loc[7]
    ik(W,7,6,4,hand.translation,V((.88,-.8,-.44)))
    W[4]=hand
    W[14]=W[27]@loc[14]
    px,py,pz,bend=smooth([
        (0,-.54,1.16,.43,15),(5,-.76,1.26,.24,25),
        (9,-.62,.63,.68,48),(13,-.39,.099,.78,85),
        (35,-.39,.099,.78,85),(39,-.56,.77,.43,56),
        (43,-.83,1.17,.12,22),(53,-.48,1.07,.5,25)])
    palm=V((px,py,pz))
    reach=palm-W[14].translation
    if reach.length>.814:palm=W[14].translation+reach.normalized()*.814
    ik(W,14,13,11,palm,V((-.84,.15,-.77)))
    W[11]=T(palm)@R(bend,-8,10)
    L=[m.copy() for m in loc]
    for i in [2,4,6,7,11,13,14,27,29,31,33,35,37,39]:
        L[i]=W[parents[i]].inverted()@W[i]
    nod,=smooth([(0,-18),(7,8),(15,18),(20,1),(32,-12),(42,-4),(53,0)])
    neck=T((0,.18,.018))
    L[26]=neck@R(-pitch*.52+nod,-yaw*.41,-roll*.45)@neck.inverted()@loc[26]
    blend,=smooth([(0,0),(46,0),(53,1)])
    return [a.lerp(b,blend) for a,b in zip(L,rows['Rest'][0])]

clips={'Rest':300,'Walk':60,'Haul':240,'Leap':45,'Chop1':29,'Chop2':32,'Chop3':46,'Heave':147,'Tether':57,'Slam':53,'Kneel':53}
assets=root/'Assets/ChudSelect/Champions/pickle/Resources'
rows={}
with (out/'RootMotion.bytes').open('wb') as bin:
    for name,length in clips.items():
        print('Clip',name,flush=True)
        poses=[]
        bin.write(struct.pack('<i',length+1))
        errors=[]
        for j in range(length+1):
            L=kneel(j) if name=='Kneel' else frame(name,j/length if name.startswith('Chop') else j)
            if name=='Tether' and j>=44:
                # Catch with both hands and carry the pull into the Q3 preload.
                # Finish on Heave 93, one sample before the first playable Q3 pose.
                target=rows['Heave'][max(87,93-(length-j))]
                x=min(1,(j-44)/10)
                mix=x*x*(3-2*x)
                L=[a.lerp(b,mix) if mix<1 else b.copy() for a,b in zip(L,target)]
            poses.append(L)
            tip=world(L)[2]@V((-.439,0,2.83))
            errors.append(tip.y)
            for m in L:
                v=m.translation;q=m.to_quaternion()
                bin.write(struct.pack('<10f',*v,q.x,q.y,q.z,q.w,*m.to_scale()))
        rows[name]=poses
        print('tip limits',min(errors),max(errors))
if '--blend' in sys.argv:
    bpy.ops.wm.open_mainfile(filepath=str(out/'11-Broccosloan.blend'))
    arm=bpy.data.objects['BriarRig']
    arm.animation_data_create()
    basis=Matrix(convert.tolist()).to_4x4()
    C={}
    for bone in arm.pose.bones:
        inv=bone.bone.matrix_local.inverted()
        if bone.parent:inv=inv@bone.parent.bone.matrix_local
        C[ix(bone.name)]=inv@basis
    for name,poses in rows.items():
        action=bpy.data.actions.new('Burden '+name);action.use_fake_user=True
        arm.animation_data.action=action
        last={}
        for j,L in enumerate(poses):
            for i,change in C.items():
                b=arm.pose.bones[names[i]]
                b.matrix_basis=change@L[i]@basis.transposed()
                if i in last and last[i].dot(b.rotation_quaternion)<0:b.rotation_quaternion.negate()
                last[i]=b.rotation_quaternion.copy()
                for path in ['location','rotation_quaternion','scale']:
                    b.keyframe_insert(path,frame=j)
    s=bpy.context.scene;s.render.fps=60;s.frame_start=0;s.frame_end=147;s.frame_set(42)
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(out/'12-Hollow.blend'))

