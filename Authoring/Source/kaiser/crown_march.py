"""Author Crick's circling reliquary and export a static coloured mesh."""
import bpy, math, struct
from pathlib import Path
from math import sin, cos, pi
from mathutils import Vector
src=Path(__file__).resolve().parent
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
v=[]; faces=[]; colors=[]
ivory=(.84,.98,1,.86); lapis=(.025,.16,.38,.56)
gold=(1,.67,.23,.89); bronze=(.5,.22,.03,.6)
ice=(.18,.72,1,.77); clear=(.04,.32,.65,0)
def p(a,r,h): return (cos(a)*r,sin(a)*r,h)
def panel(verts,paint):
    n=len(v); v.extend(verts)
    faces.append(tuple(range(n,n+len(verts))))
    colors.extend(paint if isinstance(paint,list) else [paint]*len(verts))
def band(a,b,r,s,h,k,c,d,n):
    for j in range(n):
        x=a+(b-a)*j/n;y=a+(b-a)*(j+1)/n
        panel([p(x,r,h),p(y,r,h),p(y,s,k),p(x,s,k)],[c,c,d,d])
# A soft pool and two thin rails leave room for attack warnings.
band(0,2*pi,2.76,4.46,.07,.075,clear,(.07,.38,.86,.18),120)
band(0,2*pi,4.46,4.5,.075,.085,ice,ivory,120)
band(0,2*pi,4.5,4.42,.085,.42,(.09,.44,1,.25),clear,120)
for i in range(12):
    a=i*pi/6
    band(a+.054,a+.4696,4.12,4.155,.08,.08,bronze,gold,12)
    # Flanking tracery, gold spurs and alternating ice lancets.
    for hand in [-1,1]:
        for j in range(3):
            u=a+hand*(.051+j*.055)
            panel([p(u,4.43,.10),p(u+.052*hand,4.37,.12),
                   p(u+.087*hand,4.45,.38-j*.083),p(u+.024*hand,4.47,.21-j*.044)],
                  [lapis,lapis,ivory,ice])
        panel([p(a,4.31,.128),p(a+hand*.026,4.18,.14),p(a,3.66,.09)],
              [gold,bronze if hand<0 else ivory,ice])
    h=.96 if i%3==0 else .62
    for j,(r,w,tip,tone,shade) in enumerate([(4.41,.049,h,gold,bronze),(4.4,.033,h*.83,ivory,ice)]):
        low=p(a,r,.08+.06*j); high=p(a,r,tip)
        for hand in [-1,1]:
            mid=p(a+hand*w,r,.34*h+.08)
            ridge=p(a,r-.1,.36*h+.09)
            panel([low,mid,ridge],[shade,shade,tone])
            panel([ridge,mid,high],[tone,shade if hand<0 else ice,ivory])
mesh=bpy.data.meshes.new('March • enamel tracery')
mesh.from_pydata(v,[],faces);mesh.update()
assert not mesh.validate()
attr=mesh.color_attributes.new(name='Enamel',type='FLOAT_COLOR',domain='POINT')
for row,c in zip(attr.data,colors): row.color=c
o=bpy.data.objects.new('Crown of Twelve',mesh);scene.collection.objects.link(o)
mat=bpy.data.materials.new('Glacial cloisonne');mat.use_nodes=True
nodes=mat.node_tree.nodes;links=mat.node_tree.links
t=nodes.new('ShaderNodeVertexColor');t.layer_name='Enamel'
emit=nodes.new('ShaderNodeEmission');fade=nodes.new('ShaderNodeBsdfTransparent');mix=nodes.new('ShaderNodeMixShader')
links.new(t.outputs[0],emit.inputs[0]);links.new(t.outputs[1],mix.inputs[0])
links.new(fade.outputs[0],mix.inputs[1]);links.new(emit.outputs[0],mix.inputs[2])
links.new(mix.outputs[0],nodes.get('Material Output').inputs[0]);mesh.materials.append(mat)
scene.world=bpy.data.worlds.new('Midnight');scene.world.color=(.012,.018,.031)
bpy.ops.object.camera_add(location=(0,-13,6.3))
scene.camera=bpy.context.object;scene.camera.rotation_euler=(-scene.camera.location).to_track_quat('-Z','Y').to_euler();scene.camera.data.lens=42
scene.render.engine='CYCLES';scene.cycles.samples=4;scene.cycles.use_denoising=False
scene.render.resolution_x=760;scene.render.resolution_y=390;scene.render.resolution_percentage=100
scene.view_settings.view_transform='Standard'
scene.render.filepath=str(src/'Refined/Crown.png')
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(src/'CrownMarch.blend'))
bpy.ops.render.render(write_still=True)
mesh.calc_loop_triangles()
assert len(v)<65535 and max(math.hypot(x,y) for x,y,z in v)<=4.50001
with (src/'Refined/CrownMarch.bytes').open('wb') as f:
    f.write(struct.pack('<ii',len(v),len(mesh.loop_triangles)*3))
    for (x,y,z),c in zip(v,colors): f.write(struct.pack('<7f',x,z,y,*c))
    for tri in mesh.loop_triangles:
        assert tri.area>1e-7
        f.write(struct.pack('<3H',*tri.vertices))
print('Crown pass',len(v),len(mesh.loop_triangles))
