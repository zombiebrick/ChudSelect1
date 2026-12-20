"""Groom existing hair cards and encode free tips in the unused coat alpha."""
from mathutils import Vector
from nape import smooth


def groom(obj):
    mesh = obj.data
    paint = mesh.color_attributes['Color'].data
    # Only isolated triangles are hair. The two close vertices form the root.
    uses = bytearray(len(mesh.vertices))
    for loop in mesh.loops:
        uses[loop.vertex_index] += 1
    head = obj.vertex_groups['Head'].index
    center = Vector((0,-.842,.262))
    tips = 0
    for face in mesh.polygons:
        if len(face.vertices) != 3 or any(uses[i]!=1 for i in face.vertices):
            continue
        if face.material_index not in (0,5,6,7,8,9,10):
            continue
        ids = list(face.vertices)
        v = [mesh.vertices[i].co.copy() for i in ids]
        end = min(range(3), key=lambda j: (v[j-1]-v[j-2]).length_squared)
        base = (v[end-1]+v[end-2])*.5
        strand = v[end]-base
        if strand.length < .018 or strand.length > .2:
            continue
        loop = face.loop_start+end
        paint[loop].color = (*paint[loop].color[:3], 1-min(1,strand.length*12))
        tips += 1
        if not any(g.group==head for g in mesh.vertices[ids[end]].groups):
            continue
        # Keep eyes and the projected face clear. Lengthen and fan out the
        # shorter fibers over the crown and behind the ears into the collar.
        w = smooth(-1.16,-.77,base.y)
        normal = (base-center).normalized()
        for j,i in enumerate(ids):
            if j == end:
                delta = (strand*.38 + normal*.026 - Vector((0,0,.011)))*w
            else:
                delta = ((v[j]-base)*.41 + normal*.003)*w
            for block in mesh.shape_keys.key_blocks:
                block.data[i].co += delta
            mesh.vertices[i].co = v[j]+delta
    print('Coat tips',tips)
    assert tips>24000
    mesh.update()

