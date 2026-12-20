"""Build the ruined church and separate bell tower. Run from the project root."""
import bpy, bmesh, sys, json, random
from pathlib import Path
from math import *
from mathutils import Vector
here=Path(__file__).parent
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
bpy.context.preferences.filepaths.save_version=0
palette={}
for key,c in dict(Ashlar=(.29,.214,.16), Limestone=(.49,.393,.29), Slate=(.09,.088,.105), Bronze=(.56,.24,.05), Damask=(.31,.017,.012), Votive=(1,.42,.05)).items():
    m=bpy.data.materials.new(key)
    m.use_nodes=True
    m.diffuse_color=(*c,1)
    p=m.node_tree.nodes.get('Principled BSDF')
    p.inputs["Base Color"].default_value=(*c,1)
    if key=='Bronze': p.inputs['Metallic'].default_value=.56
    if key=='Votive':
        p.inputs['Emission Color'].default_value=(*c,1)
        p.inputs['Emission Strength'].default_value=6.
    palette[key]=m
stone='Ashlar'
trim='Limestone'
gold='Bronze'
roof='Slate'
chunks={}
def solid(v,f,m):
    vs,fs,ms=chunks.setdefault(part,([],[],[]))
    n=len(vs)
    vs.extend(v)
    fs.extend([[j+n for j in face] for face in f])
    ms.extend([m]*len(f))
def prism(poly,y,d,m=stone):
    n=len(poly)
    solid([(x,a,z) for a in (y-d/2,y+d/2) for x,z in poly],
          [list(range(n)),list(reversed(range(n,2*n)))]+[[i,i+n,(i+1)%n+n,(i+1)%n] for i in range(n)],m)
def block(x,y,z,w,d,h,m=stone):
    prism([(x-w/2,z),(x+w/2,z),(x+w/2,z+h),(x-w/2,z+h)],y,d,m)
def turned(x,y,z,profile,m=trim,n=8,phase=pi/8):
    v=[(x+r*cos(i*tau/n+phase),y+r*sin(i*tau/n+phase),z+h) for h,r in profile for i in range(n)]
    solid(v,[list(reversed(range(n))),list(range(len(v)-n,len(v)))]+
        [[i+k*n,(i+1)%n+k*n,(i+1)%n+(k+1)*n,i+(k+1)*n] for k in range(len(profile)-1) for i in range(n)],m)
def polar(x,z,r,t):
    return x+r*cos(t),z+r*sin(t)
def ring(x,y,z,r,w,d,m=trim,n=32,a=0,b=tau):
    for i in range(n):
        l=a+(b-a)*i/n
        h=l+(b-a)/n
        prism([polar(x,z,r,l),polar(x,z,r+w,l),polar(x,z,r+w,h),polar(x,z,r,h)],y,d,m)
def beam(a,b,y,w,d,m=trim):
    v=(Vector(a)-Vector(b)).normalized()
    t=Vector((-v.y,v.x))*w/2
    prism([Vector(a)-t,Vector(b)-t,Vector(b)+t,Vector(a)+t],y,d,m)
def lancet(x,y,z,r,w,d,m=trim,n=11):
    for s in (-1,1):
        def point(i,u):
            t=i*pi/(3*n)
            return (x+s*((2*r+u)*cos(t)-r),z+(2*r+u)*sin(t))
        for i in range(n):
            prism([point(i,0),point(i+1,0),point(i+1,w),point(i,w)],y,d,m)
def pinnacle(x,y,z,r,h):
    turned(x,y,z,[(0,r),(.06*h,r),(.09*h,.83*r),(.34*h,.77*r),(.39*h,r),(.44*h,r),(.45*h,r*.84),(.97*h,.08*r),(h,.04*r)],trim)
    if level>=4:
        for i in range(4):
            t=pi*i/2
            turned(x+r*cos(t)*.68,y+r*sin(t)*.68,z+h*.42,[(0,.16*r),(.14*h,.13*r),(.23*h,.01*r)],stone,4)
        for i in range(4):
            a=r*(.86-.155*i)
            turned(x,y,z+(.5+.1*i)*h,[(0,a),(.065,a),(.12,a*.73)],stone)
def scar(x,y,z,w,d,rows,rng):
    # Broken courses end in uneven voussoirs.
    for j in range(rows):
        n=3 if j==0 else 2
        for i in range(n):
            a=x+(i-1)*w/3+rng.uniform(-.1,.1)
            h=z+j*.32
            r=w*.16
            prism([(a-r,h),(a+r,h),(a+r-.04,h+rng.uniform(.19,.42)),(a-r+.04,h+rng.uniform(.28,.41))],y,d*rng.uniform(.68,1.04),stone if i else trim)
def abbey():
    global part
    rng=random.Random(101)
    for s in [-1,1]:
        x=s*5.8
        part='FoundationWest' if s<0 else 'FoundationEast'
        block(s*4.62,0,0,4,2,2.8)
        block(s*4.62,0,0,4.3,2.6,.64,trim)
        if level>=6:
            block(x,1,0,2.31,3,2.8)
            block(x,1,.22,2.59,3.32,.53,trim)
            block(x,1,2.52,2.51,3.21,.28,trim)
        part='Fracture_Portal'+str(s)
        block(s*4.62,0,2.8,4,2,1.65)
        for i in range(11):
            def wall(j):
                t=(11-j)*pi/33
                return s*(5.24*cos(t)-2.62),4.45+5.24*sin(t)
            a,b=wall(i),wall(i+1)
            outer=6.6 if level<10 else 6.33
            prism([b,a,(s*outer,a[1]),(s*outer,b[1])],0,2)
        if level>=2:
            for k in range(4):
                r=2.62+.235*k
                turned(r*s,1+.16*k,.5,[(0,.21),(.3,.21),(.38,.145),(3.53,.145),(3.62,.225),(3.95,.22)],trim if k%2 else stone)
                if s==1:lancet(0,1+.16*k,4.45,r,.24,.35,trim if k%2 else stone)
        part='Fracture_Buttress'+str(s)
        for z,w,h in [(2.8,2.14,5.6),(8.4,1.71,4.6),(13,1.4,3.4)]:
            if level>=11:part='Fracture_Pier'+str(s)+'_'+str(z)
            block(x,1,z,w,2.86,h)
            if level>=8:
                for j in range(round(h/.46)):
                    height=h/round(h/.46)
                    block(x,2.427,z+height*j,w*.82,rng.uniform(.032,.11),height-.023)
            block(x,1,z+h-.32,w+.23,3.1,.32,trim)
            if level>=3:
                for f in [-1,1]:
                    turned(x+f*w*.41,2.42,z,[(0,.2),(h-.32,.2)],trim)
                block(x,2.44,z+.25,.55,.14,h-1.3,roof)
                lancet(x,2.47,z+h-1.05,.275,.11,.18)
        part='Fracture_Spire'+str(s)
        if level>=11 and s<0:scar(x,1,16.4,1.9,2.95,2,rng)
        else:pinnacle(x,1,16.4,1.11,6.6 if s==1 else 5.7)
        if level>=2 and (s==1 or level<11):
            for f in [-1,1]:pinnacle(x+f*.62,2.34,16.4,.38,2.8)
        part='Fracture_Gable'+str(s)
        for i in range(24):
            if level>=11:part='Fracture_Vault'+str(s)+'_'+str(i//6)
            def rim(j):
                a=pi*(j/24-.5)
                return s*4.45*cos(a),13.45+4.45*sin(a)
            a,b=rim(i),rim(i+1)
            prism([a,b,(s*6,b[1]),(s*6,a[1])],0,1.7)
        if level>=11:
            part='Fracture_Crest'+str(s)
            for k,h in enumerate([1,2,3,5,5,2,1,0] if s>0 else [1,1,0,0,2,1,0,1]):
                if h:scar((k+.5)*.71*s,0,17.89,.74,1.67,h,rng)
            if s>0:beam((1.72,18.88),(3.52,19.59),0,.44,1.9,trim)
        else:prism([(0,17.9),(6*s,17.9),(6*s,18.05),(0,21.32)],0,1.7)
        if level<11:beam((0,21.32),(6*s,18.05),0,.47,2,trim)
        if 3<=level<11:
            for i in range(7):
                pinnacle(s*(i+.45)*.79,0,21.25-(i+.45)*.43,.21,.9)
        if 7<=level<11:
            for i in range(7):
                beam((s*i*.81,21.34-.44*i),(s*(i+.86)*.81,20.96-.44*i),.88,.25,.27,trim)
            if s==1:
                ring(0,.91,19.4,.78,.16,.35,trim)
                block(0,1.05,18.49,.18,.23,2.01,gold)
                block(0,1.05,19.53,1.4,.23,.14,gold)
                pinnacle(0,0,21.33,.34,1.57)
        part='Fracture_Aisle'+str(s)
        for i in range(2):
            u=(7+i*4.3)*s
            part='Foundation_Aisle'+str(s)+str(i)
            block(u,0,0,1.6,2.4,2.25)
            part='Fracture_Aisle'+str(s)+str(i)
            h=8-i*1.32+(.65 if s>0 else 0)
            block(u,0,2.25,1.26,1.98,h-2.25)
            block(u,0,h-.45,1.61,2.45,.45,trim)
            pinnacle(u,0,h,.69,4.35-i*1.33)
            if i==0 or s==1:
                lancet(u+s*2.15,0,h-3,1.64,.48,1.65,stone)
                if level>=3:lancet(u+s*2.15,.8,h-3,1.6,.16,.4)
            else:
                for j in range(4):
                    block(u+s*(.65+j*.28),0,h-3+j*.52,.6,1.62,.56)
        part='Fracture_End'+str(s)
        block(15.55*s,0,0,1.17,1.98,5.92 if s==1 else 2.3)
        if level>=9:
            for j in range(19):
                u=rng.uniform(9.9,15.24)
                y=rng.uniform(1.22,3.25)
                r=rng.uniform(.15,.53)
                turned(s*u,y,0,[(0,r),(r*.49,.93*r),(r*rng.uniform(.69,1.42),.36*r)],stone,5,rng.random())
            for j in range(4):
                block(15.55*s+rng.uniform(-.16,.16),0,(5.92 if s==1 else 2.3)+j*.34,1.12-j*.17,1.76-j*.27,.33)
        if level>=12:
            # A roofless second arcade rises behind each ruined chapel.
            part='Foundation_Scree'+str(s)
            for j in range(90):
                u=rng.uniform(3.7,23.9)
                y=rng.uniform(.51,4.37)
                r=rng.uniform(.18,.93)*(1.5-y*.22)
                turned(s*u,y,-.03,[(0,r),(.47*r,.83*r),(rng.uniform(.63,1.35)*r,.41*r)],stone if j%4 else trim,4,rng.random())
            for j in range(4):
                x=(8+j*5.65)*s
                y=-5
                h=[14,12,10,11][j] if s>0 else [12,15,14,10][j]
                part='Foundation_Nave'+str(s)+str(j)
                block(x,y,0,2.3,3.4,2.1)
                part='Fracture_Nave'+str(s)+str(j)
                block(x,y,2.1,1.55,2.32,h-2.1)
                for z in [2.1,h-4.8,h-.44]:block(x,y,z,1.88,2.72,.44,trim)
                for f in [-1,1]:
                    turned(x+.66*f,y+1.12,2.4,[(0,.22),(h-2.74,.22)],trim,6)
                if level>=13:part+='_top'
                if j==1:pinnacle(x,y,h,.87,5.43)
                else:scar(x,y,h,1.43,2.25,2,rng)
                if j==3:continue
                part='Fracture_NaveArch'+str(s)+str(j)
                broken=(j==1 if s>0 else j==2)
                for f in [-1,1]:
                    n=4 if broken and f==s else 8 if broken else 12
                    for k in range(n):
                        def pt(k,r):
                            t=k*pi/36
                            return (x+2.825*s+f*((4.48+r)*cos(t)-2.24),7.6+(4.48+r)*sin(t))
                        for r,w,d,m in [(0,.66,1.74,stone),(-.15,.19,2.09,trim),(.57,.19,1.93,trim)]:
                            prism([pt(k,r),pt(k+1,r),pt(k+1,r+w),pt(k,r+w)],y,d,m)
            part='Foundation_Wreck'+str(s)
            for j in range(5):
                a=10+j*1.53
                block(s*a,1.2,0,1.5,1.4,1.37+j*.4)
                scar(s*a,1.2,1.37+j*.4,1.5,1.4,2,rng)
    part='Fracture_Rose'
    if level<11:ring(0,0,13.45,4,.47,2.06,stone,64)
    if 2<=level<11:
        ring(0,1,13.45,3.91,.17,.33,trim,64)
        ring(0,1,13.45,4.41,.19,.4,trim,64)
    if level>=11:
        for j in range(8):
            part='Fracture_Rim'+str(j)
            for y,r,w,d,m in [(0,4,.47,2.06,stone),(1,3.91,.17,.33,trim),(1,4.41,.19,.4,trim)]:
                ring(0,y,13.45,r,w,d,m,8,j*pi/4,(j+1)*pi/4)
        part='Fracture_Rose'
    if level>=2:
        ring(0,.48,13.45,.71,.21,.84)
        for i in range(12):
            a=i*pi/6
            if level>=11:
                part='Fracture_Quatrefoil'+str(i//2)
                if i in [1,2,8]:
                    beam(polar(0,13.45,.8,a),polar(0,13.45,rng.uniform(1.04,1.82),a),.37,.24,.61)
                    continue
                # Tall lancet petals taper at the hub.
                L=polar(0,13.45,2.65,a+.201);R=polar(0,13.45,2.65,a-.201)
                for p in [L,R]:beam(p,polar(0,13.45,.8,a),.37,.157,.61)
                x,z=polar(0,13.45,3.14,a)
                ring(x,.35,z,.631,.19,.68,trim,16,a=a-.35,b=a+4.1 if i in [0,3,9] else a-.35+tau)
                for t in [-.14,.14]:
                    x,z=polar(0,13.45,3.31,a+t)
                    ring(x,.35,z,.24,.093,.47,trim,8)
                continue
            x,z=polar(0,13.45,3.1,a)
            ring(x,.35,z,.695,.205,.68,trim,16)
            beam(polar(0,13.45,.8,a),polar(0,13.45,2.37,a),.37,.21,.67)
            if level>=4:
                x,z=polar(0,13.45,1.75,a+pi/12)
                ring(x,.33,z,.285,.138,.47,trim,12)
                beam(polar(0,13.45,2.15,a+pi/12),polar(0,13.45,3.97,a+pi/12),.34,.144,.49)
    if level>=3:
        for s in [-1,1]:
            part='Fracture_Banner'+str(s)
            x=s*7.65
            if level>=6:
                block(x,1.65,12.74,3.51,.29,.19,gold)
                beam((s*6.38,11.1),(s*8.5,12.8),1.52,.16,.27,gold)
            block(x,1.65,12.7,2.5,.22,.21,gold)
            block(x,1.55,5.2,1.89,.11,7.5,'Damask')
            if level>=9:
                rag=[(x+.0945*i,3.96+abs(i)*.12+rng.uniform(-.4,.38)) for i in range(-10,11)]
                prism([(x-.945,5.2),*[(u,min(5.18,z)) for u,z in rag],(x+.945,5.2)],1.55,.11,'Damask')
            else:prism([(x-.945,5.2),(x,4),(x+.945,5.2)],1.55,.11,'Damask')
            block(x,1.62,6.4,.145,.09,4.6,gold)
            block(x,1.62,9.38,1.21,.09,.16,gold)
            ring(x,1.63,9.46,.4,.08,.11,gold,16)
            for f in [-1,1]:block(x+f*.84,1.63,5.2,.061,.09,7.5,gold)
            part='Foundation_Flame'+str(s)
            turned(3.9*s,2.45,0,[(0,.52),(.25,.52),(.5,.34),(1.52,.34),(1.67,.46),(1.84,.46)])
            turned(3.9*s,2.45,1.84,[(0,.26),(.72,.26)],'Votive')
            turned(3.9*s,2.45,2.56,[(0,.44),(.12,.44),(.49,.04)],gold)
            for f in [-1,1]:block(3.9*s+.25*f,2.64,1.84,.051,.11,.72,gold)

def shrine():
    global part
    # Lift the portal onto the playable 6m choir, without moving outlying aisles.
    rng=random.Random(729)
    for key in list(chunks):
        if key.startswith('Fracture_Crest'):
            del chunks[key]
            continue
        if key.startswith(('Foundation_Flame','Fracture_Portal','Fracture_Vault','Fracture_Rim','Fracture_Quatrefoil','Fracture_Rose','Fracture_Gable')):
            v=chunks[key][0]
            v[:]=[(x*.898,y,6+z*.833) for x,y,z in v]
    for s in (-1,1):
        part='Foundation_Sanctum'+str(s)
        block(s*4.26,0,0,3.74,2.24,6.18)
        block(s*4.23,0,5.63,3.9,2.7,.38,trim)
        block(s*5.12,.23,5.95,1.04,2.42,14.48)
        part='Fracture_Pitch'+str(s)
        # Remaining stepped, shattered parapet and stone drip caps.
        for k in range(10):
            if level>=15 and k==6:part='Fracture_Kneeler'+str(s)
            x=s*(k+.5)*.55
            h=3.35-k*.34
            if s>0 and k>4:h*=.32
            if k%4==3:h-=.33
            if h>.06:
                block(x,0,20.86,.55,1.75,h)
                block(x,.06,20.86+h,.58,2,.13,trim)
                if k in (0,3,6) and (s<0 or k<5):pinnacle(x,0,20.99+h,.21,1.4-k*.06)
                elif k!=9:scar(x,0,20.98+h,.43,1.44,1,rng)
        if s<0:
            beam((0,24.07),(s*5.41,20.86),1,.33,.49,trim)
            beam((0,23.67),(s*5.41,20.46),1,.13,.41,roof)
        else:beam((0,24.07),(s*2.07,22.84),1,.33,.49,trim)
        part='Fracture_HighSpur'+str(s)
        # Flying buttresses cantilever over ruined side aisles.
        for j in range(2):
            x=5.86+j*5.54
            h=17.84-j*4
            yy=-1.75-j*1.73
            for k in range(8):
                if s>0 and j==1 and 2<=k<6:continue
                def path(n,d):
                    t=n/8
                    return (s*(x+5.54*t), h-4*t*t+d)
                prism([path(k,0),path(k+1,0),path(k+1,1.1),path(k,1.1)],yy,1.35,stone)
                beam(path(k,1.13),path(k+1,1.13),yy,.22,1.54,trim)
            x=s*(x+5.54)
            block(x,yy,0,1.53,2,h-3)
            block(x,yy,h-3,1.8,2.3,.41,trim)
            pinnacle(x,yy,h-2.59,.7,4.48 if s<0 else 2.24)
            turned(x,yy+1.03,0,[(0,.37),(h-3,.31)])
        part='Fracture_PortalShade'+str(s)
        for k in range(3):
            r=1.95+k*.17
            if s<0:lancet(0,.3+k*.25,9.81,r,.19,.53,roof if k%2==0 else gold)
            turned(s*r,.3+k*.25,6,[(0,.18),(.32,.18),(.44,.11),(3.6,.11),(3.87,.178)],roof)
        # Open gilded screen, freely traversable through the centre.
        part='Fracture_Screen'+str(s)
        block(1.57*s,-.34,6,1.25,.38,4,roof)
        for j in range(6):
            block(s*(1.05+.18*j),-.06,6.27,.102,.16,3.32,'Votive' if j%2==0 else gold)
        for h in [6,6.35,8.02,9.68]:
            block(1.58*s,.11,h,1.4,.18,.14,gold)
        for j in range(4):
            x=s*(.32+j*.42)
            h=sqrt(3.89**2-(abs(x)+1.93)**2)
            block(x,-.18,9.98,.27,.24,h*.87, 'Votive' if j==1 else roof)
            block(x,.01,9.98,.08,.12,h*.98, gold)
        turned(s*.77,-.07,6,[(0,.18),(.14,.19),(.32,.09),(4,.09)],gold)
        for i in range(2):
            x=s*(1.17+i*.64)
            turned(x,-.42,6,[(0,.28),(.95,.13),(1.72,.04)],'Votive')
    if level>=15:
        part='Fracture_Lintel'
        block(0,-.09,9.85,4.17,.58,.19,roof)
        block(0,.24,9.95,4.13,.15,.07,gold)
        lancet(0,.07,9.91,1.92,.18,.56,roof)
        ring(0,.32,10.98,.74,.13,.37,gold,20)
        turned(0,.32,10.09,[(0,.06),(1.77,.06)],gold)
        block(0,.32,11.11,1.28,.19,.11,gold)
        # A corbelled broken stump left above the shortened pier.
        part='Fracture_TornWing'
        for j in range(7):
            block(5.92,.9,16.4+j*.43,1.8-j*.09,3.02,.42)
        scar(5.92,.9,19.41,1.15,2.92,3,rng)
        for s in [-1,1]:
            for j in range(4):
                block(s*3.18,1.73,5.92+j*.35,.65,.71,.33)
            turned(s*3.18,1.74,7.31,[(0,.43),(.11,.47),(.34,.32)],gold)
            turned(s*3.18,1.74,7.65,[(0,.19),(.32,.23),(.82,.02)],'Votive')
    part='Fracture_RoseLace' 
    # Tracery missing on the same sections as the fractured spokes.
    for i in [0,3,4,5,6,7,9,10,11]:
        a=(i+.5)*pi/6
        x,z=polar(0,17.204,1.71,a)
        ring(x,.61,z,.3,.095,.4,trim,10)
        beam(polar(0,17.204,1.97,a),polar(0,17.204,3.51,a),.65,.092,.32,stone)
    for i in [0,3,5,7,9]:
        x,z=polar(0,17.204,3.16,(i+.5)*pi/6)
        ring(x,.91,z,.31,.094,.44,roof,12)
    if level>=15:
        for i in [1,2]:
            part='Fracture_Eroded'+str(i)
            for j in range(4):
                a=(i+rng.uniform(-.3,.3))*pi/6
                beam(polar(0,17.204,3.6,a),polar(0,17.204,rng.uniform(2.63,3.39),a),.71,.18,.47)

def bell():
    global part
    rng=random.Random(78)
    part='Foundation_Bell'
    block(0,0,0,5.8,5.8,.75)
    block(0,0,.75,5.4,5.4,2.25)
    if level>=10:
        for j in range(5):
            block(0,0,.75+j*.45,5.51,5.51,.42)
        block(0,0,2.82,5.64,5.64,.24,trim)
    for i in range(3):
        z=3+i*2.25
        for s in [-1,1]:
            part='Fracture_Storey'+str(i)+str(s)
            if level>=13 and i==2 and s<0:
                # Torn upper storey, exposing the surviving corner shaft.
                block(s*1.15,-.83,z,2.3,2.94,2.25)
                for j in range(5):
                    w=[2.3,1.7,.71,.35,.89][j]
                    block(-2.3+w*.5,1.43,z+.45*j,w,1.74,.43)
                for f in [-1,1]:block(s*2.13,f*2.13,z,.8,.8,2.25,trim)
                continue
            block(s*1.15,0,z,2.3,4.6,2.25)
            if level>=8:
                for j in range(5):
                    for f in [-1,1]:
                        block(s*2.299,f*.92,z+j*.45,rng.uniform(.045,.12),1.82,.428)
                    block(s*.94,2.299,z+j*.45,1.83,rng.uniform(.04,.1),.429)
            for f in [-1,1]:
                block(s*2.13,f*2.13,z,.8,.8,2.25,trim)
            if level>=2:
                block(s*.95,2.31,z+.18,.51,.12,1.39,roof)
                lancet(.95*s,2.38,z+1.57,.27,.14,.21,trim,5)
        if i!=1:
            part='Fracture_Cornice'+str(i)
            block(0,0,z+2,5.41,5.41,.25,trim)
    for s in [-1,1]:
        for f in [-1,1]:
            part='Fracture_Post'+str(s)+str(f)
            turned(2*s,2*f,9.75,[(0,.65),(.3,.65),(.47,.46),(2.11,.46),(2.26,.65),(2.48,.65)],trim)
        part='Fracture_Belfry'+str(s)
        if level>=13 and s==1:
            for a,b in [(0,1.95),(2.44,pi)]:
                ring(0,s*2,12.04,1.43,.65,1.09,stone,round((b-a)*6),a,b)
                ring(0,s*2.55,12.04,1.38,.16,.25,trim,round((b-a)*6),a,b)
            block(s*2,0,13.4,1,4.35,.72)
            continue
        ring(0,s*2,12.04,1.43,.65,1.09,stone,18,0,pi)
        if level>=2:ring(0,s*2.55,12.04,1.38,.16,.25,trim,18,0,pi)
        block(s*2,0,13.4,1,4.35,.72)
    part='Fracture_Bell'
    if level>=10:
        for s in [-1,1]:
            block(s*1.9,.15,12.5,.32,4.02,.47,roof)
        turned(0,.6,10.95,[(0,1.04),(.07,1.04),(.16,.94)],gold,32)
    turned(0,.6,10.05,[(0,.26),(.35,.28),(.45,.13),(.66,.13)],gold,20)
    turned(0,.6,10.49,[(0,1.31),(.14,1.31),(.27,1.09),(.41,1.03),(.55,.89),(1.38,.74),(1.6,.67),(1.76,.53),(1.84,.16),(2.45,.16)],gold,32)
    block(0,.6,12.88,4.4,.6,.46,roof)
    part='Fracture_Crown'
    if level>=11:
        for s in (-1,1):
            for f in (-1,1):
                part='Fracture_Roof'+str(s)+str(f)
                block(s*1.36,f*1.36,14.08,2.72,2.72,.49,trim)
                if s<0 and f>0:
                    scar(s*1.97,f*1.34,14.57,1.5,2.45,2,rng)
                    continue
                v=[(s*x,f*y,14.57) for x,y in [(0,0),(2.93,0),(2.93,2.93),(0,2.93)]]+[(0,0,17.78)]
                solid(v,[(0,1,2,3),(0,1,4),(1,2,4),(2,3,4),(3,0,4)],roof)
                pinnacle(s*2.4,f*2.4,14.41,.34,1.85)
        return
    block(0,0,14.08,5.49,5.49,.49,trim)
    turned(0,0,14.57,[(0,4.15),(.19,4.15),(.67,3.27),(3.15,.13)],roof,4,pi/4)
    if level>=3:
        if level>=6:
            for i in range(6):
                r=3.32-i*.513
                turned(0,0,15.21+i*.41,[(0,r),(.09,r),(.17,r-.18)],stone,4,pi/4)
            for s in [-1,1]:
                for f in [-1,1]:
                    pinnacle(s*2.41,f*2.41,14.41,.31,1.66)
        turned(0,0,17.52,[(0,.23),(.58,.04)],gold)
def finish():
    for key,(v,f,m) in chunks.items():
        mesh=bpy.data.meshes.new(key)
        mesh.from_pydata(v,[],f)
        materials=list(dict.fromkeys(m))
        for name in materials:mesh.materials.append(palette[name])
        for face,name in zip(mesh.polygons,m):face.material_index=materials.index(name)
        assert not mesh.validate()
        bm=bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        if level>=5:
            edges=[e for e in bm.edges if level<6 or e.calc_length()>.41]
            bmesh.ops.bevel(bm,geom=edges,offset=.028,segments=1,affect='EDGES',clamp_overlap=True)
        if level>=13 and key.startswith('Fracture_Nave') and not key.endswith('_top') and 'Arch' not in key:
            # Preserve a base and a broken, staggered head instead of a pristine column.
            for v in bm.verts:
                x,y,z=v.co
                v.co.x+=.19*sin(x*.73)*max(0,z-2)/12
        if level>=12:
            for v in bm.verts:
                x,y,z=v.co
                if z<.2:continue
                grit=sin(3.42*x+4.86*y+5.89*z)*cos(2.77*y-4.32*x)
                v.co.x+=.044*grit+.039*sin(z*1.77)
                v.co.y+=.058*grit
                v.co.z+=.047*grit
        bm.to_mesh(mesh)
        bm.free()
        mesh.update()
        uv=mesh.uv_layers.new(name='Course')
        for face in mesh.polygons:
            a=max(range(3),key=lambda i:abs(face.normal[i]))
            for li in face.loop_indices:
                co=mesh.vertices[mesh.loops[li].vertex_index].co
                uv.data[li].uv=(co[1 if a==0 else 0]/3,co[1 if a==2 else 2]/3)
        obj=bpy.data.objects.new(key,mesh)
        scene.collection.objects.link(obj)
        center=sum((Vector(p) for p in obj.bound_box),Vector())*.125
        for vertex in mesh.vertices:vertex.co-=center
        obj.location=center
    chunks.clear()
def consolidate_foundation():
    # Keep independently pivoted impact chunks. Only masonry that remains in
    # place after the fall shares a single mesh and common material slots.
    meshes=[o for o in scene.objects if o.type=='MESH']
    foundation=[o for o in meshes if o.name.startswith('Foundation')]
    pivots={o.name:o.location.copy() for o in meshes if o.name.startswith('Fracture_')}
    assert len(meshes)==len(foundation)+len(pivots) and len(foundation)>1
    bpy.ops.object.select_all(action='DESELECT')
    for o in foundation:o.select_set(True)
    bpy.context.view_layer.objects.active=base=foundation[0]
    bpy.ops.object.join()
    base.name=base.data.name='Foundation'
    assert all((scene.objects[n].location-p).length<.0001 for n,p in pivots.items())
    assert len(set(base.data.materials))==len(base.data.materials)

def aim(obj,point):obj.rotation_euler=(Vector(point)-obj.location).to_track_quat('-Z','Y').to_euler()
def preview():
    bpy.ops.object.camera_add(location=(1,49,2))
    scene.camera=cam=bpy.context.object
    aim(cam,(-6,0,11))
    cam.data.lens=28 if level>=12 else 27
    bpy.ops.object.light_add(type='SUN',location=(13,8,13))
    sun=bpy.context.object
    sun.data.energy=4
    sun.data.color=(1,.69,.4)
    aim(sun,(0,0,0))
    scene.world=bpy.data.worlds.new('Dusk')
    scene.world.color=(.48,.46,.53)
    scene.render.engine='CYCLES'
    scene.cycles.samples=10 if level>=10 else 3
    scene.cycles.use_denoising=False
    scene.render.resolution_percentage=100
    scene.render.resolution_x=920
    scene.render.resolution_y=486
    scene.render.filepath=str(here/f'Pass{level}.png')
    bpy.ops.render.render(write_still=True)
level=int(sys.argv[-1])
audit={}
for name,build in [('Abbey',abbey),('Bell',bell)]:
    build()
    if name=='Abbey' and level>=14:shrine()
    finish()
    if name=='Abbey' and level>=16:consolidate_foundation()
    bpy.context.view_layer.update()
    objects=[o for o in scene.objects if o.type=='MESH' and o.name not in audit.get('Abbey',{}).get('objects',[])]
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects:o.select_set(True)
    pts=[o.matrix_world@Vector(p) for o in objects for p in o.bound_box]
    dims=[round(max(p[i] for p in pts)-min(p[i] for p in pts),3) for i in range(3)]
    audit[name]=dict(objects=[o.name for o in objects],dimensions=dims,triangles=sum(len(o.data.loop_triangles) for o in objects))
    assert abs(dims[2]-((25.6 if level>=14 else 23) if name=='Abbey' else 18))<.5 and all(o.data.uv_layers for o in objects)
    if '--publish' in sys.argv and (name=='Abbey' or level<14):
        out=here.parents[3]/'Assets/ChudSelect/Resources/Titan'
        out.mkdir(exist_ok=True,parents=True)
        bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,object_types={'MESH'},use_triangles=True,use_selection=True)
    if name=='Bell':
        for o in objects:o.location.x-=21
(here/f'Audit{level}.json').write_text(json.dumps(audit,indent=2))
preview()
if '--publish' in sys.argv:bpy.ops.wm.save_as_mainfile(filepath=str(here/'HolyCrick.blend'))
