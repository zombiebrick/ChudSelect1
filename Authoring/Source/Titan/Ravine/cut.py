"""Blender 5.3.1 -b -P cut.py [-- publish]. Ellipse and bend match RavineRadius."""
import bpy as b, random, math, sys
from pathlib import Path
from math import sin,cos,tau
from mathutils import Vector
b.ops.wm.read_factory_settings(use_empty=True)
b.context.preferences.filepaths.save_version=0
s=b.context.scene
d=Path(__file__).parent
out=d.parents[3]/'Assets/ChudSelect/Resources/Titan'
random.seed(4724)
r=random.uniform
v=[];f=[];uv=[];levels=[]
def point(a,radius,h):
 t=radius*sin(a)
 x=side*(8+radius*2.16*cos(a)+.6*sin(4.5*t)+.21*sin(10*t))
 z=(4+6.7*t if side<0 else -6+5*t)
 # FBX export from this project reverses XY to Unity XZ.
 return (-x,-z,h)
def ring(a,radius,h,m):
 v.append(point(a,radius,h));uv.append((a*6,h/1.4));levels.append(m)
def face(*ids):
 f.append(ids if side>0 else ids[::-1])
for side in [-1,1]:
 # Radially fractured schist rows. lichen patina follows the upper split.
 n=126
 start=len(v)
 for j in range(n+1):
  a=tau*j/n
  notch=.018*sin(a*23)+.018*cos(a*19)
  jag=.04*sin(37*a)+.055*cos(13*a)
  for rad,h,m in [(1.27,-.21,0),(1.17,.03+jag,.04),(1.08,.18+jag,.09),(1.025,.15+jag,.14),(.987,.048+jag,.21),(.981,-.085,.26),(.94,-.14,.29),(.92,-.36,.36),(.96,-.57,.46),(.9,-.7,.53),(.93,-1.2,.7),(.77,-1.55,.84),(.5,-2.65,.98),(.01,-3.9,1)]:
   vein=sin(13*a+11*m)+.4*cos(33*a-8*m)+.3*sin(51*a+19*m)
   ring(a,rad+notch*min(1,rad*3)+min(rad,.065)*vein*m,h+vein*.27*m,m)
  if j:
   for k in range(13):
    i=start+(j-1)*14+k
    face(i,i+14,i+15,i+1)
 # overlapping wedge-shaped crown, hand broken cross sections
 for i in range(88):
  if r(0,1)<.29:continue
  a=tau*(i+.04)/88
  length=r(.03,.071)
  height=r(.12,.42)
  flare=r(.02,.14)
  start=len(v)
  for u in [0,.13,.82,1]:
   for rad,h in [(1.19+flare,-.14),(1.13+flare,height*.65),(1.06,height),(1.015,height*.56),(1,-.18)]:
    ring(a+length*u+r(-.003,.003),rad+r(-.019,.019),h+r(-.05,.05)-(.065 if u in (0,1) else 0),.08)
  for j in range(3):
   for k in range(4):
    t=start+5*j+k
    face(t,t+5,t+6,t+1)
  face(*range(start,start+5))
  face(*reversed(range(start+15,start+20)))
mesh=b.data.meshes.new("Schist • basin faults")
mesh.from_pydata(v,[],f)
assert not mesh.validate()
for key,coords in [('Rock',uv),('Depth',[(q,0) for q in levels])]:
 layer=mesh.uv_layers.new(name=key)
 for loop in mesh.loops:layer.data[loop.index].uv=coords[loop.vertex_index]
mesh.uv_layers.active_index=0
obj=b.data.objects.new('Ravines',mesh)
s.collection.objects.link(obj)
mat=b.data.materials.new('Coal limestone')
mat.use_nodes=True
nodes=mat.node_tree.nodes
stone=nodes.new('ShaderNodeTexImage')
stone.image=b.data.images.load(str(out/'Fossil.png'))
stone.image.pack()
mat.node_tree.links.new(stone.outputs[0],nodes['Principled BSDF'].inputs[0])
mesh.materials.append(mat)
tri=len(mesh.loop_triangles)
assert 7000<tri<12000
print('Validated',tri,'triangles',len(v),'vertices')
if 'publish' in sys.argv:
 b.ops.wm.save_as_mainfile(filepath=str(d/'Ravine.blend'))
 b.ops.export_scene.fbx(filepath=str(out/'Ravine.fbx'),axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,object_types={'MESH'},use_triangles=True)
 b.ops.wm.read_factory_settings(use_empty=True)
 b.ops.import_scene.fbx(filepath=str(out/'Ravine.fbx'))
 m=next(iter(b.context.scene.objects)).data
 assert len(m.loop_triangles)==tri and len(m.uv_layers)==2
 print('PASS roundtrip')
else:
 b.ops.object.camera_add(location=(14,1.2,7))
 cam=s.camera=b.context.object
 cam.rotation_euler=(Vector((8,-4,-1))-cam.location).to_track_quat('-Z','Y').to_euler()
 cam.data.lens=32
 b.ops.object.light_add(type='SUN',rotation=(.5,.4,.1))
 b.context.object.data.energy=5
 s.render.engine='CYCLES';s.cycles.samples=2
 s.render.resolution_percentage=100;s.render.resolution_x=640;s.render.resolution_y=360
 s.render.filepath=str(d.parents[3]/'Library/RavinePreview.png')
 b.ops.render.render(write_still=True)
