"""Blender 5.3.1 -b --factory-startup -P district.py -- [publish]
Unity east ward, mirrored west by runtime. X=east Y=south Z=up.
Four collapse groups per ward. Basement arcade clear of the floor.
Baseline HighCourt.png shows isolated platforms, no urban fabric or traversable roofline,
and blue tree trunks/empty stretches in the high-angle return view.
"""
import bpy as b, random, json,sys
from math import *
from mathutils import Vector
from pathlib import Path
d=Path(__file__).resolve().parent
theta=0
b.ops.wm.read_factory_settings(use_empty=True)
b.context.preferences.filepaths.save_version=0
s=b.context.scene
materials={}
for name,c in dict(Obsidian=(.025,.019,.038), Moss=(.28,.33,.06), Kelp=(.03,.09,.025), Ashlar=(.24,.17,.15), Limestone=(.52,.39,.29), Slate=(.11,.078,.097), Bronze=(.49,.17,.034), Damask=(.45,.017,.012), Votive=(1,.36,.028), FarCrag=(.42,.31,.32), Castle=(.23,.146,.156), Spire=(.135,.074,.078), Pines=(.066,.072,.059)).items():
    m=b.data.materials.new(name);materials[name]=m;m.diffuse_color=(*c,1);m.use_nodes=True;m.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value=(*c,1)
    if name=='Votive':
        m.use_nodes=True
        p=m.node_tree.nodes.get('Principled BSDF')
        p.inputs['Emission Color'].default_value=(*c,1)
        p.inputs['Emission Strength'].default_value=9
A='Ashlar';L='Limestone';S='Slate';B='Bronze';D='Damask';V='Votive'
v=[];f=[];slot=[];audit={}
def emit(q,m):
    f.append(q);slot.append(m)
def pier(x,y,z,profile,m=A,n=8,scale=1,twist=0):
    j=len(v)
    for h,r in profile:
        for i in range(n):
            t=(i+.5)*tau/n+twist
            v.append((x+r*cos(t),y+r*sin(t)*scale,z+h))
    emit(tuple(reversed(range(j,j+n))),m)
    for h,r in profile[1:]:
        for i in range(n):
            a=j+i;t=j+(i+1)%n
            emit((a,t,t+n,a+n),m)
        j+=n
    emit(tuple(range(j,j+n)),m)
def block(x,y,z,w,l,h,m=A):
    a=w*sqrt(.5)
    pier(x,y,z,[(0,a),(h,a)],m,4,l/w)
def prism(points,y,t,m=A):
    j=len(v);n=len(points)
    p=list(points)
    if sum(a[0]*q[1]-a[1]*q[0] for a,q in zip(p,p[1:]+p[:1]))<0:p.reverse()
    v.extend((x,u,z) for u in (y-t*.5,y+t*.5) for x,z in p)
    emit(tuple(range(j,j+n)),m);emit(tuple(reversed(range(j+n,j+n*2))),m)
    for i in range(n):
        a=j+i;k=j+(i+1)%n;emit((a,a+n,k+n,k),m)
def finish(label):
    if not f:return
    mesh=b.data.meshes.new(label)
    mesh.from_pydata(v,[],f)
    ids=list(dict.fromkeys(slot))
    for mid in ids:mesh.materials.append(materials[mid])
    mesh.polygons.foreach_set('material_index',[ids.index(x) for x in slot])
    assert not mesh.validate()
    import bmesh
    bm=bmesh.new();bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    
    # Restore authored winding on open fabric sheets and embroidery.
    bm.verts.index_update()
    bm.faces.ensure_lookup_table()
    for i,face in enumerate(bm.faces):
        if slot[i] in (B,D):
            src=f[i]
            if face.loops[0].link_loop_next.vert.index != src[(src.index(face.loops[0].vert.index)+1)%len(src)]:
                face.normal_flip()
    bm.to_mesh(mesh);bm.free()
    mesh.update()
    uv=mesh.uv_layers.new(name='Mortar')
    for face in mesh.polygons:
        a=max(range(3),key=lambda k:abs(face.normal[k]))
        for i in face.loop_indices:
            p=mesh.vertices[mesh.loops[i].vertex_index].co;uv.data[i].uv=(p[1 if a==0 else 0]/3,p[1 if a==2 else 2]/3)
    obj=b.data.objects.new(label,mesh);s.collection.objects.link(obj)
    mid=sum((Vector(q) for q in obj.bound_box),Vector())/8
    for vert in mesh.vertices:vert.co-=mid
    obj.location=mid
    obj.rotation_euler.z=theta
    audit[label]=[len(mesh.vertices),len(mesh.loop_triangles),ids]
    v.clear();f.clear();slot.clear()
def arch(x,y,z,r,w,depth,stop,layer):
    for sign in (-1,1):
        def pt(i,k):
            t=pi*i/21
            return (x+sign*((2*r+k)*cos(t)-r),z+(2*r+k)*sin(t))
        for i in range(stop if sign==1 else 7 if stop==7 else max(0,stop-2)):
            prism([pt(i,0),pt(i+1,0),pt(i+1,w),pt(i,w)],y,depth,layer)
def turret(x,y,z,r,h):
    pier(x,y,z,[(0,r),(.34*h,r*.78),(.37*h,r),(.44*h,r),(.46*h,.75*r),(.91*h,.15*r),(h,.025*r)],L)
    for i in range(4):
        a=i*pi/2
        pier(x+.81*r*cos(a),y+.81*r*sin(a),z,[(0,r*.15),(.32*h,.15*r),(.57*h,.015*r)],A,4)
def rod(points,r,m,n=4):
    # Transport the cross section along a bent stem or iron rib.
    base=len(v)
    for i,p in enumerate(points):
        t=(Vector(points[min(i+1,len(points)-1)])-Vector(points[max(i-1,0)])).normalized()
        a=t.orthogonal().normalized() if not i else (a-t*a.dot(t)).normalized()
        c=t.cross(a)
        for k in range(n):
            v.append(tuple(Vector(p)+r*(cos(tau*k/n)*a+sin(tau*k/n)*c)))
        if i:
            for k in range(n):
                u=base+k;w=base+(k+1)%n
                emit((u,w,w+n,u+n),m)
            base+=n
    emit(tuple(reversed(range(base-n*(len(points)-1),base-n*(len(points)-2)))),m)
    emit(tuple(range(base,base+n)),m)

def lamp(x,y,z):
    iron='Obsidian'
    pier(x,y,z,[(0,.39),(.08,.39),(.15,.21),(.32,.105),(.455,.293)],iron)
    pier(x,y,z,[(.18,.21),(.23,.21),(.26,.15)],B)
    pier(x,y,z,[(.44,.36),(.51,.36),(.54,.29)],B,6)
    pier(x,y,z,[(.52,.26),(.91,.326),(1.14,.288),(1.31,.09)],V,6)
    pier(x,y,z,[(1.12,.36),(1.18,.405),(1.22,.32),(1.34,.17),(1.49,.081),(1.79,.012)],iron,6)
    pier(x,y,z,[(1.43,.083),(1.52,.115),(1.59,.051)],B,6)
    for i in range(6):
        a=(i+.5)*tau/6
        def radial(t,r,h):return (x+r*cos(t),y+r*sin(t),z+h)
        rod([radial(a,r,h) for r,h in [(.29,.49),(.35,.9),(.35,1.19),(.26,1.275)]],.042,iron)
        # Paired lancets meet over each pane.
        if hypot(x,y)>56: continue
        rod([radial(a+t*pi/6,r,h) for t,r,h in [(0,.35,.84),(.35,.304,1.015),(1,.262,1.14),(1.65,.304,1.015),(2,.35,.84)]],.026,iron)
R=random.uniform

random.seed(391)
def side(x,poly,d,m=A):
    j=len(v);prism(poly,0,d,m)
    for i in range(j,len(v)):
        u,w,z=v[i];v[i]=(x-w,u,z)

# Compound shafts and ribbed pointed vaulting. Profiles use metres.
def finish_part(k,id):
    finish(f'Fracture_{k}_{id}')
def shaft(x,y,h,r=.76):
    pier(x,y,-.12,[(0,r*1.4),(.55,r*1.4),(.78,r),(h-1.51,r*.77),(h-1.28,r*1.18),(h-1,r*1.22)],A)
    for a in range(4):
        pier(x+r*.83*cos(a*pi/2),y+r*.83*sin(a*pi/2),.53,[(0,.23),(.24,.23),(.39,.144),(h-2.28,.13),(h-2.04,.23)],L,6)
    for z in (1,h-1.65,h-1.18):pier(x,y,z,[(0,r*1.24),(.11,r*1.27)],L)
def vault(x,y,h,span,trans=False,stop=9):
    # Two centres give a pointed arch. Intrados ribs break at the crown.
    r=span*.5
    for sign in (-1,1):
        for i in range(stop if sign>0 else max(stop-1,2) if stop<9 else 9):
            def p(j,offset):
                a=pi*j/27
                u=sign*((2*r+offset)*cos(a)-r)
                z=h-1.27+(sin(a)-.866)*(min(4.7,r*1.45))+offset*sin(a)
                return (y+u if trans else x+u,z)
            for k,l,thick,m in ((0,.49,.81,A),(-.07,.075,1.03,L)):
                poly=[p(i,k),p(i+.996,k),p(i+.996,l),p(i,l)]
                if trans:side(x,poly,thick,m)
                else:prism(poly,y,thick,m)
def pennant(x,y,h):
    rod([(x-.9,y,h),(x+.9,y,h)],.064,B,6)
    near=hypot(x,y)<56
    # Wind lifts the loose hem. Gold piping and the Watcher's eye follow the pleats.
    phase=sin(x+y)
    def cloth(u,t,offset=0):
        q=t/3.9
        return (x+u*(.64-.064*q)+.13*q*q,
                y+.12*q+.076*sin(7*u+phase+q*2)*(.42+q)+.097*q*sin(t*3+u)+offset,
                h-t-.05*q*cos(5*u))
    cols=12 if near else 6
    rows=8 if near else 3
    first=len(v)
    for j in range(rows+1):
        for k in range(cols+1):
            u=2*k/cols-1
            end=3.9-min(abs(u)*2,1)*.84+max(abs(u)-.5,0)*.66
            v.append(cloth(u,j*end/rows))
    for j in range(rows):
        for k in range(cols):
            a=first+j*(cols+1)+k
            emit((a,a+1,a+cols+2,a+cols+1),D)
    # Turned back lining for views through either archway.
    size=len(v)-first
    v.extend((a,b0-.019,c) for a,b0,c in v[first:])
    for face in f[-rows*cols:]:emit(tuple(i+size for i in reversed(face)),D)
    for offset in (.044,-.063):
        def ribbon(samples):
            j=len(v)
            for i,(u,t,w,r) in enumerate(samples):
                v.extend((cloth(u,t,offset),cloth(w,r,offset)))
                if i:
                    a=j+2*i
                    face=(a-2,a-1,a+1,a)
                    normal=(Vector(v[a-1])-Vector(v[a-2])).cross(Vector(v[a])-Vector(v[a-2]))
                    emit(face if normal.y*offset>0 else face[::-1],B)
        for sign in (-1,1):
            if near:ribbon([(sign*.95,t,sign*.888,t) for t in (0,.4,.8,1.2,1.6,2,2.4,2.8,3.24)])
            ribbon([(u,1.36+sign*.45*(1-u*u/.64),u,1.36+sign*.34*(1-u*u/.64)) for u in [i*.2 for i in range(-4,5)]])
        ribbon([(u,1.36-r,u,1.36+r) for u,r in [(-.24,.014),(-.13,.23),(0,.315),(.13,.23),(.24,.014)]])
        if near:
            for sign in (-1,1):
                ribbon([(u,t,w,t) for u,w,t in [(-.02,.02,1.36+sign*.5),(-.17,.17,1.36+sign*.69),(-.105,.105,1.36+sign*(.88 if sign<0 else 1.06)),(-.009,.009,1.36+sign*(1.15 if sign<0 else 1.67))]])
def rail(x,y,h):
    block(x,y,h,.78,.78,.48)
    block(x,y,h+.48,.92,.91,.12,L)
    lamp(x,y,h+.60)
def rubble(x,y,z=0,n=9):
    for j in range(n):
        r=R(.07,.39)
        pier(x+R(-1,1),y+R(-1,1),z-.07,[(0,r),(r+.11,.68*r)],random.choice((A,A,L,S)),random.choice((4,5)),R(.66,1.66),R(0,2))
def vine(x,y,z):
    # Keep the original RNG stream for subsequent ruins and fracture groups.
    for i in range(14):
        R(-.48,.48);random.choice(('Kelp','Moss'))
    rng=random.Random(str((x,y,z))).uniform
    near=hypot(x,y)<56
    for branch in ([-1,0,1] if near else [0]):
        count=(10 if branch==0 else int(rng(4,8))) if near else 6
        points=[(x+branch*.24*sqrt(i)+.08*sin(i+z),y+.06*sin(i*1.4)+.04*i/count,z+.11-i*.195) for i in range(count)]
        rod(points,.021,'Kelp',3)
        for i,(a,c,h) in enumerate(points):
            angle=(-1)**i*rng(.28,1.24)+branch*.29
            length=rng(.29,.52)*(1-.45*i/count)
            m='Kelp' if rng(0,1)<.59 else 'Moss'
            # Raised midrib, three lobes, curled tip and recessed sinus.
            outline=[(0,0),(-.36,-.09),(-.31,.19),(-.56,.45),(-.205,.46),(0,1),(.205,.46),(.56,.45),(.31,.19),(.36,-.09)]
            j=len(v)
            tilt=rng(-.46,.46)
            if not near: outline=[outline[k] for k in (0,1,3,5,7,9)]
            n=len(outline)
            for u,w in outline+[(0,.32)]:
                v.append((a+length*(u*cos(angle)+w*sin(angle)),
                          c+length*(tilt*u+.23*w+(.16 if w==.32 else 0)),
                          h+length*(u*sin(angle)-w*cos(angle))))
            vx,vy,vz=v[-1];v.append((vx,vy-.011,vz))
            for k in range(n):
                b0=j+k;b1=j+(k+1)%n
                emit((j+n,b0,b1),m)
                emit((j+n+1,b1,b0),m)
def slab(x,y,h,w,l):
    block(x,y,h-.89,w,l,.64)
    block(x,y,h-.41,w+.09,l+.09,.38,L)
    m,n=round(w/1.5),round(l/1.5)
    for i in range(m):
        for j in range(n):
            block(x+((i+.5)/m-.5)*w,y+((j+.5)/n-.5)*l,h-.24,w/m-.024,l/n-.024,.24,random.choice((A,A,A,L)))
def flight(group,x,y,h,length,rise,across=False):
    # Each stair at the host surface sampled at its centre.
    count=round(length*2)
    for i in range(count):
        t=(i+.5)/count
        u=x+t*length if across else x
        w=y if across else y-t*length
        level=h+t*rise
        block(u,w,level-.92,.498 if across else 6,6 if across else .498,.92,A if i%4 else L)
        for sign in (-1,1):
            a=u if across else u+sign*2.95
            b0=w+sign*2.95 if across else w
            block(a,b0,level-.42,.493 if across else .25,.25 if across else .493,.51,L)
            if i%12==1:
                shaft(a,b0,level,.46) if level>3.2 else block(a,b0,-.2,.64,.64,level+.21)
                if (sign==1)==(i//12%2==0):rail(a,b0,level)
                else:
                    block(a,b0,level,.77,.74,R(.3,.58),A)
                    vine(a+.33,b0+.44,level+.02)
        if i%12==11 or i==count-1: finish_part(group,f'Step{i}')
# The west approach spans the old keep and appears to buttress its south wall.
for j in range(2):
    slab(25.75+5.5*j,14,6,5.5,6)
    finish_part(0,f'Link{j}')
for i,y in enumerate((11.36,16.64)):
    vault(28.5,y,6,10.4)
    for x in (23.3,33.7):
        shaft(x,y,6,.65)
        rail(x,y,6)
    for j in range(6):
        block(24.1+j*1.73,y,6,.96,.53,R(.28,.66))
        if j%2:vine(24.1+j*1.73,y+.57,5.93)
    pennant(28.5,y+.58,5.86)
    finish_part(0,f'Parapet{i}')
# Two unequal chapter houses linked by a raised procession stair.
for k,cy,h in ((1,14,6),(3,-24,10)):
    for i in (-1,1):
        for j in (-1,1):
            x,y=40+5*i,cy+5*j
            slab(40+i*3,cy+j*(4 if k==1 else 3),h,6,8 if k==1 else 6)
            finish_part(k,f'Floor{i}_{j}')
            shaft(x,y,h)
            rubble(x,y)
            block(x,y,h,.97,.97,.85,A)
            block(x,y,h+.85,1.15,1.15,.22,L)
            if i!=j or k==3:turret(x,y,h+1.07,.69,R(2,5))
            else:lamp(x,y,h+1.07)
            pennant(x,y+j*.93,h-.42)
            vine(x+.48,y+j*1.01,h-.08)
            finish_part(k,f'Pier{i}_{j}')
        vault(40,cy+5*i,h,10)
        vault(40+i*5,cy,h,10,True)
        if k==1:
            # Outer buttress extensions on the longer south gallery
            for x in (35,45):
                block(x,cy+6.26*i,h-1.42,1.11,2.62,.62)
        finish_part(k,f'Chapel{i}')
    for j in range(12):
        a=j*pi/6
        pier(40+3*cos(a),cy+3*sin(a),h+.005,[(0,.25),(.023,.21)],B,4,1,a)
    for i in range(24):
        a=i*tau/24
        def knot(t,r):return (40+r*cos(t),cy+r*sin(t))
        j=len(v)
        prism([knot(a-.097,.53),knot(a,2.7 if i%2 else 1.77),knot(a+.097,.53)],0,.026,B if i%2 else S)
        prism([knot(a,2.84),knot(a+.262,2.84),knot(a+.262,2.93),knot(a,2.93)],0,.018,B)
        for t in range(j,len(v)):
            a0,w,z=v[t];v[t]=(a0,z,h+.02-w)
    finish_part(k,'Apse')
    # Broken tracery screens on exterior edges.
    for t in range(3):
        y=cy-4.75+t*4.75
        x=45.43
        hei=R(2.59,5.31)
        block(x,y,h,.78,.9,hei,A)
        block(x,y,h+hei,.92,1.02,.14,L)
        if t==1:turret(x,y,h+hei+.14,.44,2.23)
        if t<2:
            for j in range(4):block(x,y+.55+j*1.14,h,.53,1.12,R(.13,.74))
            if t==0:vault(x,y+2.375,h+5.4,4.75,True,5)
            vine(x-.32,y+.09,h+.86)
    finish_part(k,'Fretwork')
flight(1,40,34,0,12,6)
flight(2,40,6,6,24,4)
flight(3,14,-24,0,20,10,True)
for j in range(4):
    for x in (37.05,42.95):
        vault(x,3-6*j,6.13+j,6,True)
    finish_part(2,f'Arcade{j}')


# Chapter-house ruins framing the western facade of the central abbey.
for j in range(3):
    x=5.68+j*3.5;y=-29.5
    h=(11.8,9.1,7.5)[j]
    shaft(x,y,h)
    block(x,y,h-1.2,1.8,1.7,1.22,A)
    block(x,y,h,1.95,1.85,.17,L)
    if j!=1:turret(x,y,h+.17,.81,h*.29)
    else:rubble(x,y,h+.17)
    if j<2:
        vault(x+1.75,y,h-1.54,3.5,stop=7 if j else 9)
        vault(x+1.75,y,5.8,3.5)
    pennant(x,y+.91,h-.26)
    vine(x-.34,y+1,h-.2)
    rubble(x,y)
    finish(f'LadyChapel{j}')
# Dilapidated precinct quadrants outside the traversable ring.
for j in range(16):
    a=(j+.5)*pi/16
    x,y=67*sin(a),67*cos(a)
    h=R(6,17)
    for i in range(5):
        u,w=x+R(-3.4,3.4),y+R(-3.4,3.4)
        r=R(2.3,6)
        pier(u,w,-6,[(0,r*1.86),(R(4,6),r*1.2),(R(6.1,8),r*.76)],random.choice((A,S,'Castle')),6,R(.69,1.31),R(0,1))
    shaft(x,y,h,1.15)
    pier(x,y,h-1.18,[(0,1.9),(.88,1.8),(1.14,2.2),(1.38,2.2)],A)
    if j%3:turret(x,y,h+.2,1.56,h*.39)
    else: rubble(x,y,h+.2)
    for i in range(4):
        # Broken lancets, adjacent wall stubs and sacramental banners
        u=x+(i-1.5)*2.53
        if hypot(u,y)<64:continue
        height=h*R(.54,.87)
        block(u,y,-.6,1.33,2.15,height)
        block(u,y,height-.62,1.54,2.51,.18,L)
        if i%2: pennant(u,y+1.19,height-.64)
        vine(u-.4,y+1.25,height-.61)
        if i in (1,2):
            block(u,y-.72,-.1,2.6,1.77,height*.9,S)
        elif height>7:
            for t in range(3):block(u-.58+.55*t,y+.56,height-.43,.53,.61,R(.23,1.38),A)
            block(u,y+1.09,1.18,.27,.075,height*.43,V)
            for sign in (-1,1):block(u+sign*.27,y+1.115,1.11,.15,.117,height*.45,L)
    # Low masonry skirts behind the towers carry pointed doorways.
    x1,y1=70*sin(a),70*cos(a)
    start=len(v)
    for edge in (-1,1):
        hei=R(4,8.5)
        block(edge*4.8,0,-.27,5,1.58,hei)
        for t in range(6):block(edge*(2.65+t*.85),0,hei-.27,.831,1.42,R(.08,1.75))
        shaft(edge*2.71,-.64,6.24)
    vault(0,-.64,6.24,5.42)
    for i in range(start,len(v)):
        u,w,z=v[i]
        v[i]=(x1+u*cos(a)+w*sin(a),y1-u*sin(a)+w*cos(a),z)
    finish(f'Rampart{j}')
    for i in range(9):
        t=a+R(-.071,.071)
        r=R(54,63)
        x,y=r*sin(t),r*cos(t)
        rubble(x,y,0,7)
        if i%3==0:
            pier(x,y,-.12,[(0,.77),(.22,.81),(.36,.56),(R(.48,.86),.43)],A)
            if not i:lamp(x,y,.61)
    finish(f'Cairn{j}')
# Plaza cobble fields on low relief. Isolated wear instead of a repeated rectangular carpet.
for j in range(9):
    a=(j+.5)*pi/9
    x,y=55*sin(a),55*cos(a)
    for i in range(-6,7):
        for k in range(-6,7):
            if i*i+k*k>R(16,40) or R(0,1)<.24:continue
            block(x+i*1.12+.49*(k%2),y+k*.76,-.119,1.08,.71,R(.13,.18),random.choice((A,A,L,S)))
    finish(f'Court{j}')
# Eight 22.5-degree visibility sectors. Keep the nearer Lady Chapel separate
# and never merge the independently falling stairs, piers or gallery bays.
def sector(label, names):
    parts=[audit.pop(key) for key in names]
    b.ops.object.select_all(action='DESELECT')
    for key in names:b.data.objects[key].select_set(True)
    b.context.view_layer.objects.active=obj=b.data.objects[names[0]]
    b.ops.object.join()
    obj.name=obj.data.name=label
    ids=[mat.name for mat in obj.data.materials]
    assert len(ids)==len(set(ids)) and set(ids)==set().union(*(part[2] for part in parts))
    assert len(obj.data.loop_triangles)==sum(part[1] for part in parts)
    audit[label]=[len(obj.data.vertices),len(obj.data.loop_triangles),ids]

b.context.view_layer.update()
sector('LadyChapel',[f'LadyChapel{i}' for i in range(3)])
for k in range(8):
    names=[f'{kind}{i}' for i in (2*k,2*k+1) for kind in ('Rampart','Cairn')]
    names.extend(f'Court{i}' for i in range(9) if int((i+.5)*8/9)==k)
    sector(f'Bailey{k}',names)
total=sum(item[1] for item in audit.values())
print('Ward mesh count',len(audit),'triangles',total)
(d/'audit.json').write_text(json.dumps(audit,indent=2))
def aim(o,p):o.rotation_euler=(Vector(p)-o.location).to_track_quat('-Z','Y').to_euler()
b.ops.object.light_add(type='SUN',location=(45,35,40))
sun=b.context.object;sun.data.energy=3.5;sun.data.color=(1,.76,.55)
aim(sun,(0,0,0))
s.world=b.data.worlds.new('Evening');s.world.use_nodes=True;s.world.node_tree.nodes.get('Background').inputs[0].default_value=(.57,.47,.46,1)
b.ops.object.camera_add(location=(4,41,29))
cam=s.camera=b.context.object;cam.data.lens=29
aim(cam,(34,0,4))
s.render.engine='CYCLES';s.cycles.samples=3;s.cycles.use_denoising=True;s.cycles.max_bounces=1
s.render.resolution_percentage=100;s.render.resolution_x=880;s.render.resolution_y=610
if 'publish' in sys.argv:
    b.ops.wm.save_as_mainfile(filepath=str(d/'Ward.blend'))
    b.ops.export_scene.fbx(filepath=str(d.parents[3]/'Assets/ChudSelect/Resources/Titan/Ward.fbx'),axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,object_types={'MESH'},use_triangles=True)
else:
    for name,loc,target in [('Route',(4,41,29),(34,0,4)),('Interior',(27,16,2),(40,12,3)),('Dusk',(40,13,8),(40,-18,11))]:
        cam.location=loc;aim(cam,target)
        s.render.filepath=str(d/(name+'.png'));b.ops.render.render(write_still=True)
