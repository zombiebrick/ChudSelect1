"""Build the Leafburst thorn thicket in Blender. Preview by default, --publish stages the audited mesh for Unity."""
import bpy, struct, sys, shutil
from pathlib import Path
from math import sin, cos, pi
from mathutils import Vector as V
project=Path(__file__).resolve().parents[3]
src=project/'Authoring/Source/pickle/LeafburstBriars.blend'
out=project/'Authoring/Build/pickle'
out.mkdir(parents=True,exist_ok=True)
dest=project/'Assets/ChudSelect/Champions/pickle/Resources/Leafburst.bytes'
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.unit_settings.system='METRIC'
mats=[]
for name,color in [('Bark',(.095,.051,.026)),('Russet',(.24,.092,.031)),('Dry edge',(.47,.23,.061)),('Thorn',(.15,.087,.045))]:
    m=bpy.data.materials.new(name)
    m.diffuse_color=(*color,1)
    mats.append(m)
verts=[]; faces=[]; inks=[]
up=V((0,0,1))
def radial(a): return V((cos(a),sin(a),0))
def quad(n,w,ink):
    faces.extend([(n-w-1,n-w,n),(n-w-1,n,n-1)])
    inks.extend([ink,ink])
def stem(spine,width):
    for i,p in enumerate(spine):
        axis=(spine[min(len(spine)-1,i+1)]-spine[max(i-1,0)]).normalized()
        side=axis.cross(V((1,0,0))).normalized()
        cross=side.cross(axis)
        for j in range(6):
            a=j*2*pi/5
            n=len(verts)
            verts.append(p+width*(1-.62*i/(len(spine)-1))*(side*cos(a)+cross*sin(a)))
            if i and j: quad(n,6,0)
def leaf(p,axis,side,w,lift,ink):
    # Two planes fold off the raised midrib. Curl the tip toward the light.
    for i in range(5):
        t=i/4
        span=w*(.018+sin(t*pi)**.8)
        middle=p+axis*t+up*(lift*sin(2.7*t))
        for j in [-1,0,1]:
            n=len(verts)
            verts.append(middle+span*(side*j+up*(.32 if j==0 else -.14)))
            if i and j!=-1: quad(n,3,ink+(1 if j and ink ==1 else 0))
def thorn(p,direction):
    a=direction.normalized()
    side=a.cross(up).normalized()
    offset=a.cross(side)
    n=len(verts)
    for j in range(4):
        verts.append(p+.029*(side*cos(j*pi/2)+offset*sin(j*pi/2)))
    verts.append(p+direction)
    for j in range(4):
        faces.append((n+j,n+(j+1)%4,n+4))
        inks.append(3)
def shoot(a,length,height,count):
    f=radial(a)
    side=f.cross(up)
    def arc(t):
        return f*(length*(.23*t+.77*t*t))+up*(height*sin(2.16*t)+.025*sin(13*t))+side*(.104*sin(5*t))
    stem([arc(i/13) for i in range(14)],.033)
    for i in range(count):
        t=.16+.79*i/count
        s=(-1)**i
        d=side*s*.14+f*.043+up*.11
        thorn(arc(t),d*.73)
        if i%3==0: continue
        end=arc(t)+d
        stem([arc(t),arc(t)+d*.58+up*.031,end],.014)
        axis=side*s*.105+f*.14-up*(.04+.06*cos(i))
        leaf(end,axis,axis.cross(up).normalized(),.066,.045,1)
    thorn(arc(1),f*.14+up*.08)
shoot(pi/2,.81,.68,7)
shoot(-.58,.49,.42,5)
for i in range(4):
    d=radial(i*2.4)
    leaf(V(),d*.31+up*(.07+.04*cos(i)),d.cross(up),.057,.089,1)
mesh=bpy.data.meshes.new('Autumn briars')
mesh.from_pydata(verts,[],faces);mesh.update()
for m in mats:mesh.materials.append(m)
for p,ink in zip(mesh.polygons,inks):p.material_index=ink
ob=bpy.data.objects.new('Leafburst • rooted cluster',mesh)
scene.collection.objects.link(ob)
assert len(mesh.vertices)<800 and max(v.co.length for v in mesh.vertices)<1.6
assert min(p.area for p in mesh.polygons)>1e-9
assert max(v.co.z for v in mesh.vertices)>.6
scene.render.engine='BLENDER_WORKBENCH'
scene.display.shading.light='STUDIO'
scene.display.shading.color_type='MATERIAL'
scene.display.shading.background_type='WORLD'
scene.world=bpy.data.worlds.new('Midnight')
scene.world.color=(.009,.014,.024)
scene.render.resolution_x=scene.render.resolution_y=540
scene.render.resolution_percentage=100
cam=bpy.data.cameras.new('Garden');cam.type='ORTHO';cam.ortho_scale=2.1
scene.camera=bpy.data.objects.new('Garden',cam)
scene.camera.location=(3,-2,2.1)
scene.camera.rotation_euler=(V((0,.23,.42))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
scene.collection.objects.link(scene.camera)
scene.render.filepath=str(out/'LeafburstBriars.png')
if not src.exists():bpy.ops.wm.save_as_mainfile(filepath=str(src))
stage=out/'Leafburst.bytes'
with stage.open('wb') as f:
    f.write(struct.pack('<4sii',b'FERN',len(mesh.vertices),len(mesh.polygons)))
    for v in mesh.vertices:f.write(struct.pack('<fff',v.co.x,v.co.z,v.co.y))
    for p in mesh.polygons:f.write(struct.pack('<HHHB',*p.vertices,p.material_index))
assert stage.stat().st_size==12+12*len(verts)+7*len(faces)
print('Leafburst audit',len(verts),len(faces),stage)
if '--publish' in sys.argv:shutil.copyfile(stage,dest)
else:bpy.ops.render.render(write_still=True)

