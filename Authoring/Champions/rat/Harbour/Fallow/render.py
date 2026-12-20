names={o.name:len(o.data.loop_triangles) for o in scene.objects}
print(names,sum(names.values()))
anchor=bpy.data.objects.new('FirstLight',None)
scene.collection.objects.link(anchor)
anchor.location=flames[0]+up*1.91
path=here/'Fallow.fbx'
bpy.ops.export_scene.fbx(filepath=str(path),axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,use_triangles=True,colors_type='SRGB')
# Save the isolated editable collection before preview dressing.
bpy.ops.wm.save_as_mainfile(filepath=str(here/'Fallow.blend'))
with bpy.data.libraries.load(str(here.parent/'LanternQuay.blend'),link=False) as (lib,items):
    items.objects=[s for s in lib.objects if s.startswith(('Effigy','Lagoon'))]
for ob in items.objects: scene.collection.objects.link(ob)
scene.world=bpy.data.worlds.new('Twilight')
scene.world.use_nodes=True
world=scene.world.node_tree
world.nodes.get('Background').inputs[0].default_value=(.48,.56,.81,1)
for o in list(scene.objects):
    if o.type!='MESH':continue
    for mat in o.data.materials:
        if not mat or not mat.node_tree:continue
        tree=mat.node_tree
        output=tree.nodes.get('Material Output')
        if not output or not output.inputs['Surface'].links:continue
        base=output.inputs['Surface'].links[0].from_socket
        camera=tree.nodes.new('ShaderNodeCameraData')
        strength=tree.nodes.new('ShaderNodeMapRange')
        strength.inputs[1].default_value=19; strength.inputs[2].default_value=139
        strength.inputs[4].default_value=.90
        tree.links.new(camera.outputs['View Distance'],strength.inputs[0])
        mix=tree.nodes.new('ShaderNodeMixShader')
        glow=tree.nodes.new('ShaderNodeEmission')
        glow.inputs[0].default_value=(.39,.36,.46,1)
        tree.links.new(strength.outputs[0],mix.inputs[0])
        tree.links.new(base,mix.inputs[1])
        tree.links.new(glow.outputs[0],mix.inputs[2])
        if o.name.startswith(('Canopy','Fir0')):
            if o.name.startswith('Fir0'):
                for nd in tree.nodes:
                    if nd.type=='BSDF_PRINCIPLED':
                        nd.inputs['Emission Color'].default_value=(.091,.13,.19,1)
                        nd.inputs['Emission Strength'].default_value=1
            # Retain cutout opacity for leaves in the preview.
            continue
        tree.links.new(mix.outputs[0],output.inputs[0])
exec((here/'vista.py').read_text())
bpy.ops.object.light_add(type='SUN',rotation=(-1.13,.24,.12))
sun=bpy.context.object.data
sun.energy=3.6
sun.color=(1,.73,.46)
sun.angle=.09
for p in flames:
    bpy.ops.object.light_add(type='POINT',location=p*.935+up*1.97)
    light=bpy.context.object.data
    light.energy=350
    light.color=(1,.27,.045)
    light.shadow_soft_size=.55
bpy.ops.object.camera_add()
cam=scene.camera=bpy.context.object
scene.render.engine='CYCLES'
scene.cycles.samples=5
scene.cycles.transparent_max_bounces=48
scene.cycles.max_bounces=2
scene.cycles.use_denoising=True
scene.render.resolution_x=1000
scene.render.resolution_y=562
scene.render.resolution_percentage=100
def shoot(tag,p,q,lens):
    cam.location=p
    cam.rotation_euler=(Vector(q)-Vector(p)).to_track_quat('-Z','Y').to_euler()
    cam.data.lens=lens
    scene.render.filepath=str(here/(tag+'.png'))
    bpy.ops.render.render(write_still=True)
shoot('garden',(1,-8,3.7),(0,1,2.4),20)
shoot('spire',(-1,4,1.3),(5,29,8),23)
shoot('sky',(6,-7,2),(21,66,22),26)
shoot('lantern',(-6,14,1.8),(-4,22,2.6),23)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(path))
report={}
for ob in bpy.context.scene.objects:
    if ob.type=='EMPTY': continue
    mesh=ob.data
    bm=bmesh.new()
    bm.from_mesh(mesh)
    assert ob.name in names and mesh.color_attributes and len(mesh.vertices)<65535
    if ob.name.startswith(('Canopy','Fir0')): assert mesh.uv_layers
    else: assert all(e.is_manifold and e.is_contiguous for e in bm.edges),ob.name
    assert all(len(f.verts)==3 and f.calc_area()>1e-10 for f in bm.faces),ob.name
    if ob.name=='Meadow': assert mesh.uv_layers and abs(ob.dimensions.x-44)<.5
    report[ob.name]=len(bm.faces)
    bm.free()
assert report==names and 'FirstLight' in bpy.data.objects
(here/'audit.json').write_text(json.dumps(report,indent=2))
