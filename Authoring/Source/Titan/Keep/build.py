"""Blender -b -P build.py -- [publish]. Stonework adapted from Precinct.
Gatehouse at local origin. Clear portal under platform, narrow crest, bright stair margins.
Deck X ±5 Z ±4 H 6. Ramp X ±2.5 Z -14 .. -4. Live checks at lip, foot and occupied collapse.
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
    import bmesh
    bm=bmesh.new();bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bmesh.ops.bevel(bm,geom=[e for e in bm.edges if e.calc_length()>.38],offset=.018,segments=1,affect='EDGES',clamp_overlap=True)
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
def lamp(x,y,z):
    pier(x,y,z,[(0,.55),(.23,.55),(.32,.38)],B,6)
    pier(x,y,z+.32,[(0,.34),(.72,.42)],V,6)
    pier(x,y,z+1.04,[(0,.56),(.12,.56),(.42,.12),(.64,.041)],B,6)
    for a in (0,pi,pi*.5,1.5*pi):block(x+.38*cos(a),y+.38*sin(a),z+.29,.071,.073,.78,B)
R=random.uniform

random.seed(391)
def side(x,poly,d,m=A):
    j=len(v);prism(poly,0,d,m)
    for i in range(j,len(v)):
        u,w,z=v[i];v[i]=(x-w,u,z)
# Four flights. Tops meet the linear gameplay surface at tread centres.
for i in range(20):
    y=13.75-i*.5;h=(i+.5)*.3
    # Low approach camera sees only risers. Recess slate behind projecting
    # limestone nosings so the staircase still reads below the landing.
    block(0,y-.023,h-.49,5,.45,.39,S)
    off=R(-.4,.4)
    for q in (-1,1):
        w=2.5-q*off
        block(off+w*q*.5,y+.014,h-.111,w-.015,.527,.111,L)
        block(q*2.19,y,h,.114,.499,.017,B)
        if i%2==1:
            side(q*2.476,[(y-.25,h-.66),(y+.75,h-1.26),(y+.75,h-.15),(y-.25,h+.45)],.252,L)
            side(q*2.476,[(y-.25,h+.45),(y+.75,h-.15),(y+.75,h-.12),(y-.25,h+.48)],.136,B)
    if i%5==4:finish('Fracture_Stair%d'%(i//5))
for q in (-1,1):
    for j in range(3):
        y=13.5-j*4.25;x=q*2.68;h=(14-y)*.6
        block(x,y,-.11,.75,.93,h+.37)
        block(x,y,h+.26,.87,1.08,.17,L)
        if j==0 or j==2:lamp(x,y,h+.43)
        if j<2:
            side(q*2.42,[(y,h-.69),(y-4.25,h+1.86),(y-4.25,h+2.3),(y,h-.25)],.46,S)
        finish('Fracture_Rail%d_%d'%(q,j))
    # Narrow piers leave an open nave and side passage beneath the upper deck.
    for i in (-1,1):
        x=4.44*q;y=3.47*i
        pier(x,y,-.1,[(0,.918),(.36,.918),(.56,.75),(4.72,.69),(5.08,.84),(5.25,.84)],A)
        for a in range(4):
            pier(x+.63*cos(a*pi*.5),y+.63*sin(a*pi*.5),.46,[(0,.165),(.18,.203),(4.05,.146),(4.39,.21)],L)
        block(x,y,5.14,1.72,1.72,.26,L)
        finish('Fracture_Pier%d_%d'%(q,i))
        # Broken crenellated crowns and narrow damask panels.
        if i==1:
            block(x,y,6,.87,.87,.51)
            block(x,y,6.51,1,1,.13,L)
            if q>0:turret(x,y,6.64,.425,1.36)
        else:
            for n in range(3 if q<0 else 1):
                block(x,y,6+.339*n,.9,.88,.326)
            if q<0:turret(x,y,7.014,.63,2.65)
        x*=1.005
        prism([(x-.42,5.33),(x+.42,5.33),(x+.42,2.65),(x+.18,2.92),(x,2.19),(x-.17,3.02),(x-.42,2.87)],4.25*i,.065,D)
        block(x,4.289*i,3.09,.094,.049,1.95,B)
        block(x,4.289*i,4.46,.551,.049,.115,B)
        block(x,4.26*i,5.22,1.21,.154,.148,B)
        finish('Fracture_Crown%d_%d'%(q,i))
        # Broken arches projected inward toward the centre.
        for j in range(7):
            def corner(t,k):
                a=pi*t/14
                return q*(.9+(2.84+k)*cos(a)),2.31+(2.84+k)*sin(a)
            prism([corner(j,0),corner(j+1,0),corner(j+1,.43),corner(j,.43)],y,.937,A)
            prism([corner(j,-.092),corner(j+1,-.092),corner(j+1,.081),corner(j,.081)],y+.47*i,.119,L)
        block(q*.456,y,5.14,.945,.941,.31,L)
        finish('Fracture_Vault%d_%d'%(q,i))
    # Longitudinal arcade
    for i in (-1,1):
        for j in range(6):
            def footing(t,k):
                a=pi*t/12
                return i*(.08+(2.88+k)*cos(a)),2.36+(2.88+k)*sin(a)
            side(4.44*q,[footing(j,0),footing(j+1,0),footing(j+1,.43),footing(j,.43)],.889,A)
            side(4.91*q,[footing(j,-.08),footing(j+1,-.08),footing(j+1,.09),footing(j,.09)],.17,L)
    finish('Fracture_Flank%d'%q)
    for j in range(5):
        y=(j-2)*1.22
        if (j+q)%3:
            block(q*4.73,y,6,.49,.839,.49)
            if j%2==0:block(q*4.73,y,6.49,.563,.91,.105,L)
        else:
            for n in range(3):pier(q*4.69,y+R(-.23,.23),6,[(0,.21),(.137,.18)],A,5,.86,R(0,2))
    finish('Fracture_Merlon%d'%q)
# Four stone platform sectors with directional copper inlay.
for i in (-1,1):
    for j in (-1,1):
        block(i*2.5,j*2,5.33,4.998,3.998,.51,A)
        block(i*2.54,j*2.053,5.71,5.065,4.104,.15,L)
        for a in range(5):
            for t in range(4):block((a+.5)*i,(t+.5)*j,5.858,.98,.98,.142,A if R(0,1)>.35 else L)
        for a in range(8):
            def knot(k,r):return (i*r*cos(k*pi/16),j*r*sin(k*pi/16))
            n=len(v)
            prism([knot(a,2.17),knot(a+1,2.17),knot(a+1,2.29),knot(a,2.29)],0,.042,B)
            for k in range(n,len(v)):
                x,u,h=v[k];v[k]=(x,h,5.997-u)
        finish('Fracture_Deck%d_%d'%(i,j))
print(len(audit),sum(item[1] for item in audit.values()))
assert sum(item[1] for item in audit.values())<32000
(d/'audit.json').write_text(json.dumps(audit,indent=2))
def aim(o,p):o.rotation_euler=(Vector(p)-o.location).to_track_quat('-Z','Y').to_euler()
b.ops.object.light_add(type='SUN',location=(45,35,40))
sun=b.context.object;sun.data.energy=3.5;sun.data.color=(1,.76,.55)
aim(sun,(0,0,0))
s.world=b.data.worlds.new('Evening');s.world.use_nodes=True;s.world.node_tree.nodes.get('Background').inputs[0].default_value=(.57,.47,.46,1)
b.ops.object.camera_add(location=(17,21,13))
cam=s.camera=b.context.object;cam.data.lens=29
aim(cam,(0,4,3.6))
s.render.engine='CYCLES';s.cycles.samples=4;s.cycles.use_denoising=True;s.cycles.max_bounces=1
s.render.resolution_percentage=100;s.render.resolution_x=780;s.render.resolution_y=536
s.render.filepath=str(d/'Keep.png')
if 'publish' in sys.argv:
    b.ops.wm.save_as_mainfile(filepath=str(d/'Keep.blend'))
    b.ops.export_scene.fbx(filepath=str(d.parents[3]/'Assets/ChudSelect/Resources/Titan/Keep.fbx'),axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,object_types={'MESH'},use_triangles=True)
else:b.ops.render.render(write_still=True)

