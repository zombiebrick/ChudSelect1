"""Render the court at the chase angle, then a low architectural plate. No export."""
import bpy,sys,random
from pathlib import Path
from math import *
from mathutils import Vector
here=Path(__file__).resolve().parent
scene=bpy.context.scene
rng=random.Random(322)
R=rng.uniform
pick=rng.choice
up=Vector((0,0,1))
def xy(a,r,z=0): return Vector((r*cos(a),r*sin(a),z))
flames=[xy(i*pi/4+.24,21.93) for i in range(8)]
V=[];F=[];C=[]
def color(c):return tuple(int(c[i:i+2],16)/255 for i in (0,2,4))+(1,)
def polygon(ids,c):
    F.append(tuple(ids))
    C.extend([color(c)]*len(ids))
src=(here/'grove.py').read_text()
exec(src[src.index('def finish'):src.index('# Inner walkable')])
src=(here/'render.py').read_text()
exec(src[src.index('with bpy.data.libraries'):src.index("shoot('garden'")])
n=world.nodes
link=world.links.new
add.inputs[1].default_value=-.26
add.inputs[2].default_value=.14
add.inputs[0].default_value=.21
# Opaque foreground, airy sky and a sun halo through the clouds.
bias=n.new('ShaderNodeMath')
bias.operation='SUBTRACT'
bias.inputs[1].default_value=.22
link(add.outputs[0],bias.inputs[0])
link(bias.outputs[0],ramp.inputs[0])
direction=n.new('ShaderNodeVectorMath')
direction.operation='DOT_PRODUCT'
direction.inputs[1].default_value=Vector((.478,1,.46)).normalized()
link(coords.outputs['Normal'],direction.inputs[0])
hot=n.new('ShaderNodeMath')
hot.operation='POWER'
hot.use_clamp=True
hot.inputs[1].default_value=34
link(direction.outputs[1],hot.inputs[0])
sunbeam=n.new('ShaderNodeMixRGB')
sunbeam.blend_type='ADD'
sunbeam.inputs[2].default_value=(3.2,1.4,.46,1)
link(hot.outputs[0],sunbeam.inputs[0])
link(ramp.outputs[0],sunbeam.inputs[1])
link(sunbeam.outputs[0],n.get('Background').inputs[0])
for m in bpy.data.materials:
    if m.name=='Meadow':
        m.node_tree.nodes.get('Principled BSDF').inputs['Roughness'].default_value=.73
with bpy.data.libraries.load(str(here.parents[1]/'Flow.blend'),link=False) as (lib,items):
    items.objects=['Daniel','Rig']
for obj in items.objects:scene.collection.objects.link(obj)
rig=bpy.data.objects['Rig']
rig.rotation_euler.z=pi
scene.frame_set(5)
# Keep the foreground subject clear of the practice shield.
rig.location.x=-.69
scene.view_settings.look='AgX - Medium High Contrast'
# Side view of the nave against sunset for visual inspection.
if '--full' in sys.argv:
    scene.render.resolution_x=3840
    scene.render.resolution_y=2160
    scene.cycles.samples=7
    shoot('Court4K',(2.2,-8.6,1.92),(7.5,28,8.3),20.8)
else:
    shoot('court',(2.2,-8.6,1.92),(7.5,28,8.3),20.8)
    shoot('chase',(1.38,-7.98,3.16),(.44,0,1.75),19.45)
