"""Blender 5.3.1 -b -P keystone.py -- [publish]"""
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
for name,c in dict(Moss=(.28,.33,.06), Kelp=(.03,.09,.025), Ashlar=(.24,.17,.15), Limestone=(.52,.39,.29), Slate=(.11,.078,.097), Bronze=(.49,.17,.034), Damask=(.45,.017,.012), Votive=(1,.36,.028), FarCrag=(.42,.31,.32), Castle=(.23,.146,.156), Spire=(.135,.074,.078), Pines=(.066,.072,.059)).items():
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

# Broken chapter-house lintel fallen across the road.
def chunk(x,y,z,w,l,h,m):
    j=len(v)
    pier(x,y,z,[(0,w*.5),(.08,w*.53),(h-.07,w*.515),(h,w*.46)],m,8,l/w)
    for i in range(j,len(v)):
        u,o,q=v[i]
        v[i]=(u+R(-.052,.052),o+R(-.052,.052),q+R(-.06,.06))
chunk(-.12,0,.03,2.52,2.1,.93,A)
chunk(-.12,0,.82,2.64,2.26,.23,L)
chunk(-.12,0,1.04,2.19,2.08,.22,S)
for i in range(8):
    t=i*pi/4
    chunk(.91*cos(t)-.12,.87*sin(t),1.22,.53,.41,R(.21,.31),A)
pier(-.12,0,1.19,[(0,.73),(.14,.74),(.21,.63)],L,16)
pier(-.12,0,1.36,[(0,.52),(.14,.53)],A,16)
block(-.12,0,1.48,.137,.98,.04,B)
block(-.12,.076,1.48,.76,.147,.052,B)
for i in range(16):
    t=R(-pi,pi)
    chunk(cos(t)*1.23,sin(t)*1.04,.05,R(.24,.66),R(.24,.62),R(.26,.54),L if i%3==0 else A)
# Normalize all physical extents together before export.
lo=[min(p[i] for p in v) for i in range(3)]
hi=[max(p[i] for p in v) for i in range(3)]
v[:]=[tuple((p[i]-lo[i])/(hi[i]-lo[i])*length-offset for i,(length,offset) in enumerate(((2.7,1.35),(2.4,1.2),(1.5,0)))) for p in v]
finish('Keystone')
obj=b.data.objects['Keystone']
for vertex in obj.data.vertices:vertex.co+=obj.location
obj.location=(0,0,0)
print(audit)
def aim(o,p):o.rotation_euler=(Vector(p)-o.location).to_track_quat('-Z','Y').to_euler()
b.ops.object.light_add(type='SUN',location=(45,35,40))
sun=b.context.object;sun.data.energy=3.5;sun.data.color=(1,.76,.55)
aim(sun,(0,0,0))
s.world=b.data.worlds.new('Evening');s.world.use_nodes=True;s.world.node_tree.nodes.get('Background').inputs[0].default_value=(.57,.47,.46,1)
b.ops.object.camera_add(location=(2.7,2.6,2.8))
cam=s.camera=b.context.object;cam.data.lens=29
aim(cam,(0,0,.7))
s.render.engine='CYCLES';s.cycles.samples=3;s.cycles.use_denoising=True;s.cycles.max_bounces=1
s.render.resolution_percentage=100;s.render.resolution_x=880;s.render.resolution_y=610
if 'publish' in sys.argv:
    b.ops.wm.save_as_mainfile(filepath=str(d/'Keystone.blend'))
    b.ops.export_scene.fbx(filepath=str(d.parents[3]/'Assets/ChudSelect/Resources/Titan/Keystone.fbx'),axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,object_types={'MESH'},use_triangles=True)
else:
    s.render.filepath=str(d/'Keystone.png');b.ops.render.render(write_still=True)
