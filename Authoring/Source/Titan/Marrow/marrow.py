"""Blender 5.3 -b -P marrow.py -- --publish. Edit the actual paired pincer shapes."""
import bpy as b, numpy as np, pathlib, json, sys
from math import pi
src=pathlib.Path(__file__).resolve().parent
dest=src.parents[3]/'Assets/ChudSelect/Resources/Titan'
b.ops.wm.open_mainfile(filepath=str(src.parent/'Claw/CathedralSweep.blend'))
obj=next(o for o in b.context.scene.objects if o.type=='MESH' and o.data.shape_keys)
me=obj.data
assert me.uv_layers.active and not me.validate()
obj.name='Chuddle exposed tendons'
me.materials.clear()
b.context.preferences.filepaths.save_version=0
# 1k banded muscle atlas, fibres, vein boundaries and pores
n=1024
y,x=np.mgrid[0:n,0:n].astype(np.float32)*2*pi/n
s=np.sin
rng=np.random.default_rng(427)
p=x+.075*s(y*3+x*2)+.04*s(x*7-5*y)
strand=.47+.13*s(p*22+y*4)+.08*s(71*p-y*3)+.085*s(120*p+6*y)+.16*s(4*p+3*y)
vein=np.exp(-120*np.abs(s(4*x+2*y+s(6*x-y*5)+.33*s(16*x+y*7))))
v=np.clip(strand+.31*vein+rng.normal(0,.04,x.shape),0,1)
rgb=np.stack([.35+.64*v,.024+.46*v**2,.11+.23*v,np.ones_like(v)],axis=-1).astype('f')
img=b.data.images.new('Ventricular fibres',width=n,height=n)
img.pixels.foreach_set(rgb.ravel());img.file_format='PNG';img.filepath_raw=str(src/'Systole.png');img.save();img.pack()
mat=b.data.materials.new('Mantle');mat.use_nodes=True
node=mat.node_tree.nodes.new('ShaderNodeTexImage');node.image=img
mapping=mat.node_tree.nodes.new('ShaderNodeMapping')
mapping.inputs['Scale'].default_value=(5,12,1)
uv=mat.node_tree.nodes.new('ShaderNodeTexCoord')
mat.node_tree.links.new(uv.outputs['UV'],mapping.inputs['Vector'])
mat.node_tree.links.new(mapping.outputs['Vector'],node.inputs['Vector'])
bs=mat.node_tree.nodes.get('Principled BSDF')
bs.inputs['Roughness'].default_value=.25
mat.node_tree.links.new(node.outputs[0],bs.inputs[0])
me.materials.append(mat)
b.context.view_layer.objects.active=obj;obj.select_set(True)
me.calc_loop_triangles()
audit=dict(vertices=len(me.vertices),triangles=len(me.loop_triangles),bounds=list(obj.dimensions),shapes=list(me.shape_keys.key_blocks.keys()),atlas=list(img.size))
assert 'Close' in audit['shapes'] and 29<obj.dimensions.x<34 and min(img.size)>=1024
(src/'audit.json').write_text(json.dumps(audit,indent=2))
b.ops.wm.save_as_mainfile(filepath=str(src/'Systole.blend'))
if '--publish' in sys.argv:
    (dest/'SystolePaint.png').write_bytes((src/'Systole.png').read_bytes())
