"""Two continuous closed merchant skins. All excursions and colour changes share boundaries.
Forward is negative local Y. Keys are sampled by AramDistrict independently of simulation."""
from math import exp
from mathutils import Quaternion
exec((here/'coroner.py').read_text(encoding='utf8'))
def merchant(s):
    wild=s<0
    base=pt(5*s,101.31*s)
    def world(p):return base+pt(p.x*s,p.y*s,p.z)
    armWeights={}
    robe='265f50' if wild else '441e37'
    velvet='198679' if wild else '762739'
    leather='5a3827' if wild else '312323'
    brass='efa947'
    lining='f3d898' if wild else 'c5a56b'
    glove='85482f' if wild else '261e20'
    def row(coords):
        start=len(V)
        V.extend([world(p) for p in coords])
        return list(range(start,len(V)))
    def radial(n,z,x,y,dy=0,ripple=0):
        ring=[]
        for k in range(n):
            a=tau*k/n
            m=1+ripple*cos(a*12)
            ring.append(pt(x*sin(a)*m,dy-y*cos(a)*m,z))
        return row(ring)
    def join(lo,hi,colour,omit=()):
        n=len(lo)
        for i in range(n):
            if i in omit:continue
            ix=[lo[i],lo[(i+1)%n]]
            if len(hi)==n:ix += [hi[(i+1)%n],hi[i]]
            else:ix += [hi[k%len(hi)] for k in range(4*i+4,4*i-1,-1)]
            polygon(ix,colour(i) if callable(colour) else colour)
    # Broad pleated hem, rope waist and embroidered collar.
    body=[]
    for z,w,d,c in [(0,.75,.55,leather),(.13,.78,.61,brass),(.22,.76,.58,robe),(.86,.56,.42,robe),
                    (.96,.57,.42,leather),(1.06,.58,.45,brass),(1.12,.57,.43,leather),
                    (1.23,.57,.44,robe),(1.68,.6,.43,velvet),(1.81,.48,.38,lining),
                    (1.88,.46,.34,brass),(1.92,.34,.28,leather)]:
        ring=radial(24,z,w,d,0,.063 if z<.9 else .018)
        if not body:polygon(ring[::-1],leather)
        else:
            join(body[-1],ring,lambda i:brass if i in (0,23) and z>.92 else c,
                 (4,5,6,7,16,17,18,19) if z==1.68 else ())
        body.append(ring)
    for sign,k in [(1,4),(-1,16)]:
        previous=body[7][k:k+5]+body[8][k:k+5][::-1]
        sleeve=[(.71,-.08,1.49,.239,0,robe),(.9,-.25,1.36,.26,.08,velvet),
                (.92,-.47,1.32,.26,.33,robe),(.91,-.56,1.34,.28,.52,brass),
                (.88,-.63,1.35,.25,.74,lining),(.87,-.66,1.37,.14,.85,leather),
                (.84,-.75,1.4,.169,1,glove),(.81,-.87,1.43,.154,1,glove),(.78,-.95,1.43,.059,1,glove)]
        if not wild:
            sleeve=sleeve[:3]+[
                (.919,-.492,1.316,.284,.376,hide),(.917,-.506,1.322,.287,.416,patina),
                (.913,-.529,1.328,.283,.46,pitch),(.91,-.56,1.34,.28,.52,hide),
                (.897,-.599,1.346,.271,.66,edgeHide),(.891,-.61,1.351,.272,.71,stitch),
                (.881,-.628,1.354,.256,.74,pitch),(.869,-.663,1.368,.141,.84,glove),
                (.842,-.738,1.391,.166,.976,glove),(.837,-.765,1.405,.173,1,hide),
                (.833,-.788,1.412,.177,1,patina),(.826,-.796,1.418,.171,1,hide),
                (.817,-.835,1.421,.161,1,glove),(.81,-.87,1.43,.154,1,glove),
                (.79,-.926,1.43,.113,1,glove),(.78,-.95,1.43,.059,1,glove)]
        for x,y,z,w,r,c in sleeve:
            # Transition shoulder loops from vertical side faces to forward-facing palms.
            turn=min(1,-y*2)
            side=pt(sign*turn,1-turn,.03).normalized()
            ring=row([pt(sign*x,y,z)+side*(sign*w*sin((j-2)*tau/10))+up*(-w*.84*cos((j-2)*tau/10)) for j in range(10)])
            join(previous,ring,c)
            for index in ring:armWeights[index]=(sign,r)
            previous=ring
        polygon(previous,glove)
    # Painted mask, raised sockets and beak carved directly into the head.
    head=body[-1]
    def faceShape(t,a):
        fx=sin(a)
        fw=.424+.228*sin(t*pi)**.72
        depth=.33+.21*sin(t*pi)**.5
        x=fx*fw
        y=-depth*cos(a)-.072
        z=1.86+t*1.03
        if cos(a)>.0:
            eyes=hypot((abs(x)-.259)/.145,(z-2.396)/.171)
            y-=.069*exp(-eyes*eyes*.63)+.043*exp(-((eyes-.93)/.19)**2)
            bridge=exp(-((x/.148)**2+((z-2.247)/.184)**2))
            y-=(.172 if wild else .59)*bridge
            z-=(.042 if wild else .257)*bridge
        return pt(x,y,z)
    def pigment(t,a):
        x=abs(sin(a)*(.424+.228*sin(t*pi)**.72))
        z=1.86+1.03*t
        if cos(a)<.23:return '6d492f' if wild else '302526'
        eye=hypot((x-.259)/.145,(z-2.396)/.171)
        if eye<.92:
            if hypot(x-.226,z-2.45)<.038:return 'fffbe4'
            if wild:return '201716' if eye<.68 else 'a55a2d'
            return '261d20' if eye<.56 else 'ae6c31'
        if eye<1.13:return '39241c' if wild else brass
        if wild:
            if z<2.14+.091*cos(24*x):return 'd8cbab'
            if x<.119 and abs(z-2.23)<.11:return 'c95635'
            if hypot(x-.43,z-2.24)<.087:return 'ce693d'
            return 'c19359'
        if abs(x)<.139 and z<2.43:return 'd8ae69'
        if z<2.04:return '3c2723'
        return 'b7a583'
    for j in range(34 if wild else 0):
        t=j/33
        ring=row([faceShape(t,tau*i/96) for i in range(96)])
        join(head,ring,lambda i:pigment(max(0,t-.015),tau*(i+.5)/len(head)))
        head=ring
    # Spotted toadstool cap vs the crooked-crowned felt hat of a parish coroner.
    if wild:
        profile=[(2.74,.67,'cb9f63'),(2.69,.92,'f4d38f'),(2.64,1.08,'fff3b9'),
                 (2.69,1.13,'a52f16'),(2.79,1.087,'c3421d')]
        for j in range(1,24):profile.append((2.79+.81*sin(j*pi/48),1.087*cos(j*pi/48),'bf321a'))
    else:
        first=len(V)
        head=coroner(head,row,join)
        for n in range(first,len(V)):
            delta=V[n]-base
            turn=-.18*min(1,max(0,(delta.z-2.0)*6)) if delta.y>-.68 else -.18
            V[n]=base+Quaternion(up,turn)@delta
        profile=[]
    for z,w,c in profile:
        rim=[]
        for k in range(96):
            a=k*tau/96
            off=.082*sin(a)*w+.027*cos(5*a)*w+.126*max(0,cos(a))**4
            rim.append(pt(w*sin(a)-(.12 if wild else .24)*max(z-2.7,0),-.074-w*cos(a),z+off))
        ring=row(rim)
        def hat(i):
            if wild:
                if z<=2.69 and c!='a52f16':return c if i%3 else 'd39c59'
                if z>=2.79:
                    for height,count,width,offset in [(2.95,9,.133,.15),(3.245,7,.112,.57),(3.48,4,.066,.2)]:
                        angle=((i+.5)*tau/96+offset)*count/tau
                        u=(angle-round(angle))*tau/count*w
                        if hypot(u,z-height)<width:return 'ffe59d'
                    return 'd34221' if i%13 else 'bc361b'
            elif z in (2.92,3.03) and min(i,95-i)<4:return brass
            return c
        join(head,ring,hat)
        head=ring
    polygon(head,'ad301c' if wild else '403041')
    if not wild:
        tags=[region(''.join(f'{round(v*255):02x}' for v in col[:3])) for col in C]
    ob=finish('MossKeeper' if wild else 'AshKeeper')
    ob.shape_key_add(name='Basis')
    inhale=ob.shape_key_add(name='Inhale')
    greet=ob.shape_key_add(name='Offer')
    blink=ob.shape_key_add(name='Nod')
    def hinge(p,pivot,axis,angle):
        return pivot+Quaternion(axis,angle)@(p-pivot)
    for vertex in ob.data.vertices:
        delta=vertex.co-base
        p=pt(delta.x*s,delta.y*s,delta.z)
        amount=min(1,max(0,p.z-.58))
        inhale.data[vertex.index].co=world(p+pt(.023*amount,-.046*amount,.062*amount))
        if vertex.index in armWeights:
            sign,r=armWeights[vertex.index]
            chosen=1 if wild else -1
            new=hinge(p,pt(.91*sign,-.31,1.33),pt(1,0,0),(-1.37 if sign==chosen else -.32)*r)
            greet.data[vertex.index].co=world(new)
        amount=min(1,max(0,(p.z-1.76)*4))
        blink.data[vertex.index].co=world(hinge(p,pt(0,0,1.86),pt(1,.3,0),.246*amount))
    # Soften the mask paint across neighbouring facets and curve the head normals.
    mesh=ob.data
    if not wild:
        mesh.uv_layers.new(name='Regions')
        mesh.uv_layers.new(name='Rest')
        for loop in mesh.loops:
            x,y,z=mesh.vertices[loop.vertex_index].co-base
            mesh.uv_layers[0].data[loop.index].uv=(tags[loop.index],.75*x+.43*y+z)
            mesh.uv_layers[1].data[loop.index].uv=(x+.67*y,z+.31*y)
        # Smooth the smoked glass tint without bleeding brass across the gasket.
        attr=mesh.color_attributes['Color']
        lenses={}
        for loop in mesh.loops:
            if tags[loop.index]==.75:lenses.setdefault(loop.vertex_index,[]).append(loop.index)
        for ids in lenses.values():
            c=sum((Vector(attr.data[i].color_srgb[:3]) for i in ids),pt(0,0,0))/len(ids)
            for i in ids:attr.data[i].color_srgb=(*c,1)
        for poly in mesh.polygons:poly.use_smooth=True
        mesh.update()
        return
    attr=mesh.color_attributes.get('Color')
    pigments=[pt(0,0,0) for _ in mesh.vertices]
    weights=[0]*len(mesh.vertices)
    for loop in mesh.loops:
        pigments[loop.vertex_index]+=Vector(attr.data[loop.index].color_srgb[:3])
        weights[loop.vertex_index]+=1
    for loop in mesh.loops:
        i=loop.vertex_index
        if mesh.vertices[i].co.z<1.85:continue
        c=Vector(attr.data[loop.index].color_srgb[:3])
        c=c.lerp(pigments[i]/weights[i],.48 if mesh.vertices[i].co.z<2.74 else .88)
        attr.data[loop.index].color_srgb=(*c,1)
    for poly in mesh.polygons:poly.use_smooth=True
    mesh.update()
for team in (-1,1):merchant(team)




