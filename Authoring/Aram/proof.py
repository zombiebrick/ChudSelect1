"""Open Authoring/Source/Aram/Parish.blend in background and run -P Authoring/Aram/proof.py."""
from pathlib import Path
from mathutils import Vector
import bpy
here=Path(__file__).resolve().parent
scene=bpy.context.scene
scene.world=bpy.data.worlds.new('Dusk')
scene.world.use_nodes=True
scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.33,.43,.61,1)
for mat in bpy.data.materials:
    if not mat.use_nodes or mat.name.startswith('Canopy'):continue
    tree=mat.node_tree
    bs=tree.nodes.get('Principled BSDF')
    if not bs:continue
    if mat.name in ('Brick','Paving'):
        # Preview only, approximates Unity world-space running bond.
        road=mat.name=='Paving'
        coord=tree.nodes.new('ShaderNodeTexCoord')
        separate=tree.nodes.new('ShaderNodeSeparateXYZ')
        tree.links.new(coord.outputs['Object'],separate.inputs[0])
        tex=tree.nodes.new('ShaderNodeTexBrick')
        if road:
            tree.links.new(coord.outputs['Object'],tex.inputs[0])
        else:
            add=tree.nodes.new('ShaderNodeMath')
            add.operation='ADD'
            tree.links.new(separate.outputs[0],add.inputs[0]);tree.links.new(separate.outputs[1],add.inputs[1])
            combine=tree.nodes.new('ShaderNodeCombineXYZ')
            tree.links.new(add.outputs[0],combine.inputs[0]);tree.links.new(separate.outputs[2],combine.inputs[1])
            tree.links.new(combine.outputs[0],tex.inputs[0])
        tex.inputs['Scale'].default_value=1.0
        tex.inputs['Brick Width'].default_value=1.44 if road else .43
        tex.inputs['Row Height'].default_value=.89 if road else .173
        tex.inputs['Mortar Size'].default_value=.016 if road else .009
        tex.inputs['Color1'].default_value=(1,1,1,1)
        tex.inputs['Color2'].default_value=(.51,.53,.54,1)
        tex.inputs['Mortar'].default_value=(.23,.24,.26,1)
        mix=tree.nodes.new('ShaderNodeMixRGB')
        mix.blend_type='MULTIPLY'
        mix.inputs[0].default_value=1
        tree.links.new(bs.inputs['Base Color'].links[0].from_socket,mix.inputs[1])
        tree.links.new(tex.outputs[0],mix.inputs[2])
        tree.links.new(mix.outputs[0],bs.inputs['Base Color'])
    if mat.name.startswith('Sash'):
        tree.links.new(bs.inputs['Base Color'].links[0].from_socket,bs.inputs['Emission Color'])
        bs.inputs['Emission Strength'].default_value=3
    camera=tree.nodes.new('ShaderNodeCameraData')
    strength=tree.nodes.new('ShaderNodeMapRange')
    strength.inputs[1].default_value=8
    strength.inputs[2].default_value=105
    strength.inputs[4].default_value=.88
    tree.links.new(camera.outputs['View Distance'],strength.inputs[0])
    mix=tree.nodes.new('ShaderNodeMixShader')
    glow=tree.nodes.new('ShaderNodeEmission')
    glow.inputs[0].default_value=(.36,.37,.48,1)
    tree.links.new(strength.outputs[0],mix.inputs[0])
    tree.links.new(bs.outputs[0],mix.inputs[1])
    tree.links.new(glow.outputs[0],mix.inputs[2])
    tree.links.new(mix.outputs[0],tree.nodes['Material Output'].inputs[0])
bpy.ops.object.light_add(type='SUN',rotation=(-1.13,.24,.12))
sun=bpy.context.object.data
sun.energy=4.6
sun.color=(1,.73,.46)
sun.angle=.09
bpy.ops.object.camera_add()
cam=scene.camera=bpy.context.object
scene.render.engine='CYCLES'
scene.cycles.samples=3
scene.cycles.transparent_max_bounces=48
scene.cycles.max_bounces=2
scene.cycles.use_denoising=True
scene.render.resolution_x=840
scene.render.resolution_y=468
scene.render.resolution_percentage=100
cam.data.lens=21
for tag,p,q in [('doctor',(3.05,98.55,2.72),(5,101,2.39)),('mycelium',(-3,-93,2.8),(-5,-102,3.15)),('crow',(2,93,3),(5,101,3)),('cap',(-5,-98,2.37),(-5,-101.3,2.32)),('coroner',(5,98,2.4),(5,101.3,2.1)),('woods',(3,-67,3),(13,-53,5)),('ruins',(3,31,2.4),(15,37,3.5)),('cottages',(5,50,2.6),(14,57,3.1)),('passage',(9,51,1.8),(20,51,3.3)),('houses',(-6,69,2.6),(-15,77,2.8)),('city',(0,56,4),(5,83,7)),('nature',(2,-34,4),(-6,-56,7)),('square',(0,-14,6),(13,12,7))]:
    cam.data.lens=31 if tag in ('doctor','coroner') else (43 if tag=='cap' else 21)
    cam.location=p
    cam.rotation_euler=(Vector(q)-Vector(p)).to_track_quat('-Z','Y').to_euler()
    scene.render.filepath=str(here/(tag+'.png'))
    bpy.ops.render.render(write_still=True)






