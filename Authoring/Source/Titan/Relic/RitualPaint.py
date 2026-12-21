"""Bake 2K base colour into the existing Blender smart UVs without touching FBX GUIDs."""
import bpy as b, sys
from pathlib import Path
base=Path(__file__).resolve().parent
out=base.parents[2]/'Build'/'Reliquary'
out.mkdir(exist_ok=True,parents=True)
# Linear pigments from church brass, blue-black schist and verdigris.
palette={
'Brass':('251810','66401d','cda463','f5da9e'),
'Bronze':('15161a','373126','88603b','cea468'),
'Obsidian':('050811','161923','313942','65645e'),
'Ivory':('59351e','957040','e9ca8b','fff0cf'),
'Jade':('081d1c','0d524a','3fb59a','c9efc7'),
'Votive':('4b1808','994311','e89224','fff3c0')}
def rgb(s):
    return tuple((int(s[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,)
for asset in ('Relic','Reliquary'):
    b.ops.wm.open_mainfile(filepath=str(base/(asset+'.blend')))
    scene=b.context.scene
    scene.render.engine='CYCLES'
    scene.cycles.samples=4
    scene.render.bake.margin=5
    obj=next(o for o in scene.objects if o.type=='MESH')
    b.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    b.context.view_layer.objects.active=obj
    assert len(obj.data.uv_layers)==1
    atlas=b.data.images.new(asset+'Paint',width=2048,height=2048,alpha=False)
    for m in obj.data.materials:
        tree=m.node_tree
        tree.nodes.clear()
        def node(kind,x,y):
            n=tree.nodes.new('ShaderNode'+kind);n.location=x,y;return n
        link=tree.links.new
        xyz=node('TexCoord',-1250,0)
        noise=node('TexNoise',-990,40)
        link(xyz.outputs['Object'],noise.inputs['Vector'])
        noise.inputs['Scale'].default_value=11 if m.name=='Jade' else 26
        noise.inputs['Detail'].default_value=7
        noise.inputs['Roughness'].default_value=.74
        noise.inputs['Distortion'].default_value=1.7 if m.name=='Jade' else .32
        fine=node('TexNoise',-990,-390)
        link(xyz.outputs['Object'],fine.inputs['Vector'])
        fine.inputs['Scale'].default_value=205
        fine.inputs['Detail'].default_value=3
        blend=node('MixRGB',-740,0)
        blend.inputs[0].default_value=.33
        link(noise.outputs['Fac'],blend.inputs[1]);link(fine.outputs['Fac'],blend.inputs[2])
        pigment=node('ValToRGB',-470,0)
        ramp=pigment.color_ramp
        ramp.elements.remove(ramp.elements[1])
        for k,c in enumerate(palette[m.name]):
            p=(.31,.46,.575,.695)[k]
            stop=ramp.elements.new(p) if k else ramp.elements[0]
            stop.position=p;stop.color=rgb(c)
        if m.name in ('Brass','Bronze'):
            ramp.elements.new(.377).color=rgb('235149')
        if m.name=='Jade':
            ramp.elements.new(.492).color=rgb('a6d7ae')
            ramp.elements.new(.505).color=rgb('195448')
        link(blend.outputs[0],pigment.inputs[0])
        cavity=node('AmbientOcclusion',-130,0)
        cavity.samples=6
        cavity.inputs['Distance'].default_value=.088
        link(pigment.outputs[0],cavity.inputs[0])
        emit=node('Emission',110,0)
        link(cavity.outputs[0],emit.inputs[0])
        link(emit.outputs[0],node('OutputMaterial',320,0).inputs[0])
        target=node('TexImage',0,-240)
        target.image=atlas;tree.nodes.active=target
    b.ops.object.bake(type='EMIT')
    atlas.filepath_raw=str(out/(atlas.name+'.png'))
    atlas.file_format='PNG'
    atlas.save()
    print(atlas.name,atlas.size[:],len(obj.data.uv_layers),flush=True)
