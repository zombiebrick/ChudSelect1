"""Daniel authoring build. Run through Export.ps1 with Blender 5.3."""
from collections import Counter
from pathlib import Path
import json
import sys

import bpy
from mathutils import Vector

build = Path(__file__).resolve().parent / "Build"
build.mkdir(exist_ok=True)
fbx = build / "Daniel.fbx"
scene = bpy.context.scene
actions = {"RAT_" + suffix for suffix in
           "BiteL BiteR Emerge Hit Inhale Light Lunge Scurry Victory".split()}
tail = [f"RatTail{i}" for i in range(18)]


def check(condition, message):
    if not condition:
        raise RuntimeError(message)


def audit(mesh, rig):
    bones = rig.data.bones
    check(len(bones) == 60 and all(name in bones for name in tail), "Unexpected skeleton")
    for parent, child in zip(tail, tail[1:]):
        check(bones[child].parent == bones[parent], f"Disconnected hierarchy at {child}")
    check(any(m.type == 'ARMATURE' and m.object == rig for m in mesh.modifiers), "Broken binding")
    groups = {g.index: g.name for g in mesh.vertex_groups if g.name in bones}
    influences = Counter()
    usage = Counter()
    error = 0
    for v in mesh.data.vertices:
        weights = {groups[g.group]: g.weight for g in v.groups
                   if g.group in groups and g.weight > 0}
        usage.update(weights.keys())
        influences[len(weights)] += 1
        error = max(error, abs(1 - sum(weights.values())))
    clips = {a.name.split('|')[-1]: list(a.frame_range) for a in bpy.data.actions}
    report = dict(bones=len(bones), vertices=len(mesh.data.vertices),
                  influences=dict(influences), max_weight_error=error,
                  tail_weights={name: usage[name] for name in tail},
                  unweighted_bones=sorted(set(bones.keys()) - usage.keys()),
                  actions=clips, materials=[m.name for m in mesh.data.materials],
                  dimensions=list(mesh.dimensions))
    print(report, flush=True)
    check(influences[0] == 0 and error < 0.001, "Unbound or non-normalized weights")
    check(actions <= clips.keys(), "Missing animation")
    check(all(usage[name] for name in tail), "Tail bone without weights")
    moving = set()
    for action in bpy.data.actions:
        if action.name.split('|')[-1] in actions:
            curves = (curve for layer in action.layers for strip in layer.strips
                      for bag in strip.channelbags for curve in bag.fcurves)
            if any('pose.bones' in c.data_path and
                      any(abs(p.co.y - c.keyframe_points[0].co.y) > 0.0001
                          for p in c.keyframe_points) for c in curves):
                moving.add(action.name.split('|')[-1])
    check(actions <= moving, f"No bone motion in {actions - moving}")
    report['shape_keys'] = [k.name for k in mesh.data.shape_keys.key_blocks][1:] if mesh.data.shape_keys else []
    check(mesh.data.uv_layers and mesh.data.color_attributes and
          len(mesh.data.materials) == 11, "Missing surface data")
    return report


def preview(mesh):
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 6
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 3
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    scene.render.filepath = str(build / "Daniel.png")
    scene.world = bpy.data.worlds.new("Studio")
    scene.world.color = (.32, .36, .48)
    target = Vector((0, 0, .72))
    for location, energy, color in [
            ((-3, -4, 5), 550, (1, .81, .64)),
            ((2, 3, 4), 720, (.58, .79, 1)),
            ((4, -4, 3), 350, (1, .91, .8))]:
        bpy.ops.object.light_add(type='AREA', location=location)
        light = bpy.context.object
        light.rotation_euler = (target - light.location).to_track_quat('-Z', 'Y').to_euler()
        light.data.energy = energy
        light.data.size = 4
        light.data.color = color
    floor = min((mesh.matrix_world @ v.co).z for v in mesh.data.vertices)
    bpy.ops.mesh.primitive_plane_add(size=100, location=(0, 0, floor - .01))
    mat = bpy.data.materials.new('Slate')
    mat.diffuse_color = (.048, .069, .102, 1)
    bpy.context.object.data.materials.append(mat)
    bpy.ops.object.camera_add(location=(6, -5, 3.25))
    cam = scene.camera = bpy.context.object
    cam.rotation_euler = (Vector((0, .85, .65)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    cam.data.lens = 53
    bpy.ops.render.render(write_still=True)


mesh, rig = bpy.data.objects['Daniel'], bpy.data.objects['Rig']
check(scene.unit_settings.scale_length == 1, "Use metre units")
sys.path.insert(0, str(build.parent))
from nape import refine_nape
refine_nape(mesh)
from groom import groom
groom(mesh)
scene.frame_set(1)
source = audit(mesh, rig)
face = bpy.data.images['face_rat']
check(face.packed_file, "Pack the face texture before export")
face.filepath_raw = str(build / 'face_rat.png')
face.file_format = 'PNG'
png = bpy.data.scenes.new('Texture')
png.view_settings.view_transform = 'Standard'
png.render.image_settings.file_format = 'PNG'
png.render.image_settings.color_mode = 'RGB'
face.save_render(str(build / 'face_rat.png'), scene=png)
bpy.data.scenes.remove(png)
check((build / 'face_rat.png').read_bytes().startswith(b'\x89PNG'), "Expected PNG")
bpy.ops.object.select_all(action='DESELECT')
for obj in [mesh, rig]:
    obj.select_set(True)
bpy.context.view_layer.objects.active = rig
result = bpy.ops.export_scene.fbx(
    filepath=str(fbx), use_selection=True, object_types={'MESH', 'ARMATURE'},
    axis_forward='-Z', axis_up='Y', global_scale=1, apply_unit_scale=True,
    apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=False,
    use_mesh_modifiers=True, mesh_smooth_type='OFF', colors_type='LINEAR',
    prioritize_active_color=True, path_mode='STRIP', embed_textures=False,
    add_leaf_bones=False, use_armature_deform_only=False, primary_bone_axis='Y',
    secondary_bone_axis='X', bake_anim=True, bake_anim_use_all_bones=True,
    bake_anim_use_nla_strips=False, bake_anim_use_all_actions=True,
    bake_anim_force_startend_keying=True, bake_anim_step=1, bake_anim_simplify_factor=0)
check('FINISHED' in result, "FBX export failed")
if '--preview' in sys.argv:
    preview(mesh)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(fbx), colors_type='LINEAR')
objects = bpy.context.scene.objects
imported = audit(next(o for o in objects if o.type == 'MESH'),
                 next(o for o in objects if o.type == 'ARMATURE'))
for key in ('vertices', 'tail_weights', 'influences', 'actions', 'materials', 'shape_keys'):
    check(source[key] == imported[key], f"{key} changed on reimport")
check(all(abs(a-b) < .05 for a,b in zip(source['dimensions'], imported['dimensions'])),
      "Dimensions changed on reimport")
(build / 'audit.json').write_text(json.dumps(dict(source=source, imported=imported), indent=2))




