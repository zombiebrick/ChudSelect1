"""Run with Blender on the archived burgerPhoto import. Never save over the input."""
import bpy as b, bmesh, numpy as np, json, sys
from math import *
from mathutils import Vector as V, Matrix
from pathlib import Path
here=Path(__file__).resolve().parent
project=here.parents[2]
src=project/'Authoring/Source/burger'
stage=here/'Build'
docs=project/'Docs/Champions/burger/Previews'
scene=b.context.scene
scene.render.fps=30
scene.frame_start=1;scene.frame_end=181
scene.unit_settings.system='METRIC'
old={o.name:o for o in b.data.objects}
pivot={k:o.matrix_world.translation.copy() for k,o in old.items()}
for o in old.values():o.name='Archive_'+o.name
def select(o):
 b.ops.object.select_all(action='DESELECT');o.select_set(True);b.context.view_layer.objects.active=o
def link(name,d):
 o=b.data.objects.new(name,d);scene.collection.objects.link(o);return o
def smooth(x):
 x=max(0,min(1,x));return x*x*(3-2*x)
def mix(a,c,t):
 t=smooth(t);return {a:1-t,c:t}
def tone(c,f):return tuple(x*f for x in c)
def shader(name):
 m=b.data.materials.new(name);m.use_nodes=True
 tree=m.node_tree;n=tree.nodes;bs=n.get('Principled BSDF')
 bs.inputs['Roughness'].default_value=.72
 col=n.new('ShaderNodeVertexColor');col.layer_name='Color'
 tree.links.new(col.outputs[0],bs.inputs['Base Color'])
 if name=='Twill':
  tex=n.new('ShaderNodeTexImage');tex.image=weave
  mult=n.new('ShaderNodeMixRGB');mult.blend_type='MULTIPLY';mult.inputs[0].default_value=1
  tree.links.new(col.outputs[0],mult.inputs[1]);tree.links.new(tex.outputs[0],mult.inputs[2])
  tree.links.new(mult.outputs[0],bs.inputs['Base Color'])
 return m
# A seamless woven cloth tile in UV space, with alternating warp and weft.
y,x=np.mgrid[0:512,0:512]*tau/512
strand=.89+.045*np.cos(x*96)+.035*np.sin(y*80)+.06*np.sin(x*48+y*40)+.027*np.sin(6*x+4*y)
weave=b.data.images.new('BenTwill',512,512)
weave.pixels.foreach_set(np.stack([strand,strand,strand,np.ones_like(x)],-1).astype('f').ravel())
weave.filepath_raw=str(stage/'Twill.png');weave.file_format='PNG';weave.save();weave.pack()
paint=shader('BenPaint');cloth=shader('Twill')
face=old['BenFace'].active_material
# Rest axes share a common basis. Bend frames are inherited by the wrists and sockets.
arm=b.data.armatures.new('BenRig');rig=link('BenRig',arm);select(rig)
b.ops.object.mode_set(mode='EDIT')
def bone(k,parent=None,at=None):
 q=arm.edit_bones.new(k);q.head=pivot[k] if at is None else at;q.tail=q.head+V((0,0,.09))
 if parent:q.parent=arm.edit_bones[parent]
bone('Root',None,(0,0,0));bone('Body','Root');bone('Spine','Body',(0,0,1.47));bone('Chest','Spine',(0,0,1.74))
bone('Neck','Chest',(0,0,1.99));bone('Head','Neck')
for s in ['-1','1']:
 bone('Clavicle'+s,'Chest',(.115*int(s),0,1.9))
 for k,p in [('Arm','Clavicle'),('Glove','Arm'),('Fist','Glove'),('Knee','Hip'),('Foot','Knee')]:
  if k=='Knee':bone('Hip'+s,'Root')
  bone(k+s,p+s)
bone('Meal','Fist1');bone('Vintage','Fist-1')
b.ops.object.mode_set(mode='OBJECT')
def hem(p):
 if p.z>=1.27:return torso(p)
 strength=.92*smooth((1.27-p.z)/.24)
 side=smooth((p.x+.20)/.40)
 return {'Body':1-strength,'Hip1':strength*side,'Hip-1':strength*(1-side)}
def torso(p):
 z=p.z
 if z<1.45:return mix('Body','Spine',(z-1.22)/.23)
 return mix('Spine','Chest',(z-1.45)/.36)
def skin(o,weights):
 groups={}
 for i,w in enumerate(weights):
  if isinstance(w,str):w={w:1}
  for k,v in w.items():
   if v<=0:continue
   if k not in groups:groups[k]=o.vertex_groups.new(name=k)
   groups[k].add([i],v,'REPLACE')
def retain(k,weight,fabric=False,filterPart=None):
 base=old[k];d=base.data.copy();d.transform(base.matrix_world);o=link(k+'Detail',d)
 m=bmesh.new();m.from_mesh(d)
 if k not in ('Hair','Beard'):bmesh.ops.remove_doubles(m,verts=list(m.verts),dist=.000005)
 if filterPart:
  seen=set()
  for v in list(m.verts):
   if not v.is_valid or v in seen:continue
   queue=[v];seen.add(v)
   for q in queue:
    for e in q.link_edges:
     t=e.other_vert(q)
     if t not in seen:queue.append(t);seen.add(t)
   if not filterPart(queue):bmesh.ops.delete(m,geom=queue,context='VERTS')
 m.to_mesh(d);m.free()
 d.materials.clear();d.materials.append(face if k=='BenFace' else cloth if fabric else paint)
 if k=='BenFace':
  attr=d.color_attributes.new(name='Color',type='FLOAT_COLOR',domain='POINT')
  for c in attr.data:c.color=(1,1,1,1)
 else:
  attr=d.color_attributes.active_color;attr.name='Color'
  if attr.domain!='POINT' or attr.data_type!='FLOAT_COLOR':
   select(o);b.ops.geometry.color_attribute_convert(domain='POINT',data_type='FLOAT_COLOR')
  d.color_attributes.active_color.name='Color'
 uv=d.uv_layers.active or d.uv_layers.new();uv.name='UVMap'
 if fabric:
  for l in d.loops:
   x,y,z=d.vertices[l.vertex_index].co;uv.data[l.index].uv=(x*2+y*1.3,z*2)
 if weight:skin(o,[weight(v.co) if callable(weight) else weight for v in d.vertices])
 return o
# Loft closed rings along a changing centre line. Orthonormal sections avoid
# collapsing the fabric inside the bent gun elbow.
class Surface:
 def __init__(self):self.v=[];self.f=[];self.c=[];self.w=[];self.uv=[]
 def point(self,p,c,w,uv):
  self.v.append(tuple(p));self.c.append((*c,1));self.w.append(w);self.uv.append(uv);return len(self.v)-1
 def bridge(self,a,b):
  for i in range(len(a)):self.f.append((a[i-1],a[i],b[i],b[i-1]))
 def tube(self,rows,color,weights,n=24,detail=None):
  path=[V(r[:3]) for r in rows];length=0;prev=None
  for j,(p,r) in enumerate(zip(path,rows)):
   if j:length+=(p-path[j-1]).length
   axis=(path[min(j+1,len(path)-1)]-path[max(j-1,0)]).normalized()
   u=axis.cross(V((0,1,0)) if abs(axis.y)<.99 else V((0,0,1))).normalized() if not j else (u-axis*axis.dot(u)).normalized()
   v=axis.cross(u);ring=[]
   for i in range(n):
    a=tau*i/n
    scale,factor=detail(a,j) if detail else (1,1)
    pt=p+scale*(u*r[3]*cos(a)+v*r[4]*sin(a))
    ring.append(self.point(pt,tone(color,factor*(r[5] if len(r)>5 else 1)),weights(j,pt) if callable(weights) else weights,(i/n*1.6,length*2)))
   if prev:self.bridge(prev,ring)
   else:self.f.append(tuple(reversed(ring)))
   prev=ring
  self.f.append(tuple(ring))
 def finish(self,name,mat):
  d=b.data.meshes.new(name);d.from_pydata(self.v,[],self.f);d.materials.append(mat);d.update()
  attr=d.color_attributes.new(name='Color',type='FLOAT_COLOR',domain='POINT')
  attr.data.foreach_set('color',np.array(self.c,dtype='f').ravel())
  uv=d.uv_layers.new(name='UVMap')
  for l in d.loops:uv.data[l.index].uv=self.uv[l.vertex_index]
  for poly in d.polygons:poly.use_smooth=True
  m=bmesh.new();m.from_mesh(d);bmesh.ops.recalc_face_normals(m,faces=list(m.faces))
  assert all(e.is_manifold for e in m.edges),name
  m.to_mesh(d);m.free()
  o=link(name,d);skin(o,self.w);return o

def saddle(x,z):
 strength=1-smooth((z-.91)/.33)
 spread=smooth((z-.82)/.235)
 side=(1-spread)*(1 if x>0 else 0)+spread*smooth((x+.115)/.23)
 return {'Body':1-strength,'Hip1':strength*side,'Hip-1':strength*(1-side)}
def trousers():
 g=Surface();khaki=(.43,.399,.319)
 # Ankle to saddle. Inner points share a crotch seam, outer arcs flow into waist.
 waist=[];shared={}
 profile=[(.144,.102,.099,.58),(.163,.119,.112,.84),(.192,.118,.119,.95),(.205,.109,.115,.69),(.229,.133,.132,1),(.252,.128,.128,.95),(.282,.11,.114,.79),(.31,.124,.122,1),(.37,.122,.119,1),(.46,.127,.137,1),(.53,.128,.135,.96),(.57,.119,.129,.87),(.606,.123,.137,.98),(.635,.135,.144,1.07),(.668,.131,.148,1),(.702,.135,.149,.92),(.75,.144,.149,1),(.84,.145,.155,1),(.932,.148,.163,.95),(1.01,.148,.167,.94),(1.055,.151,.169,.92)]
 for side in [1,-1]:
  s=str(side);prev=None
  for j,(z,rx,ry,shade) in enumerate(profile):
   ring=[]
   for i in range(24):
    a=(i-9)*tau/24
    fold=(.006*sin(3*a+j*1.28)+.005*cos(5*a-j*.75))*(1 if j<8 or 10<j<16 else .40)
    x=side*(.153+(rx+fold)*cos(a));y=-.012-.026*exp(-((z-.66)/.19)**2)+(ry+fold)*sin(a)
    h=z+.009*sin(a*2+j)*exp(-((z-.29)/.24)**2)
    if j==20 and i>=18 or j==20 and i==0:
     if i in shared:ring.append(shared[i]);continue
     x=0;y=-.012+.128*(1-(i-18)/3) if i else -.14;h=1.05+.021*(abs(y)/.14)**2
     w=saddle(x,h)
    elif z<.32:w=mix('Foot'+s,'Knee'+s,(z-.14)/.13)
    elif z<.9:w=mix('Knee'+s,'Hip'+s,(z-.53)/.27)
    else:w=saddle(x,h)
    value=shade*(1+fold*6)*(.78 if i==9 else 1)
    idx=g.point((x,y,h),tone(khaki,value),w,(a/pi,z*2))
    if x==0:shared[i]=idx
    ring.append(idx)
   if prev:g.bridge(prev,ring)
   else:g.f.append(tuple(reversed(ring)))
   prev=ring
  waist.extend(ring[:18] if side==1 else ring[18:0:-1])
 for j,z in enumerate([1.113,1.15,1.205,1.245,1.26]):
  ring=[]
  for i in range(36):
   a=i*tau/36-pi/2
   x=(.297-.035*smooth((z-1.1)/.09))*cos(a);y=(.19-.031*smooth((z-1.1)/.09))*sin(a)
   w=saddle(x,z)
   ring.append(g.point((x,y,z),tone(khaki,.87 if j<3 else .62),w,(a/pi,z*2)))
  g.bridge(waist,ring);waist=ring
 g.f.append(tuple(ring))
 return g.finish('TailoredCargo',cloth)
def sleeves(coat):
 g=Surface()
 for side in [-1,1]:
  s=str(side);el=pivot['Glove'+s];wrist=pivot['Fist'+s]
  shoulder=pivot['Arm'+s]
  # Cubic easing around the inside of each elbow
  top=[(.221*side,0,1.935,.039,.068),(.249*side,0,1.932,.072,.102),(.292*side,0,1.909,.108,.131),(.326*side,0,1.883,.129,.148),(.35*side,-.003,1.837,.146,.15),(.366*side,-.006,1.794,.138,.14),(.378*side,-.01,1.731,.132,.132)]
  direction=(wrist-el).normalized();a=V(top[-1][:3]);c=el+direction*.177
  for i in range(1,9):
   t=i/8;p=(1-t)**2*a+2*t*(1-t)*el+t*t*c
   radius=.126+.009*sin(i*2.17)
   top.append((*p,radius,radius))
  for f,r,shade in [(.575,.109,.74),(.61,.124,1.05),(.66,.123,1),(.695,.111,.78),(.727,.12,1.06),(.76,.118,.98),(.79,.105,.79),(.817,.117,1),(.85,.097,.8),(.86,.091,.68),(.88,.097,.93),(.98,.09,.82),(1,.087,.71),(1.01,.074,.6)]:
   top.append((*el.lerp(wrist,f),r,r,shade))
  def weight(i,p):
   if i<6:return mix('Clavicle'+s,'Arm'+s,.44+i*.16)
   if i<17:
    along=(p-el).dot((direction+(el-shoulder).normalized()).normalized())
    return mix('Arm'+s,'Glove'+s,(along+.15)/.30 if side<0 else (i-6)/8)
   return mix('Glove'+s,'Fist'+s,(i-23)/7)
  def fold(a,j):
   rib=j>=25
   f=.018*cos(16*a) if rib else .031*cos(4*a+j*.87)+.016*cos(6*a-j*1.3)+.047*sin(2*a+j*2.82)*exp(-((j-10)/5)**2)
   return 1+f,(1+f*5)*(.8 if abs(a-3.14)<.06 else 1)
  g.tube(top,(.008,.008,.018) if coat else (.111,.078,.175),weight,32,fold)
 return g.finish('SetInSleeves',cloth)
def hands():
 g=Surface()
 for side in [-1,1]:
  key='Fist'+str(side);origin=pivot[key]
  def part(path,c):
   rows=[]
   for x,y,z,r,d in path:
    if side<0:y,z=z,-y
    rows.append((*origin+V((x*side,y,z)),r,d))
   g.tube(rows,c,key,12)
  part([(0,0,.048,.05,.057),(0,0,.01,.065,.068),(.006,-.008,-.036,.071,.077),(.008,-.011,-.079,.067,.078),(.004,-.012,-.099,.057,.062),(-.004,-.012,-.12,.04,.055)],(.398,.197,.113))
  for i in range(4):
   y=-.071+i*.039;z=-.092+.006*abs(i-1)
   part([(.038,y,z+.04,.018,.018),(.047,y,z,.026,.021),(.031,y,z-.034,.025,.021),(-.002,y,z-.05,.021,.02),(-.035,y,z-.041,.021,.018),(-.046,y,z-.017,.016,.017),(-.035,y,z+.017,.011,.012)],(.437-.012*i,.216,.133))
  part([(-.018,-.038,-.008,.032,.035),(-.043,-.061,-.036,.037,.035),(-.064,-.061,-.066,.03,.026),(-.063,-.032,-.091,.026,.023),(-.048,-.004,-.091,.014,.014)],(.45,.227,.14))
 return g.finish('Grip',paint)
def nape():
 # Locks follow the round of the skull, shorter and darker towards the neckline.
 rng=np.random.default_rng(31);g=Surface()
 for i in range(175):
  az=rng.uniform(-1.14,1.14); start=rng.uniform(.52,1.43)
  length=rng.uniform(.49,.85);twist=rng.uniform(0,tau)
  color=tone((.135,.033,.011),rng.uniform(.46,1.18))
  rows=[]
  for j in range(8):
   f=j/7; polar=start+length*f; a=az+.085*sin(twist+5*f)
   r=sin(polar)*(.165+.014*sin(pi*f))
   width=(.004+.009*sin(pi*f))*(.19 if j==7 else 1)
   rows.append((r*sin(a),-.021+r*cos(a),2.322+.177*cos(polar)+.009*sin(6*f+twist),width,width*.76))
  g.tube(rows,color,'Head',5)
 return g.finish('Nape',paint)
def outfit(coat):
 pieces=[trousers(),sleeves(coat),hands(),retain('Body',lambda p:mix('Chest','Neck',(p.z-1.94)/.16),False,lambda group:len(group)<150)]
 for s in ['-1','1']:
  pieces.extend([retain('Foot'+s,'Foot'+s),retain('Hip'+s,'Hip'+s,True,lambda group:len(group)<200)])
  if coat:
   for v in pieces[-1].data.vertices:v.co.z-=.093
 for k in ['Head','Beard','BenFace','Hat' if coat else 'Hair']:pieces.append(retain(k,'Head'))
 pieces.append(retain('Coat' if coat else 'Hoodie',hem if coat else torso,True))
 if not coat:pieces.append(nape())
 pieces.append(retain('Vintage','Vintage'))
 select(pieces[0])
 for o in pieces:o.select_set(True)
 b.ops.object.join();o=b.context.object
 o.name='BenGlider' if coat else 'BenEveryday';o.data.name=o.name
 o.parent=rig;o.modifiers.new('Skin','ARMATURE').object=rig
 return o
base=outfit(False);alt=outfit(True)
treat=retain('Treat',None);treat.name='Treat'
for o in old.values():b.data.objects.remove(o,do_unlink=True)
for o in [alt,treat]:o.hide_render=True;o.hide_set(True)
select(rig)
def save(name):
 path=src/(name+'.blend')
 if not path.exists():b.ops.wm.save_as_mainfile(filepath=str(path),copy=True)
save('Ben_02_Tailored')

def pose(name,x=0,y=0,z=0):
 q=rig.pose.bones[name];orientation=q.bone.matrix_local.to_3x3()
 q.rotation_quaternion=(orientation.inverted()@Matrix.Rotation(radians(x),3,'X')@Matrix.Rotation(radians(y),3,'Y')@Matrix.Rotation(radians(z),3,'Z')@orientation).to_quaternion()
 q.keyframe_insert('rotation_quaternion',frame=frame)
def bell(t,center,width):return exp((cos(t-center)-1)/width)
for confident in [0,1]:
 rig.animation_data_create().action=b.data.actions.new('BEN_GliderIdle' if confident else 'BEN_Idle')
 rig.animation_data.action.use_fake_user=True
 for frame in range(1,182,2):
  t=(frame-1)*tau/180
  breath=sin(2*t);sway=sin(t);glance=bell(t,1.6,.13)-.78*bell(t,4.8,.19)
  nod=bell(t,3.38,.05)-.6*bell(t,3.09,.06);adjust=bell(t,5.3,.095)
  pose('Spine',1+1.2*breath,1.7*sway,-1.7*sway)
  pose('Chest',.85*breath,1*sway,1.8*glance)
  pose('Neck',-.8*breath+1.8*nod,0,3*glance)
  pose('Head',-3+5*confident+6*nod-1.25*breath,-3*sway,(12+4*confident)*glance-1.5*sway)
  pose('Clavicle1',0,-1.5*breath,-2*glance)
  pose('Clavicle-1',0,1.7*breath+3*adjust,2*glance)
  pose('Arm-1',-3-3*adjust+1.4*breath,-2,-2*glance)
  pose('Glove-1',3-8*adjust-6*confident-1.1*breath,0,1.5*sway)
  pose('Fist-1',4*adjust,2*adjust,0)
  pose('Arm1',-2+3*sin(t+.7)+6*confident,4-2*sway+6*confident,0)
  pose('Glove1',-4+2*breath-3*nod-confident*(14+27*bell(t,2.5,.21)))
  pose('Fist1',2*breath,1.6*sway,4*sin(t+.3))
rig.animation_data.action=b.data.actions['BEN_Idle']
scene.frame_set(1)
for o in [base,alt]:
 print(o.name,len(o.data.vertices),[(a.name,a.domain,a.data_type) for a in o.data.color_attributes], [m.name for m in o.data.materials],flush=True)
save('Ben_07_Weights')
if '--export' in sys.argv:
 exec((here/'inspect_export.py').read_text())
 sys.exit(0)
# Orthographic turntable studio. No edits to the saved models after this point.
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
show(False);render('Back',154,25);render('Everyday',14,40)
rig.animation_data.action=b.data.actions['BEN_GliderIdle']
show(True);render('Glider',-23,146)
if '--quick' not in sys.argv:
 rig.animation_data.action=b.data.actions['BEN_Idle']
 show(False);render('Portrait',-11,85,900,920,1.27,(0,-.08,2.035),.095)
# Place archived pivots and rebuilt skin under identical lights in rest pose.
rig.data.pose_position='REST'
with b.data.libraries.load(str(here/'Source/Ben.blend')) as (available,load):load.objects=available.objects
for o in load.objects:
 scene.collection.objects.link(o)
 if not o.parent:o.location.x-=.84
 if not o.name.startswith('BenFace'):o.data.materials[0]=paint
rig.location.x=.84
for coat in (False,True):
 show(coat)
 for o in load.objects:
  o.hide_render=o.name.startswith(('Hair','Hoodie','Sleeve','ArmCloth','Treat') if coat else ('Coat','Hat','Treat'))
 render('CompareGlider' if coat else 'CompareEveryday',0,1,1280,1000,3.84,elev=.11)







