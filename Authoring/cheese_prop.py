"""Daniel's stylized cheese-themed cosmetic, with named palette slots."""
from pathlib import Path
import bpy
from math import pi
root=Path(__file__).resolve().parents[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
def part(name,verts,faces):
    m=bpy.data.meshes.new(name)
    m.from_pydata(verts,[],faces)
    o=bpy.data.objects.new(name,m)
    bpy.context.collection.objects.link(o)
    return o
def cylinder(name,r,h,z):
    bpy.ops.mesh.primitive_cylinder_add(vertices=10,radius=r,depth=h,location=(0,0,z))
    bpy.context.object.name=name
cylinder('Wine',.052,.34,0)
for i in range(5):
    cylinder('Brass',.057,.023,.074*i-.15)
cylinder('Brass',.109,.052,.176)
cylinder('Ink',.073,.068,-.18)
for side in (-1,1):
    a=[(-.09,.204),(-.13,.52),(-.096,.495),(-.12,.64),(.042,1.02),(.104,.39),(.089,.204)]
    b=[(x,0,z) for x,z in a]+[(.012,side*.048,.49)]
    faces=[(j,(j+1)%7,7) for j in range(7)]
    part('Ice',b,faces if side<0 else [tuple(reversed(f)) for f in faces])
    for i in range(3):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=.034-.006*i,location=(-.031,side*.038,.39+i*.09))
        bpy.context.object.name='Gold'
for name,loc in [('Origin',(0,0,0)),('Tip',(0,0,1)),('Face',(0,-1,0))]:
    bpy.ops.object.empty_add(location=loc)
    bpy.context.object.name=name
path=root/'Assets/ChudSelect/Art/Rat/Resources/CheeseProp.fbx'
bpy.ops.export_scene.fbx(filepath=str(path),axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False)
