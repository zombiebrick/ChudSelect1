"""Rootstock. Blade local +Z is the original hand socket's strike axis."""
import math, numpy as np
from math import sin,cos,pi
def forge(matrix,slab=False):
    vertices=[];colors=[];faces=[];params=[]
    def ring(points,c,light=0):
        start=len(vertices)
        for j,p in enumerate(points):
            vertices.append(p);colors.append(np.array(c)*(1+.065*sin(j*3.7)))
            params.append([1,light])
        return start
    def join(a,b,n):
        for j in range(n):
            k=(j+1)%n
            faces.extend([(a+j,a+k,b+k),(a+j,b+k,b+j)])
    def tube(path,radii,color,emit=0,n=9):
        path=np.array(path,float)
        axis=np.array([0.,1.,0.])
        for j,(p,r) in enumerate(zip(path,radii)):
            d=path[min(len(path)-1,j+1)]-path[max(0,j-1)]
            d/=np.linalg.norm(d)
            if abs(axis@d)>.99:axis=np.array([1.,0.,0.])
            t=np.cross(axis,d);t/=np.linalg.norm(t)
            axis=np.cross(d,t)
            a=ring([p+r*(axis*cos(i*2*pi/n)+t*sin(i*2*pi/n)) for i in range(n)],color,emit)
            if j:join(a-n,a,n)
    def seed(p,r,c,light=0):
        for j in range(9):
            t=pi*(j/8-.5)
            a=ring([p+np.array(r)*[cos(t)*cos(i*pi/6),cos(t)*sin(i*pi/6),sin(t)] for i in range(12)],c,light)
            if j:join(a-12,a,12)
    edge=(.59,.85,.52);jade=(.023,.145,.087);wood=(.225,.081,.024)
    vein=(.52,.95,.115);brass=(.74,.39,.083)
    # Bevelled, double-edged slab with a clipped point and raised central rib.
    profile=[(.27,.17),(.42,.36),(.54,.43),(2.23,.43),(2.45,.40),(2.77,.13),(2.83,.015)]
    if slab:
        # Truncated cleaver. Near-vertical blunt spine opposite a broad ground bevel.
        spine=(.061,.095,.083); burnish=(.30,.46,.32)
        rows=[
            (.262,-.26,.26,.084),(.368,-.512,.425,.144),
            (.469,-.566,.439,.157),(2.215,-.566,.439,.157),
            (2.677,.174,.439,.157),(2.830,.439,.439,.00)]
        sections=[]
        for z,l,r,h in rows:
            shoulder=min(l+.209,r-.01) if h else r
            ridge=max(shoulder+.003,.079) if h else r
            back=r-.039 if h else r
            sections.append([(l,0,z),(shoulder,h*.9,z),(ridge,h,z),(back,h,z),(r,h*.73,z),
                (r,-h*.73,z),(back,-h,z),(ridge,-h,z),(shoulder,-h*.9,z)])
        # Offset the cutting bevel along the diagonal instead of a pinched taper.
        for i in [1,8]:
            sections[3][i]=(-.357,.1413*(1 if i==1 else -1),2.135)
        for j in range(1,len(rows)):
            for i,base in enumerate([edge,jade,jade,burnish,spine,burnish,jade,jade,edge]):
                k=(i+1)%9
                pts=[sections[j-1][i],sections[j-1][k],sections[j][k],sections[j][i]]
                a=ring(pts,base)
                faces.append((a,a+2,a+1))
                if j<5:faces.append((a,a+3,a+2))
        for sign in [-1,1]:
            # Brass spine binding, etched spine and branch guard pins.
            for x in [-.414,-.207,0,.207,.384]:
                seed(np.array([x,.18*sign,.404]),(.037,.024,.037),brass)
            tube([(-.528,.155*sign,.40),(.442,.155*sign,.40)],[.043,.043],spine)
            tube([(.359,.158*sign,.51),(.359,.158*sign,2.59)],[.009,.009],brass)
            for i in range(6):
                z=.68+i*.275
                tube([(.362,.156*sign,z),(.398,.156*sign,z+.058)],[.009,.007],spine)
        profile=[]
    ornament=len(vertices)
    for j,(z,w) in enumerate(profile):
        h=.12 if j<5 else [.078,.009][j-5]
        pts=[(w,0),(.81*w,h*.78),(0,h),(-.81*w,h*.78),(-w,0),(-.81*w,-h*.78),(0,-h),(.81*w,-h*.78)]
        for i in range(8):
            k=(i+1)%8
            a=ring([(*pts[i],z),(*pts[k],z)],edge if i in [0,3,4,7] else jade)
            if j:faces.extend([(a-16,a-15,a+1),(a-16,a+1,a)])
    for side in [-1,1]:
        def path(points):return [(x,side*y,z) for x,y,z in points]
        tube(path([(0,.126,.56),(0,.13,1.22),(0,.128,2.24),(0,.116,2.43),((.074 if slab else 0),(.105 if slab else .073),2.68)]),[.035,.027,.017,.01,.002],vein,.5)
        for sign in [-1,1]:
            for index in range(3 if slab else 4):
                z=1.10+index*.283
                tube(path([(0,.126,z),(.115*sign,.123,z+.081),(.24*sign,.12,z+.212),(.309*sign,.117,z+.35)] if slab else [(0,.126,z),(.115*sign,.121,z+.081),(.24*sign,.111,z+.212),(.335*sign,.098,z+.41)]),[.019,.015,.009,.001],vein,.34)
            tube(path([(0,.15,.42),(.25*sign,.143,.58),(.34*sign,.125,.85),(.22*sign,.134,1.1),(0,.136,1.24)]),[.051,.039,.034,.023,.008],brass)
        seed(np.array([0,side*.129,.826]),(.297,.055,.339),(.008,.039,.022))
        for branch in [-1,0,1]:
            tube(path([(0,.21,.535),(branch*.05,.211,.72),(branch*.147,.217,.88)]),[.048,.043,.026],(.74,.98,.28),.65)
        for x,z,r in [(-.148,.872,.095),(.148,.872,.095),(0,.99,.115),(-.059,.878,.097),(.059,.884,.092)]:
            seed(np.array([x,side*.218,z]),(r,.076,r),(.15,.78,.041),.8)
            for j in range(7):
                seed(np.array([x+r*.65*cos(j*2.4),side*.273,z+r*.65*sin(j*2.4)]),(.039,.035,.039),(.32,.88,.055),.6)
        for sign in [-1,1]:
            tube(path([(0,.089,.251),(.219*sign,.107,.343),(.487*sign,.066,.373),(.641*sign,.032,.546),(.72*sign,0,.61)]),[.108,.094,.074,.033,.002],wood)
            tube(path([(.293*sign,.131,.365),(.474*sign,.13,.394),(.576*sign,.112,.478)]),[.022,.013,.001],brass)
            tube(path([(.34*sign,.082,.348),(.49*sign,.077,.276),(.59*sign,.061,.176)]),[.048,.066,.001],(.08,.34,.035))
    if slab:
        for i in range(ornament,len(vertices)):
            p=np.array(vertices[i],dtype=float)
            if p[2]>.38:
                p[1]+=math.copysign(.041 if p[2]<2.25 else .056,p[1])
            if p[2]>2.18:
                p[0]+=max(0,p[2]-2.18)*.45
            vertices[i]=p
    for j in range(8):
        a=j*pi/4
        tube([(.068*cos(a+i*.29),.068*sin(a+i*.29),-.49+i*.05) for i in range(17)],[.044]*17,wood if j%2 else (.39,.158,.05))
    for z in [-.455,.217,.286]:
        seed(np.array([0,0,z]),(.145,.145,.063),brass)
    seed(np.array([0,0,-.535]),(.115,.115,.118),jade)
    for z in [-.27,.105]:
        seed(np.array([.086,0,z]),(.052,.067,.081),wood)
    # Four curling digits close around the branch and an opposing thumb hooks the guard.
    for j in range(4):
        z=-.156+j*.087
        tube([(.147*cos(t),.147*sin(t),z+.016*sin(t)) for t in np.linspace(-1.9,2.6,14)],
             [.035]+[.053]*12+[.03],(.127,.265,.053))
    tube([(-.125,-.09,-.105),(-.176,-.041,.005),(-.157,.061,.109),(-.105,.117,.132)],
         [.075,.081,.074,.059],(.135,.296,.075))
    p=np.array(vertices)@matrix[:3,:3].T+matrix[:3,3]
    return p,np.array(faces),np.array(colors),np.array(params)


