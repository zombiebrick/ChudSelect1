"""Scale/occlusion preview with the game's Crick and cathedral. No editor required."""
import bpy as b, pathlib, math
from mathutils import Vector as V
base=pathlib.Path(__file__).resolve().parents[3]/'Authoring'
b.ops.wm.open_mainfile(filepath=str(base/'Source/kaiser/13-Warden.blend'))
s=b.context.scene
s.render.engine='CYCLES';s.cycles.samples=6;s.cycles.use_denoising=True
s.render.resolution_x=1000;s.render.resolution_y=560;s.render.resolution_percentage=100
s.render.film_transparent=False
s.world=b.data.worlds.new('Dusk');s.world.color=(.042,.059,.104)
s.view_settings.view_transform='AgX'
for o in s.objects:
 if o.type!='MESH':continue
 if 'Color' not in o.data.color_attributes:continue
 m=b.data.materials.new(o.name+' finish');m.use_nodes=True;nt=m.node_tree
 bs=nt.nodes.get('Principled BSDF');node=nt.nodes.new('ShaderNodeVertexColor');node.layer_name='Color';nt.links.new(node.outputs[0],bs.inputs['Base Color'])
 bs.inputs['Metallic'].default_value=.52 if o.name!='Brocade' else .08
 o.data.materials.clear();o.data.materials.append(m)
with b.data.libraries.load(str(base/'Cathedral/Hall.blend')) as (src,dst):dst.objects=['Nave','Choir','Rose','Floor','Lights']
for ob in dst.objects:
 s.collection.objects.link(ob);ob.location.y-=2.75
 for mat in ob.data.materials:
  if mat.get("shaded"):continue
  mat["shaded"]=True
  rgb=tuple(mat.diffuse_color[:3])
  mat.use_nodes=True;bs=mat.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(*[u*u*.44 for u in rgb],1)
  bs.inputs["Roughness"].default_value=.29 if mat.name in ["Bronze","Marble"] else .64
  if mat.name in ['Fire','Stained glass']:
   bs.inputs['Emission Color'].default_value=(1,.49,.12,1) if mat.name=='Fire' else (.29,.36,.6,1)
   bs.inputs['Emission Strength'].default_value=4 if mat.name=='Fire' else .48
def place(label,center,x,y,uv0,uv1,opacity,emission):
 mesh=b.data.meshes.new(label)
 mesh.from_pydata([V(center)+V(x)*a+V(y)*c for a,c in [(-1,-1),(1,-1),(1,1),(-1,1)]],[],[(0,1,2,3)])
 uv=mesh.uv_layers.new()
 for l,p in zip(uv.data,[(uv0[0],uv0[1]),(uv1[0],uv0[1]),(uv1[0],uv1[1]),(uv0[0],uv1[1])]):l.uv=p
 o=b.data.objects.new(label,mesh);s.collection.objects.link(o);o.visible_shadow=False
 m=b.data.materials.new(label);mesh.materials.append(m);m.use_nodes=True;nt=m.node_tree
 tex=nt.nodes.new('ShaderNodeTexImage');tex.image=b.data.images.load(str(base/'Build/CombatArt/Parish.png'),check_existing=True)
 mul=nt.nodes.new('ShaderNodeMath');mul.operation='MULTIPLY';mul.inputs[1].default_value=opacity;nt.links.new(tex.outputs[1],mul.inputs[0])
 mix=nt.nodes.new('ShaderNodeMixShader');nt.links.new(mul.outputs[0],mix.inputs[0])
 nt.links.new(nt.nodes.new('ShaderNodeBsdfTransparent').outputs[0],mix.inputs[1])
 e=nt.nodes.new('ShaderNodeEmission');e.inputs[1].default_value=emission;nt.links.new(tex.outputs[0],e.inputs[0]);nt.links.new(e.outputs[0],mix.inputs[2]);nt.links.new(mix.outputs[0],nt.nodes.get('Material Output').inputs[0])
for side in (-1,1):
 start=0 if side<0 else .5
 place('Pinion',(side*2.89,.55,3.03),(2.17,0,0),(0,.42,2.35),(start,.5),(start+.5,1),.82,1.18)
place('Tracery',(-1,-1,.08),(1.82,0,0),(0,1.82,0),(0,0),(.5,.5),.79,1.65)
for x in [-2.84,2.84]:
 for y in [-1.75,3.25,8.25]:
  b.ops.object.light_add(type="POINT",location=(x,y,2.7));p=b.context.object.data
  p.energy=102;p.color=(1,.39,.12);p.shadow_soft_size=.35
for pos,power,size,col in [((-3,-4,6),740,4,(1,.8,.59)),((4,-2,4),440,3,(.52,.72,1)),((2,2,4),590,2,(1,.51,.25)),((-3,1,2),340,2,(.31,.68,1))]:
 b.ops.object.light_add(type='AREA',location=pos);l=b.context.object;l.data.energy=power;l.data.size=size;l.data.color=col
 l.rotation_euler=(V((0,0,1.65))-l.location).to_track_quat('-Z','Y').to_euler()
b.ops.object.camera_add(location=(.9,-9.5,4.3));s.camera=b.context.object;s.camera.data.lens=30
s.camera.rotation_euler=(V((0,0,2.34))-s.camera.location).to_track_quat('-Z','Y').to_euler()
s.render.filepath=str(base/'Build/CombatArt/Scale.png');b.ops.render.render(write_still=True)
