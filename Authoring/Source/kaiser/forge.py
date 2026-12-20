import bpy as b, bmesh, sys, numpy as np, json
from pathlib import Path
from mathutils import Vector, Quaternion
from math import sin,cos,pi,radians
root=Path(__file__).resolve().parent
sys.path.insert(0,str(root))
from studio import studio,render
b.context.preferences.filepaths.save_version=0;b.context.preferences.filepaths.file_preview_type="NONE"
mog='mog' in sys.argv
name='Mog' if mog else 'Warden'
obj=b.data.objects['Mogkaiser'];rig=obj.find_armature();mesh=obj.data
ctx=b.context
ctx.view_layer.objects.active=rig
b.ops.object.mode_set(mode='EDIT')
eb=rig.data.edit_bones
def bone(label,parent,head,tail):
 q=eb.new(label);q.head=head;q.tail=tail;q.parent=eb[parent]
bone('Spine','Body',(0,0,1.19),(0,0,1.65))
for child in list(eb['Body'].children):
 if child.name!='Spine':child.parent=eb['Spine']
bone('Hem','Cape',(0,.42,1.17),(0,.63,.45))
bone('Neck','Spine',(0,0,1.78),(0,-.062,1.913))
eb['Helm'].parent=eb['Neck']
b.ops.object.mode_set(mode='OBJECT')
for n in ['Spine','Hem','Neck']:obj.vertex_groups.new(name=n)
ids={g.name:g.index for g in obj.vertex_groups}
bm=bmesh.new();bm.from_mesh(mesh)
weights=bm.verts.layers.deform.active
paint=bm.loops.layers.float_color.active or bm.loops.layers.color.active
print('color',paint,flush=True)
parts={key:[] for key in ids}
labels=list(ids)
for v in bm.verts:parts[labels[max(v[weights].items(),key=lambda kv:kv[1])[0]]].append(v)
def blend(v,a,c,t):
 t=max(0,min(1,t));t=t*t*(3-2*t)
 d=v[weights];d.clear()
 if t<1:d[ids[a]]=1-t
 if t>0:d[ids[c]]=t
for key,verts in parts.items():
 if key.startswith(('Mantle','Eclipse','Infernal')) and not mog:
  bmesh.ops.delete(bm,geom=verts,context='VERTS');continue
 if not verts:continue
 if mog and key.startswith('Guard'):
  center=rig.data.bones[key].head_local
  for v in verts:v.co=center+(v.co-center)*1.47
 if key=='Body':
  for v in verts:blend(v,'Body','Spine',(v.co.z-1.11)/.34)
 if key=='Cape':
  for v in verts:
   blend(v,'Cape','Hem',(1.54-v.co.z)/.73)
   f=max(0,(1.9-v.co.z)/1.5)
   v.co.y+=f*(.15+.054*sin(24*v.co.x+2*f));v.co.x*=1+.38*f*f
 if key=='Helm':
  for v in verts:
   x,y,z=v.co
   # Deepen the recessed stone planes, retain the angular jaw and carved curls.
   if abs(x)<.34 and y<-.1 and z>1.83:
    shade=.56 if z>2.39 else .99
    if 2.20<z<2.255 and .042<abs(x)<.156:shade=.44
    for l in v.link_loops:
     old=l[paint];l[paint]=(old[0]*shade*.87,old[1]*shade*.95,old[2]*shade,1)
 if key=='Gaze':
  for v in verts:
   v.co.z=2.234+(v.co.z-2.234)*2.45
   v.co.y-=.009
   for l in v.link_loops:l[paint]=(1,.43,.045,1) if mog else (.18,1,.77,1)
 # Keep distinct rigid parts separate even at coincident joint pivots.
 bmesh.ops.remove_doubles(bm,verts=verts,dist=.000008)
bmesh.ops.dissolve_degenerate(bm,edges=list(bm.edges),dist=.000001)
bmesh.ops.join_triangles(bm,faces=[f for f in bm.faces if len(f.verts)==3],angle_face_threshold=.22,angle_shape_threshold=.52,cmp_materials=True)
# Closed elliptical cross sections, one weighted ring at each profile sample.
def loft(rows,a,c,color,count=24):
 prev=None
 for x,y,z,w,h,t in rows:
  verts=[]
  for j in range(count):
   q=2*pi*j/count
   v=bm.verts.new((x+w*cos(q),y+h*sin(q),z));blend(v,a,c,t);verts.append(v)
  def face(seq):
   f=bm.faces.new(seq);f.smooth=True
   for l in f.loops:l[paint]=(*color,1)
  if prev:
   for j in range(count):face([prev[j-1],prev[j],verts[j],verts[j-1]])
  else:face(verts[::-1])
  prev=verts
 face(prev)
mail=(.029,.047,.074);gold=(.57,.287,.08)
loft([(0,0,z,w,h,t) for z,w,h,t in [(.88,.285,.19,0),(1.01,.33,.226,0),(1.14,.28,.20,.12),(1.26,.275,.21,.4),(1.42,.35,.247,.92),(1.59,.434,.288,1),(1.69,.449,.25,1),(1.78,.35,.19,1),(1.83,.15,.14,1)]],'Body','Spine',mail,36)
loft([(0,-.04,z,w,w*.9,t) for z,w,t in [(1.72,.19,0),(1.84,.202,.15),(1.9,.187,.6),(2.02,.152,1)]],'Neck','Helm',(.18,.225,.265))
for z,r in [(1.819,.211),(1.859,.201),(1.895,.188)]:
 loft([(0,-.061,z+dz,r*f,.205*f,0) for dz,f in [(-.016,.96),(-.008,1),(.006,1),(.014,.96)]],'Spine','Neck',(.29,.17,.074),36)
for side in [-1,1]:
 s=str(side)
 def limb(rows,a,c):loft([(x*side,y,z,w,h,t) for x,y,z,w,h,t in rows],a+s,c+s,mail)
 limb([(.22,0,.19,.102,.1,1),(.22,.015,.33,.117,.126,1),(.22,0,.44,.144,.14,1),(.22,-.045,.55,.134,.13,.86),(.22,-.06,.602,.13,.135,.5),(.22,-.036,.664,.13,.14,.12),(.22,-.02,.76,.148,.15,0),(.22,0,.88,.166,.162,0),(.22,0,1.026,.153,.148,0)],'Hip','Knee')
 limb([(.668,-.282,1.08,.086,.093,1),(.66,-.212,1.16,.119,.113,1),(.64,-.124,1.255,.14,.144,.9),(.62,-.05,1.33,.128,.133,.5),(.595,-.03,1.4,.139,.145,.09),(.55,-.04,1.51,.165,.169,0),(.49,0,1.66,.174,.165,0),(.46,0,1.735,.143,.128,0)],'Arm','Elbow')
 # Articulated brass piping at the ankle and wrist.
 for key,x,y,z,w,h in [('Knee',.22,0,.257,.153,.154),('Elbow',.664,-.279,1.121,.132,.137)]:
  loft([(x*side,y,z+dz,w*f,h*f,0) for dz,f in [(-.018,.92),(-.011,1),(.01,1),(.016,.93)]],key+s,key+s,gold)
# Bind-space box projection with separate islands at projection changes.
uv=bm.loops.layers.uv.verify()
bm.normal_update()
for f in bm.faces:
 i=max(range(3),key=lambda j:abs(f.normal[j]))
 for l in f.loops:
  p=l.vert.co;l[uv].uv=(p[(i+1)%3]*1.45,p[(i+2)%3]*1.45)
bm.to_mesh(mesh);bm.free();mesh.update()
print('retopology',len(mesh.vertices),len(mesh.polygons),flush=True)
# Seamless directional brushed patina with occasional shallow scoring.
rng=np.random.default_rng(101)
N=512
y,x=np.mgrid[:N,:N]
v=.79+rng.normal(0,.042,(N,N))+rng.normal(0,.032,(N,1))
for _ in range(75):
 xx,yy=rng.integers(0,N,2)
 v[yy,xx:min(xx+int(rng.integers(4,64)),N)]+=rng.choice([-.28,.2])
v+=.055*np.sin(x*.061359+y*.024544)*np.cos(y*.073631)
arr=np.ones((N,N,4),dtype='f');arr[:,:,:3]=np.clip(v[:,:,None],.22,1)
im=b.data.images.new('Forged',N,N);im.pixels.foreach_set(arr.ravel())
im.filepath_raw=str(root/'Forged.png');im.file_format='PNG';im.save();im.pack()
mat=mesh.materials[0];tree=mat.node_tree;nodes=tree.nodes
p=nodes.get('Principled BSDF');tex=nodes.new('ShaderNodeTexImage');tex.image=im
mix=nodes.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=1
tree.links.new(p.inputs['Base Color'].links[0].from_socket,mix.inputs[1]);tree.links.new(tex.outputs[0],mix.inputs[2]);tree.links.new(mix.outputs[0],p.inputs['Base Color'])
p.inputs['Metallic'].default_value=.52;p.inputs['Roughness'].default_value=.35
b.ops.wm.save_as_mainfile(filepath=str(root/('02-'+name+'.blend')))
exec((root/'motion.py').read_text())
