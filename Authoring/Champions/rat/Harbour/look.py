"""Art-direction proof using authoring assets. No Unity footage."""
import bpy,math,random
from mathutils import Vector
from pathlib import Path
from math import sin,cos,pi
out=Path(__file__).resolve().parent
scene=bpy.context.scene
with bpy.data.libraries.load(str(out.parent/'Flow.blend'),link=False) as (lib,items):
    items.objects=['Daniel','Rig']
for obj in items.objects:
    scene.collection.objects.link(obj)
rig=bpy.data.objects['Rig']
rig.rotation_euler.z=pi
scene.frame_set(7)
def material(name,col,light=0):
    m=bpy.data.materials.new(name)
    m.use_nodes=True
    bs=m.node_tree.nodes.get('Principled BSDF')
    bs.inputs['Base Color'].default_value=(*col,1)
    if light:
        bs.inputs['Emission Color'].default_value=(*col,1)
        bs.inputs['Emission Strength'].default_value=light
    return m
def construct(name,v,f,slots,indices):
    me=bpy.data.meshes.new(name)
    me.from_pydata(v,[],f)
    for mat in slots: me.materials.append(mat)
    for face,i in zip(me.polygons,indices): face.material_index=i
    ob=bpy.data.objects.new(name,me)
    scene.collection.objects.link(ob)
    return ob
v=[]; f=[]; colors=[]
rng=random.Random(911)
sample=rng.uniform
for i in range(216):
    a=(i//6)*2.39996+sample(-.07,.07)
    r=sample(*[(6.35,6.83),(14,14.5),(19.8,21.65),(19.8,21.65)][i//6%4])
    h=sample(.23,.77)
    for j in range(9):
        x=sample(-.23,.23); w=sample(.018,.048); y=h*sample(.52,1.17)
        tx=x*2.1+sample(-.15,.15); z=sample(-.14,.14)
        n=len(v)
        for u,b in [(x-w,0),(x+w,0),(.67*x+.33*tx-w*.6,y*.63),(.67*x+.33*tx+w*.6,y*.63),(tx,y)]:
            v.append((r*sin(a)+u,r*cos(a)+z,b))
        f.extend([(n,n+1,n+3,n+2),(n+2,n+3,n+4)])
        colors.extend([rng.randrange(3)]*2)
construct('Sedge proof',v,f,[material('Reed',c) for c in [(.06,.092,.04),(.15,.102,.034),(.095,.13,.072)]],colors)
cam=scene.camera
def camera(pos,target,lens):
    cam.location=pos
    cam.rotation_euler=(Vector(target)-Vector(pos)).to_track_quat('-Z','Y').to_euler()
    cam.data.lens=lens
scene.render.resolution_x=1280
scene.render.resolution_y=720
scene.cycles.samples=5
camera((1.38,-7.98,4.295),(.44,0,1.23),19.45)
def render(name):
    scene.render.filepath=str(out/(name+'.png'))
    bpy.ops.render.render(write_still=True)
render('training')
# Show the approximate full-width extent of one rising slash with a tapered profile.
v=[];f=[];colors=[]
for k in range(3):
    for j in range(81):
        a=(j/40-1)*1.345
        radius=6.25-.17*k
        width=sin(pi*j/80)*[.12,.038,.012][k]
        z=1.34+1.09*sin(a)+.18*cos(2*a)+.088*k
        n=len(v)
        for s in [-1,1]:
            v.append((radius*sin(a),radius*cos(a),z+s*width))
        if j:
            f.append((n-2,n,n+1,n-1))
            colors.append(k)
construct('Diagonal reach proof',v,f,[material('Arc',c,2.8) for c in [(.27,.82,.87),(1,.38,.09),(1,.78,.46)]],colors)
render('sweep')
