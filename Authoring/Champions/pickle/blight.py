"""An old splinter of moss-covered basalt bound into a gnarled taproot. +Z out of the hand."""
import numpy as np
from math import sin,cos,pi
from random import Random

def forge(matrix,**kw):
    rng=Random(826)
    R=rng.uniform
    P=[];T=[];C=[];U=[]
    def pt(p,c,g=0):
        P.append(p);C.append(np.array(c)*R(.8,1.13));U.append((0,g))
        return len(P)-1
    def bridge(a,b,n):
        for i in range(n):
            j=(i+1)%n
            T.extend([(a+i,a+j,b+i),(b+i,a+j,b+j)])
    bark=np.array([.093,.033,.012])
    moss=np.array([.132,.188,.039])
    jade=np.array([.154,.153,.129])
    def root(points,radii,c=bark,n=5):
        path=np.array(points,dtype=float)
        up=np.array([0,1,0])
        for i,p in enumerate(path):
            vec=path[min(i+1,len(path)-1)]-path[max(0,i-1)]
            vec/=np.linalg.norm(vec)
            x=np.cross(up,vec);x/=np.linalg.norm(x)
            up=np.cross(vec,x)
            a=len(P)
            for k in range(n):
                angle=2*pi*k/n
                pt(p+radii[i]*(x*cos(angle)+up*sin(angle)),c*(.37 if k%3==1 else 1.35))
            if i:bridge(a-n,a,n)
    def shard(p,q,w,c,glow=0):
        p=np.array(p);q=np.array(q)
        v=q-p;v/=np.linalg.norm(v)
        side=np.cross(v,(0,1,0));side*=w/np.linalg.norm(side)
        ridge=np.cross(side,v)
        a=pt(p,c*.38)
        pt(p*.55+q*.45+side,c*.7)
        pt(p*.37+q*.63+ridge*.65,c*1.45,glow)
        pt(p*.62+q*.38-side,c*.43)
        pt(p*.55+q*.45-ridge*.63,c*1.24,glow)
        pt(q,c*1.98,glow*.48)
        for i in range(4):
            j=a+1+(i+1)%4
            T.extend([(a,j,a+i+1),(a+i+1,j,a+5)])
    # Bevelled, fractured edge with a long grinding corner and a shorter hooked return.
    profile=[(.23,-.17,.16),(.43,-.39,.34),(.76,-.41,.44),(1.11,-.394,.367),
             (1.18,-.358,.373),(1.21,-.393,.359),(1.79,-.374,.32),(2.02,-.41,.34),
             (2.27,-.39,.38),(2.44,-.405,.41),(2.61,-.432,.245),(2.83,-.439,-.434)]
    for i,(z,l,r) in enumerate(profile):
        a=len(P)
        for j,(x,y,b,g) in enumerate([(0,0,2.9,.12),(.087,-.49,1.92,.052),(.23,-.74,.66,0),(.68,-1,.42,0),
                (.87,-.8,.85,.025),(1,0,1.7,.018),(.88,.8,.64,.013),(.68,1,.36,0),(.23,.74,.79,0),(.083,.49,1.8,.052)]):
            scale=min(1,(r-l)*3)
            pt((l+(r-l)*x,y*.134*scale,z+(R(-.043,.043) if 0<x<1 and i not in (4,5,11) else 0)),jade*b,0)
            U[-1]=(1.5, min(1,x*2.5)*(1 if z<1.7 else .68))
        if i:bridge(a-10,a,10)
    # A branching tree forks through both flats. Leave the chipped cutting edge clear.
    for s in [-1,1]:
        for k in range(3):
            end=[2.20,1.55,1.08][k]
            path=[]
            for j in range(13):
                t=j/12
                x=(.18*sin(t*8+k*2.7)+.12)*min(1,t*4)+R(-.037,.037)
                y=s*(.126+.022*sin(t*19+k)+.034*(1-t))
                path.append((x,y,.225+(end-.15)*t))
            root(path,[.014+.116*(1-j/12)**1.7 for j in range(13)],bark*R(.62,1.61),7)
            for j in (3,6,8,10):
                x,y,z=path[j]
                d=(-1)**j
                root([path[j],(x+d*.092,y+s*.032,z+.12),(x+d*.15,y,z+.18),(x+d*.149,y*.82,z+.31)],[.046,.027,.017,.001],bark*1.45)
                if j<8:shard(path[j],(x+d*.21,y+s*.08,z+.28),.061,moss)
        for j in range(68):
            t=R(.36,1.36)
            x=R(-.135,.316);y=s*(.145+R(-.012,.043))
            shard((x,y,t),(x+R(-.066,.063),y+s*R(.041,.118),t+R(.03,.116)),R(.017,.046),moss*R(.4,1.44))
        root([(0,0,.212),(.19*s,0,.242),(.41*s,.04,.305),(.584*s,.079,.44),(.71*s,.086,.61)],[.133,.138,.092,.067,.001],bark,8)
        shard((.26*s,.03,.236),(.493*s,.069,.144),.069,bark)
        shard((.34*s,.03,.25),(.565*s,.05,.63),.068,moss)
        # Fissures caught beneath the flaked edge.
        for x,z in [(-.25,1.19),(-.28,1.94),(-.177,2.29)]:
            shard((x,s*.111,z),(x+.082,s*.147,z+.157),.018,bark,.0)
            shard((x+.076,s*.147,z+.141),(x+.03,s*.13,z+.29),.012,bark,.0)
    for k in range(5):
        a=k*2*pi/5
        root([(.047*cos(a+t*.22),.047*sin(a+t*.22),-.68+t*.074) for t in range(14)],[.036]*14,bark*(1+.21*k))
    shard((0,0,-.5),(0,0,-.845),.144,jade,.09)
    # Unity bind mirrors local X. Keep the lower quillon clear of the drag plane.
    vertices=np.array(P)
    vertices[:,0]=-np.maximum(vertices[:,0],-.465)
    return vertices@matrix[:3,:3].T+matrix[:3,3],np.array(T)[:,::-1],np.array(C),np.array(U)


