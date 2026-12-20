"""Rebuild in Blender 5.3. Preview before passing -- publish."""
import bpy as b,bmesh,sys,json
from pathlib import Path
from math import *
from mathutils import Vector
D=Path(__file__).resolve().parent
b.ops.wm.read_factory_settings(use_empty=True)
s=b.context.scene
s.unit_settings.system="METRIC"
palette=dict(Jade='38695E',Kelp='1B3934',Obsidian='161627',Brass='B48649',Verdigris='49816A',Honey='F4A83C',Votive='FF9226')
def col(c):return tuple((i/255)**2.2 for i in bytes.fromhex(c))+(1,)
def sat(x):return min(1,max(x,0))
# Vertical station, lateral bow, keel, local half-width, thickness.
knots=[(0,0,0,.02,.02),(.32,.12,-.16,.31,.28),(.78,.21,-.18,.74,.68),(1,.15,-.12,.99,.88),(1.21,.05,-.05,1.10,.94),(1.47,0,0,1.17,1.03),(1.76,-.02,.1,1.15,1.04),(2.05,-.09,.19,1.43,1.19),(2.84,-.25,.53,1.49,1.33),(4.22,-.45,1.30,1.25,1.27),(5.03,-.5,1.68,1.33,1.29),(5.8,-.43,1.9,1.46,1.46),(6.59,-.38,1.88,1.86,1.72),(7.22,-.31,1.57,2.08,1.93),(8,-.18,.74,2.09,1.94),(8.7,-.02,.08,2.21,2.18),(9,0,0,2.20,2.2)]
def profile(z):
 i=next(k for k in range(len(knots)-1) if z<=knots[k+1][0])
 p,q,r,t=knots[max(0,i-1)],knots[i],knots[i+1],knots[min(len(knots)-1,i+2)]
 u=(z-q[0])/(r[0]-q[0])
 return [q[j]*(1-u*u*(3-2*u))+r[j]*u*u*(3-2*u)+(r[0]-q[0])*u*(1-u)*((1-u)*(r[j]-p[j])/(r[0]-p[0])-u*(t[j]-q[j])/(t[0]-q[0])) for j in range(1,5)]
def stroke(z,a):
 t=sat((9-z)*1.6)*sat(z/.68)
 f=a
 grain=.018*sin(16*f+6*z)+.009*sin(35*f+1.6*z)+.013*cos(10*a-9*z)
 bend=.24*cos(3*f)+.073*sin(6*f+.34)+.029*sin(12*f)
 y=z+bend*t*.75
 d=min(abs(y-h) for h in [1,1.93,5.73,7.27])
 w=1+t*(grain+.04*cos(6*f)+.041*cos(3*f)+.069*abs(cos(f))**10-.11*exp(-(d/.056)**2)+.06*exp(-((d-.13)/.10)**2))
 m="Jade" if cos(6*f)>.05 else "Kelp"
 if d<.047:m="Obsidian"
 elif d<.097:m="Brass" if sin(12*f+z)>-.34 else "Verdigris"
 elif cos(f*6)>.86 and sin(4*z+7*f)>-.33:m="Verdigris"
 if y<.81:m="Brass" if sin(6*f)<.23 and y>.55 else "Honey"
 # striated, lit flexor tissue laps under the heavy first scute
 if 1.06<y<1.86:
  v=sin(15*f+1.6*z+sin(4*y+5*f))
  w+=.047*v
  m="Votive" if v>.48 or abs(y-1.47)<.048 else ("Brass" if v<-.84 else "Honey")
 elif 1.86<y<3.9 and cos(8*f+.8*sin(9*z))>1-.032*(3.9-y)**2 and sin(3*f)>-.23:m="Votive"
 extra=0
 for h,theta,span,length in [(2.54,3.31,.68,1.03),(3.26,3.36,.48,.52),(2.41,.31,.55,.72),(5.48,.96,.82,1.10),(6.57,3.41,.91,1.49),(7.15,.04,.92,1.07),(6.66,1.65,.61,1.05),(4.84,3.55,.56,.43)]:
  q=hypot((z-h)/span,2*sin((a-theta)/2)/.33)
  tooth=length*max(0,1-q)**1.55
  if q<.82:m="Brass" if q<.24 else ("Verdigris" if q<.52 else "Kelp")
  w+=tooth*.63
  extra+=tooth*.93
 x,b,rx,ry=profile(z)
 x+=.91*sin(z*.72)*sat((z-1.7)/2.0)*sat((8.98-z)/1.5)
 return (x+w*rx*cos(a),b+w*ry*sin(a),z+extra),m
n=96
heights=[i*.05 for i in range(181)]
verts=[];faces=[];tones=[]
for j,z in enumerate(heights):
 for i in range(n):
  a=tau*i/n
  z1=z-(.24*cos(3*a)+.073*sin(6*a+.34)+.029*sin(12*a))*sat(z/.7)*sat((9-z)*1.6)*.75
  v,m=stroke(z1,a)
  verts.append(v)
  if j:
   k=j*n+i;l=j*n+(i+1)%n
   faces.append((k-n,l-n,l,k));tones.append(m)
for j in [0,len(heights)-1]:
 mid=len(verts);verts.append((0,0,heights[j]))
 for i in range(n):
  a=j*n+i;c=j*n+(i+1)%n
  faces.append((a,c,mid) if j else (c,a,mid));tones.append("Kelp" if j else "Honey")
mesh=b.data.meshes.new("Tarsus")
mesh.from_pydata(verts,[],faces);mesh.update()
o=b.data.objects.new("Walking spine",mesh)
s.collection.objects.link(o)
for name,h in palette.items():
 mat=b.data.materials.new(name);mat.diffuse_color=col(h);mat.use_nodes=True
 bs=mat.node_tree.nodes.get('Principled BSDF')
 bs.inputs['Base Color'].default_value=col(h)
 bs.inputs['Roughness'].default_value=.38
 if name=='Votive':
  bs.inputs['Emission Color'].default_value=col(h)
  bs.inputs['Emission Strength'].default_value=3.4
 mesh.materials.append(mat)
for p,m in zip(mesh.polygons,tones):
 p.material_index=list(palette).index(m)
 p.use_smooth=True
paint=mesh.color_attributes.new(name='Pigment',type='FLOAT_COLOR',domain='POINT')
for v in mesh.vertices:
 z=v.co.z
 angle=tau*(v.index%n)/n
 tone=tones[max(0,v.index-n)]
 c=col(palette[tone])
 variation=.88+.14*sin(13*angle+.77*z)+.19*cos(11*z+angle*3)+.09*sin(19*z+angle*25)
 paint.data[v.index].color=tuple(x*variation for x in c[:3])+(1.,)
for mat in mesh.materials:
 if mat.name=='Votive':continue
 tree=mat.node_tree
 src=tree.nodes.new('ShaderNodeVertexColor');src.layer_name='Pigment'
 tree.links.new(src.outputs['Color'],tree.nodes.get('Principled BSDF').inputs['Base Color'])
bm=bmesh.new();bm.from_mesh(mesh);assert all(e.is_manifold for e in bm.edges) and bm.calc_volume(signed=True)>0
bm.free()
b.context.view_layer.objects.active=o;o.select_set(True)
b.context.preferences.filepaths.save_version=0
b.ops.object.camera_add(location=(6,-21,9));cam=s.camera=b.context.object
cam.data.lens=66
cam.rotation_euler=(Vector((0,0,4.5))-cam.location).to_track_quat('-Z','Y').to_euler()
for pos,color,en,size in [((-5,-7,10),(1,.87,.66),1420,6),((4,5,12),(1,.62,.26),3900,5),((6,-3,8),(.44,.69,.94),620,5)]:
 b.ops.object.light_add(type='AREA',location=pos)
 l=b.context.object;l.data.energy=en;l.data.size=size;l.data.color=color
 l.rotation_euler=(Vector((0,0,4))-l.location).to_track_quat('-Z','Y').to_euler()
s.world=b.data.worlds.new("Dusk");s.world.color=(.05,.035,.035)
s.render.engine='CYCLES';s.cycles.samples=4;s.render.resolution_percentage=100;s.render.resolution_x=512;s.render.resolution_y=768
b.ops.object.select_all(action='DESELECT');o.select_set(True);b.context.view_layer.objects.active=o
b.ops.wm.save_as_mainfile(filepath=str(D/'Talon.blend'))
if 'publish' not in sys.argv:
 s.render.filepath=str(D/'Detail.png')
 b.ops.render.render(write_still=True)
else:
 file=D.parents[3]/'Assets/ChudSelect/Resources/Titan/Talon.fbx'
 b.ops.export_scene.fbx(filepath=str(file),use_selection=True,axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,path_mode='STRIP')
 b.ops.wm.read_factory_settings(use_empty=True)
 b.ops.import_scene.fbx(filepath=str(file))
 obj,=[o for o in b.context.scene.objects if o.type=='MESH']
 assert abs(obj.dimensions.z-9)<.01
 assert {m.name for m in obj.data.materials}==set(palette)
 (D/'audit.json').write_text(json.dumps(dict(vertices=len(obj.data.vertices),triangles=sum(len(p.vertices)-2 for p in obj.data.polygons),manifold=True,bounds=list(obj.dimensions),materials=list(palette)),indent=2))
