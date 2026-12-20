"""Run with Blender factory startup. Stage source review and native data first."""
import bpy, json, struct, sys, base64, shutil
import numpy as np
import re
from pathlib import Path
from mathutils import Vector, Quaternion
here=Path(__file__).resolve().parent
sys.path.insert(0,str(here))
root=here.parents[2]
assets=root/'PortReference/Reference/app/assets'
raw=(assets/'broc.glb').read_bytes()
end=20+struct.unpack_from('<I',raw,12)[0]
g=json.loads(raw[20:end])
skin=json.loads((assets/'colossus.json').read_text())
nodes=g['nodes']
names=[n['name'] for n in nodes]
assert len(set(names))==len(names)==41 and names[-1]=='Growth'
def view(i):
    v=g['bufferViews'][i]
    a=end+8+v.get('byteOffset',0)
    assert not v.get('byteStride')
    return raw[a:a+v['byteLength']]
def data(i):
    a=g['accessors'][i]
    width=dict(SCALAR=1,VEC2=2,VEC3=3,VEC4=4)[a['type']]
    if 'sparse' in a:
        s=a['sparse']
        arr=np.zeros((a['count'],width),'f')
        ids=np.frombuffer(view(s['indices']['bufferView']),{5123:'H',5121:'B'}[s['indices']['componentType']])
        arr[ids]=np.frombuffer(view(s['values']['bufferView']),'f').reshape(-1,width)
        return arr
    return np.frombuffer(view(a['bufferView']),{5123:'H',5126:'f'}[a['componentType']],offset=a.get('byteOffset',0)).reshape(-1,width)
parents={i:p for p,n in enumerate(nodes) for i in n.get('children',[])}
tracks={}
for anim in g['animations']:
    for c in anim['channels']:
        s=anim['samplers'][c['sampler']]
        assert np.allclose(data(s['input']).flatten(),np.arange(547)/60)
        t=c['target']
        tracks[t['node'],t['path']]=data(s['output'])
def put(*x): f.write(struct.pack('<'+'i'*len(x),*x))
def floats(x): f.write(np.asarray(x,dtype='<f4').tobytes())
from mathutils import Matrix,kdtree
from motion import bake,gait
import bmesh,math
out=root/'Authoring/Source/pickle'
preview=root/'Docs/Champions/pickle/Previews'
B=np.array([[1,0,0],[0,0,-1],[0,1,0]])
U=np.diag([-1,1,1])
def xyz(v):return np.asarray(v)@B.T
def activate(o):
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active=o
    o.select_set(True)
def obj(name,d):
    o=bpy.data.objects.new(name,d)
    scene.collection.objects.link(o)
    return o
def geom(name,p,t):
    m=bpy.data.meshes.new(name)
    m.from_pydata(xyz(p).tolist(),[],t.tolist())
    m.update()
    return obj(name,m)
def val(i,prop,default):
    return tracks[i,prop][frame] if (i,prop) in tracks else nodes[i].get(prop,default)
def matrix(i):
    if i not in parents:return np.eye(4)
    x,y,z,w=val(i,'rotation',[0,0,0,1])
    m=np.eye(4)
    m[:3,:3]=np.array(Quaternion((w,x,y,z)).to_matrix())@np.diag(val(i,'scale',[1]*3))
    m[:3,3]=val(i,'translation',[0]*3)
    return matrix(parents[i])@m
def rigid(name):
    i=names.index(name)
    if name=='FloretCaster' and forged:
        from sword import forge
        p,t,color,uv=forge(M[i])
        return p,t,color,np.tile(np.eye(len(names))[i],(len(p),1)),uv
    pr=g['meshes'][nodes[i]['mesh']]['primitives'][0]
    a=pr['attributes']
    p=data(a['POSITION'])@M[i,:3,:3].T+M[i,:3,3]
    color=data(a['COLOR_0']) if 'COLOR_0' in a else np.ones_like(p)
    uv=data(a['TEXCOORD_0'])*[1,-1]+[0,1] if 'TEXCOORD_0' in a else np.zeros((len(p),2))
    return p,data(pr['indices']).reshape(-1,3).astype(int),color,np.tile(np.eye(len(names))[i],(len(p),1)),uv
def combine(parts):
    p,t,c,w,uv=zip(*parts)
    return np.vstack(p),np.vstack([a+b for a,b in zip(t,np.cumsum([0]+list(map(len,p))))]),np.vstack(c),np.vstack(w),np.vstack(uv)
def core():
    if not giant:return combine([rigid(n) for n in skin['names']])
    p=np.reshape(skin['pos'],(-1,3))
    w=np.zeros((len(p),len(names)))
    q=np.zeros_like(p)
    for j,n in enumerate(skin['names']):
        i=names.index(n)
        w[:,i]=np.sum((np.reshape(skin['ids'],(-1,4))==j)*np.reshape(skin['weights'],(-1,4)),axis=1)
        q+=w[:,i,None]*((p-skin['rest'][j])@M[i,:3,:3].T+M[i,:3,3])
    return q,np.reshape(skin['tri'],(-1,3)),np.reshape(skin['rgb'],(-1,3)),w,np.zeros((len(p),2))
def rebuild(src):
    p,t,c,w,_=src
    if not giant:
        # Solid cross sections inside the source's open leaf cuffs.
        for side in (-1,1):
            rings=[(.075,.072,0),(.155,.089,.006),(.24,.086,.017),(.34,.111,.035),(.43,.112,.051),(.48,.105,.055),(.58,.116,.04),(.71,.132,.023),(.83,.126,.008),(.91,.096,0)]
            start=len(p)
            points=[];faces=[]
            for k,(y,r,z) in enumerate(rings):
                for j in range(24):
                    a=j*math.tau/24
                    points.append([side*.198+r*math.cos(a),y,z+r*.97*math.sin(a)])
                    if k:
                        a=start+(k-1)*24+j;b=start+(k-1)*24+(j+1)%24
                        faces.extend([(a,a+24,b),(b,a+24,b+24)])
            end=start+len(points)-24
            for j in range(1,23):
                faces.extend([(start,start+j,start+j+1),(end,end+j+1,end+j)])
            t=np.vstack([t,faces]);p=np.vstack([p,points])
    ob=geom('Sculpt',p,t)
    activate(ob)
    me=ob.data
    me.remesh_voxel_size=.016 if giant else .014
    bpy.ops.object.voxel_remesh()
    bm=bmesh.new();bm.from_mesh(me)
    # Retain the connected anatomical shell, removing internal bubbles.
    islands=[]
    for v in bm.verts:
        if v.tag:continue
        v.tag=True; group=[v]
        for u in group:
            for e in u.link_edges:
                z=e.other_vert(u)
                if not z.tag:z.tag=True;group.append(z)
        islands.append(group)
    islands.sort(key=len,reverse=True)
    print('shells',list(map(len,islands))[:12],flush=True)
    bmesh.ops.delete(bm,geom=sum(islands[1:],[]),context='VERTS')
    for _ in range(5):bmesh.ops.smooth_vert(bm,verts=list(bm.verts),factor=.58,use_axis_x=True,use_axis_y=True,use_axis_z=True)
    bm.to_mesh(me);bm.free();me.update()
    q=np.array([v.co[:] for v in me.vertices])@B
    q[:,1]-=q[:,1].min()
    print('bounds',q.min(0),q.max(0),flush=True)
    assert q[:,1].max()>1.6 and np.ptp(q[:,0])>1.35
    tree=kdtree.KDTree(len(c))
    for i,v in enumerate(p[:len(c)]):tree.insert(v,i)
    tree.balance()
    nearest=np.array([tree.find(v)[1] for v in q])
    mix=np.hstack((c[nearest],w[nearest]))
    edges=np.array([e.vertices[:] for e in me.edges])
    a,b=np.vstack((edges,edges[:,::-1])).T
    count=np.bincount(a)[:,None]
    for _ in range(14):
        avg=np.zeros_like(mix)
        np.add.at(avg,a,mix[b])
        mix=.3*mix+.7*avg/count
    x,y,z=q.T
    # Deltoid and calf fullness, shallow longitudinal fibres and knuckle mottling.
    n=np.array([v.normal[:] for v in me.vertices])@B
    side=np.clip((abs(x)-.29)*5,0,1)
    swell=(.025*np.exp(-((y-1.48)/.16)**2)*side+.012*np.exp(-((y-.32)/.10)**2))
    fibre=np.sin(56*x+2*np.sin(8*y)+42*z)*np.cos(34*z-5*y)
    fleck=np.sin(91*x+43*z)*np.cos(84*y-77*z)
    q+=n*(swell+.002*fibre)[:,None]*np.clip(y[:,None]*8,0,1)
    color=mix[:,:3]*(1+.10*fibre+.06*fleck+.09*n[:,1])[:,None]
    faces=[tuple(f.vertices) for f in me.polygons]
    bpy.data.objects.remove(ob,do_unlink=True)
    return q,faces,color,mix[:,3:],np.zeros((len(q),2))
def create(body,extras):
    p,faces,c,w,uv=body
    pieces=[body]+[rigid(n) for n in extras]+[rigid('Portrait')]
    polys=[];offset=0
    for coords,fs,*_ in pieces:
        polys.extend([tuple(int(v)+offset for v in face) for face in fs])
        offset+=len(coords)
    p,c,w,uv=[np.vstack([part[j] for part in pieces]) for j in [0,2,3,4]]
    m=bpy.data.meshes.new(label)
    m.from_pydata(xyz(p).tolist(),[],polys)
    m.materials.append(green);m.materials.append(portrait);m.materials.append(leaf)
    m.polygons.foreach_set('use_smooth',np.ones(len(polys),bool))
    facecount=len(pieces[-1][1])
    mid=np.zeros(len(polys),'i');mid[-facecount:]=1
    if forged and not giant:
        mid[-facecount-len(pieces[-2][1]):-facecount]=2
    m.polygons.foreach_set('material_index',mid)
    col=m.color_attributes.new(name='Rind',type='FLOAT_COLOR',domain='POINT')
    col.data.foreach_set('color',np.column_stack([c,np.ones(len(p))]).astype('f').ravel())
    layer=m.uv_layers.new(name='FaceUV')
    ids=np.zeros(len(m.loops),'i')
    m.loops.foreach_get('vertex_index',ids)
    layer.data.foreach_set('uv',uv[ids].astype('f').ravel())
    m.update()
    return obj(label,m),p,c,w,uv
def rig(ob,w):
    ids=np.argsort(-w,axis=1)[:,:4]
    weights=np.take_along_axis(w,ids,axis=1)
    weights/=weights.sum(1)[:,None]
    assert np.isfinite(weights).all()
    used=set(ids[weights>0])
    for i in list(used):
        while i in parents:
            i=parents[i];used.add(i)
    arm=obj('BriarRig',bpy.data.armatures.new(label+' skeleton'))
    activate(arm);bpy.ops.object.mode_set(mode='EDIT')
    bones={}; rotations={}
    for i in sorted(used):
        a=M[i,:3,:3];r=a/np.linalg.norm(a,axis=0)
        rotations[i]=r
        b=bones[i]=arm.data.edit_bones.new(names[i])
        b.head=xyz(M[i,:3,3]);b.tail=b.head+Vector((0,.1,0))
        m=Matrix((B@r@B.T).tolist()).to_4x4()
        m.translation=b.head;b.matrix=m
    for i in used:
        if i in parents:bones[i].parent=bones[parents[i]]
    bpy.ops.object.mode_set(mode='OBJECT')
    for i in sorted(used):
        v=ob.vertex_groups.new(name=names[i])
        rows,cols=np.where((ids==i)&(weights>0))
        val=weights[rows,cols]
        if len(rows):v.add(rows[val==1].tolist(),1,'REPLACE')
        for index,value in zip(rows[val<1],val[val<1]):v.add([int(index)],float(value),'REPLACE')
    ob.modifiers.new('Briar skin','ARMATURE').object=arm
    arm.show_in_front=True;arm.data.display_type='STICK'
    loops={}
    for i in sorted(used):
        n=names[i];b=arm.pose.bones[n]
        b.rotation_mode='QUATERNION'
        if not re.match('^(Body|Arm|Glove|Fist|Pod|FloretCaster|Crest)',n):continue
        keys=[]
        for tick in range(241):
            a=math.tau*tick/240
            sin=math.sin
            side=-1 if '-' in n else 1
            breath=sin(2*a-.6)
            glance=sin(a)*(.5+.5*math.cos(2*a+.8))
            if n=='Body':angles=[(19 if giant else 3)+(3 if giant else 1.7)*breath,8*glance,2*sin(a)]
            elif n.startswith('Arm'):angles=[(6 if giant else 4)*sin(2*a-.95)+2*side*sin(a),side*3*sin(a),side*4*breath]
            elif n.startswith('Glove'):angles=[6*sin(2*a-1.4),side*6*sin(a-.3),3*sin(3*a)]
            elif n.startswith('Fist'):angles=[5*sin(2*a-1.75),side*5*sin(3*a-.8),0]
            elif n=='FloretCaster':angles=[-14+10*sin(2*a-1.25),32+3*sin(a-.45),-50+5*sin(3*a)]
            else:angles=[3*sin(2*a+i),0,2*sin(3*a+i)]
            q=Quaternion((1,0,0),math.radians(angles[0]))@Quaternion((0,1,0),math.radians(angles[1]))@Quaternion((0,0,1),math.radians(angles[2]))
            delta=carry.inverted()@q if n=='FloretCaster' else q
            keys.append([delta.x,-delta.y,-delta.z,delta.w])
            if tick%4==0:
                b.rotation_quaternion=Quaternion((q.w,q.x,-q.z,q.y));b.keyframe_insert('rotation_quaternion',frame=tick)
        assert np.allclose(keys[0],keys[-1],atol=1e-6)
        loops[i]=keys
    arm.animation_data.action.name=label+' Idle'
    return ids,weights,loops
def render(file):
    scene.render.filepath=str(preview/file)
    bpy.ops.render.render(write_still=True)
def studio():
    scene.world=bpy.data.worlds.new('Dusk')
    scene.world.color=(.055,.075,.095)
    def aim(o,p):o.rotation_euler=(Vector(p)-o.location).to_track_quat('-Z','Y').to_euler()
    for pos,power,color,size in [((-3,-4,5),420,(1,.86,.65),3),((3,-2,3),170,(.55,.79,1),3),((1,3,4),620,(.68,1,.86),2)]:
        bpy.ops.object.light_add(type='AREA',location=pos)
        o=bpy.context.object;o.data.energy=power;o.data.color=color;o.data.size=size;aim(o,(0,0,1))
    bpy.ops.object.camera_add(location=(2.9,-8,2.95) if giant else (-2,-8,3.3))
    cam=scene.camera=bpy.context.object
    cam.data.type='ORTHO';cam.data.ortho_scale=4.15 if giant else 5.5
    aim(cam,(0,0,1.26) if giant else (-1.37,0,1.2))
    bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.006))
    floor=bpy.context.object;floor.name='Studio floor'
    mat=bpy.data.materials.new('Graphite');mat.use_nodes=True
    mat.node_tree.nodes.get('Principled BSDF').inputs[0].default_value=(.026,.046,.059,1)
    floor.data.materials.append(mat)
    scene.render.engine='CYCLES';scene.cycles.samples=5
    scene.render.threads_mode='FIXED';scene.render.threads=2
    scene.render.resolution_x=640 if giant else 800;scene.render.resolution_y=576 if giant else 500
    scene.render.image_settings.file_format='PNG'
    scene.render.resolution_percentage=100
def export(ob,p,c,w,uv):
    ids,weights,loops=rig(ob,w)
    me=ob.data;me.calc_loop_triangles()
    tri=np.array([t.vertices[:] for t in me.loop_triangles])
    mid=np.array([t.material_index for t in me.loop_triangles])
    normals=np.array([v.normal[:] for v in me.vertices])@B
    assert np.isfinite(normals).all() and tri.max()<len(p)
    put(len(p));floats(p@U);floats(normals@U);floats(c);floats(uv)
    f.write(ids.astype('B').tobytes());floats(weights)
    for slot in [0,1,2]:
        ix=tri[mid==slot][:,[0,2,1]]
        put(ix.size);f.write(ix.astype('<i').tobytes())
    for m in M:
        inv=np.linalg.inv(m);inv[:3,:3]=U@inv[:3,:3]@U;inv[:3,3]=U@inv[:3,3]
        floats(inv)
    put(len(loops))
    for i,keys in loops.items():put(i);floats(keys)
    for n in names:
        for j in range(61):
            d,q=gait(n,j/60,giant)
            floats([-d[0],d[1],d[2],q.x,-q.y,-q.z,q.w])
    print(label,len(p),len(tri),'blended',sum(weights[:,1]>0),'max error',np.max(abs(weights.sum(1)-1)),flush=True)
image=view(g['images'][0]['bufferView'])
from motion import offset
carry=offset('FloretCaster',341)[1]
source=tracks.copy()
bake(nodes,tracks)
(out/'Portrait.jpg').write_bytes(image)
with (out/'BriarForms.bytes').open('wb') as f:
    put(len(names))
    for i,n in enumerate(nodes):
        name=n['name'].encode();f.write(bytes([len(name)])+name);put(parents.get(i,-1))
        for key,default in [('translation',[0]*3),('rotation',[0,0,0,1]),('scale',[1]*3)]:
            arr=tracks.get((i,key),[n.get(key,default)])
            put(len(arr));floats(arr)
    put(len(image));f.write(image)
    pcm=base64.b64decode(json.loads((assets/'calls.json').read_text())['pickle'][0])
    put(len(pcm));f.write(pcm)
    tracks=source
    for giant in [False,True]:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        scene=bpy.context.scene
        scene.render.fps=60;scene.frame_start=0;scene.frame_end=239
        frame=93 if giant else 341
        label='Brocclk' if giant else 'Broccosloan'
        M=np.array([matrix(i) for i in range(len(names))])
        M[names.index('Crest'),:3,:3]*=.74
        studio()
        green=bpy.data.materials.new('Rind');green.use_nodes=True
        tree=green.node_tree
        attr=tree.nodes.new('ShaderNodeVertexColor');attr.layer_name='Rind'
        tree.links.new(attr.outputs[0],tree.nodes.get('Principled BSDF').inputs[0])
        portrait=bpy.data.materials.new('PortraitSkin');portrait.use_nodes=True
        tree=portrait.node_tree
        tex=tree.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(out/'Portrait.jpg'));tex.image.pack()
        tree.links.new(tex.outputs[0],tree.nodes.get('Principled BSDF').inputs[0])
        leaf=green.copy();leaf.name='Rootstock'
        tree=leaf.node_tree
        shader=tree.nodes.get('Principled BSDF')
        shader.inputs['Metallic'].default_value=.32
        shader.inputs['Roughness'].default_value=.37
        tree.links.new(next(o for o in tree.nodes if o.type=='VERTEX_COLOR').outputs[0],shader.inputs['Emission Color'])
        split=tree.nodes.new('ShaderNodeSeparateXYZ')
        tree.links.new(tree.nodes.new('ShaderNodeTexCoord').outputs['UV'],split.inputs[0])
        tree.links.new(split.outputs['Y'],shader.inputs['Emission Strength'])
        extras=['Jack-1','Jack1','Crest']+(['Talons-1','Talons1']+['Pod'+str(i) for i in range(6)] if giant else ['PulseHeart','FloretCaster'])
        forged=False
        src=core()
        initial=create(src,extras)[0]
        render(label+'-original.png')
        bpy.data.objects.remove(initial,do_unlink=True)
        forged=True
        if not giant:extras.remove('PulseHeart')
        ob,p,c,w,uv=create(rebuild(src),extras)
        export(ob,p,c,w,uv)
        scene.frame_set(20)
        activate(ob)
        bpy.ops.wm.save_as_mainfile(filepath=str(out/('05-'+label+'.blend')))
        render(label+'-rebuilt.png')


