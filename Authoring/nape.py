"""Replace the separate neck shell with a continuous torso contour on Daniel21 without touching rig or face data."""
import bpy
from mathutils import Vector


def smooth(a, b, x):
    t = min(1, max(0, (x-a)/(b-a)))
    return t*t*(3-2*t)


def refine_nape(obj):
    # The original connected nape shell (314 verts) and its 1,980 fur triangles
    # occupy consecutive slots between the trunk fur and the left forelimb.
    mesh = obj.data
    if len(mesh.vertices) != 127271 or any(
            {obj.vertex_groups[g.group].name for g in v.groups} != {'Spine1', 'Spine2'}
            for v in mesh.vertices[47042:53296]):
        raise ValueError("Daniel topology changed. Re-identify nape shell and fur before export.")
    refine_shoulders(obj)
    # Stretch the upper chest and its coat toward the skull together. Retain
    # the spine weights so the head can turn freely above the shoulders.
    for v in mesh.vertices[:47042]:
        x,y,z = v.co
        t = smooth(.06,.65,-y)*smooth(-.22,.30,z)
        if not t:
            continue
        delta = Vector((-.045*x*t,-.208*t,.041*t))
        for key in mesh.shape_keys.key_blocks:
            key.data[v.index].co += delta
        v.co = (x+delta.x,y+delta.y,z+delta.z)

    # Edit-mode deletion remaps shape keys, skin weights and corner data.
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_mode(type='VERT')
    bpy.ops.mesh.select_all(action='DESELECT')
    bpy.ops.object.mode_set(mode='OBJECT')
    for v in mesh.vertices[47042:53296]:
        v.select = True
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.delete(type='VERT')
    bpy.ops.object.mode_set(mode='OBJECT')
    if len(mesh.vertices) != 121017:
        raise ValueError('Unexpected neck removal count')
    mesh.update()


def refine_shoulders(obj):
    mesh = obj.data
    colors = mesh.color_attributes['Color']
    if colors.domain != 'CORNER':
        raise ValueError("Expected the original per-corner coat colors")
    tones = {}
    for side in ('ForeL','ForeR'):
        group = obj.vertex_groups[side].index
        sign = -1 if side == 'ForeL' else 1
        for v in mesh.vertices:
            if not any(g.group == group for g in v.groups):
                continue
            x,y,z = v.co
            # Taper toward the shoulder socket, preserving the elbow connection.
            amount = smooth(-.30,.12,z)
            dx = -(x-sign*.286)*.22*amount - sign*.032*amount
            dy = -(y+.374)*.12*amount
            delta = Vector((dx,dy,-.026*smooth(.025,.23,z)))
            for key in mesh.shape_keys.key_blocks:
                key.data[v.index].co += delta
            v.co = (x+delta.x,y+delta.y,z+delta.z)
            tones[v.index] = smooth(-.22,.24,z)
    for loop in mesh.loops:
        t = tones.get(loop.vertex_index)
        if t is None:
            continue
        # Blend toward the flank palette in linear light. Retain the variation
        # in the original paint so the coat still reads as individual strands.
        sample = colors.data[loop.index]
        original = Vector(sample.color[:3])
        flank = Vector((.144,.073,.033)).lerp(Vector((.084,.040,.019)),t)
        sample.color = (*original.lerp(flank,.82),sample.color[3])


