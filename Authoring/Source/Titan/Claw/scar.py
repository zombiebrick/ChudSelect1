"""Run in Blender 5.3 with -- publish after inspecting Crown.png."""
import bpy as b, random,math,sys
from math import *
from pathlib import Path
from mathutils import Vector as V
d=Path(__file__).parent
b.ops.wm.read_factory_settings(use_empty=True)
b.context.preferences.filepaths.save_version=0
S=b.context.scene
random.seed(431)
R=random.uniform
def mesh(name,points,faces,col):
    m=b.data.meshes.new(name);m.from_pydata(points,[],faces)
    assert not m.validate()
    o=b.data.objects.new(name,m);S.collection.objects.link(o)
    mat=b.data.materials.new(name);mat.diffuse_color=(*col,1);m.materials.append(mat)
    print(name,len(points),len(faces))
v=[];f=[]
for i in range(94):
    a=i*2.399963;u=V((cos(a),sin(a),0));e=V((-u.y,u.x,0))
    r=R(1.4,3.6);size=R(.12,.63)*(1 if i<53 else .44)
    rise=R(.46,1.63)*size
    base=len(v)
    for z,shift,w in [(-.4,0,1),(.05,0,1),(rise,.45,.78),(rise+.07,.46,.59)]:
        for j in range(5):
            t=j*tau/5
            v.append((r+size*(shift+w*cos(t)))*u+e*w*size*sin(t)*.72+V((0,0,z+size*cos(t+2)*.35)))
    for j in range(15):
        k=base+j;l=k+1 if j%5!=4 else k-4
        f.append((k,l,l+5,k+5))
    f.append(tuple(range(base+15,base+20)))
mesh('Ashlar',v,f,(.245,.172,.105))
v=[];f=[]
for i in range(33):
    a=i*2.399963
    for j in range(10):
        a+=R(-.088,.088)
        u=V((cos(a),sin(a),0));e=V((-u.y,u.x,0))
        p=u*(.4+j*.47)+V((0,0,.088))
        w=.052*(1-j*.11)
        v.extend([p-e*w,p+e*w])
        if j:
            k=len(v)-4;f.append((k,k+2,k+3,k+1))
mesh('Votive',v,f,(1,.73,.02))
if 'publish' in sys.argv:
    b.ops.export_scene.fbx(filepath=str(d.parents[3]/'Assets/ChudSelect/Resources/Titan/Fault.fbx'),axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',object_types={'MESH'},bake_anim=False)
b.ops.object.camera_add(location=(0,10,6));cam=S.camera=b.context.object
cam.rotation_euler=(-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.lens=35
b.ops.object.light_add(type='SUN',location=(0,0,4));b.context.object.data.energy=3
S.render.engine='CYCLES';S.cycles.samples=3;S.render.resolution_x=580;S.render.resolution_y=315;S.render.resolution_percentage=100
S.render.filepath=str(d/'Crown.png')
b.ops.wm.save_as_mainfile(filepath=str(d/'Fault.blend'))
b.ops.render.render(write_still=True)
