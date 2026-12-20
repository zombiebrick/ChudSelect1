"""Gable treatment, door ironwork, canopy silhouette and riverside detail."""
saved=rng.getstate()
rng.seed(295)
def hoop(p,u,v,r,wire,c,segments=20,petals=0):
    n=u.cross(v).normalized()
    rows=[]
    for i in range(segments+1):
        t=tau*i/segments
        d=u*cos(t)+v*sin(t)
        rad=r*(1+.12*cos(t*petals)) if petals else r
        rows.append([p+d*(rad+wire*cos(j*tau/5))+n*wire*sin(j*tau/5) for j in range(5)])
    tube(rows,c)
def archway(p,u,r,h,d,c):
    rows=[]
    for i in range(-1,18):
        t=pi*min(16,max(0,i))/16
        q=p+r*(cos(t)*u+sin(t)*up)+up*(0 if i in (-1,17) else h)
        v=cos(t)*u+sin(t)*up
        n=up.cross(u)
        rows.append([q+v*x*d+n*y*d for x,y in [(-1,-1),(1,-1),(1,.53),(.61,1),(-1,1)]])
    tube(rows,c)
# Narrow shuttered lights and carved frames on formerly blank gable walls.
sideVines=[]
for home,a,w,h,rise in gables:
    for sign in (-1,1):
        out=xy(a,sign)
        u=xy(a+pi/2,1)
        p=home+out*(w*.5+.064)
        def B(x,y,z,d,b,t,c):block(p+u*x+out*y+up*z,d,b,t,c,a+pi/2)
        oak='463125'
        B(-3.5,0,h-.33,7,.21,.19,oak)
        B(-3.5,0,2.89,7,.176,.21,'514338')
        for dx in [-.13,-3.52,-6.87]:
            B(dx,.01,.28,.19,.17,h-.45,oak)
        for idx,x in enumerate([-1.62,-5.29]):
            z=3.59 if idx else 1.29
            B(x,.05,z,1.06,.17,1.48,'241f21')
            B(x,.12,z-.11,1.27,.37,.132,'786955')
            archway(p+u*x+out*.11+up*z,u,.51,1.26,.091,'8b7861')
            if idx:
                for j in range(2):
                    start=p+u*(x-.59)+out*(.181+j*.03)+up*(z+.27+j*.91)
                    stem(start,start+u*1.24+up*(.41-j*.75),.135,.137,oak,4)
            else:
                B(x,.15,z,.082,.114,1.51,'776e5d')
                B(x,.15,z+.94,1.07,.104,.094,'71614c')
        q=p-u*3.5+out*.079+up*(h+.61)
        stem(q,q+out*.065,.51,.488,'201e23',16)
        hoop(q+out*.071,u,up,.52,.076,'745d43')
        stem(q+out*.1-u*.46,q+out*.1+u*.46,.047,.047,oak)
        for edge in (-.82,-2.93,-5.78):
            sideVines.append((p+u*edge+out*.33+up*(h-.2),u,out))
finish('GableIron')
# Large doors, worn brass studs, gothic nail straps and an upper lancet.
for s in [-1,1]:
    x=s*1.48
    p=pt(x,110.67,.3)
    archway(p,pt(1,0),1.25,6.24,.114,'685336')
    for j in range(2):
        q=p+pt(0,-.08,1.28+3.17*j)
        hoop(q,pt(1,0),up,.84,.102,'876332',24,6)
        for k in (-1,1):
            stem(q,q+pt(.94*k,0,1.1),.089,.057,'5a4533')
    hoop(pt(s*.57,110.31,2.59),pt(1,0),up,.27,.082,'c18c43')
    # Buttress fillets frame the nave lights without filling the empty space.
    for dx in (6.8,10.9):
        stem(pt(s*dx,108.65,.1),pt(s*dx,108.65,19),.42,.226,'625443',7)
    archway(pt(8.72*s,110.79,6.18),pt(1,0),2.17,10.61,.24,'92816c')
for j in range(4):
    block(pt(0,108.33+j*.6),10.67-j*.48,1.18,.24*(j+1),'706451')
hoop(pt(0,110.44,10.28),pt(1,0),up,1.39,.149,'8a6b43',32,8)
finish('AbbeyDoor')
# Long, deeply divided branches and hanging shoots break up the clipped crown outline.
buds=[]
for ob in tuple(scene.objects):
    if not ob.name.startswith('Yew'):continue
    for v in ob.data.vertices:
        p=v.co
        if v.index%5 or p.z<6 or R(0,1)>.081:continue
        q=p+xy(R(0,tau),R(.5,2.63),R(-.21,2.04))
        t=q+xy(R(0,tau),R(.3,1.32),R(.33,1.82))
        tube([[b+xy(k*tau/4,w) for k in range(4)] for b,w in ((p,.133),(q,.084),(t,.017))],pick(branches))
        buds.append(t)
if V:finish('Branchlets')
for p in buds:
    for j in range(5):
        a=j*2.41
        spray(p-up*.3,xy(a,R(.81,1.65),R(.64,2.07)),xy(a+pi/2,R(.95,1.24)),pick(greens))
for p,u,out in sideVines:
    for j in range(rng.randint(5,14)):
        a=R(-.27,.27)
        spray(p-up*.286*j+u*a,-up*R(.61,1.03)+out*.14,u*R(.31,.82),pick(greens))
finish('CanopySide')
# Stepped highlands. Ribs follow the escarpments. Keep silhouette separate from gameplay.
for side in (-1,1):
    for j in range(13):
        p=pt(side*R(42,74),-131+j*10.37,-6)
        relief=R(11,28)
        ring=[xy(tau*i/15,R(5.6,11.8)) for i in range(15)]
        tube([[p+v*scale+up*(z+R(-.067,.067))*relief+pt(side*4.72*z,0,0) for v in ring] for z,scale in
            [(0,1.08),(.36,.86),(.44,.94),(.69,.72),(.73,.76),(.91,.56),(1,.37)]],pick(['47474a','575754','4a5551']))
    finish('Escarpment'+str(side))
rng.setstate(saved)
