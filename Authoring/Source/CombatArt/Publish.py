"""Preview the editable miniatures. Add -- --publish after reviewing the plate."""
import bpy, sys, struct, math, pathlib
from mathutils import Vector
root=pathlib.Path(__file__).resolve().parents[3]
source=pathlib.Path(__file__).with_name('Relics.blend')
build=root/'Authoring/Build/CombatArt'
destination=root/'Assets/ChudSelect/Frontend/Match/Resources/CombatArt/Relics.bytes'
names=['Crystal','Bell','Rootbreaker','Shale','Breach']
if not source.exists():
    raise RuntimeError('Missing editable source')
bpy.ops.wm.open_mainfile(filepath=str(source))
scene=bpy.context.scene
scene.world.color=(.11,.135,.19)
for x,y,col in [(-3,4,(1,.72,.43)),(4,0,(.32,.62,1))]:
    bpy.ops.object.light_add(type='AREA',location=(x,y,4))
    lamp=bpy.context.object
    lamp.rotation_euler=(-lamp.location).to_track_quat('-Z','Y').to_euler()
    lamp.data.energy=108
    lamp.data.size=3
    lamp.data.color=col
bpy.data.objects['Rootbreaker'].location.y=-2.42
data=bytearray()
for name in names:
    obj=bpy.data.objects[name]
    mesh=obj.data
    assert not mesh.validate() and len(mesh.polygons)>0
    mesh.calc_loop_triangles()
    data.extend(struct.pack('<i',len(mesh.loop_triangles)))
    for tri in mesh.loop_triangles:
        mat=mesh.materials[tri.material_index]
        rgb=mat.diffuse_color[:3]
        if name in ('Crystal','Bell','Rootbreaker'):
            n=tri.normal
            key=abs(n.dot(Vector((-.46,.69,.55))))
            sheen=abs(n.dot(Vector((.4,.3,.866))))**20
            rgb=tuple(c*(.47+.76*key)+.24*sheen for c in rgb)
        for i in tri.vertices:
            p=mesh.vertices[i].co
            assert all(math.isfinite(c) and abs(c)<1.2 for c in p)
            data.extend(struct.pack('<3f',p.x,p.y,p.z))
        data.extend(struct.pack('<3f',*rgb))
    print(name,len(mesh.loop_triangles))
scene.render.filepath=str(build/'Relics.png')
bpy.ops.render.render(write_still=True)
(build/'Relics.bytes').write_bytes(data)
if '--publish' in sys.argv:
    destination.write_bytes(data)





