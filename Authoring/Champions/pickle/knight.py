"""Connected Broccosloan. Run with Blender factory startup after rebuild.py."""
from pathlib import Path
from mathutils.bvhtree import BVHTree
from mathutils.geometry import barycentric_transform
base=Path(__file__).with_name('rebuild.py').read_text()
header,tail=base.split("(out/'Portrait.jpg').write_bytes(image)")
header=header.replace("forge(M[i])","forge(M[i],slab=True)")
header=header.replace('from sword import forge','from emerald import forge')
header=header.replace("(-3,-4,5)","(-2,-5,2.7)")
header=header.replace("(-2,-8,3.3)","(-2,-8,2.39)")
exec(header.replace('else .014','else .014'))
original_create=create

from plate import kit
def anatomy():
    portrait=rigid('Portrait')
    # Union every natural feature before weighting. The weapon is a rigid prop.
    parts=[rigid(n) for n in skin['names']]
    # Stockier legs, knees and shoulders, woody root folds and a tapered waist.
    def muscle(bone,center,radius,lean=0,base=(.11,.31,.042)):
        bm=bmesh.new()
        bmesh.ops.create_uvsphere(bm,u_segments=16,v_segments=11,radius=1)
        bm.verts.index_update()
        pts=np.array([v.co[:] for v in bm.verts])*radius
        pts[:,0]+=pts[:,1]*lean
        bmesh.ops.triangulate(bm,faces=list(bm.faces))
        tri=np.array([[v.index for v in f.verts] for f in bm.faces])
        bm.free()
        parts.append((pts+center,tri,np.tile(base,(len(pts),1)),np.tile(np.eye(41)[names.index(bone)],(len(pts),1)),np.zeros((len(pts),2))))
    for side in [-1,1]:
        muscle('Hip'+str(side),[side*.166,.804,.017],[.158,.248,.162],-.235*side)
        muscle('Hip'+str(side),[side*.189,.694,.094],[.129,.197,.102],-.157*side)
        muscle('Arm'+str(side),[side*.426,1.523,.046*side],[.166,.152,.165],-.18*side)
    muscle('Body',[0,.948,.009],[.264,.245,.199])
    for i in range(4):
        muscle('Fist-1',[-.837+.044*i,1.121,.224],[.031,.079,.102],.04,[.192,.352,.048])
    muscle('Body',[0,1.374,0],[.314,.371,.23])
    muscle('Body',[0,1.076,0],[.222,.335,.201])
    muscle('Portrait',[0,1.916,.035],[.292,.341,.316])
    muscle('Portrait',[0,1.795,.151],[.239,.187,.205])
    p,t,c,w,uv=combine(parts)
    x,y,z=p.T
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
    uv=np.zeros((len(q),2))
    torso=sat((.52-abs(x))*8)*sat((y-.65)*6)
    head=sat((y-1.71)*9)
    neck=shape(1.649,.083)
    hip=shape(.85,.15)
    oblique=shape(1.093,.178)
    rib=shape(1.40,.142)
    width=1+torso*(.048*hip-.194*oblique+.096*rib-.316*neck)-.205*head
    depth=1+torso*(-.19*oblique+.076*rib-.272*neck)-.127*head
    q[:,0]*=width
    q[:,2]*=depth
    q[:,1]+=.019*head
    bulge=sat((.41-abs(x))*11)*shape(1.46,.16)*sat(z*8)
    q[:,2]+=.042*bulge*sat(abs(x)*16)
    # narrow semitendinosus, wider shoulder insertion, bark-like root grooves
    t=sat((.86-y)*8)*sat((y-.13)*9)
    q[:,0]-=t*.179*(x-.195*np.sign(x))
    q[:,2]*=1-.115*t
    q[:,0]+=.0052*torso*np.sin(42*x+23*z+2*y)
    q[:,2]+=.0048*torso*np.cos(26*x+23*z+2*y)
    cuff=sat((abs(x)-.36)*7)*sat((.78-abs(x))*7)*shape(1.47,.225)
    q[:,1]+=cuff*.21*(y-1.48)
    q[:,2]+=cuff*.29*z
    legshare=sat((1.14-y)*3.2)*sat((y-.54)*6)*sat((.43-abs(x))*9)
    torsoWeight=weights[:,names.index("Body")]+weights[:,names.index("Portrait")]
    for sign,suffix in [(-1,"-1"),(1,"1")]:
        donor=torsoWeight*legshare*.73*sat(.5+sign*x*2.5)
        weights[:,names.index("Hip"+suffix)]+=donor
    for source in ["Body","Portrait"]:
        weights[:,names.index(source)]*=1-.73*legshare
    chin=shape(1.757,.088)*sat((.37-abs(x))*12)
    q[:,0]*=1-.12*chin
    q[:,1]+=sat((.835-y)*9)*sat((.173-abs(x))*7)*.068*sat((y-.54)*14)
    q[:,1]-=.13*sat((y-2.08)*4)
    old=obj('Topology',bpy.data.meshes.new('Topo'))
    old.data.from_pydata(xyz(q).tolist(),[],faces)
    old.data.update()
    activate(old)
    rr=old.modifiers.new('Selective simplification','DECIMATE')
    rr.ratio=.109
    rr.use_collapse_triangulate=True
    bpy.ops.object.modifier_apply(modifier=rr.name)
    mesh=old.data
    query=kdtree.KDTree(len(q))
    for i,pt in enumerate(q):query.insert(pt,i)
    query.balance()
    slim=np.array([v.co[:] for v in mesh.vertices])@B
    idx=np.array([query.find(v)[1] for v in slim])
    faces=[tuple(f.vertices) for f in mesh.polygons]
    q=slim;color=color[idx];weights=weights[idx];uv=uv[idx]
    x,y,z=q.T
    uv[:,0]=np.clip(.51+x/.352,0,1)
    uv[:,1]=np.clip((y-1.687)/.355,0,1)
    skinmask=(y>1.645)&(z>.116)&(abs(x)<.232)&(y<2.16)
    facepolys=np.array([all(skinmask[list(row)]) for row in faces])
    uv[~skinmask]=0
    skull=sat((y-1.625)*9)
    weights*=1-skull[:,None]
    weights[:,names.index('Portrait')]+=skull
    # Pull helmet rim clear of the eye-line.
    # Occlusion from cosine-weighted hemispheres and radial growth pigment.
    tree=BVHTree.FromPolygons(slim.tolist(),faces,all_triangles=True)
    normals=np.array([v.normal[:] for v in mesh.vertices])@B
    shadow=[]
    for point,normal in zip(q,normals):
        n=Vector(normal);axis=n.orthogonal().normalized();cross=n.cross(axis)
        start=Vector(point)+n*.003
        visibility=0
        for j in range(19):
            r=math.sqrt((j+.5)/19)
            v=axis*(r*math.cos(2.39996*j))+cross*(r*math.sin(2.39996*j))+n*math.sqrt(1-r*r)
            d=tree.ray_cast(start,v,.42)[3]
            visibility+=1 if d is None else min(1,d*2.3)
        shadow.append(visibility/19)
    ao=np.array(shadow)
    x,y,z=q.T
    mottling=.5+.5*np.sin(17*x+3*np.cos(8*z))*np.sin(21*z+1.88*np.sin(19*y))
    ribs=(.5+.5*np.sin(72*x+24*z+3*np.sin(7*y+x*12)))**6
    speckle=np.cos(275*y-63*z)*np.sin(137*x+98*z)
    contrast=np.clip(.23+.9*ao+.35*normals[:,1],.095,1.32)
    green=np.array([.019,.115,.041])+np.outer(mottling,[.036,.069,.002])
    green+=np.outer(ribs,[.125,.108,.011])+np.outer(speckle,[.014,.033,.008])
    buds=sat((y-2.06)*6)
    tip=sat((normals[:,1]+.17)*1.32)*(.42+.66*mottling+.24*speckle)
    crown=np.array([.009,.077,.039])+np.outer(tip**2,[.164,.249,.016])
    crown+=np.outer(ribs,[.043,.118,.018])
    dye=green*(1-buds[:,None])+crown*buds[:,None]
    dye=dye*contrast[:,None]**1.4
    inner=skinmask.copy()
    for j,row in enumerate(faces):
        if not facepolys[j]:inner[list(row)]=False
    color=np.where(inner[:,None],np.array([.59,1,.43])*(.89+.11*ao[:,None]),dye)
    color=np.clip(color,.001,1)
    bpy.data.objects.remove(old,do_unlink=True)
    pv,pt,pc,pw,pu=kit(names)
    seen=len(q);nf=len(faces)
    pv[pw[:,names.index("Portrait")]>0,1]+=.026
    faces+=[tuple(i+seen for i in row) for row in pt]
    facepolys=np.r_[facepolys,np.zeros(len(pt),bool)]
    q=np.vstack((q,pv));weights=np.vstack((weights,pw));color=np.vstack((color,pc));uv=np.vstack((uv,pu))
    sword=rigid('FloretCaster')
    v,fs,c,w,u=sword
    m=bpy.data.meshes.new(label)
    m.from_pydata(xyz(np.vstack((q,v))).tolist(),[],faces+[tuple(row+len(q)) for row in fs])
    for mat in [globals()['green'],globals()['portrait'],leaf]:m.materials.append(mat)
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
    assert len(visited)==seen
    stats=dict(vertices=seen,armor=len(pv),connected=len(visited),weapon=len(v),boundary=sum(not e.is_manifold for e in bm.edges if e.verts[0] in visited))
    print('Connected',stats,flush=True)
    (out/'RootTopology.json').write_text(json.dumps(stats,indent=2))
    bm.free()
    return obj(label,m),np.vstack((q,v)),c,np.vstack((weights,w)),uv

tail=tail.replace('BriarForms.bytes','RootBodyStage.bytes').replace("'05-'","'09-'")
tail=tail[:tail.index('        initial=create')]+'''
        if not giant:
            mx=portrait.node_tree.nodes.new('ShaderNodeMixRGB');mx.blend_type='MULTIPLY';mx.inputs[0].default_value=1
            vc=portrait.node_tree.nodes.new('ShaderNodeVertexColor');vc.layer_name='Rind'
            portrait.node_tree.links.new(tex.outputs[0],mx.inputs[1])
            portrait.node_tree.links.new(vc.outputs[0],mx.inputs[2])
            portrait.node_tree.links.new(mx.outputs[0],portrait.node_tree.nodes.get('Principled BSDF').inputs[0])
        for mat in [green,leaf]:
            nt=mat.node_tree
            bs=nt.nodes.get('Principled BSDF')
            bs.inputs['Metallic'].default_value=.0
            bs.inputs['Roughness'].default_value=.63 if mat==green else .47
            noise=nt.nodes.new('ShaderNodeTexNoise')
            noise.inputs['Scale'].default_value=83
            noise.inputs['Detail'].default_value=4
            normal=nt.nodes.new('ShaderNodeBump')
            normal.inputs['Strength'].default_value=.47
            normal.inputs['Distance'].default_value=.026
            nt.links.new(noise.outputs[0],normal.inputs['Height'])
            nt.links.new(normal.outputs['Normal'],bs.inputs['Normal'])
        forged=True
        if giant:ob,p,c,w,uv=original_create(rebuild(src),extras)
        else:ob,p,c,w,uv=anatomy()
'''+tail[tail.index('        export(ob'):].replace("        render(label+'-rebuilt.png')","        if not giant: render('Knight.png')")
exec(tail)
review=Path(__file__).with_name('review_forms.py').read_text()
exec(review.replace('BriarForms.bytes','RootBodyStage.bytes').replace('BriarReady.bytes','RootBody.bytes').replace('audit.json','RootAudit.json').replace("'05-'","'09-'"))

