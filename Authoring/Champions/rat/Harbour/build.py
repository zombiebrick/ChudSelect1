"""Blender 5.3.1 · Lantern Quay. Z up, metres. Stage beside this script."""
import bpy, random, math, json
from math import cos,sin,tau,pi
from mathutils import Vector
from pathlib import Path
out=Path(__file__).resolve().parent
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
bpy.context.preferences.filepaths.save_version=0
rng=random.Random(7281)
pick=rng.choice
rand=rng.uniform
cream='888577'; blue='414c4e'; red='3f6560'; gold='ae8350'; deep='202930'
jade='305051'; mint='79cfad'; clay='ef8352'; chalk='989382'
V=[]; F=[]; C=[]
soft=set()
index={}
def rgba(col): return tuple(int(col[i:i+2],16)/255 for i in (0,2,4))+(1,)
def face(points,col):
    ids=[]
    for p in points:
        if p not in index:
            index[p]=len(V)
            V.append(p)
        ids.append(index[p])
    F.append(tuple(ids))
    C.extend([rgba(col)]*len(ids))
exec((out/'weather.py').read_text())
def finish(name):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(V,[],F)
    paint=mesh.color_attributes.new(name='Color',type='BYTE_COLOR',domain='CORNER')
    for l in mesh.loops: paint.data[l.index].color_srgb=C[l.index]
    for j in soft: mesh.polygons[j].use_smooth=True
    soft.clear(); index.clear()
    mesh.update()
    ob=bpy.data.objects.new(name,mesh)
    scene.collection.objects.link(ob)
    mat=bpy.data.materials.new(name)
    mat.use_nodes=True
    nodes=mat.node_tree.nodes
    attr=nodes.new('ShaderNodeVertexColor')
    attr.layer_name='Color'
    mat.node_tree.links.new(attr.outputs['Color'],nodes.get('Principled BSDF').inputs['Base Color'])
    wear(mat,attr,name)
    mesh.materials.append(mat)
    V.clear(); F.clear(); C.clear()
    return ob
def post(x,y,z,r,h,c,n=10,top=None,a=0):
    index.clear()
    def ring(z,r): return [(x+r*cos(a+tau*i/n),y+r*sin(a+tau*i/n),z) for i in range(n)]
    b=ring(z,r); t=ring(z+h,r if top is None else top)
    face(t,c); face(b[::-1],c)
    for i in range(n): face([b[i-1],b[i],t[i],t[i-1]],c)
def polar(a,r,z): return (r*cos(a),r*sin(a),z)
def tile(a,b,r,R,z,c,depth=.22):
    index.clear()
    p=[polar(a,r,z),polar(a,R,z),polar(b,R,z),polar(b,r,z)]
    face(p,c)
    q=[(x,y,z-depth) for x,y,_ in p]
    face(q[::-1],c)
    for j in range(4): face([q[j-1],q[j],p[j],p[j-1]],c)
def inlay(p,c):
    index.clear()
    q=[(x,y,z-.025) for x,y,z in p]
    face(p,c)
    face(q[::-1],c)
    for i in range(len(p)): face([q[i-1],q[i],p[i],p[i-1]],c)
def band(r,R,z,c):
    index.clear()
    n=48 if r<2 else 96 if r<10 else 128
    rings=[[polar(j*tau/n,R0,z0) for R0,z0 in [(r,z-.03),(R,z-.03),(R,z),(r,z)]] for j in range(n)]
    for j in range(n):
        a,b=rings[j-1],rings[j]
        for k in range(4): face([a[k-1],b[k-1],b[k],a[k]],c)
# Continuous dark grout under individual stone courses.
post(0,0,-2.6,22,2.57,deep,144)
post(0,0,-.029,21.98,.025,'252d31',160)
post(0,0,-.028,1.4,.028,blue,48)
for k in range(16):
    r=1.4+1.29*k
    n=8*max(2,round((r+.65)*.39))
    for j in range(n):
        a=tau*(j+.5*(k%2))/n
        c=pick(['535957','585f5e','555c5c','535957','5b605c','545955'])
        if k in (4,14,15): c=pick(['394447','354142','354448'])
        tile(a+.014/r,a+tau/n-.014/r,r+.014,r+1.276,0,c)
for r in [1.38,6.57,7.83,19.49,20.75,21.86]:
    band(r-.04,r+.04,.005,gold if r<21 else cream)
for j in range(32):
    a=tau*j/32
    for r,l in [(7.15,.47),(20.1,.47),(21.4,.32)]:
        w=.105 if j%4==0 else .048
        inlay([polar(a,r-l,.009),polar(a-w/r,r,.009),polar(a,r+l,.009),polar(a+w/r,r,.009)],cream if j%4 else gold)
    if j%4==0:
        tip=2.1 if j%8==0 else 1.62
        for s in [-1,1]:
            p=[polar(a,.12,.011),polar(a+s*pi/8, .38,.011),polar(a,tip,.011)]
            inlay(p if s<0 else p[::-1],gold if s<0 else cream)
finish('Quay')
# Breakwaters beyond maximum camera travel, with carved arch openings.
exec((out/'arcade.py').read_text())
exec((out/'ruins.py').read_text())
post(0,0,-2.35,170,.49,'1f5157',128)
finish('Lagoon')
path=out/'LanternQuay.fbx'
names={o.name:len(o.data.vertices) for o in scene.objects}
assert len(names)==16 and max(names.values())<65535,names
bpy.ops.export_scene.fbx(filepath=str(path),axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,use_triangles=True,colors_type='SRGB')
bpy.data.objects['Effigy'].location=(0,5,1)
scene.world=bpy.data.worlds.new('Sea haze')
scene.world.color=(.35,.48,.58)
bpy.ops.object.light_add(type='SUN',rotation=(.52,-.68,-.3))
bpy.context.object.data.energy=3.25
bpy.context.object.data.angle=.085
bpy.ops.object.camera_add()
cam=scene.camera=bpy.context.object
scene.render.engine='CYCLES'
scene.cycles.samples=3
scene.cycles.use_denoising=True
scene.render.resolution_x=960
scene.render.resolution_y=540
scene.render.resolution_percentage=100
for tag,pos,target in [('detail',(6,25,1.1),(5,41,3)),('plan',(14,-26,34),(0,0,0)),('play',(1,-8,3.8),(0,0,1.2))]:
    cam.location=pos
    cam.rotation_euler=(Vector(target)-Vector(pos)).to_track_quat('-Z','Y').to_euler()
    cam.data.lens=24
    scene.render.filepath=str(out/(tag+'.png'))
    bpy.ops.render.render(write_still=True)
patina.pack()
bpy.ops.wm.save_as_mainfile(filepath=str(out/'LanternQuay.blend'))
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(path))
for o in bpy.context.scene.objects:
    assert o.name in names and o.data.color_attributes
    if o.name=='Quay': assert abs(o.dimensions.x-44)<.1
assert len(bpy.context.scene.objects)==len(names)
(out/'audit.json').write_text(json.dumps(names,indent=2))





