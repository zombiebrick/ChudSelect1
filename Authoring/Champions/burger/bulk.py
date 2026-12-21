"""Blender -b Authoring/Source/burger/Ben_10_Encore.blend -P Authoring/Champions/burger/bulk.py"""
import bpy as b,sys
from mathutils import Vector as V
from math import *
from pathlib import Path
here=Path(__file__).resolve().parent
root=here.parents[2]
docs=root/'Docs/Champions/burger/Previews'
scene=b.context.scene
rig=b.data.objects['BenRig']
base,alt=[b.data.objects[k] for k in ('BenEveryday','BenGlider')]
def smooth(x):
 t=min(1,max(0,x))
 return t*t*(3-2*t)
for o in [base,alt]:
 ref=o.shape_key_add(name='Basis')
 for k in ('Feast','Hungry'):
  key=o.shape_key_add(name=k,from_mix=False)
  big=k=='Feast'
  for v in o.data.vertices:
   g=o.vertex_groups[max(v.groups,key=lambda a:a.weight).group].name
   if g in ('Head','Vintage','Foot1','Foot-1','Fist1','Fist-1','Neck'):continue
   p=key.data[v.index].co
   x,y,z=p
   if g.startswith(('Arm','Glove','Clavicle')):
    # Keep sleeves tapered to the wrist and free of the receiver.
    side=1 if x>0 else -1
    r=smooth((z-1.16)/.37)*smooth((y+.33)/.25)
    p.x+=(x-side*.346)*r*(.23 if big else -.32)
    p.y+=y*r*(.17 if big else -.45)
    p.x+=side*r*(.118 if big else -.082)
   elif g.startswith(('Hip','Knee')):
    r=smooth((z-.22)/.58)
    p.x+=(x-copysign(.13,x))*r*(.30 if big else -.55)
    p.y+=y*r*(.35 if big else -.56)
   else:
    belly=exp(-((z-1.38)/.37)**2)
    r=smooth((z-.91)/.27)*smooth((2.10-z)/.25)
    p.x+=x*r*((.16+.45*belly) if big else -(.29+.24*belly))
    p.y+=y*r*((.21+(.87 if y<0 else .44)*belly) if big else -(.32+.23*belly))
    if not big:p.x*=1-.11*r
    if big:p.z-=.073*belly*smooth(-y/.21)
  print(o.name,k,max((a.co-v.co).length for a,v in zip(key.data,o.data.vertices)))
b.ops.wm.save_as_mainfile(filepath=str(root/'Authoring/Source/burger/Ben_11_Bulk.blend'),copy=True)
scene.render.engine='CYCLES';scene.cycles.samples=5 if '--quick' in sys.argv else 10
scene.cycles.use_denoising=True;scene.cycles.max_bounces=3
scene.render.resolution_percentage=60 if '--quick' in sys.argv else 100
scene.world=b.data.worlds.new('Softbox');scene.world.color=(.19,.205,.25)
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
def light(p,e,size,c):
 b.ops.object.light_add(type='AREA',location=p);o=b.context.object;o.data.energy=e;o.data.size=size;o.data.color=c
 o.rotation_euler=(V((0,0,1.32))-o.location).to_track_quat('-Z','Y').to_euler()
light((-3,-4,5),510,3.3,(1,.86,.75));light((4,-2,3),290,3,(.65,.81,1));light((1,2,4),470,2.4,(.8,.91,1))
b.ops.mesh.primitive_plane_add(size=200);floor=b.context.object
m=b.data.materials.new('Slate');m.use_nodes=True;m.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.043,.06,.087,1);floor.data.materials.append(m)
b.ops.object.camera_add();cam=scene.camera=b.context.object;cam.data.type='ORTHO'
def render(name,yaw=17,frameNo=1,width=800,height=1040,span=3.04,center=(0,-.06,1.32),elev=.205):
 scene.frame_set(frameNo);scene.render.resolution_x=width;scene.render.resolution_y=height
 cam.location=V(center)+V((sin(radians(yaw)),-cos(radians(yaw)),elev))*8
 cam.rotation_euler=(V(center)-cam.location).to_track_quat('-Z','Y').to_euler()
 cam.data.ortho_scale=span;scene.render.filepath=str(docs/(name+'.png'));b.ops.render.render(write_still=True)
def show(coat):
 base.hide_render=coat;alt.hide_render=not coat


for o in (base,alt):
 show(o==alt)
 for k in ('Hungry','Feast'):
  key=o.data.shape_keys.key_blocks[k]
  key.value=1
  render(o.name+k,24,40,520,620,3.04)
  key.value=0
