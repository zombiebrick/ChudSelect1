"""Blender 5.3 -b -P reach.py [-- publish]. Authored chitin with longitudinal deformation stations."""
import bpy as b,bmesh,json,sys,struct
from pathlib import Path
from math import *
from mathutils import Vector
d=Path(__file__).resolve().parent
b.ops.wm.read_factory_settings(use_empty=True)
b.context.preferences.filepaths.save_version=0
s=b.context.scene
N=48
bands=16
verts=[];faces=[];paint=[];tex=[];rows=[]
# Narrow condyles, angled overlap lips and raised carinae. Everything shares its boundary loops.
profile=[(0,.855,.3),(.034,.894,.54),(.067,1.026,1.19),(.109,1.057,1.03),(.225,1.044,.99),(.49,1.027,.97),(.78,.986,.89),(.91,.945,.76),(.98,.865,.48)]
for j in range(bands+1):
    for phase,relief,shade in profile if j<bands else [profile[0]]:
        t=(j+phase)/bands
        x=240*(.39*t+.61*t*t)
        rows.append(x)
        r=4.56+11.2*t+1.12*sin(4*pi*t)+2.1*exp(-((t-.61)/.093)**2)
        for k in range(N):
            a=2*pi*k/N
            crest=max(0,sin(a))**18*max(0,1-abs(phase-.22)*2.8)
            keel=(.02*cos(8*a+j*.45)+.041*sin(5*a+.64*j)+.038*cos(2*a+.21*j))
            scale=r*relief*(1+keel+.25*crest)
            # Use a fraction of the plate length to sweep the back of each lip.
            sweep=(.39+1.22*t)*(.092*sin(3*a)+.13*abs(cos(a))+.052*cos(5*a+.34*j))*15
            verts.append((x+sweep*min(1,x/4,(240-x)/12),cos(a)*scale*.94,sin(a)*scale))
            patina=shade*(.92+.13*cos(a*3+2*j)+.04*cos(a*15+j))
            paint.append((patina*(1.17 if phase==.067 else .92),patina*.96,patina*.84,1))
            tex.append((.0125+.975*k/N,(.024+.952*((phase+j)%2 if j%2==0 else 1-phase))/3))
        if len(rows)>1:
            p=len(verts)-2*N
            for i in range(N):
                q=p+(i+1)%N
                faces.append((p+i,q,q+N,p+i+N))
faces.extend([tuple(reversed(range(N))),tuple(range(len(verts)-N,len(verts)))])
m=b.data.meshes.new('Chela • wrist to shoulder')
m.from_pydata(verts,[],faces);assert not m.validate()
bm=bmesh.new();bm.from_mesh(m)
assert all(e.is_manifold and e.is_contiguous for e in bm.edges) and bm.calc_volume(signed=True)>0
bm.free()
col=m.color_attributes.new(name='Patina',type='FLOAT_COLOR',domain='POINT')
for v,c in zip(col.data,paint):v.color=c
uv=m.uv_layers.new(name='Atlas')
for face in m.polygons:
    face.use_smooth=len(face.vertices)==4
    seam=len(face.vertices)==4 and face.vertices[0]%N==N-1
    for li in face.loop_indices:
        i=m.loops[li].vertex_index
        u,v=tex[i];uv.data[li].uv=(.9875 if seam and i%N==0 else u,v)
m.update()
o=b.data.objects.new('Chuddle • reach',m)
s.collection.objects.link(o)
mat=b.data.materials.new('Tidal jade');m.materials.append(mat);mat.use_nodes=True
tree=mat.node_tree
bs=tree.nodes.get('Principled BSDF')
texNode=tree.nodes.new('ShaderNodeTexImage')
asset=d.parents[3]/'Assets/ChudSelect/Resources/Titan'
texNode.image=b.data.images.load(str(asset/'ClawPaint.png'));texNode.image.pack()
color=tree.nodes.new('ShaderNodeVertexColor');color.layer_name='Patina'
mix=tree.nodes.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=1
tree.links.new(texNode.outputs[0],mix.inputs[1]);tree.links.new(color.outputs[0],mix.inputs[2]);tree.links.new(mix.outputs[0],bs.inputs[0])
def aim(o,p):o.rotation_euler=(Vector(p)-o.location).to_track_quat('-Z','Y').to_euler()
s.world=b.data.worlds.new('Evening');s.world.color=(.32,.29,.34)
b.ops.object.light_add(type='SUN',location=(-5,-2,8));sun=b.context.object;sun.data.energy=4;aim(sun,(0,0,0))
b.ops.object.camera_add(location=(-16,-29,12));s.camera=b.context.object;aim(s.camera,(24,0,-2));s.camera.data.lens=31
s.render.engine='CYCLES';s.cycles.samples=5;s.render.resolution_percentage=100;s.render.resolution_x=780;s.render.resolution_y=380;s.render.filepath=str(d/'Wrist.png')
b.ops.wm.save_as_mainfile(filepath=str(d/'Reach.blend'))
b.ops.render.render(write_still=True)
# Unwrap by one duplicate vertex at the angular seam. Row centres drive parallel transported frames in Unity.
stats=dict(stations=len(rows),sides=N,vertices=len(verts),triangles=len(m.loop_triangles),manifold=True,length=rows[-1])
print(stats);(d/'Reach.json').write_text(json.dumps(stats,indent=2))
if 'publish' in sys.argv:
    with (asset/'Reach.bytes').open('wb') as f:
        f.write(struct.pack('<4sii',b'ARM1',len(rows),N))
        for row,x in enumerate(rows):
            f.write(struct.pack('<f',x))
            for k in range(N+1):
                i=row*N+(k%N);v=m.vertices[i];u,w=tex[i]
                f.write(struct.pack('<11f',v.co.x-x,v.co.y,v.co.z,*v.normal,.9875 if k==N else u,w,*paint[i][:3]))
    assert (asset/'Reach.bytes').stat().st_size==12+len(rows)*(4+44*(N+1))

