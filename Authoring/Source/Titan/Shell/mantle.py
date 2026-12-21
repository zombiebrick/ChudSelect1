"""Blender 5.3.1 -b --factory-startup --python-exit-code 1 -P mantle.py [-- publish]
The datum is Chuddle's eye bridge. Blender +Y faces the arena, Z is up.
"""
import bpy as b, bmesh, json, sys, shutil
import numpy as np
from math import sin, cos, tau, pi
from mathutils import Vector as V
from pathlib import Path
d=Path(__file__).resolve().parent
out=d.parents[3]/'Assets/ChudSelect/Resources/Titan'
b.ops.wm.read_factory_settings(use_empty=True)
b.context.preferences.filepaths.save_version=0
v=[]; f=[]; ink=[]; tex=[]; parts=[]
# Mineral layers, from blue-black membrane to brass edging, in linear RGB.
gut=(.024,.046,.057); deep=(.038,.119,.126); green=(.074,.235,.219)
aqua=(.123,.348,.287); gold=(.485,.291,.098); horn=(.64,.465,.213)
def shade(c,t):return tuple(min(.98,k*t) for k in c)
def rings(name,rows,n=32):
    start=len(v)
    for j,(col,vertex) in enumerate(rows):
        for k in range(n):
            a=tau*k/n
            v.append(vertex(a))
            c=shade(col,(.92+.064*cos(7*a+j*.32)+.042*sin(17*a-j)+.03*cos(3*a)))
            ink.append((*c,1))
            if j:
                i=start+j*n+k; h=start+j*n+(k+1)%n
                f.append((i-n,h-n,h,i))
                u=k/n; w=(k+1)/n; t=(j-1)/(len(rows)-1); z=j/(len(rows)-1)
                tex.extend(((u,t),(w,t),(w,z),(u,z)))
    for first in (start,len(v)-n):
        centre=sum((V(q) for q in v[first:first+n]),V())/n
        tip=len(v);v.append(centre);ink.append(ink[first])
        for k in range(n):
            f.append((first+k,first+(k+1)%n,tip))
            tex.extend(((k/n,0),((k+1)/n,0),(.5,.5)))
    parts.append(name)
def dome(name,x,y,z,w,h,r,c,drop=0,angle=0,n=40):
    rows=[]
    for j,(a,u,col) in enumerate([(-1,.1,gut),(-.86,.57,deep),(-.72,.82,gold),(-.61,.96,aqua),(-.42,1,c),(0,.99,c),(.56,.84,c),(.84,.53,green),(1,.09,deep)]):
        def point(t,a=a,u=u):
            edge=1+.04*sin(7*t)+.02*cos(14*t)
            X=w*u*cos(t)*edge
            Z=r*a-drop*(1-abs(cos(t))**.72)*u
            return x+X*cos(angle)-Z*sin(angle),y+h*u*sin(t),z+Z*cos(angle)+X*sin(angle)
        rows.append((col,point))
    rings(name,rows,n)
def segment(name,A,B,r,h,c=green,n=18,tip=False):
    a=V(A);axis=V(B)-a
    right=axis.cross(V((0,1,0))).normalized()
    up=axis.normalized().cross(right)
    rows=[]
    for t,bump,col in [(0,.68,gut),(.06,.94,deep),(.1,1.12,aqua),(.15,1,c),(.27,1.02,c),(.6,1,c),(.85,.93,green),(.92,1.06,gold),(.96,1,deep),(1,.72,gut)]:
        rad=(r+(h-r)*t)*bump
        def point(q,t=t,rad=rad):
            rib=1+.048*cos(6*q)+.05*sin(3*q)
            return a+axis*t+(right*cos(q)+up*sin(q)*.86)*rad*rib
        rows.append((horn if tip and t>.85 else col,point))
    rings(name,rows,n)
dome('Thorax',0,-35,-75,69,43,63,deep,5,n=72)
dome('Carapace',0,-43,-40,77,44,25,green,10,n=80)
# Overlapping sternites and nested side shields leave dark seams in silhouette.
for i in range(6):
    w=46-3*i
    dome('Sternite',0,5-1.2*i,-35-14*i,w,18-i,11,green if i%2 else aqua,13-i,n=64)
    for s in (-1,1):
        dome('Gill cover',s*(44-i*2),-6,-43-13*i,24,19,12,deep,7,s*.43)
        segment('Costal spine',(s*(54-i*2),-4,-46-i*13),(s*(75-i*3),1,-36-i*14),5,.4,aqua,12,True)
for s in (-1,1):
    dome('Arm socket',s*45,-4,-31,27,24,20,green,10,s*.22)
    for i in range(3):
        segment('Crown',(s*(53+i*6),-18-i*7,-32),(s*(68+i*10),-21-i*6,-6-6*i),7,.25,green,16,True)
    for i in range(4):
        depth=-58+21*i
        a=(s*(54-3*i),depth,-57-13*i)
        k=(s*(125-13*i),depth+4,-19-19*i)
        p=(s*(151-15*i),depth+18,-97-11*i)
        toe=(s*(134-16*i),depth+47,-166-6*i)
        dome('Coxa',*a,19,17,17,deep,n=24)
        segment('Merus',a,k,13-i*.85,8.3-i*.35,green,24)
        dome('Carpus',*k,11,10,12,green,2,s*.2,n=24)
        segment('Knee spur',k,(s*(abs(k[0])+12),depth+7,k[2]+17),6,.3,aqua,14,True)
        segment('Propodus',k,p,9-i*.6,5.8-i*.4,deep,22)
        segment('Dactyl',p,toe,6.6-i*.54,.3,green,18,True)
m=b.data.meshes.new('Mantle')
m.from_pydata(v,[],f);assert not m.validate()
uv=m.uv_layers.new(name='Enamel')
uv.data.foreach_set('uv',np.array(tex,dtype='f').ravel())
paint=m.color_attributes.new(name='Chitin',type='FLOAT_COLOR',domain='POINT')
paint.data.foreach_set('color',np.array(ink,dtype='f').ravel())
bm=bmesh.new();bm.from_mesh(m)
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
assert all(e.is_manifold and e.is_contiguous for e in bm.edges)
assert min(q.calc_area() for q in bm.faces)>1e-7
bm.to_mesh(m); bm.free()
for p in m.polygons:p.use_smooth=len(p.vertices)==4
m.update()
o=b.data.objects.new('Mantle',m);sc=b.context.scene;sc.collection.objects.link(o)
# A periodic chitin atlas of growth lines, mica and fine scratches.
N=512
rng=np.random.default_rng(313)
y,x=np.mgrid[:N,:N]/N
def noise(size):
    q=rng.uniform(-1,1,(size,size))
    u=x*size;w=y*size;i=u.astype(int);j=w.astype(int)
    a=u-i;z=w-j;a=a*a*(3-2*a);z=z*z*(3-2*z)
    def row(k):return q[k,i]*(1-a)+q[k,(i+1)%size]*a
    return row(j)*(1-z)+row((j+1)%size)*z
grain=noise(17)+noise(38)*.47+noise(84)*.22
bands=np.sin(tau*(15*y+.17*grain+.4*np.sin(tau*3*x)))
field=np.clip(.5+.123*grain+.065*bands+.046*noise(200)+.19*(bands>.96),.12,.92)
img=b.data.images.new('MantlePaint',width=N,height=N,alpha=False,float_buffer=True)
img.pixels.foreach_set(np.stack((field,field,field,np.ones_like(field)),axis=-1).astype('f').ravel())
img.filepath_raw=str(d/'MantlePaint.png');img.file_format='PNG';img.save();img.pack()
mat=b.data.materials.new('Jade');mat.use_nodes=True;m.materials.append(mat)
nodes=mat.node_tree.nodes;links=mat.node_tree.links
vc=nodes.new('ShaderNodeVertexColor');vc.layer_name='Chitin'
tx=nodes.new('ShaderNodeTexImage');tx.image=img
mix=nodes.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=1
links.new(vc.outputs[0],mix.inputs[1]);links.new(tx.outputs[0],mix.inputs[2])
bs=nodes.get('Principled BSDF');links.new(mix.outputs[0],bs.inputs[0]);bs.inputs['Metallic'].default_value=.24
sc.world=b.data.worlds.new('Dusk');sc.world.color=(.34,.43,.52)
b.ops.object.light_add(type='SUN',rotation=(.58,-.65,-.53));b.context.object.data.energy=4.5
b.ops.object.camera_add(location=(0,455,-185));cam=sc.camera=b.context.object
cam.rotation_euler=(V((0,0,-76))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.lens=42
b.ops.object.light_add(type='SUN',rotation=(-1.84,.4,.49));b.context.object.data.energy=2.1
sc.render.engine='CYCLES';sc.cycles.samples=3;sc.cycles.max_bounces=2
sc.render.resolution_x=1080;sc.render.resolution_y=640;sc.render.resolution_percentage=100
sc.render.filepath=str(d/'Mantle.png')
b.ops.object.select_all(action='DESELECT');o.select_set(True);b.context.view_layer.objects.active=o
audit=dict(vertices=len(m.vertices),triangles=len(m.loop_triangles),parts=len(parts),manifold=True,walking_legs=parts.count('Dactyl'),bounds=[list(a) for a in o.bound_box],materials=[mat.name],uv=m.uv_layers[0].name,texture=list(img.size))
assert audit['walking_legs']==8 and audit['triangles']<65000 and len(m.color_attributes)==1
print(audit);(d/'Mantle.json').write_text(json.dumps(audit,indent=2))
b.ops.wm.save_as_mainfile(filepath=str(d/'Mantle.blend'),compress=True)
if 'publish' in sys.argv:
    b.ops.export_scene.fbx(filepath=str(out/'Mantle.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,use_mesh_modifiers=False,colors_type='LINEAR',path_mode='STRIP')
    shutil.copyfile(d/'MantlePaint.png',out/'MantlePaint.png')
else:b.ops.render.render(write_still=True)


