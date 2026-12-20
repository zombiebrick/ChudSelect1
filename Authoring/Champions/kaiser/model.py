import bpy as b, pathlib, sys, shutil
from mathutils import Vector
base=pathlib.Path(__file__).resolve().parent
b.ops.wm.read_factory_settings(use_empty=True)
b.ops.import_scene.gltf(filepath=str(pathlib.Path('PortReference/Reference/lord/assets/lord.glb').resolve()),bone_heuristic='BLENDER')
b.data.objects.remove(b.data.objects['Icosphere'],do_unlink=True)
def audit():
    print([(o.name,o.type,len(o.data.vertices) if o.type=="MESH" else 0) for o in b.context.scene.objects]); mesh=max((o for o in b.context.scene.objects if o.type=="MESH"),key=lambda o:len(o.data.vertices))
    rig=mesh.find_armature()
    print(mesh.name,mesh.dimensions,len(mesh.data.vertices),list(rig.data.bones.keys()),mesh.data.color_attributes.keys())
    assert 3.50<mesh.dimensions.z<3.55 and mesh.data.color_attributes and len(mesh.data.vertices)>=94002
    assert all(k in rig.data.bones for k in ('Mace','Hand-1','Helm','Body','Cape','Hip1','Knee1','Foot1'))
    assert all(abs(sum(g.weight for g in v.groups)-1)<.001 for v in mesh.data.vertices)
    return mesh
m=audit()
mat=m.data.materials[0]
mat.use_nodes=True
nodes=mat.node_tree.nodes
p=nodes.get('Principled BSDF')
c=nodes.new('ShaderNodeVertexColor')
c.layer_name=m.data.color_attributes[0].name
mat.node_tree.links.new(c.outputs[0],p.inputs['Base Color'])
p.inputs['Metallic'].default_value=.32
p.inputs['Roughness'].default_value=.43
b.context.preferences.filepaths.save_version=0
b.ops.wm.save_as_mainfile(filepath=str(base/'Lord.generated.blend'))
f=str(base/'Lord.fbx')
b.ops.export_scene.fbx(filepath=f,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False,bake_anim=False,colors_type='LINEAR')
b.ops.wm.read_factory_settings(use_empty=True)
b.ops.import_scene.fbx(filepath=f,colors_type='LINEAR')
m=audit()
mat=m.data.materials[0]
mat.use_nodes=True
nodes=mat.node_tree.nodes
p=nodes.get('Principled BSDF')
c=nodes.new('ShaderNodeVertexColor')
c.layer_name=m.data.color_attributes[0].name
mat.node_tree.links.new(c.outputs[0],p.inputs['Base Color'])
p.inputs['Metallic'].default_value=.32
print(m.data.color_attributes[0].data[0].color[:]);s=b.context.scene
s.world=b.data.worlds.new('Dusk')
s.world.color=(.12,.16,.21)
s.render.engine='CYCLES'
s.cycles.samples=4
s.render.resolution_x=s.render.resolution_y=480
s.render.resolution_percentage=100
for loc in [(3,-5,6),(-4,3,4)]:
    b.ops.object.light_add(type='AREA',location=loc)
    l=b.context.object
    l.data.energy=650
    l.data.size=4
    l.rotation_euler=(Vector((0,0,1.6))-l.location).to_track_quat('-Z','Y').to_euler()
b.ops.object.camera_add(location=(2,-8,3.4))
s.camera=b.context.object
s.camera.rotation_euler=(Vector((0,0,1.7))-s.camera.location).to_track_quat('-Z','Y').to_euler()
s.camera.data.type='ORTHO'
s.camera.data.ortho_scale=4.6
s.render.filepath=str(base/'Lord.png')
b.ops.render.render(write_still=True)
if '--publish' in sys.argv: shutil.copyfile(f,'Assets/ChudSelect/Champions/kaiser/Resources/Kaiser/Lord.fbx')


