"""Read-only audit. blender -b --disable-autoexec model.blend -P Authoring/audit_roster.py -- report.json"""
import bpy, json, sys
from pathlib import Path
from mathutils import Vector

scene = bpy.context.scene
report = dict(source=bpy.data.filepath, meshes=[], rigs=[], missing_images=[])
for image in bpy.data.images:
    if image.source == 'FILE' and not image.packed_file and image.filepath and not Path(bpy.path.abspath(image.filepath, library=image.library)).is_file():
        report['missing_images'].append(image.name)
for obj in scene.objects:
    if obj.type != 'MESH' or obj.hide_render:
        continue
    mesh = obj.data
    rig = obj.find_armature()
    weights = {}
    if rig:
        bones = {b.name for b in rig.data.bones if b.use_deform}
        valid = {g.index for g in obj.vertex_groups if g.name in bones}
        sets = [[g.weight for g in v.groups if g.group in valid and g.weight>1e-6] for v in mesh.vertices]
        weights = dict(unweighted=sum(not s for s in sets), over_four=sum(len(s)>4 for s in sets),
                       unnormalized=sum(abs(sum(s)-1)>.001 for s in sets))
    report['meshes'].append(dict(name=obj.name, rig=rig.name if rig else None,vertices=len(mesh.vertices),
        triangles=sum(len(f.vertices)-2 for f in mesh.polygons),uv=len(mesh.uv_layers),
        materials=[s.name for s in obj.material_slots],**weights))
for obj in scene.objects:
    if obj.type != 'ARMATURE':
        continue
    data = obj.animation_data
    rig = dict(name=obj.name,bones=len(obj.data.bones),idles=[])
    report['rigs'].append(rig)
    if not data:
        continue
    initial, slot, nla = data.action, data.action_slot, data.use_nla
    data.use_nla = False
    try:
        for action in bpy.data.actions:
            if 'idle' not in action.name.lower():
                continue
            data.action = action
            if not data.action_slot:
                continue
            lo, hi = map(round, action.frame_range)
            poses=[]
            for i in range(9):
                scene.frame_set(round(lo+(hi-lo)*i/8))
                poses.append([p.matrix.copy() for p in obj.pose.bones if p.bone.use_deform])
            def delta(pose):
                return max((abs(a-b) for m,n in zip(poses[0],pose) for u,v in zip(m,n) for a,b in zip(u,v)),default=0.)
            rig['idles'].append(dict(name=action.name,frames=[lo,hi],max_pose_change=max(map(delta,poses)),loop_delta=delta(poses[-1])))
    finally:
        data.action = initial
        if slot: data.action_slot = slot
        data.use_nla = nla
Path(sys.argv[sys.argv.index('--')+1]).write_text(json.dumps(report,indent=2),encoding='utf8')
