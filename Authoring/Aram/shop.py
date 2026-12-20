exec((here/'counter.py').read_text(encoding='utf8'))
"""Shop houses form the end stops of the street. All counters are outside the movement envelope."""
def house(s):
    wild=s<0
    def P(x,y,z):return pt((5+x)*s,(100+y)*s,z)
    def b(x,y,z,w,d,h,c):block(P(x,y,z),w,d,h,c)
    def lathe(x,y,profile,n=20):
        prev=None
        for z,r,c in profile:
            start=len(V)
            V.extend([P(x+r*sin(tau*k/n),y-r*cos(tau*k/n),z) for k in range(n)])
            if prev==None:polygon(reversed(range(start,start+n)),c)
            else:
                for i in range(n):
                    k=(i+1)%n
                    polygon((prev+i,prev+k,start+k,start+i),c)
            prev=start
        polygon(range(prev,prev+n),profile[-1][-1])
    def arch(x,y,z,w,h,r,c):
        rows=[]
        for j in range(-1,18):
            t=max(0,min(16,j))*pi/16
            p=P(x+w*cos(t),y,z+(h+w*sin(t) if j not in (-1,17) else 0))
            u=pt(s*cos(t),0,sin(t))
            v=pt(0,s,0)
            rows.append([p+u*r*cos(k*tau/8)+v*r*sin(k*tau/8) for k in range(8)])
        tube(rows,c)
    def panel(x,y,z,w,h,c):
        def edge(i):
            t=pi*i/16
            return x+w*cos(t),z+h+w*sin(t)
        ring=[(x+w,z)]+[edge(i) for i in range(17)]+[(x-w,z)]
        tube([[P(u,y+off,v) for u,v in ring] for off in [-.06,.06]],c)
    weathered='524233'
    copper='d89348'
    flashes=[];pots=[]
    if wild:
        # Hollow fungus stipe, turned lip and an asymmetric red cap with radial gills.
        lathe(0,4.56,[(-.26,3.24,'96683a'),(.64,2.88,'ae8555'),(2.6,2.52,'ba9958'),(3.92,2.82,'dcc790'),(4.63,3.32,'c8a16a')],36)
        panel(0,1.74,.12,1.86,1.76,'332920')
        arch(0,1.61,.13,1.88,1.69,.19,'715536')
        def cap(x,y,z,size):
            n=96 if size>.55 else 32
            prev=None
            profile=[(0,.07,'d59443'),(-.29,1.96,'fcd986'),(-.63,3.45,'ecd887'),(-.52,4.17,'fff1bd'),(-.31,4.32,'722114')]
            for k in range(0,25,1 if size>.55 else 2):
                profile.append((.02+3.37*sin(k*pi/50),4.27*cos(k*pi/50),'b53519'))
            spot={}
            for dz,r,c in profile:
                start=len(V)
                for i in range(n):
                    a=tau*i/n
                    if dz>0:
                        value=0
                        for height,count,width,offset in [(.48,12,.41,.31),(1.44,8,.52,.63),(2.45,7,.39,.22),(3.16,4,.21,.98)]:
                            angle=(a+offset)*count/tau
                            distance=hypot((angle-round(angle))*tau*r/count,dz-height)
                            value=max(value,min(1,.53+4.45*(width-distance)))
                        spot[len(V)]=value
                    q=r*(1+.063*sin(5*a)+.021*cos(a*9)-.047*cos(3*a))
                    flute=.068*cos(a*32) if dz<-.35 else 0
                    V.append(P(x+size*(q*sin(a)-.46*max(0,dz)),y-size*q*cos(a),z+size*(dz+.112*q*sin(a+.76)+.056*q*cos(a*5)-.086*q*cos(a*2)+flute)))
                if prev==None:polygon(reversed(range(start,start+n)),c)
                else:
                    for i in range(n):
                        tone=c
                        k=(i+1)%n
                        if dz<-.34 and i%3==0:tone='c0915d'
                        if dz>=0:
                            if i%13==0:tone='a1371c'
                            for height,count,width,offset in [(.48,12,.41,.31),(1.44,8,.52,.63),(2.45,7,.39,.22),(3.16,4,.21,.98)]:
                                angle=((i+.5)*tau/96+offset)*count/tau
                                if hypot((angle-round(angle))*tau*r/count,dz-height)<width:tone='f2cc84'
                        polygon((prev+i,prev+k,start+k,start+i),tone)
                prev=start
            polygon(range(prev,prev+n),'c3421f')
            # Blend through the existing mesh vertices, avoiding stairsteps at the spot edges.
            lowest=min(spot)
            count=0
            for face in reversed(F):
                if max(face)<lowest:break
                count+=len(face)
                for j,index in enumerate(face):
                    if index in spot:
                        f=spot[index]
                        C[j-count]=tuple(v*(1-f)+w*f for v,w in zip(color('933318'),color('edc88b')))
        cap(0,4.58,4.85,1)
        for sign in (-1,1):
            x=sign*2.14
            panel(x,2.32,1.11,.49,1.22,weathered)
            arch(x,2.21,1.11,.49,1.22,.103,copper)
            flashes.append((x,2.18,1.18,.364,1.1))
            for i in range(4):
                m=R(.14,.39)
                px=sign*R(2.83,3.89);py=R(1.36,3.86)
                lathe(px,py,[(0,.79*m,'87684a'),(2*m,.55*m,'ccaf72'),(3.8*m,.77*m,'eed298')])
                cap(px,py,3.8*m,m)
        # Climbing vines thread through the gills.
        for j in range(31):
            a=j*.203
            if cos(a)>.74:continue
            vine.append((P(3.93*sin(a),4.57-3.93*cos(a),4.45),a,R(.81,3.54)))
    else:
        # Apothecary stall in a ruined side chapel. Hollow fenestration and chipped crest.
        for sign in (-1,1):
            x=2.76*sign
            shell=[]
            for j in range(15):
                y=1.4+j*.4
                h=(6.24 if sign==1 else 3.42)+R(-.63,.48)+1.77*sin(.34*j)
                shell.append([P(x+dx,y,z) for dx,z in [(-.45,0),(.45,0),(.45,h),(-.45,h-.18)]])
            tube(shell,'5c5650')
            lathe(x,1.34,[(0,.74,'413732'),(.74,.69,'594d43'),(.83,.77,'9a7f63'),(1.05,.53,'685446'),
                         (4.35,.492,'776450'),(4.53,.688,'af9269'),(4.87,.671,'91775a'),(5.19,.49,'69493b'),(6.46 if sign==1 else 5.45,.11,'453638')],8)
            b(2*sign,3.68,.0,1.66,1.38,4.46,'56463d')
            stem(P(x,.89,4.62),P(x,-.37,4.21),.107,.087,weathered)
            for j in range(8):
                vine.append((P(x+R(-.47,.54),1.08,4.72),0,R(.94,3.18)))
        arch(0,3.14,.26,1.87,3.27,.31,'978169')
        arch(0,3.2,.26,1.53,3.15,.12,copper)
        panel(0,3.47,.21,1.62,3.21,'221e1f')
        # Three carved orders following a leaning ogee. The broken outer trim
        # dies into the low stump on the left, with a longer intact right spring.
        for order,(width,depth,tone) in enumerate([(.216,1.26,'7a6656'),(.093,1.054,'bd9667'),(.12,1.27,'5c4338')]):
            rows=[]
            for j in range(57 if order!=2 else 49):
                t=pi*j/56
                u=cos(t)
                v=sin(t)
                k=2.61+order*.173
                x=k*u-.48*v**3
                z=3.48+.41*u+2.33*v+.98*(1-abs(u))**5
                y=depth-.17*v
                normal=pt(u,0,v)
                rows.append([P(x,y,z)+normal*(width*cos(i*tau/10))+pt(0,width*sin(i*tau/10),0) for i in range(10)])
            tube(rows,tone)
        # An incomplete tracery fan rises from the high impost.
        for sign in (-1,1):
            rows=[]
            for j in range(21):
                t=j/20
                q=P(-.48+sign*(1.99-1.99*t)**1.12,1.38,4.012+.24*sign+1.33*t+.61*sin(pi*t*.82))
                rows.append([q+pt(.067*cos(k*tau/8)*sign*(1-t),.078*sin(k*tau/8),.069*cos(k*tau/8)*t) for k in range(8)])
            tube(rows,'bba078')
        # One ragged awning with pieced, sun-bleached lanes of madder and ochre.
        prev=None
        for j in range(49):
            x=(j-24)*.116
            sy=1.03*(1-min(1,abs((x+.36)/2.83))**1.63)+.133*x+.084*sin(x*3.21)-.42
            scallop=.103*cos(j*pi*.5)+R(-.08,.08)-(.28 if j in (34,35,37,38,40) else 0)
            z=4.14+sy
            start=len(V)
            V.extend([P(x,y,z+dz) for y,dz in [(3.03,1.31),(2.26,.55),(.78,.11),(-.23+.085*x*x,.04),(-.23+.085*x*x,-.16+scallop)]])
            if prev!=None:
                for k in range(4):
                    polygon((prev+k,prev+k+1,start+k+1,start+k),('84293a' if (j-1)//4%2 else 'b88146') if k<3 else '642839')
            prev=start
        for j in range(3):
            x=(j-1)*1.36
            panel(x,3.26,1.32,.51,1.36,'372420')
            arch(x,3.14,1.32,.51,1.36,.065,'917555')
            flashes.append((x,3.2,1.39,.385,1.17))
        for j in [-1,1]:
            stem(P(2.74*j,1.47,4.62),P(2.73*j,-.22,4.39),.086,.073,'51382e')
            stem(P(2.73*j,-.22,4.39),P(2.13*j,.63,3.31),.018,.019,'704830')
        # Splintered truss and broken gable.
        stem(P(-2.88,3,4.64),P(.37,3.07,7.49),.193,.136,weathered,4)
        stem(P(.21,3.01,7.32),P(1.5,3,6.29),.164,.182,'423222',4)
        for j in range(5):
            a=j*.57
            stem(P(-2.66+a,3,4.93+.83*a),P(-2.53+a,5.34,5.21+.83*a),.127,.142,'3a2924',4)
    counterStart=len(V)
    old_counter(s,P,wild)
    counterEnd=len(V)
    for sign in (-1,1):
        x=sign*1.56
        if wild:
            lathe(x,1.99,[(0,.22,weathered),(4.21,.13,'765130')],10)
        chainX=2.136*sign
        stem(P(chainX,.63,4.33),P(chainX,.63,3.17),.021,.025,copper)
        lathe(chainX,.63,[(2.47,.12,weathered),(2.59,.26,copper),(2.63,.196,copper)],6)
        lathe(chainX,.63,[(3.11,.264,copper),(3.21,.19,copper),(3.36,.048,weathered)],6)
        pots.append((chainX,.63,2.61,.213,3.11))
    photos={}
    for j in range(5):
        x=1.16+.22*j
        z=1.23
        h=R(.34,.66); r=R(.099,.156)
        tint=pick(['438873','cf673d','507d9a','791f3f'])
        first=len(V)
        # Blown glass, pinched shoulders, rolled lip and inset stopper.
        profile=[(0,.69),(.035,.79),(.14,.94),(.31,1),(.5,.955),(.61,.84),(.69,.61),(.74,.39),(.81,.36),(.827,.49),(.87,.49),(.894,.36),(.9,.318),(.998,.355)]
        lathe(x,.22+.24*(j%2),[(z+t*h,r*w,tint if t<.82 else copper if t<.9 else leather) for t,w in profile],24)
        for i in range(first,len(V)):
            t=profile[(i-first)//24][0]
            a=(i-first)%24*tau/24
            photos[i]=(1+j%2 if j!=4 else 2,.5+.5*sin(a),t)
    for j in range(3):
        first=len(V)
        block(P(-1.65,.38,1.23+j*.132),.819,.48,.127,pick(['854328','59412f','582538']),R(-.21,.21))
        for i in range(first,len(V)):
            co=V[i]
            photos[i]=(3,.5+(co.x*s-3.35)*.94,(i-first)//4)
    for j in range(3):
        first=len(V)
        b(-1.65,.11,1.24+j*.132,.72,.041,.061,'b28e62')
        for i in range(first,len(V)):
            photos[i]=(4,.5+(V[i].x*s-3.35)*1.37,(i-first)//4)
    for sign in (-1,1):
        for k in (-1,1):
            stem(P(sign*2.136+k*.168,.477,2.59),P(sign*2.136+k*.168,.477,3.12),.022,.023,'594328')
    for vertex in V:
        if vertex.z<2.5:vertex.y=s*max(100.012,s*vertex.y)
    mesh=finish('Toadstool' if wild else 'RuinShop').data
    mesh.uv_layers.new(name='Ware')
    mesh.uv_layers.new(name='Projection')
    for poly in mesh.polygons:
        for idx in poly.loop_indices:
            i=mesh.loops[idx].vertex_index
            x,y,z=mesh.vertices[i].co
            k,u,v=photos.get(i,(0,0,0))
            if counterStart<=i<counterEnd and abs(x*s-5)<2.08 and abs(y*s-100)<.95:
                k,u,v=5,x*s-5,z
            if k in (1,2) and v<.82 and abs(poly.normal.z)<.97:poly.use_smooth=True
            mesh.uv_layers[0].data[idx].uv=(k,0)
            mesh.uv_layers[1].data[idx].uv=(u,v)

    for args in flashes:panel(*args,'ff9b45')
    for x,y,h,r,top in pots:lathe(x,y,[(h,r,'ffbb48'),(top,r,'ffbb48')],6)
    finish('SashLanternWild' if wild else 'SashLanternCity')
leather='503525'
for s in (-1,1):house(s)





