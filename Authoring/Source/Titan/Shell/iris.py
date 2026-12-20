"""Blender 5.3, -P iris.py -- [publish]. The near eye and spectacle frame."""
import bpy as b, math,random,sys
from math import *
from pathlib import Path
from mathutils import Vector
d=Path(__file__).parent
b.ops.wm.read_factory_settings(use_empty=True)
b.context.preferences.filepaths.save_version=0
S=b.context.scene
v=[];f=[];colors=[];lid=[]
ink=(.009,.013,.016);jade=(.041,.17,.117)
def ring(x,z,y,profile,n=128,shape=0,blink=False):
    start=len(v)
    for j,(r,h,t,c) in enumerate(profile):
        for i in range(n):
            a=tau*i/n
            u=cos(a);w=sin(a)
            X=x+r*u;Z=z+h*w*(1-shape*abs(u)**2)+.09*X
            v.append((X,y+t,Z))
            colors.append((c(a) if callable(c) else c)+(1,))
            lid.append(blink)
            if j:
                k=start+(j-1)*n+i;l=start+(j-1)*n+(i+1)%n
                f.append((k,k+n,l+n,l))
def veins(a):
    t=.48+.28*sin(93*a)+.17*cos(161*a)+.09*sin(321*a)
    return (.093+.39*t,.135+.36*t,.045+.098*t)
ring(0,0,0,[(.001,.001,2.4,ink),(3,3,2.35,ink),(3.34,3.34,2.29,(.61,.43,.081)),(4.2,4.2,2.17,veins),(5.41,5.41,1.9,veins),(5.66,5.66,1.85,ink),(6.12,6.12,.72,(.52,.58,.45)),(11,7.5,.1,(.38,.44,.36)),(20,9,-1,(.12,.15,.11))],384,0,True)
for x,z,r in [(-2,1.6,.68),(-3.25,.92,.22),(1.1,-2.4,.18)]:
    ring(x,z,2.6,[(.001,.001,0,(1,1,.85)),(r,r,0,(.72,.86,.78))],32,0,True)
# Keep the orbital tissue entirely inside the forged rim. Use the outer
# rim to tuck into the cheek instead of a separate floating patch of skin.
socket=len(v)
ring(0,0,0,[(15,5.4,2.75,ink),(15.45,6,2.86,ink),(16.55,6.9,2.61,jade),(17.8,8,1.7,(.019,.067,.055)),(19,8.44,1.66,jade),(20.3,9.9,1.51,(.034,.11,.085))],96,.49)
for i in range(socket,len(v)):
    a=tau*((i-socket)%96)/96
    k=(i-socket)//96
    x,y,z=v[i]
    t=max(0,(k-1)/4)
    xx=20.3*copysign(abs(cos(a))**.31,cos(a))
    zz=9.9*copysign(abs(sin(a))**.31,sin(a))+.09*xx
    v[i]=(x*(1-t)+xx*t,y,(z-.42*max(0,z-.09*x))*(1-t)+zz*t)
# Forged rectangular spectacles with a bevel on both edges.
start=len(v)
for r,h,y,c in [(19.5,9,1.4,ink),(19.5,9,3.24,ink),(19.86,9.36,3.63,(.07,.07,.063)),(21,10.64,3.62,ink),(21.27,10.98,3.26,(.059,.051,.047)),(21.27,10.98,.5,ink)]:
    for i in range(96):
        a=tau*i/96
        x=r*copysign(abs(cos(a))**.31,cos(a));z=h*copysign(abs(sin(a))**.31,sin(a))
        if len(v)>=start+96:
            k=len(v)-96;l=k+1 if i<95 else k-95
            f.append((k,k+96,l+96,l))
        v.append((x,y,z+.09*x));colors.append(c+(1,));lid.append(False)
for i in range(96):
    a=tau*i/96
    x=21.27*copysign(abs(cos(a))**.31,cos(a))
    z=10.98*copysign(abs(sin(a))**.31,sin(a))
    k=len(v)-96;l=k+1 if i<95 else k-95
    f.append((k,k+96,l+96,l))
    v.append((x,-5,z+.09*x));colors.append(ink+(1,));lid.append(False)
m=b.data.meshes.new('Oculus');m.from_pydata(v,[],[face[::-1] for face in f]);assert not m.validate()
C=m.color_attributes.new(name='Iris',type='FLOAT_COLOR',domain='POINT')
for i,c in enumerate(colors):C.data[i].color=c
o=b.data.objects.new('Oculus',m);S.collection.objects.link(o)
mat=b.data.materials.new('Oculus');mat.use_nodes=True
node=mat.node_tree.nodes.new('ShaderNodeVertexColor');node.layer_name='Iris'
mat.node_tree.links.new(node.outputs[0],mat.node_tree.nodes.get('Principled BSDF').inputs[0]);m.materials.append(mat)
o.shape_key_add(name='Basis')
for key in ('Flinch','Focus'):
    k=o.shape_key_add(name=key,from_mix=False);k.value=0
    for i,(x,y,z) in enumerate(v):
        if lid[i] and key=='Focus':k.data[i].co.x+=1.19*max(0,min(1,(14-abs(x))/8))
        if key=='Flinch' and abs(x)<18 and abs(z-.09*x)<9:
            k.data[i].co.z=.09*x+(z-.09*x)*(.06+.94*max(0,(abs(z-.09*x)-6)/3))
b.context.view_layer.objects.active=o
o.select_set(True)
print(len(v),len(f),o.dimensions[:])
if 'publish' in sys.argv:
    b.ops.export_scene.fbx(filepath=str(d.parents[3]/'Assets/ChudSelect/Resources/Titan/Oculus.fbx'),axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',object_types={'MESH'},use_mesh_modifiers=False,bake_anim=False,colors_type='LINEAR')
b.ops.object.camera_add(location=(0,54,0));cam=S.camera=b.context.object
cam.rotation_euler=(Vector((0,0,0))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.lens=36
b.ops.object.light_add(type='AREA',location=(9,26,15));b.context.object.data.energy=22000;b.context.object.data.size=20
S.render.engine='CYCLES';S.cycles.samples=4;S.render.resolution_x=700;S.render.resolution_y=360;S.render.resolution_percentage=100
S.render.filepath=str(d/'Gaze.png')
b.ops.wm.save_as_mainfile(filepath=str(d/'Oculus.blend'))
b.ops.render.render(write_still=True)

