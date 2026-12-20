"""Broken east window, side chapels, mouldings and rose tracery."""
for idx,(a,d,w,h) in enumerate([(1.48,29,5.75,9.4),(3.52,30,3.8,5.7),(5.16,28,4.6,7.2)]):
    u=xy(a-pi/2,1); normal=xy(a,1)
    origin=xy(a,d)
    def pos(x,z,y=0): return origin+u*x+up*z+normal*y
    def rib(path,r,c,y=0):
        rows=[]
        for i,(x,z) in enumerate(path):
            prev=path[max(i-1,0)]; nxt=path[min(i+1,len(path)-1)]
            side=(u*(nxt[1]-prev[1])-up*(nxt[0]-prev[0])).normalized()
            rows.append([pos(x,z,y)+r*(cos(tau*j/8)*side+sin(tau*j/8)*normal) for j in range(8)])
        tube(rows,c)
    def lancet(cx,width,base,r,depth,broken=False):
        for s in [-1,1]:
            path=[(cx+s*width,-2),(cx+s*width,base)]
            for j in range(1,(6 if s==1 else 9) if broken else 15):
                t=j/14
                path.append((cx+s*width*(1-t*t),base+width*(1.53*t-.29*t*t)))
            rib(path,r,'666157',depth)
            rib(path,r*.55,'948473',depth-r*.89)
    lancet(0,w,h,.72,0,idx==2)
    lancet(0,w-.66,h-.06,.215,-.23,idx==2)
    for s in [-1,1]:
        x=s*w
        for j in range(5):
            dx=(j-2)*.35
            length=h*(1.18+.18*sin(3*j+s)) + R(-.62,.4)
            stem(pos(x+dx,-2,.34),pos(x+dx,length,.34),.52,.32,pick(slate),9)
            stem(pos(x+dx,length,.34),pos(x+dx,length+R(.34,2.8),.34),.37,.048,'5c554b',8)
        for z in [h*.52,h-.32,h]:
            stem(pos(x,z),pos(x,z+.25),1.24,1.17,'786855',14)
        lancet(s*w*.43,w*.43,h*.76,.20,.14,idx==2)
        if (s<0 or idx==0):
            lancet(s*w*1.62,w*.54,h*.65,.36,.28,True)
        for j in range(11):
            t=R(.05,1)
            p=pos(x+s*t*4,0,0)
            clump(p,R(1,3),R(3,7),pick(slate))
    if idx!=2:
        center=h+w*.572
        for radius,r in [(w*.42,.24),(w*.36,.092),(w*.084,.09)]:
            rib([(radius*cos(tau*k/48),center+radius*sin(tau*k/48)) for k in range(49)],r,'8e8070')
        for j in range(8):
            phase=j*pi/4
            rib([(w*(.21*cos(phase)+.129*cos(tau*k/18)),center+w*(.21*sin(phase)+.129*sin(tau*k/18))) for k in range(19)],.071,'988970')
    ob=finish('Abbey%02d'%idx)
    for face in ob.data.polygons: face.use_smooth=True

