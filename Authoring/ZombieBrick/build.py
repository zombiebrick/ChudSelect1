import bpy as b, math, random, json
from mathutils import Vector,Quaternion
from pathlib import Path
b.ops.wm.read_factory_settings(use_empty=True)
scene=b.context.scene
src=Path('Authoring/Source/ZombieBrick').resolve()
dst=Path('Authoring/Build/ZombieBrick').resolve()
random.seed(51)
mat=b.data.materials.new('ZB_StreetPaint')
mat.use_nodes=True
node=mat.node_tree.nodes.new('ShaderNodeTexImage')
node.image=b.data.images.load(str(src/'Atlas.png'))
node.image.pack()
mat.node_tree.links.new(node.outputs[0],mat.node_tree.nodes.get('Principled BSDF').inputs[0])
anatomy=mat.copy()
anatomy.name='ZB_Anatomy'
t=next(n for n in anatomy.node_tree.nodes if n.type=='TEX_IMAGE')
t.image=b.data.images.load(str(src/'AnatomyGame.png'))
t.image.pack()
points={}; objects={};mesh={}
def pivot(n,p,parent=None):
 points[n]=Vector(p)
 mesh[n]=([],[],[])
 objects[n]=(parent,p)
def poly(n,vs,uv):
 verts,faces,tex=mesh[n];start=len(verts)
 verts.extend([Vector(v)-points[n] for v in vs])
 faces.append(tuple(range(start,len(verts))))
 if isinstance(uv,int):
  x=uv*128+64;y=random.randint(1740,1970);uv=(x-53,y-64,x+53,y+64)
 x,y,u,v=uv
 tex.extend([(i/2048,1-j/2048) for i,j in [(x,v),(u,v),(u,y),(x,y)][:len(vs)]])
def cube(n,p,s,front,back=None,other=(1030,1030,1525,1525)):
 vs=[Vector(p)+Vector((x*s[0]/2,y*s[1]/2,z*s[2]/2)) for z in [-1,1] for y in [-1,1] for x in [-1,1]]
 for idx,c in [('0154',front),('3267',back or front),('1375',other),('2046',other),('4576',other),('2310',other)]:
  poly(n,[vs[int(i)] for i in idx],c)
exec(compile((Path(__file__).parent/'sculpt.py').read_text(), 'sculpt.py','exec'))
part('shell')
pivot('Tab',(0,0,0))
cube('Tab',(0,0,0),(.2,.009,.2),(1548,1038,2035,1520))
pivot('Paw',(0,0,0))
# Four pads around a chunky mitten with carved stepped brick knuckles.
for x,z,r in [(0,-.16,.316),(-.37,.135,.128),(-.14,.364,.143),(.14,.364,.143),(.37,.135,.128)]:
 orb('Paw',(x,0,z),(r,r*.63,r),4,14,8)
 orb('Paw',(x,-r*.37,z),(r*.916,r*.43,r*.916),9,14,8)
 orb('Paw',(x,-r*.49,z),(r*.866,r*.474,r*.866),11,14,8)
part('paint_uv')
nodes={}
for n,(parent,p) in objects.items():
 vs,fs,tex=mesh[n]
 m=b.data.meshes.new(n);m.from_pydata(vs,[],fs);m.update()
 assert not m.validate(),n
 layer=m.uv_layers.new()
 for k,v in enumerate(tex):layer.data[k].uv=v
 if n.startswith('Brick'):
  coords=m.uv_layers.new(name='Joint')
  for face in m.polygons:
   for k,uv in zip(face.loop_indices,[(0,0),(1,0),(1,1),(0,1)]):coords.data[k].uv=uv
  m.uv_layers.active_index=0
  layer=m.uv_layers[0];layer.active_render=True
 shell=n.startswith('Brick') or n=='Tab'
 if not shell:
  for f in m.polygons:f.use_smooth=True
 m.materials.append(mat if shell else anatomy)
 o=nodes[n]=b.data.objects.new(n,m);scene.collection.objects.link(o)
 o.parent=nodes.get(parent)
 o.location=points[n]-points.get(parent,Vector())
b.context.view_layer.update()
assert all(len(nodes['Brick%02d'%i].data.polygons)==6 for i in range(20))
for i in range(20):
 o=nodes['Brick%02d'%i]
 assert all(abs(u.normal.dot(u.center))>.03 and u.normal.dot(u.center)>0 for u in o.data.polygons)
 assert all(len(u.vertices)==4 for u in o.data.polygons)
assert len(skinNames)==28
assert all(0<=uv<=1 for v,f,t in mesh.values() for pair in t for uv in pair)
assert len(ordered)==20 and ordered[-1][-1]

report=dict(sizes=[s for _,s,*_ in ordered],triangles=sum(sum(len(p.vertices)-2 for p in n.data.polygons) for n in nodes.values()),bricks=[list(p) for p,*_ in ordered])
(dst/'Audit.json').write_text(json.dumps(report,indent=2))
print(report)
part('bind')
scene.render.engine='CYCLES'
scene.cycles.samples=4
scene.render.resolution_x=scene.render.resolution_y=512
scene.render.film_transparent=True
scene.view_settings.view_transform='Standard'
scene.world=b.data.worlds.new('Ambient')
scene.world.color=(.52,.46,.58)
for pos,en,color in [((-3,-4,6),460,(1,.84,.72)),((2,1,4),510,(.72,.47,1))]:
 b.ops.object.light_add(type='AREA',location=pos)
 light=b.context.object;light.data.energy=en;light.data.color=color;light.data.size=3
 light.rotation_euler=(Vector((0,0,1))-light.location).to_track_quat('-Z','Y').to_euler()
b.ops.object.camera_add(location=(1.25,-5,2.6))
cam=scene.camera=b.context.object;cam.data.type='ORTHO'
def render(name,z,size):
 cam.data.ortho_scale=size;cam.rotation_euler=(Vector((0,0,z))-cam.location).to_track_quat('-Z','Y').to_euler()
 scene.render.filepath=str(dst/(name+'.png'))
 b.ops.render.render(write_still=True)
nodes['Tab'].hide_render=nodes['Paw'].hide_render=True
b.context.preferences.filepaths.save_version=0

nodes['Guts'].scale=(.015,)*3
render('zombiebrick',1.645,1.59)
render('Full',1.13,2.67)
cam.location.y=5
render('Rear',1.13,2.67)
cam.location.y=-5
for i in range(20):
 nodes['Brick%02d'%i].hide_render=True
 if i==9:render('Half',1.13,2.67)
nodes['Guts'].scale=(1,1,1)
render('Exposed',1.13,2.67)
render('Detail',1.581,1.2)
cam.location.y=5
render('Spine',1.1,2.45)
cam.location.y=-5

for n,o in nodes.items():o.hide_render=n in skinNames
for prop in ['Tab','Paw']:nodes[prop].hide_render=nodes[prop].hide_viewport=True
nodes['Guts'].scale=(.015,)*3
scene.render.fps=30
b.ops.wm.save_as_mainfile(filepath=str(src/'ZombieBrick.blend'))
