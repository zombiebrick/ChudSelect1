"""Level-dressing pass. Cubic guide curves remain editable in the source, not in the FBX.
The level is divided into short patches so the renderer can cull occluded stretches."""

gardenState=rng.getstate()
rng.seed(4712)
layout=bpy.data.collections.new('LEVEL | verge and arcade guides')
scene.collection.children.link(layout)
layout.hide_render=True

def path(label,anchors):
    curve=bpy.data.curves.new(label,'CURVE')
    curve.dimensions='3D'
    spline=curve.splines.new('BEZIER')
    spline.bezier_points.add(len(anchors)-1)
    for point,p in zip(spline.bezier_points,anchors):
        point.co=p
        point.handle_left_type=point.handle_right_type='AUTO'
    ob=bpy.data.objects.new(label,curve)
    layout.objects.link(ob)
    ob.hide_render=True
    points=spline.bezier_points
    def sample(t):
        i=int(t)
        a=points[i]
        b=points[i+1]
        k=t-i
        return a.co*(1-k)**3+3*k*(1-k)**2*a.handle_right+3*k*k*(1-k)*b.handle_left+k**3*b.co
    return sample
def leaf(p,a,h,w,col):
    # Swept, folded blade with a single connected spine.
    d=xy(a,h*.81);v=xy(a+pi/2,w)
    k=len(V)
    V.extend([p,p+d*.42-v+up*(h*.59),p+d*.42+up*(h*.67),p+d*.42+v+up*(h*.59),p+d+up*(h*.92)])
    polygon([k,k+1,k+2],col)
    polygon([k+2,k+1,k+4],col)
    polygon([k,k+2,k+3],col)
    polygon([k+3,k+2,k+4],col)

def blossom(p,a,h,c):
    # A pinwheel of wild anemones, joined to the stalk.
    tip=p+xy(a,h*.24,h)
    start=len(V)
    for k in range(5):
        b=k*tau/5
        V.extend([p+xy(b,.009),tip+xy(b,.026),tip+xy(b,.076,.047),tip+xy(b+.43,.104,.034)])
    for k in range(5):
        i=start+k*4
        j=start+(k+1)%5*4
        polygon([i,j,j+1,i+1],'55843a')
        polygon([i+1,i+2,i+3,j+1],c)
    polygon([start+4*j+1 for j in range(5)],'fbc145')

for s in (-1,1):
    edge=path('Meadow '+str(s),[pt(s*(width(z)+R(-.56,.42)),z) for z in range(-102,3,4)])
    for section in range(4):
        for j in range(64):
            sample=edge((section+j/64)*6.5)
            if abs(sample.y+79)<4:continue
            colour=pick(['eadcbc','7a7ac7','cedaf2','b56faa','a69dd5'])
            if j%2 and sin(.42*sample.y+s)>-.34:
                for k in range(4):
                    p=sample+xy(R(0,tau),R(.21,.68),-.01)
                    blossom(p,R(0,tau),R(.49,.97),colour)
            for l in range(1 if cos(.54*sample.y+s)>.31 else 3):
                p=sample+xy(R(0,tau),R(.04,1.31),-.033)
                m=R(.19,.59) if abs(p.x)<width(p.y) else R(.36,.97)
                for k in range(6):
                    leaf(p,k*2.4+l,R(.47,1.25)*m,m*R(.042,.125),pick(['748739','407239','435820','6f7631','427539']))
        finish('Underleaf%d_%d'%(s,section))
    # Drift around the ford with a restrained sprinkling across the paving.
    for j in range(620):
        z=R(-98,-.4)
        if abs(z+79)<4:continue
        edgeX=width(z)
        p=pt(s*(edgeX-R(0,5.8)),z,-.022)
        if sin(.68*z+abs(p.x)*.91)<-.39:continue
        scale=.067+.17*(abs(p.x)/edgeX)**4+.087*(1+sin(.38*z))
        for k in range(3):
            a=k*2.1+j
            spray(p,xy(a,.76*scale,scale),xy(a+pi/2,.69*scale),pick(['708939','4e661c','9c8e37']))
    finish('CanopyMarsh'+str(s))
    # Sweep the shadows of the trees with lush, lower leaf canopies.
    for j in range(57):
        z=R(-100,-2)
        x=width(z)+R(3.8,10)
        if abs(z+79)<6:continue
        p=pt(s*x,z,0)
        q=p+xy(R(0,tau),1,R(1.9,3.73))
        r=q+xy(R(0,tau),R(.41,1.5),R(.96,1.87))
        tube([[m+xy(i*tau/6,w) for i in range(6)] for m,w in ((p,.19),(q,.083),(r,.03))],'493f2d')
        for k in range(4):
            t=q+xy(k*2.4,R(.97,2.22),R(.83,1.99))
            stem(q,t,.078,.024,'4d462e',4)
            vine.append((t,R(0,tau),R(1.06,2.84)))
    finish('Hazel'+str(s))

# Blasted bays. Soot-black window openings survive above torn, leaning side walls.
def frontage(p,side,h,w,tilt,openSide):
    def local(x,y,z):
        return p+pt(side*(y+z*tilt),x,z)
    def surface(samples,shade):
        rows=[]
        for x,bot,top in samples:
            depth=.51+.089*cos(x*1.49)
            rows.append([local(x,0,bot),local(x,depth,bot),local(x,depth,top),local(x,0,top)])
        tube(rows,shade)
    # An arched sash hole is left open through the masonry.
    left=-w*.5;right=w*.5
    c=pick(['8a5041','8a6851','754e43','987361'])
    for s in (-1,1):
        samples=[]
        for k in range(9):
            f=k/8
            x=s*(.71+(w*.5-.71)*f)
            top=h-.21+R(-.27,.28)-f*(h*.76 if s==openSide else h*.23)
            top=max(1.16,round(top*4)/4)
            if k:samples.append((x-s*.021,-.13,samples[-1][2]))
            samples.append((x,-.13,top))
        surface(samples,c)
    surface([(-.71,-.12,.99),(.71,-.12,1.08)],c)
    arch=[]
    for j in range(15):
        x=-.71*cos(j*pi/14)
        bottom=2.61+.81*sin(j*pi/14)
        top=h+R(-.29,.21)
        if j%3:top=arch[-1][2]
        if j and not j%3:arch.append((x-.009,bottom,arch[-1][2]))
        arch.append((x,bottom,top))
    surface(arch,c)
    # The top of one corner has peeled away and taken half the floor with it.
    q=local(-openSide*(w*.5-.3),-.22,h-.82)
    r=local(openSide*(w*.5-.13),1.96,.63)
    stem(q,r,.166,.212,'3f2c25',4)
    stem(local(-.74,-.13,.92),local(.91,-.16,1.91),.103,.103,'503932',4)
    rows=[]
    for k in range(19):
        x=-w*.5+w*k/18
        y=R(-1.27,-.64)
        rows.append([local(x,v,z) for v,z in ((.61,-.08),(.08,R(.37,1.2)),(.47*y,R(.19,.61)),(y,-.02))])
    tube(rows,'676052')
    for j in range(11):
        x=R(-.75,.75)
        vine.append((local(x,-.19,h-.27),side*pi/2,R(.45,2.43)))
    return q
for s in (-1,1):
    site=[(14,6.94,5.12),(31,5.16,4.43),(42,4.68,4.36),(64,5.68,4.19),(73,4.88,4.86),(97,5.94,4.28)]
    for j,(z,h,w) in enumerate(site):
        if (s<0 and j in (0,4)) or (s>0 and j in (2,4)):continue
        if s<0:z-=3.0
        x=max(width(z-2.6),width(z+2.6))+2.62
        anchor=pt(s*x,z)
        path('Broken bay %d %d'%(s,j),[anchor+pt(0,-w/2),anchor+pt(0,w/2)])
        q=frontage(anchor,s,h,w,-.088 if j%2 else .146,pick([-1,1]))
    finish('Scarp'+str(s))

# A broken bell arch leans over the terraced lane. Its piers stay behind the kerb.
for s,z in [(1,23),(-1,81)]:
    axis=path('Belfry '+str(s),[pt(s*(width(z)+4),z,0),pt(s*(width(z)+3),z,6.83),
        pt(s*(width(z)+1.1),z,10.21),pt(s*(width(z)-2.35),z,12.21),pt(s*(width(z)-4.63),z,12.54)])
    for k in range(2):
        rows=[]
        for i in range(34):
            t=3.98*i/33 if k==0 else 2.87*i/33
            p=axis(t)+pt(0,k*2.74)
            u=(axis(t+.007)-p+pt(0,k*2.74)).normalized().cross(pt(0,1))
            v=pt(0,1)
            d=(1.37-.18*t)*R(.96,1.04)
            rows.append([p+d*(u*x+v*y) for x,y in [(-.82,-1),(.82,-1),(1,-.77),(1,.77),(.82,1),(-.82,1),(-1,.77),(-1,-.77)]])
            if i>12 and i%2==0:
                vine.append((p+u*(d*s),0,R(1.79,4.92)))
        tube(rows,'726762')
    finish('Belfry'+str(s))
rng.setstate(gardenState)


