"""Woven emerald blade. Local GLTF +Z from the palm."""
import numpy as np
from math import sin,cos,pi
from random import Random
def forge(matrix,**kw):
    P=[];C=[];T=[];U=[]
    rng=Random(77)
    def add(p,c,g=0):
        P.append(p);C.append(c);U.append([0,g]);return len(P)-1
    def connect(a,b,n):
        for j in range(n):
            i=(j+1)%n
            T.extend([(a+j,a+i,b+i),(b+i,b+j,a+j)])
    def tube(path,r,c,n=6):
        q=np.array(path,dtype=float);v=np.array([0.,1.,0.])
        for i,p in enumerate(q):
            d=q[min(i+1,len(q)-1)]-q[max(0,i-1)]
            d/=np.linalg.norm(d)
            t=np.cross(d,v);t/=np.linalg.norm(t);v=np.cross(t,d)
            a=len(P)
            for k in range(n):
                ang=2*pi*k/n
                add(p+r[i]*(1+.125*sin(i*.81+k*2.31))*(v*cos(ang)+t*sin(ang)),np.array(c)*(.29+.79*rng.random()+.47*(k%3==0)))
            if i:connect(a-n,a,n)
    # Connected fluted leaf planes over a thick spine.
    for k,(z,w,h) in enumerate([(.238,.155,.087),(.46,.365,.15),(.71,.395,.146),(1.92,.35,.122),(2.47,.359,.098),(2.72,.446,.062),(2.83,.439,.004)]):
        a=len(P)
        for j in range(16):
            x=cos(pi*j/8);y=sin(pi*j/8)
            c=np.array((.005,.206,.091))*(.4+.86*rng.random())
            if j%8==0:c=(.092,.756,.403)
            elif j%4==0:c=(.01,.406,.145)
            add((w*x,h*y,z),c,.085 if j%8==0 else .012)
        if k:connect(a-16,a,16)
    for i in range(1,15):T.append((a,a+i,a+i+1))
    def leaf(start,end,r,c,sign,shine=0):
        a=len(P);x,y,z=start;u,v,w=end
        add(start,c)
        for j in [1,2,3]:
            t=j/4
            p=np.array(start)*(1-t)+np.array(end)*t
            for side in [-1,0,1]:
                add(p+np.array([side*r*sin(pi*t),sign*r*(1.36-.56*abs(side))*sin(pi*t),0]),np.array(c)*[.29,2.03,.56][side+1],shine*(1-abs(side)))
        add(end,np.array(c)*1.37,shine)
        tris=[(0,1,2),(0,2,3),(7,10,8),(8,10,9)]
        for k in (1,2,4,5):tris.extend([(k,k+3,k+1),(k+1,k+3,k+4)])
        for tri in tris:T.append(tuple(a+i for i in (tri if sign>0 else reversed(tri))))
    for side in [-1,1]:
        for j in range(7):
            t=.44+j*.292
            for direction in [-1,1]:
                leaf((direction*.016,side*.144,t),(direction*(.339 if j<6 else .426),side*.03,min(2.822,t+.584)),.085,(.003,.092+.21*rng.random(),.071),side,.052)
        leaf((0,side*.13,1.86),(0,side*.01,2.83),.102,(.014,.32,.089),side,.11)
        # Winding sapwood and a pair of twig guards.
        bark=(.123,.036,.009)
        tube([(0,0,.01),(.07*side,.09*side,.23),(.34*side,0,.33),(.47*side,.03,.304),(.615*side,0,.366)],[.1,.127,.096,.058,.004],bark,8)
        for k in range(3):
            path=[]
            for j in range(14):
                t=j/13;ang=t*(4.1+k*.8)+k*.53
                x=(.39-.12*t)*sin(ang)*side
                y=side*(.14+.08*sin(pi*t))*(1-.65*(x/.39)**2)
                z=.23+t*(1.68-k*.413)
                p=(x,y,z)
                path.append(p)
                if j%3==0:
                    d=rng.choice([1,-1])
                    leaf(p,(x+.154*d,y+side*.065,z+.185),.046,(.076,.292,.027),side,.067)
            tube(path,[.005+.078*(1-i/13)**1.38 for i in range(14)],bark)
        for i in range(44):
            x=rng.uniform(-.327,.327);z=rng.uniform(.276,.734)
            y=side*(.133-.062*(x/.39)**2)
            d=rng.uniform(.012,.058)
            a=len(P)
            c=np.array((.16,.264,.017))*rng.uniform(.48,1.16)
            for j in range(5):add((x+d*cos(j*2*pi/5),y,z+d*sin(j*2*pi/5)),c)
            add((x,y+side*d,z),c*1.8)
            for j in range(5):T.append((a+j,a+5,a+(j+1)%5) if side>0 else (a+j,a+(j+1)%5,a+5))
    for i in range(6):
        a=2*pi*i/6
        tube([(.068*cos(a+t*.31),.068*sin(a+t*.31),-.58+t*.09) for t in range(11)],[.052]*11,(.123,.046,.013) if i%2 else (.308,.122,.041),6)
    tube([(0,0,-.727),(0,0,-.61),(0,0,-.55),(0,0,-.41)],[.002,.14,.127,.089],(.065,.202,.046),9)
    for j in range(4):
        z=-.156+j*.087
        tube([(.147*cos(t),.147*sin(t),z+.016*sin(t)) for t in np.linspace(-1.9,2.6,11)],[.035]+[.053]*9+[.03],(.127,.265,.053))
    tube([(-.125,-.09,-.105),(-.176,-.041,.005),(-.157,.061,.109),(-.105,.117,.132)],[.075,.081,.074,.059],(.135,.296,.075))
    return np.array(P)@matrix[:3,:3].T+matrix[:3,3],np.array(T),np.array(C),np.array(U)



