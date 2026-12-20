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
# Blender texture bake. Sample the anatomical reference at two independent scales.
ref=b.data.images.load(str(src/'Rose1938.jpg'))
w,h=ref.size
assert (w,h)==(1828,2050)
pixels=np.empty(w*h*4,dtype='f')
ref.pixels.foreach_get(pixels)
density=np.sqrt(np.clip(pixels.reshape(h,w,4)[:,:,0],0,1))
b.data.images.remove(ref)
n=2048
y,x=np.mgrid[0:n,0:n].astype(np.float32)/n
s=np.sin
rng=np.random.default_rng(427)
# A toroidal lattice of locally rotated samples with cosine blending at edges.
def folds(x,y,k,r):
    anchors=rng.uniform(-1,1,(k,k,3)).astype('f')
    a=x*k;b=y*k
    out=np.zeros_like(x)
    for i in range(2):
        for j in range(2):
            u=np.floor(a).astype(np.int32)+i
            v=np.floor(b).astype(np.int32)+j
            du=(a-u).astype('f');dv=(b-v).astype('f')
            p,q,t=anchors[u%k,v%k].transpose(2,0,1)
            cs=np.cos(t*pi);sn=s(t*pi)
            X=(w*.5+p*252+r*(du*cs-dv*sn)).astype(np.int32)
            Y=(h*.5+q*300+r*(du*sn+dv*cs)).astype(np.int32)
            out+=density[Y,X]*.25*(1+np.cos(pi*du))*(1+np.cos(pi*dv))
    return out
a=x*2*pi;c=y*2*pi
warp=.016*s(a*5+c*2)+.005*s(c*8-a*6)
lobe=folds(x+warp,y+.009*s(a*3+c*5),5,332)
fine=folds(y+warp,x,11,295)
hue=folds(x,y,3,290)
phase=(x+warp)*2*pi
grain=.013*s(phase*111+c*32)+.009*s(phase*241-c*44)+rng.normal(0,.014,x.shape)
d=np.clip(.84*lobe+.32*fine+grain-.13,0,1)
cartilage=np.clip((d+.24*hue-.7)*3.9,0,1)**2
rgb=np.stack([.036+.81*d**1.37+.13*d*hue,.003+.097*d**2+.26*cartilage,.013+.14*d*(1-hue)+.13*cartilage,np.ones_like(d)],axis=-1).astype('f')
img=b.data.images.new('Subshell muscle',width=n,height=n)
img.pixels.foreach_set(rgb.ravel());img.file_format='PNG';img.filepath_raw=str(src/'Systole.png');img.save();img.pack()
mat=b.data.materials.new('Mantle');mat.use_nodes=True
node=mat.node_tree.nodes.new('ShaderNodeTexImage');node.image=img
mapping=mat.node_tree.nodes.new('ShaderNodeMapping')
mapping.inputs['Scale'].default_value=(1,3,1)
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
assert 'Close' in audit['shapes'] and 29<obj.dimensions.x<34 and min(img.size)>=2048
(src/'audit.json').write_text(json.dumps(audit,indent=2),newline="\n")
b.ops.wm.save_as_mainfile(filepath=str(src/'Systole.blend'))
if '--publish' in sys.argv:
    (dest/'SystolePaint.png').write_bytes((src/'Systole.png').read_bytes())
