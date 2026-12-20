"""Scale check of the heavy Warden attack in the original Heartwood studio."""
import bpy as b,pathlib
from mathutils import Matrix,Vector
from math import sin,cos,tau
base=pathlib.Path(__file__).resolve().parents[3]
b.ops.wm.open_mainfile(filepath=str(base/'Authoring/Source/pickle/HeartwoodV2.blend'))
s=b.context.scene
s.frame_set(212)
s.camera.location=(5,-16,9)
s.camera.rotation_euler=(Vector((0,0,1.95))-s.camera.location).to_track_quat('-Z','Y').to_euler()
s.camera.data.ortho_scale=13.6
s.render.resolution_x=960;s.render.resolution_y=540;s.render.resolution_percentage=100
s.cycles.samples=5;s.cycles.use_denoising=True
with b.data.libraries.load(str(base/'Authoring/Source/CombatArt/Relics.blend')) as (src,dst):dst.objects=['Rootbreaker']
root=dst.objects[0]
grain=b.data.images.load(str(base/'Assets/ChudSelect/Champions/pickle/Resources/LeafburstWood.png'))
for m in root.data.materials:
 rgb=tuple(m.diffuse_color[:3])
 m.use_nodes=True;nt=m.node_tree;bs=nt.nodes.get('Principled BSDF')
 tex=nt.nodes.new('ShaderNodeTexImage');tex.image=grain;tex.projection='BOX';tex.projection_blend=.25
 coord=nt.nodes.new('ShaderNodeTexCoord');nt.links.new(coord.outputs['Generated'],tex.inputs[0])
 mix=nt.nodes.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=.74;mix.inputs[1].default_value=(*rgb,1)
 nt.links.new(tex.outputs[0],mix.inputs[2]);nt.links.new(mix.outputs[0],bs.inputs[0])
 if m.name.startswith('Dry edge'):
  bs.inputs['Emission Color'].default_value=(.98,.32,.019,1);bs.inputs['Emission Strength'].default_value=.49
for j in range(16):
 v=sin(19.7*j+1.3);a=j*tau/16+.079*v
 r=6*(.83+.115*v);h=2.43*(.78+.21*cos(7*j));w=.43*1.55
 o=root.copy();s.collection.objects.link(o)
 anchor=.38+.16*v
 run=(1-anchor)*r
 tilt=h*(.38+.13*v)
 o.matrix_world=Matrix(((sin(a)*run,cos(a)*.24*v,cos(a)*w,sin(a)*r*anchor),(-cos(a)*run,sin(a)*.24*v,sin(a)*w,-cos(a)*r*anchor),(-tilt,h*(.87+.17*v),0,-.17),(0,0,0,1)))
s.render.filepath=str(base/'Authoring/Build/CombatArt/Grove.png')
b.ops.render.render(write_still=True)


