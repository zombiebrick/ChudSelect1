"""Blender 5.3.1 -b --factory-startup -P watershed.py -- 1 or 2 [publish]"""
from pathlib import Path
import bpy as b, random,sys,json
from math import *
from mathutils import Vector
d=Path(__file__).parent
stage=int(sys.argv[sys.argv.index('--')+1])
b.ops.wm.read_factory_settings(use_empty=True)
s=b.context.scene
b.context.preferences.filepaths.save_version=0
random.seed(713)
R=random.uniform
pal=dict(River='67839A',Moss='819046',Pines='414248',Castle='685153',Bronze='BA703E',Kelp='1B3934',Damask='9B1B22',Ashlar='897365',FarCrag='84757A',Spire='453A49',Slate='463D48',Limestone='C5AB8E')
mats={}
for name,h in pal.items():
 m=b.data.materials.new(name);m.diffuse_color=(*(pow(c/255,2.2) for c in bytes.fromhex(h)),1);m.use_nodes=True;m.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value=m.diffuse_color;mats[name]=m
v=[];f=[];ink=[]
def face(q,c):
 f.append(q);ink.append(c)
def river(x):return -108+18*sin(x*.027)+11*sin(.047*x+.8)+.08*x
def ramp(t):
 t=min(1,max(t,0));return t*t*(3-2*t)
def floorZ(x,y):
 r=hypot(x,y)
 h=2*sin(.071*x+.1*y)+2.8*cos(.078*y-.024*x)+sin(.171*x+.037*y)
 a=atan2(y,x)
 q=r+16*cos(a*7)+6*sin(14*a)+11*sin(.038*y+.051*x)
 z=-.45+ramp((r-66)/32)*(-3.4+h)
 for band,height,size in [(210,27,38),(296,54,49),(425,74,80)]:
  phase=.08*band
  mod=.80+.20*sin(a*5+phase)+.14*cos(.093*x+.066*y+phase)+.07*sin(a*34)
  z+=height*mod*exp(-((q-band)/size)**2)
 z+=ramp((r-132)/90)*(2*sin(.18*x+.069*y)+1.3*sin(.23*y-.133*x)+.8*sin(.37*x+.24*y))
 return min(z,(abs(y-river(x))-9)*.59-10)
def paint(x,y):
 if abs(y-river(x))<13:return 'Ashlar'
 h=floorZ(x,y)
 if h>0:return 'FarCrag'
 if h<=0:return 'FarCrag'
 if abs(x)<2 or abs(y)<2:return 'Ashlar'
 return 'Moss' if sin(.052*x+.016*y)+cos(.046*y+.03*x)>.6 else 'Pines'
def fan(x,y,z,w,h,c,n=4):
 j=len(v)
 for i in range(n):
  a=tau*i/n+.47
  v.append((x+cos(a)*w,y+sin(a)*w,z))
 v.append((x,y,z+h))
 for i in range(n):face((j+i,j+(i+1)%n,j+n),c)
def finish(name):
 m=b.data.meshes.new(name);m.from_pydata(v,[],f)
 assert not m.validate()
 if name=='Fallow terraces':m.polygons.foreach_set('use_smooth',[True]*len(f))
 names=list(dict.fromkeys(ink))
 for c in names:m.materials.append(mats[c])
 m.polygons.foreach_set('material_index',[names.index(c) for c in ink])
 uv=m.uv_layers.new()
 for l in m.loops:uv.data[l.index].uv=m.vertices[l.vertex_index].co.xy*.25
 o=b.data.objects.new(name,m);s.collection.objects.link(o)
 print(name,len(v),len(m.loop_triangles))
 v.clear();f.clear();ink.clear()
# Nonuniform sampling holds the floodplain dense without a large outer grid.
axis=[-600,-490,-452,-428,-414]+[i*4 for i in range(-100,101)]+[414,428,452,490,600]
N=len(axis)
for y in axis:
 for x in axis:
  X=x+R(-.95,.95);Y=y+R(-.95,.95)
  v.append((X,Y,floorZ(X,Y)))
for j in range(N-1):
 for i in range(N-1):
  k=j*N+i
  face((k,k+1,k+N+1,k+N),paint(axis[i],axis[j]))
finish('Fallow terraces')
for i in range(221):
 x=(i-110)*4
 y=river(x)
 v.extend([(x,y-16,-9),(x,y+16,-9)])
 if i:face((2*i-2,2*i,2*i+1,2*i-1),'River')
finish('Meltwater')
if stage>=2:
 for cluster in range(235):
  X,Y=R(-312,312),R(-312,312)
  color=random.choice(['Kelp','Pines','Pines','Damask','Bronze'])
  for k in range(18):
   x,y=X+R(-13,13),Y+R(-13,13)
   if hypot(x,y)<78 or abs(y-river(x))<16 or min(abs(x),abs(y))<4:continue
   h=R(3.5,9.5)
   z=floorZ(x,y)-2.5;j=len(v);w=h*R(.26,.44)
   for row,rad in ((0,.7),(.58,1)):
    for t in range(4):
     a=t*pi*.5+x
     v.append((x+w*cos(a)*rad,y+w*sin(a)*rad,z+h*row))
   v.append((x+.6,y,z+h))
   for t in range(4):
    face((j+t,j+(t+1)%4,j+4+(t+1)%4,j+4+t),color)
    face((j+4+t,j+4+(t+1)%4,j+8),color)
 finish('Grove and orchard')
 for i in range(62):
  X,Y=R(-250,250),R(-310,230)
  if hypot(X,Y)<96 or abs(Y-river(X))<30:continue
  for j in range(12):
   x=X+(j%4-1.5)*8+R(-1,1);y=Y+(j//4-1)*10+R(-1,1)
   z=floorZ(x,y)+R(3,8)
   w=R(2,3.4);l=R(2.5,4)
   t=len(v)
   for h in (-12,0):
    for a,c in [(-1,-1),(1,-1),(1,1),(-1,1)]:v.append((x+w*a,y+l*c,z+h))
   v.extend([(x,y-l,z+2.8),(x,y+l,z+2.8)])
   for a in range(4):face((t+a,t+(a+1)%4,t+(a+1)%4+4,t+a+4),'Ashlar')
   face((t+4,t+5,t+8),'Ashlar');face((t+6,t+7,t+9),'Ashlar')
   face((t+5,t+6,t+9,t+8),'Slate');face((t+4,t+8,t+9,t+7),'Slate')
 finish('Valley boroughs')
audit={o.name:[len(o.data.vertices),len(o.data.loop_triangles)] for o in s.objects}
assert max(val[0] for val in audit.values())<64000
(d/f'audit{stage}.json').write_text(json.dumps(audit,indent=2))
b.ops.object.camera_add(location=(103,-224,169))
cam=s.camera=b.context.object;cam.rotation_euler=(Vector((52,-310,20))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.lens=24
b.ops.object.light_add(type='SUN',rotation=(.5,.4,.1));b.context.object.data.energy=5
s.world=b.data.worlds.new('Sky');s.world.color=(.49,.39,.45);s.world.use_nodes=True;s.world.node_tree.nodes.get("Background").inputs[0].default_value=(.49,.39,.45,1)
s.render.engine='CYCLES';s.cycles.samples=3;s.render.resolution_percentage=100;s.render.resolution_x=864;s.render.resolution_y=486
s.render.filepath=str(d/f'Pass{stage}.png')
if 'publish' in sys.argv:
 out=d.parents[3]/'Assets/ChudSelect/Resources/Titan/Basin.fbx'
 b.ops.wm.save_as_mainfile(filepath=str(d/'Basin.blend'))
 b.ops.export_scene.fbx(filepath=str(out),axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,object_types={'MESH'},use_triangles=True)
 b.ops.wm.read_factory_settings(use_empty=True)
 b.ops.import_scene.fbx(filepath=str(out))
 assert {o.name:len(o.data.loop_triangles) for o in b.context.scene.objects}=={k:v[1] for k,v in audit.items()}
 print('PASS',audit)
else:b.ops.render.render(write_still=True)
