"""Blender 5.3 headless, append -- publish after reviewing the imported silhouette."""
from math import radians,sin,cos,tan
from pathlib import Path
import bpy,sys,shutil,json,re,uuid
from mathutils import Vector, noise

here=Path(__file__).resolve().parent
project=here.parents[3]
out=project/'Authoring/Build/Caldera'
out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
# Measured in degrees from the courtyard. The sun gap stays clear on the left.
crests=[(-180,12),(-137,18),(-122,8),(-83,15),(-57,9),(-34,15),(-30,20),(-26,17),(-23,19),(-19,16),(-16,21),(-6,10),
        (4,15),(8,21),(10,20),(13,23),(16,19),(19,17),(23,19),(26,17),(31,21),
        (34,19),(38,24),(44,16),(56,11),(68,16),(93,7),(113,18),(135,11),(160,17),(180,12)]
def height(x):
    for (a,h),(b,k) in zip(crests,crests[1:]):
        if x<=b:return h+(k-h)*(x-a)/(b-a)
    return 12
verts=[]; faces=[]; tex=[]
for layer,(radius,scale,count,rows) in enumerate(((268,1,1080,10),(205,.67,720,7),(155,.38,520,5))):
    start=len(verts)
    for i in range(count+1):
        a=i*360/count-180
        d=radians(a)
        x,y=sin(d),-cos(d)
        def vein(f,t):
            return noise.noise(Vector((x*f,y*f,t+layer*9.4)),noise_basis='PERLIN_NEW')
        ridge=height(a)+layer*(2*sin(d*8)+2*cos(d*17))
        ridge+=vein(17,2)*3+vein(61,3)*1.6+vein(134,6)*1.2
        for j in range(rows+1):
            t=j/rows
            fold=vein(32,1+t*2)*.65+vein(88,2+t*4)*.35
            r=radius*(.73+.27*t+fold*.094+.058*vein(9,t))
            h=radius*tan(radians(ridge*scale))*t+radius*(t-1)*.06
            verts.append((x*r,y*r,h))
            tex.append((layer*.33+.15,t))
            if i and j:
                q=len(verts)-1
                faces.append((q-rows-2,q-rows-1,q,q-1))
mesh=bpy.data.meshes.new("Caldera")
mesh.from_pydata(verts,[],faces)
for p in mesh.polygons:p.use_smooth=True
uv=mesh.uv_layers.new(name="Strata")
for l in mesh.loops:uv.data[l.index].uv=tex[l.vertex_index]
ob=bpy.data.objects.new("PanoramaCaldera",mesh)
mesh.materials.append(bpy.data.materials.new("Hornfels"))
bpy.context.scene.collection.objects.link(ob)
fbx=out/'Caldera.fbx'
bpy.ops.export_scene.fbx(filepath=str(fbx),axis_forward="-Z",axis_up="Y",apply_scale_options="FBX_SCALE_UNITS",bake_anim=False,object_types={"MESH"},use_triangles=True)
bpy.ops.wm.save_as_mainfile(filepath=str(here/'Caldera.blend'))
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(fbx))
s=bpy.context.scene
ob,=s.objects
assert len(ob.data.materials)==1 and ob.data.uv_layers and len(ob.data.polygons)<40000
assert all(p.normal.dot(Vector((-p.center.x,-p.center.y,0)))>0 for p in ob.data.polygons)
(out/'audit.json').write_text(json.dumps(dict(objects=1,triangles=len(ob.data.polygons),materials=1,uv=True,inward=True)))
bpy.ops.object.camera_add(location=(0,15,4))
cam=s.camera=bpy.context.object
cam.data.clip_end=500
cam.data.angle=radians(78)
cam.scale.x=-1
cam.rotation_euler=Vector((.24,-1,.21)).to_track_quat('-Z','Y').to_euler()
s.render.engine='BLENDER_WORKBENCH'
s.render.resolution_x=1000
s.render.resolution_y=500
s.render.resolution_percentage=100
s.render.filepath=str(out/'ridge.png')
bpy.ops.render.render(write_still=True)
if 'publish' in sys.argv:
    dest=project/'Assets/ChudSelect/Resources/Titan'
    shutil.copyfile(fbx,dest/fbx.name)
    meta=dest/'Caldera.fbx.meta'
    if not meta.exists():
        meta.write_text(re.sub('guid: [a-f0-9]+','guid: '+uuid.uuid4().hex,(dest/'Basin.fbx.meta').read_text(),count=1))
