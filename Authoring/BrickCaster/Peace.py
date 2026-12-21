"""Review staged V silhouette in palm view at game resolution, before publishing."""
import bpy,struct,io
from mathutils import Vector
from pathlib import Path
folder=Path('Authoring/Build/BrickCaster/Unity')
f=io.BytesIO((folder/'Skin.bytes').read_bytes())
def take(fmt):
    s=struct.Struct('<'+fmt)
    return s.unpack(f.read(s.size))
_,n,count,indices,frames=take('4s4i')
heads=[];names=[]
for i in range(n):
    names.append(f.read(take('B')[0]).decode('ascii'))
    j,*p=take('i3f')
    heads.append(Vector(p)+(heads[j] if j>=0 else Vector()))
pivot=heads[names.index('Hand.L')]
verts=[]
for i in range(count):
    x,y,z,*_=take('3f3f4f4fBBH')
    verts.append(Vector((x,y,z))-pivot)
faces=[take('3H') for _ in range(indices//3)]
f=io.BytesIO((folder/'Peace.bytes').read_bytes())
changes=take('i')[0]
for i in range(changes):
    k,x,y,z,*_=take('H6f')
    verts[k]+=Vector((x,y,z))
assert not f.read(1)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
geo=bpy.data.meshes.new('Peace')
geo.from_pydata([(-v.x,-v.y,v.z) for v in verts],[],[a for a in faces if all(verts[i].length<.22 for i in a)])
obj=bpy.data.objects.new('Proof',geo)
scene.collection.objects.link(obj)
for face in geo.polygons:face.use_smooth=True
bpy.ops.object.camera_add(location=(0,-1,.081))
scene.camera=c=bpy.context.object
c.data.type='ORTHO';c.data.ortho_scale=.265
scene.render.engine='BLENDER_WORKBENCH'
scene.display.shading.light='STUDIO'
scene.display.shading.show_cavity=True
scene.display.shading.show_specular_highlight=False
scene.display.shading.cavity_type='BOTH'
scene.render.resolution_x=scene.render.resolution_y=480
scene.render.resolution_percentage=100
for k,x in enumerate([0,.8]):
    c.location.x=x
    c.rotation_euler=(Vector((0,0,.081))-c.location).to_track_quat('-Z','Y').to_euler()
    scene.render.filepath=str(Path('Authoring/Build/BrickCaster/Peace%d.png'%k).resolve())
    bpy.ops.render.render(write_still=True)
print('PASS',changes,'peace vertices')
