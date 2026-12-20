"""Connected Broccosloan. Run with Blender factory startup after rebuild.py."""
from pathlib import Path
from mathutils.bvhtree import BVHTree
from mathutils.geometry import barycentric_transform
base=Path(__file__).with_name('rebuild.py').read_text()
header,tail=base.split("(out/'Portrait.jpg').write_bytes(image)")
header=header.replace("forge(M[i])","forge(M[i],slab=True)")
exec(header.replace('else .014','else .014'))
original_create=create

def anatomy():
    portrait=rigid('Portrait')
    # Union every natural feature before weighting. The weapon is a rigid prop.
    parts=[rigid(n) for n in skin['names']+['Jack-1','Jack1','Crest','Portrait']]
    # Stockier legs, knees and shoulders, woody root folds and a tapered waist.
    p,t,c,w,uv=combine(parts)
    x,y,z=p.T
    y[(y<1.96)&(w[:,names.index('Crest')]>0)]=1.96
    y[w[:,names.index("Crest")]>0]+=.08
    q,faces,color,weights,ignore=rebuild((p,t,c,w,uv))
    x,y,z=q.T
    sat=lambda v:np.clip(v,0,1)
    shape=lambda a,b:np.exp(-((y-a)/b)**2)
    face=sat(1-(abs(x)-.16)*7)*sat((z-.075)*6)*sat((y-1.22)*4)
    waist=shape(.94,.23)*sat((.55-abs(x))*8)
    calves=shape(.41,.32)
    x+=.019*np.sign(x)*calves
    x*=1+.066*shape(1.37,.21)-.058*waist
    z*=1+.17*calves+.11*waist
    # Mottled vein filaments run along the stalk with dark undersides at folds.
    veins=np.maximum(0,np.cos(72*x+30*z+np.sin(y*9)*.7))**7
    ridges=np.sin(37*x+np.cos(12*z+6*y))*np.sin(17*z+np.sin(7*y))
    pigment=np.minimum(color[:,2]*3,1)*sat((2.36-y)*3)
    color=color*(1-pigment[:,None])+pigment[:,None]*np.array([.149,.30,.057])
    color*=1+(.19*veins+.09*ridges)[:,None]
    color*=np.array([.85,1.16,.73])
    color+=np.outer(veins*(1-face),[.009,.018,.002])
    color*=1-.27*shape(1.96,.11)[:,None]
    # Reproject the original face onto the same welded vertices.
    fp,ft,_,_,fu=portrait
    tree=BVHTree.FromPolygons(fp.tolist(),ft.tolist(),all_triangles=True)
    uv=np.zeros((len(q),2))
    skinmask=np.zeros(len(q),bool)
    for i in np.where((y>1.12)&(abs(x)<.405)&(z>.025))[0]:
        pt,no,j,d=tree.find_nearest(q[i])
        if d>.055:continue
        tri=ft[j]
        v=barycentric_transform(pt,*[Vector(fp[k]) for k in tri],*[Vector((*fu[k],0)) for k in tri])
        uv[i]=v[:2]
        skinmask[i]=True
    # Restrict face coverage to the facial region while preserving green edge loops.
    facepolys=np.array([all(skinmask[list(row)]) for row in faces])
    print("face quads",sum(facepolys))
    # Skin boundary is welded. Leave common boundary vertices moss-green to avoid a white outline.
    inner=skinmask.copy()
    for j,row in enumerate(faces):
        if not facepolys[j]:inner[list(row)]=False
    color[inner]=np.array([1.,1.,1.])
    body=(q,faces,color,weights,uv)
    sword=rigid('FloretCaster')
    v,fs,c,w,u=sword
    m=bpy.data.meshes.new(label)
    m.from_pydata(xyz(np.vstack((q,v))).tolist(),[],faces+[tuple(row+len(q)) for row in fs])
    for mat in [green,globals()['portrait'],leaf]:m.materials.append(mat)
    mid=np.r_[facepolys.astype(int),np.full(len(fs),2)].astype('i')
    m.polygons.foreach_set('material_index',mid)
    m.polygons.foreach_set('use_smooth',np.ones(len(mid),bool))
    c=np.vstack((color,c))
    col=m.color_attributes.new(name='Rind',type='FLOAT_COLOR',domain='POINT')
    col.data.foreach_set('color',np.column_stack([c,np.ones(len(c))]).astype('f').ravel())
    uv=np.vstack((uv,u))
    layer=m.uv_layers.new(name='FaceUV')
    ids=np.zeros(len(m.loops),'i')
    m.loops.foreach_get('vertex_index',ids)
    layer.data.foreach_set('uv',uv[ids].astype('f').ravel())
    m.update()
    bm=bmesh.new();bm.from_mesh(m);bm.verts.ensure_lookup_table()
    visited={bm.verts[0]};stack=list(visited)
    for vert in stack:
        for edge in vert.link_edges:
            other=edge.other_vert(vert)
            if other not in visited:
                visited.add(other);stack.append(other)
    assert len(visited)==len(q)
    stats=dict(vertices=len(q),connected=len(visited),weapon=len(v),boundary=sum(not e.is_manifold for e in bm.edges if e.verts[0] in visited))
    print('Connected',stats,flush=True)
    (out/'RootTopology.json').write_text(json.dumps(stats,indent=2))
    bm.free()
    return obj(label,m),np.vstack((q,v)),c,np.vstack((weights,w)),uv

tail=tail.replace('BriarForms.bytes','RootBodyStage.bytes').replace("'05-'","'07-'")
tail=tail[:tail.index('        initial=create')]+'''
        forged=True
        if giant:ob,p,c,w,uv=original_create(rebuild(src),extras)
        else:ob,p,c,w,uv=anatomy()
'''+tail[tail.index('        export(ob'):].replace("        render(label+'-rebuilt.png')","        if not giant: render('RootSlab.png')")
exec(tail)
review=Path(__file__).with_name('review_forms.py').read_text()
exec(review.replace('BriarForms.bytes','RootBodyStage.bytes').replace('BriarReady.bytes','RootBody.bytes').replace('audit.json','RootAudit.json').replace("'05-'","'07-'"))

