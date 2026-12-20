"""Blender 5.3, run -- 1, -- 2, -- 3, -- --publish 3. Unity faces Blender -Y.
Baseline Holy05-0344. Test at entry, east-facing and above the deck.
Avoid cutting the rose window, exposing void at the perimeter, and intersecting the orbit at radius 36.
"""
import bpy as b, random, json,sys
from math import *
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from pathlib import Path
d=Path(__file__).resolve().parent
rev=int(sys.argv[-1])
b.ops.wm.read_factory_settings(use_empty=True)
b.context.preferences.filepaths.save_version=0
s=b.context.scene
materials={}
for name,c in dict(Ashlar=(.24,.17,.15), Limestone=(.52,.39,.29), Slate=(.11,.078,.097), Bronze=(.49,.17,.034), Damask=(.45,.017,.012), Votive=(1,.36,.028), FarCrag=(.42,.31,.32), Castle=(.23,.146,.156), Spire=(.135,.074,.078), Pines=(.066,.072,.059)).items():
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
    mesh.update()
    uv=mesh.uv_layers.new(name='Mortar')
    for face in mesh.polygons:
        a=max(range(3),key=lambda k:abs(face.normal[k]))
        for i in face.loop_indices:
            p=v[mesh.loops[i].vertex_index];uv.data[i].uv=(p[1 if a==0 else 0]/3,p[1 if a==2 else 2]/3)
    obj=b.data.objects.new(label,mesh);s.collection.objects.link(obj)
    obj.rotation_euler.z=theta
    audit[label]=[len(v),len(mesh.loop_triangles),round(min(hypot(x,y) for x,y,z in v),3)]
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
def lamp(x,y,z):
    pier(x,y,z,[(0,.55),(.23,.55),(.32,.38)],B,6)
    pier(x,y,z+.32,[(0,.34),(.72,.42)],V,6)
    pier(x,y,z+1.04,[(0,.56),(.12,.56),(.42,.12),(.64,.041)],B,6)
    for a in (0,pi,pi*.5,1.5*pi):block(x+.38*cos(a),y+.38*sin(a),z+.29,.071,.073,.78,B)
R=random.uniform
def cloister(index):
    y=-53;step=10.4
    for j in range(5):
        x=step*(j-2)
        h=R(9,15)
        if index==0:h=4 if j in (0,4) else 0
        if index==1 and j<2 or index==7 and j>2:h=R(4,7)
        if h:
            block(x,y,-7,3,3,10)
            block(x,y,2.6,3.39,3.39,.4,L)
            block(x,y,3,2,2,h-3)
            for sign in (-1,1):
                pier(x+sign*.8,y+1.03,3,[(0,.32),(h-3,.25)],L,6)
            block(x,y,h,2.57,2.52,.51,L)
            if h>9 and j%2==0:
                turret(x,y,h+.5,1.56,R(5,11))
                if rev>=2:
                    # Radial abutment with sloping stone saddle.
                    block(x,y+4,-4,2,2.2,9.8)
                    block(x,y+4,5.8,2.5,2.4,.51,L)
                    turret(x,y+4,6.31,1.2,4)
                    j0=len(v)
                    prism([(0,4.9),(3.6,5.8),(2.2,h*.67),(0,h*.88)],0,1)
                    for i in range(j0,len(v)):
                        a,c,dz=v[i];v[i]=(x-c,y+a,dz)
            if j in (1,3) and h>8:
                block(x,y+1.42,h-1,3.4,.17,.17,B)
                prism([(x-1.2,h-1),(x+1.2,h-1),(x+1.2,4),(x+.6,4.6),(x,3),(x-.85,4.1),(x-1.2,3.9)],y+1.48,.065,D)
                block(x,y+1.57,5,.14,.05,h-6.5,B)
                block(x,y+1.57,h-3,1.52,.05,.17,B)
            if j%2:lamp(x,y+2,3)
        if j<4 and index!=0 and not(index==1 and j<2 or index==7 and j>1):
            stop=random.choice((2,4,7,7,7))
            arch(x+step/2,y,6.2,4.2,.94,1.7,stop,A)
            arch(x+step/2,y+.88,6.2,4.16,.24,.28,stop,L)
    # Walkable margin beyond the deck, rubble at the meadow line.
    j0=len(v)
    block(0,-50,-6,43,27,5.58,A)
    for i in range(j0,len(v)):
        u,y0,w=v[i]
        v[i]=(copysign(-y0*tan(pi/8),u),y0,w)
    for j in range(11):
        x=(j-5)*2.92
        if j in ((0,4,10),(2,9),(0,6),(1,7,9))[index%4]:
            block(x,-39,-1,1.48,1.47,2.81)
            block(x,-39,1.8,1.63,1.64,.21,L)
            lamp(x,-39,2.01)
        elif j%4:
            block(x,-39,-1,2.9,1.05,1+R(.42,1.2))
        for k in range(5):
            r=R(.12,.72)
            pier(x+R(-1.4,1.4),R(-40,-37.6),-.4,[(0,r),(.35+r,r*.65),(.43+r,r*.38)],random.choice((L,A,S)),4,R(.5,1.7),R(0,1))

def vista(index):
    # Climb08 871/991: keep every crown connected to the actual ridge
    # through the full ascent, including at the eight panorama seams.
    for tier in (0,):
        r=(93,172)[tier]
        for j in range(16):
            t=(j-7.5)*pi/64
            height=(R(9,13) if not tier else R(19,24))*(1+.62*sin(t*7+2.1*index))
            if index==0:height*=.6
            x=r*sin(t);y=-r*cos(t)
            pier(x,y,-32,[(0,r*.19),(height+15,r*.12),(height+28,r*.088),(height+31,r*.067)],'FarCrag' if tier else 'Castle',5,.76,R(-1,1))
    if rev>=3:
        ridge=BVHTree.FromPolygons(v,f)
        for j in range(120):
            a=R(-.415,.415)
            height=R(9,13)*(1+.62*sin(a*7+2.1*index))
            if index==0:height*=.6
            h=R(3,8)
            x=92*sin(a);y=-92*cos(a)
            if rev>=7:
                # Follow the stone beneath the entire square footprint.
                tops=[ridge.ray_cast((x+u,y+w,40),(0,0,-1))[0].z
                      for u in (-1.09,0,1.09) for w in (-1.09,0,1.09)]
                base=min(tops)-.6
                crown=tops[4]+h
                pier(x,y,base,[(0,1.54),(crown-base-h*.75,1.25),(crown-base,.07)],'Pines',4)
            else:
                pier(x,y,height-5,[(0,1.54),((h+5)*.65,1.25),(h+5,.15)],'Pines',4)
            if j%16==0 and (j+index)%3:
                pier(x,y+2,-4,[(0,1.48),(height+5,1.48)],'Castle',6)
                pier(x,y+2,height+1,[(0,1.48),(1.24,1.48)],V,6)
                pier(x,y+2,height+2.24,[(0,1.81),(5,.03)],'Spire',6)
        if index in [0,1,3,5,7]:
            for j in range(9):
                x=(j-4)*7.5
                if index==0 and abs(x)<15:continue
                block(x,-64,-14,1.85,2.2,25,'Castle')
                block(x,-64,4,2.34,2.65,.52,L)
                block(x,-64,10,2.68,2.89,.57,L)
                if j%2:lamp(x,-64,11)
                if j<8 and not (index==0 and x==-15):
                    arch(x+3.75,-64,4.42,2.85,.89,1.62,7,'Castle')
                    block(x+3.75,-64,9.26,7.5,1.71,1.21,'Castle')
                    block(x+3.75,-64,10.47,7.5,1.97,.29,L)
                    for k in range(5):block(x+.75+1.5*k,-64,10.76,.6,1.68,.45,'Castle')
    if index==0:return
    for j in range(24):
        x=R(-31,31);y=-R(76,84)
        height=R(4,8)+6*abs(sin(x*.084))
        if index==1 and x<0 or index==7 and x>0:height*=.66
        r=R(1.6,3.6);n=8 if j%3==0 else 4
        pier(x,y,-12,[(0,r),(height+12,r),(height+13,r*1.14),(height+14,r*1.14)],'Castle',n)
        if j%3:
            h=R(2,4)
            prism([(x-r,height+2),(x,height+2+h),(x+r,height+2)],y,1.63*r,'Spire')
            block(x+.34*r,y,height+2,r*.23,r*.31,h*.97,'Castle')
        else:
            pier(x,y,height+2,[(0,r*1.22),(r,r*.86),(r*R(2.1,4),r*.04)],'Spire',n)
        for k in range(3):
            if random.random()<.5:block(x,y+r*.91,height-k*2.2,.28,.53,.82,V)
    for j in range(74):
        x=R(-25,25);y=R(-63,-55);h=R(8,15)
        pier(x,y,-6,[(0,h*.146),(.54*h,h*.161),(.81*h,h*.129),(h,.06)],'Pines',5)
for index in range(8):
    random.seed(276+index);theta=index*pi/4
    cloister(index);finish('Cloister%02d'%index)
    if rev>=2:
        vista(index);finish('Panorama%02d'%index)
assert min(q[2] for q in audit.values())>36
audit['total']=[sum(a[i] for a in audit.values()) for i in range(2)]
print(audit)
(d/f'audit{rev}.json').write_text(json.dumps(audit,indent=2))
def aim(o,p):o.rotation_euler=(Vector(p)-o.location).to_track_quat('-Z','Y').to_euler()
b.ops.object.light_add(type='SUN',location=(45,35,40))
sun=b.context.object;sun.data.energy=3.5;sun.data.color=(1,.76,.55)
aim(sun,(0,0,0))
s.world=b.data.worlds.new('Evening');s.world.color=(.56,.36,.32);s.world.use_nodes=True;s.world.node_tree.nodes.get("Background").inputs[0].default_value=(.57,.47,.46,1)
b.ops.object.camera_add(location=(0,0,2))
cam=s.camera=b.context.object
cam.data.lens=23
aim(cam,(0,-52,6))
s.render.engine='CYCLES';s.cycles.samples=2;s.cycles.use_denoising=True;s.cycles.max_bounces=1;s.cycles.sample_clamp_indirect=1
s.render.resolution_percentage=100;s.render.resolution_x=950;s.render.resolution_y=410
s.render.filepath=str(d/f'Pass{rev}.png')
if '--publish' in sys.argv:
    assert rev>=3 and audit['total'][1]<145000
    b.ops.wm.save_as_mainfile(filepath=str(d/'Precinct.blend'))
    b.ops.export_scene.fbx(filepath=str(d.parents[3]/'Assets/ChudSelect/Resources/Titan/Precinct.fbx'),axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,object_types={'MESH'},use_triangles=True)
else:b.ops.render.render(write_still=True)

