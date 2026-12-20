# Daniel21 after nape and groom. Coordinates are local to Daniel.
def sculpt(refined):
    keys=mesh.shape_keys.key_blocks
    def shift(i,d):
        co=mesh.vertices[i].co.copy()
        for key in keys:
            key.data[i].co+=d
        mesh.vertices[i].co=co+d

    ears={obj.vertex_groups['Ear'+s].index for s in 'LR'}
    head=obj.vertex_groups['Head'].index
    for v in mesh.vertices:
        x,y,z=v.co
        if v.index<47042:
            # Round the hollow between the shoulder blades and the back of the skull.
            t=smooth(.04,-.55,y)*smooth(.04,.38,z)*smooth(.53,.08,abs(x))
            shift(v.index,Vector((-.06*x,-.048,.105))*t)
        elif any(g.group in ears for g in v.groups):
            u=smooth(.525,.92,z)
            shift(v.index,Vector((.052 if x>0 else -.052,.124,-.064))*u*u*(.72 if refined else 1))

    paint=mesh.color_attributes['Color'].data
    count=0
    for p in mesh.polygons:
        if len(p.vertices)!=3 or p.material_index in (1,2,3,4): continue
        ids=list(p.vertices)
        if not any(g.group==head for g in mesh.vertices[ids[0]].groups): continue
        alpha=[paint[i].color[3] for i in p.loop_indices]
        if min(alpha)>.8: continue
        end=alpha.index(min(alpha))
        coords=[mesh.vertices[i].co.copy() for i in ids]
        root=(coords[end-1]+coords[end-2])*.5
        x,y,z=root
        temple=smooth(-.86,-1.17,y)*smooth(-1.30,-1.18,y)*smooth(-.08,.18,z)
        collar=smooth(-.91,-.47,y)*smooth(.0,.36,z)
        normal=(root-Vector((0,-.842,.262))).normalized()
        if refined: temple*=.52
        for j,i in enumerate(ids):
            strand=coords[j]-root
            if j==end:
                d=(strand*.16+normal*.018)*temple+Vector((0,.077,-.029))*collar
            else:
                d=strand*(.74*temple+.22*collar)
            shift(i,d)
        count+=1
    mesh.update()
    print('Adjusted cards',count)
    return count
