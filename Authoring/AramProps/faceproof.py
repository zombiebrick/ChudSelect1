"""Check the ChuddleJade bind-space projection in Blender, without modifying the rig."""
import bpy
from pathlib import Path
from mathutils import Vector as V
here=Path(__file__).resolve().parent
bpy.ops.wm.open_mainfile(filepath=str(here.parent/'Source/AramProps/Chuddle3.blend'))
ob=next(o for o in bpy.context.scene.objects if o.type=='MESH')
m=ob.data
uv=m.uv_layers.new()
alpha=m.attributes.new('Coverage','FLOAT','POINT')
def inv(a,b,x):return min(1,max(0,(x-a)/(b-a)))
def lerp(a,b,t):return a+(b-a)*t
def mapUV(p):
    x,h,z=p.x,p.z,-p.y
    w=abs(x)
    dx=(46 if x<0 else 26)*min(1,w/.045)+(145 if x<0 else 88)*max(0,w-.045)/.273
    u=314+(-1 if x<0 else 1)*lerp(dx,w*(606 if x<0 else 457),inv(.84,.63,h))
    v=(lerp(462,371,inv(.37,.62,h)) if h<.62 else lerp(371,291,inv(.62,.74,h)) if h<.74 else lerp(291,171,inv(.74,.915,h)) if h<.915 else lerp(171,12,inv(.915,1.207,h)))-x*80
    mask=inv(.648,.797,z)*inv(.399,.316,w)*inv(.398,.473,h)*inv(1.212,1.103,h)
    if x>0:mask*=inv(.36,.282,x)
    return ((353+253*u/512)/664,1-(223+253*v/512)/659),mask
for l in m.loops:
    v=m.vertices[l.vertex_index]
    pos,t=mapUV(v.co)
    uv.data[l.index].uv=pos
    alpha.data[v.index].value=t*t*(3-2*t)
tree=m.materials[0].node_tree
n=tree.nodes.new('ShaderNodeTexImage')
n.image=bpy.data.images.load(str(here.parents[1]/'Assets/ChudSelect/Frontend/Match/Resources/AramProps/ChuddleFace.png'))
mask=tree.nodes.new('ShaderNodeAttribute');mask.attribute_name='Coverage'
vc=next(x for x in tree.nodes if x.type=='VERTEX_COLOR')
bs=tree.nodes.get('Principled BSDF')
face=tree.nodes.new('ShaderNodeEmission');tree.links.new(n.outputs[0],face.inputs[0])
mix=tree.nodes.new('ShaderNodeMixShader')
tree.links.new(mask.outputs['Fac'],mix.inputs[0])
tree.links.new(bs.outputs[0],mix.inputs[1]);tree.links.new(face.outputs[0],mix.inputs[2])
tree.links.new(mix.outputs[0],tree.nodes.get('Material Output').inputs[0])
sc=bpy.context.scene;sc.world=bpy.data.worlds.new('Dusk');sc.world.color=(.22,.31,.42)
bpy.ops.object.light_add(type='SUN',rotation=(.7,-.49,-.3))
bpy.context.object.data.energy=3.4
bpy.ops.object.camera_add(location=(-3.09,-7.2,3.05))
cam=sc.camera=bpy.context.object
cam.rotation_euler=(V((0,0,.78))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO';cam.data.ortho_scale=2.76
sc.render.engine='CYCLES';sc.cycles.samples=4;sc.cycles.max_bounces=2
sc.render.resolution_x=756;sc.render.resolution_y=630
sc.render.filepath=str(here/'ChuddleFaceProof.png')
bpy.ops.render.render(write_still=True)
