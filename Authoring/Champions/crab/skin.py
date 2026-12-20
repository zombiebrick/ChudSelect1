import bpy as b, mathutils as m, pathlib, sys, math, gzip, struct, json
from math import sin,cos,pi,radians
V=m.Vector
here=pathlib.Path(__file__).resolve().parent
src=here.parents[1]/'Source/crab'
out=here.parents[2]/'Docs/Champions/crab/Previews'
args=sys.argv[sys.argv.index('--')+1:]
def studio(label,size=600):
    sc=b.context.scene
    for mat in b.data.materials:
        if not mat.use_nodes: continue
        tree=mat.node_tree
        node=tree.nodes.get('Principled BSDF')
        if node:
            if mat.name!='Slate' and not node.inputs[0].is_linked:tree.links.new(tree.nodes.new('ShaderNodeVertexColor').outputs[0],node.inputs[0])
            node.inputs['Roughness'].default_value=.69
    sc.world=b.data.worlds.new('Midnight')
    sc.world.color=(.27,.32,.44)
    b.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.001))
    mat=b.data.materials.new('Slate')
    mat.use_nodes=True
    mat.node_tree.nodes.get("Principled BSDF").inputs[0].default_value=(.032,.049,.083,1)
    b.context.object.data.materials.append(mat)
    for pos,col,power,sz in [((-3,-4,5),(1,.82,.65),430,4),((2,-4,2),(.64,.82,1),230,3),((1,2,4),(.65,.85,1),640,2)]:
        b.ops.object.light_add(type='AREA',location=pos)
        light=b.context.object
        light.rotation_euler=(V((0,0,1.5))-light.location).to_track_quat('-Z','Y').to_euler()
        light.data.color=col
        light.data.energy=power
        light.data.shape='DISK'
        light.data.size=sz
    b.ops.object.camera_add(location=(-2.7,-9,2.85 if human else 4.45))
    cam=sc.camera=b.context.object
    cam.rotation_euler=(V((0,0,1.29 if human else 1.46))-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.type='ORTHO'
    cam.data.ortho_scale=3.05 if human else 3.65
    sc.render.engine='CYCLES'
    sc.cycles.samples=6 if size<900 else 12
    sc.cycles.use_denoising=True
    sc.render.resolution_x=int(size*(.8 if human else 1))
    sc.render.resolution_y=size
    if 'compare' in args:
        sc.render.resolution_x=int(size*(1.28 if human else 2.15))
        cam.data.ortho_scale*=sc.render.resolution_x/size
    sc.render.filepath=str(out/(label+'.png'))
    b.ops.render.render(write_still=True)
def original():
    global human
    for name in ('kacper','crabPhoto'):
        human=name=='kacper'
        b.ops.wm.open_mainfile(filepath=str(src/(name+'-00.blend')))
        if human:
            for key in ('Vintage','Treat','Meal'): b.data.objects[key].hide_render=True
        else:
            b.data.objects['Tome'].location.z=.577
            b.data.objects['Body'].location.z=.824
        studio(name+'-before',760)
if 'original' in args: original()
def smooth(a,c,x):
    t=min(1,max(0,(x-a)/(c-a)))
    return t*t*(3-2*t)
def make(name,version):
    global human
    human=name=='kacper'
    b.ops.wm.open_mainfile(filepath=str(src/(name+'-00.blend')))
    sc=b.context.scene
    if not human:
        sc.objects['Tome'].location.z=.577
        sc.objects['Body'].location.z=.824
        b.context.view_layer.update()
    obs=list(sc.objects)
    pos=[];cols=[];faces=[];tex=[];weights=[];mats=[];slots=[]
    pivots={};parents={}
    def adjust(p,key):
        x,y,z=p
        if not human:return V(p)
        if key.startswith(('Hip','Knee','Foot')):
            s=1 if x>0 else -1
            x+=s*(.022+.062*(1-smooth(.13,1.26,z)))
            y+=.042*s
        if key in ('Hair','Head','BenFace','Beard'):
            x*=1.106;y*=1.07;z=2.065+(z-2.065)*1.085
        if key.startswith(('Arm','Fist','Glove','Sleeve')):x*=1.085
        if key in ('Body','Hoodie'):
            if key=='Body' and z>1.89:
                x*=.68;y*=.66
            x*=1+.056*smooth(1.35,1.94,z)
        return V((x,y,z))
    for o in obs:
        k=o.name
        if human and (k.startswith('Coat') or k in ('Vintage','Treat','Meal','Hat')):continue
        parent=o.parent.name if o.parent else ''
        if human and k not in ('Body','Head','Arm1','Arm-1','Glove1','Glove-1','Fist1','Fist-1','Hip1','Hip-1','Knee1','Knee-1','Foot1','Foot-1'):continue
        pivots[k]=adjust(o.matrix_world.translation,k)
        parents[k]=parent
    if not human:
        for side,s in [('L',-1),('R',1)]:
            hinge='Hinge'+side
            pivots[hinge]=pivots['Tome']+V((s*.122,0,0))
            parents[hinge]='Tome'
            for part in ('Marker','Folio','Leaf'):parents[part+side]=hinge
    def w(key,other=None,f=0):
        if not other or f<.001:return [(key,1)]
        if f>.999:return [(other,1)]
        return [(key,1-f),(other,f)]
    def vertex(p,c,weight,uv=(0,0)):
        pos.append(p);cols.append((*c[:3],1));weights.append(weight);tex.append(uv)
    def poly(ids,slot=0):
        faces.append(ids);slots.append(slot)
    for o in obs:
        key=o.name
        if o.type!='MESH':continue
        if human and (key.startswith(('Coat','Hip','Knee')) or key in ('Vintage','Treat','Meal','Hat')):continue
        mesh=o.data
        attr=mesh.color_attributes.active_color
        uv=mesh.uv_layers.active
        bone=key if key in pivots else parents.get(key,o.parent.name if o.parent else '')
        if key=='Hoodie':bone='Body'
        for mat in mesh.materials:
            if mat not in mats:mats.append(mat)
        indices={}
        for polygon in mesh.polygons:
            if key=='Tome':bone='HingeL'
            if key=='LeafL':bone='HingeR' if sum(mesh.vertices[ix].co.x for ix in polygon.vertices)>0 else 'LeafL'
            ids=[]
            for i in polygon.loop_indices:
                j=mesh.loops[i].vertex_index
                idx=(tuple(mesh.vertices[j].co),tuple(uv.data[i].uv) if uv else (0,0),bone,tuple(attr.data[j if attr.domain=='POINT' else i].color) if attr else ())
                if idx not in indices:
                    p=adjust(o.matrix_world@mesh.vertices[j].co,key)
                    x,y,z=p
                    c=attr.data[j if attr.domain=='POINT' else i].color[:] if attr else (1,1,1)
                    weight=w(bone)
                    if human:
                        if key.startswith(('ArmCloth','Sleeve','Glove','Arm')):
                            side='-1' if x<0 else '1'
                            elbow='Glove'+side
                            arm='Arm'+side
                            f=smooth(.108,-.089,z-1.56+(.52*(y+.02) if x<0 else 0))
                            weight=w(arm,elbow,f) if z<1.83 else w(arm,'Body',.48*smooth(.47,.23,abs(x)))
                        if key=='Body' and z>1.94:weight=w('Body','Head',smooth(1.96,2.14,z))
                        if key=='Hoodie' or key.startswith(('ArmCloth','Sleeve')):
                            c=[v*(.91+.055*sin(186*z+18*x)+.035*cos(214*x+39*y)) for v in c[:3]]
                    else:
                        if key.startswith('CatTail'):
                            weight=w(bone,parents[bone],.45*smooth(.23,0,(p-pivots[bone]).length))
                        if key.startswith(('CatArm','CatLeg','CatWrist','CatBoot','Ear')):
                            weight=w(bone,parents[bone],.44*smooth(.235,.02,(p-pivots[bone]).length))
                        if key=='Body' and z>1.64:weight=w('Body','Head',.4*smooth(1.64,1.93,z))
                    indices[idx]=len(pos)
                    vertex(p,c,weight,idx[1])
                ids.append(indices[idx])
            if len(set(ids))==len(ids):poly(ids,mats.index(mesh.materials[polygon.material_index]))
    if human:
        # Continuous elliptical trouser loops. Additional rings hold the cuff and bend at the knee.
        rings=[(.145,.109,.12),(.18,.116,.126),(.204,.118,.13),(.215,.128,.136),(.245,.127,.13),(.27,.115,.125),(.31,.123,.128),(.39,.121,.14),(.469,.126,.145),(.51,.127,.139),(.548,.12,.132),(.563,.131,.143),(.586,.124,.133),(.61,.132,.144),(.65,.134,.146),(.68,.14,.153),(.706,.131,.14),(.73,.144,.147),(.754,.14,.155),(.81,.147,.16),(.95,.162,.18),(1.08,.169,.182),(1.19,.165,.169),(1.248,.139,.14)]
        for s in (-1,1):
            side=str(s)
            base=len(pos)
            for h,(z,rx,ry) in enumerate(rings):
                center=adjust((.153*s,-.046*sin(pi*(z-.14)/1.1),z),'Hip'+side)
                tuck=smooth(.97,1.178,z)
                center.x-=s*.046*tuck
                center.y*=1-.8*tuck
                rx*=1-.23*tuck;ry*=1-.32*tuck
                weight=w('Knee'+side,'Hip'+side,smooth(.53,.805,z)) if z>.34 else w('Knee'+side,'Foot'+side,smooth(.295,.133,z))
                for j in range(36):
                    a=2*pi*j/36
                    r=1+.017*cos(9*a+4*z)+.012*sin(14*a+9*z)
                    p=center+V((rx*cos(a)*r,ry*sin(a)*r,.007*sin(2*a+z*17)))
                    light=(.78+.13*sin(3*a+z*19)+.06*cos(13*a+z*7)+.04*sin(39*z+7*a))
                    if h in (1,4,10,16):light*=.83
                    if (j==0 and s==1) or (j==18 and s==-1):light*=.68
                    vertex(p,(.62*light,.57*light,.49*light),weight)
                    if h:
                        i=base+h*36+j
                        k=base+h*36+(j+1)%36
                        poly((i-36,k-36,k,i))
            poly(tuple(reversed(range(base,base+36))))
            poly(tuple(range(len(pos)-36,len(pos))))
            # Tailored cargo pocket and flap following the upper leg.
            for z,depth,height,color in [(.905,.026,.113,(.395,.354,.286)),(.99,.034,.038,(.49,.45,.37))]:
                base=len(pos)
                for dz,scale in [(-height,.78),(-height+.014,1),(height-.014,1),(height,.78)]:
                    for j in range(16):
                        a=pi*j/8
                        vertex(V((s*.337+depth*cos(a)*scale,-.04+.042*s+.11*sin(a)*scale,z+dz)),color,w('Hip'+side))
                        if len(pos)-base>16:
                            i=len(pos)-1;k=i+1 if j<15 else i-15
                            poly((i-16,k-16,k,i))
                poly(tuple(range(len(pos)-16,len(pos))))
                poly(tuple(reversed(range(base,base+16))))
            # Thumb pad folding around the fingers, with tapered tip.
            base=len(pos)
            center=pivots['Fist'+side]+V((-.061*s,-.079,-.002 if s==-1 else -.052))
            for row,(height,radius) in enumerate([(-.057,.009),(-.043,.028),(-.02,.034),(.006,.032),(.031,.026),(.045,.014),(.048,.002)]):
                for j in range(16):
                    a=j*pi/8
                    vertex(center+V((radius*cos(a)+s*.52*height,radius*sin(a),height)),(.57,.279,.175),w('Fist'+side))
                    if row:
                        i=len(pos)-1;k=i+1 if j<15 else i-15
                        poly((i-16,k-16,k,i))
            poly(tuple(range(len(pos)-16,len(pos))))
            poly(tuple(reversed(range(base,base+16))))
        # Rib-knit collar with a rolled lip following the hood opening.
        base=len(pos)
        for row,(z,rad) in enumerate([(1.915,.146),(1.947,.188),(1.98,.186),(2.017,.16),(2.04,.153),(2.046,.147),(2.034,.133),(2.015,.119)]):
            for j in range(112):
                a=j*2*pi/112
                r=rad+.002*(-1)**j
                color=tuple(v*(.86+.14*(-1)**j) for v in (.32,.027,.036))
                vertex((r*cos(a),r*sin(a)-.052,z+.03*sin(a)),color,w('Body','Head',.24*smooth(1.96,2.04,z)))
                if row:
                    i=len(pos)-1;k=i+1 if j<111 else i-111
                    poly((i-112,k-112,k,i))
        # Finish the ribbed hem over the pelvis and bridge the gap between the trouser tops.
        base=len(pos)
        for h,(z,rx,ry) in enumerate([(1.014,.12,.095),(1.046,.249,.17),(1.09,.32,.20),(1.128,.34,.21),(1.134,.35,.223),(1.16,.352,.224),(1.196,.349,.221),(1.218,.337,.213),(1.248,.312,.202)]):
            for j in range(128):
                a=2*pi*j/128
                rib=1+.008*(-1)**j
                color=(.515,.475,.411) if h<4 else tuple(v*(.83+.12*(-1)**j) for v in (.66,.68,.7))
                vertex((rx*cos(a)*rib,ry*sin(a)*rib-.009,z),color,w('Body'))
                if h:
                    i=base+h*128+j;k=base+h*128+(j+1)%128
                    poly((i-128,k-128,k,i))
        poly(tuple(reversed(range(base,base+128))))
    for o in obs:b.data.objects.remove(o,do_unlink=True)
    geo=b.data.meshes.new(name+' Skin')
    geo.from_pydata(pos,[],faces)
    geo.update()
    for mat in mats:geo.materials.append(mat)
    geo.polygons.foreach_set('material_index',slots)
    geo.polygons.foreach_set('use_smooth',[True]*len(slots))
    color=geo.color_attributes.new(name='Color',type='FLOAT_COLOR',domain='POINT')
    color.data.foreach_set('color',[v for c in cols for v in c])
    uv=geo.uv_layers.new(name='UVMap')
    uv.data.foreach_set('uv',[v for l in geo.loops for v in tex[l.vertex_index]])
    obj=b.data.objects.new(name+' Skin',geo)
    sc.collection.objects.link(obj)
    for mat in mats:
        tree=mat.node_tree
        node=tree.nodes.get('Principled BSDF')
        if node and not node.inputs[0].is_linked:tree.links.new(tree.nodes.new('ShaderNodeVertexColor').outputs[0],node.inputs[0])
    arm=b.data.armatures.new(name+' Skeleton')
    rig=b.data.objects.new(name+' Rig',arm)
    sc.collection.objects.link(rig)
    b.context.view_layer.objects.active=rig
    rig.select_set(True)
    b.ops.object.mode_set(mode='EDIT')
    for key,p in pivots.items():
        bone=arm.edit_bones.new(key)
        bone.head=p;bone.tail=p+V((0,.14,0))
    for key,parent in parents.items():
        if parent:arm.edit_bones[key].parent=arm.edit_bones[parent]
    b.ops.object.mode_set(mode='OBJECT')
    groups={k:obj.vertex_groups.new(name=k) for k in pivots}
    for i,weight in enumerate(weights):
        for k,f in weight:groups[k].add([i],f,'REPLACE')
    obj.modifiers.new('Skin','ARMATURE').object=rig
    obj.parent=rig
    rig.show_in_front=True
    arm.display_type='STICK'
    sc.frame_start=1;sc.frame_end=144;sc.render.fps=24
    for frame in range(1,146,4):
        a=(frame-1)*pi/72
        breath=sin(2*a)
        glance=smooth(.15,.93,sin(a-.45))
        for pb in rig.pose.bones:
            k=pb.name
            xyz=(0,0,0);d=(0,0,0)
            if human:
                if k=='Body':xyz=(1.4*breath,-1.45*sin(a),-3.3*sin(a));d=(.013*sin(a),0,.009*breath)
                if k=='Head':xyz=(-3+19*glance+1.5*breath,4*glance,-19*glance+3*sin(a))
                if k=='Arm-1':xyz=(-7-8*glance+2*breath,0,3*glance)
                if k=='Glove-1':xyz=(-4-13*glance,-6*glance,8*glance)
                if k=='Arm1':xyz=(3*sin(a+.3),-4+2*breath,-2)
                if k=='Glove1':xyz=(-3+2*breath,0,0)
            else:
                if k=='Tome':d=(.023*sin(a),0,.042*breath);xyz=(1.25*sin(a),2*sin(a),0)
                if k=='Body':d=(0,0,.017*breath);xyz=(0,2*sin(a),-12*glance)
                if k=='Head':xyz=(2*breath+5*glance,8*glance,7*sin(a)-18*glance)
                if k.startswith('Ear'):xyz=(11*sin(a*12)*glance*(1 if k=='EarL' else -.62),0,0)
                if k.startswith('CatTail'):
                    j=int(k[-1]);xyz=(4*cos(2*a-.53*j),0,6*sin(2*a-.54*j))
                if k.startswith('Leaf'):xyz=(0,(1 if k.endswith('L') else -1)*(2+1.6*sin(4*a)),0)
                if k=='CatArmL':xyz=(-24*glance,0,0)
            pb.rotation_mode='XYZ'
            pb.rotation_euler=tuple(radians(x) for x in xyz)
            pb.location=d
            for path in ('rotation_euler','location'):pb.keyframe_insert(data_path=path,frame=frame)
    rig.animation_data.action.name=name+' | Six second idle'
    sc.frame_set(1)
    print('CHECKPOINT',name,len(pos),len(faces),list(pivots),flush=True)
    path=src/(name+'-'+version+'.blend')
    assert not path.exists(),path
    b.ops.wm.save_as_mainfile(filepath=str(path))
    sc.frame_set(42)
    studio(name+'-'+version,660)
if 'make' in args:
    for name in args[2:]:make(name,args[1])



C=m.Matrix(((1,0,0),(0,0,1),(0,-1,0)))
def export(name,version):
    b.ops.wm.open_mainfile(filepath=str(src/(name+'-'+version+'.blend')))
    sc=b.context.scene
    rig=b.data.objects[name+' Rig']
    obj=b.data.objects[name+' Skin']
    assert len([o for o in sc.objects if o.type=='MESH'])==1 and obj.modifiers[0].object==rig
    mesh=obj.data
    bones=list(rig.data.bones)
    bykey={bone.name:i for i,bone in enumerate(bones)}
    path=here/'stage'/('Skin_'+name+'.bytes')
    with gzip.open(path,'wb',compresslevel=4) as f:
        def put(fmt,*a): f.write(struct.pack('<'+fmt,*a))
        put('iii',20261217,len(bones),144)
        for i,bone in enumerate(bones):
            k=bone.name.encode()
            parent=bykey[bone.parent.name] if bone.parent else -1
            assert parent<i and len(k)<128
            put('B',len(k));f.write(k)
            put('i3f',parent,*(C@bone.head_local))
        def sample():
            row=[]
            for bone in bones:
                pb=rig.pose.bones[bone.name]
                mat=pb.parent.matrix.inverted()@pb.matrix if pb.parent else pb.matrix
                q=(C@mat.to_3x3()@C.transposed()).to_quaternion()
                row.extend([*(C@mat.translation),q.x,q.y,q.z,q.w])
            assert all(math.isfinite(v) for v in row)
            return row
        for frame in range(1,146):
            sc.frame_set(frame)
            data=sample()
            if frame==1:first=data
            if frame<145:put(str(len(data))+'f',*data)
        err=max(abs(x-y) for x,y in zip(first,data))
        assert err<.00001,err
        sc.frame_set(1)
        put('i',len(mesh.vertices))
        uv=mesh.uv_layers.active.data
        coords=[(0,0)]*len(mesh.vertices)
        for l in mesh.loops:coords[l.vertex_index]=tuple(uv[l.index].uv)
        colors=mesh.color_attributes.active_color.data
        blended=0
        for v in mesh.vertices:
            weights=[(bykey[obj.vertex_groups[g.group].name],g.weight) for g in v.groups]
            assert 1<=len(weights)<=2 and abs(sum(x[1] for x in weights)-1)<1e-5
            if len(weights)==2:blended+=1
            else:weights.append((0,0))
            data=(*(C@v.co),*(C@v.normal),*coords[v.index],*colors[v.index].color[:3])
            assert all(math.isfinite(x) for x in data)
            put('11fBBf',*data,weights[0][0],weights[1][0],weights[0][1])
        assert blended>100
        tris=[[] for _ in mesh.materials]
        mesh.calc_loop_triangles()
        for tri in mesh.loop_triangles:tris[tri.material_index].extend(reversed(tri.vertices))
        put('i',len(tris))
        for mat,indices in zip(mesh.materials,tris):
            assert indices and max(indices)<len(mesh.vertices)
            put('?i',any(n.type=='TEX_IMAGE' for n in mat.node_tree.nodes),len(indices))
            put(str(len(indices))+'i',*indices)
    results=dict(bones=len(bones),vertices=len(mesh.vertices),triangles=len(mesh.loop_triangles),blended=blended,loop_error=err,bytes=path.stat().st_size)
    print(name,results,flush=True)
    path.with_suffix('.json').write_text(json.dumps(results,indent=2))
def beauty(name,version,frame,size):
    global human
    human=name=='kacper'
    b.ops.wm.open_mainfile(filepath=str(src/(name+'-'+version+'.blend')))
    sc=b.context.scene
    sc.frame_set(frame)
    if human and 'book' in args:
        with b.data.libraries.load(str(src/('crabPhoto-'+version+'.blend'))) as (lib,loaded):
            loaded.objects=['crabPhoto Rig','crabPhoto Skin']
        for o in loaded.objects:sc.collection.objects.link(o)
        cat=b.data.objects['crabPhoto Rig']
        cat.animation_data_clear()
        for pb in cat.pose.bones:pb.matrix_basis=m.Matrix.Identity(4)
        p=cat.pose.bones
        p['Body'].scale=(.0001,)*3
        for side,s in [('L',-1),('R',1)]:
            h=p['Hinge'+side]
            h.rotation_mode='XYZ';h.rotation_euler.y=radians(-88*s)
            h.location.x=-.022*s
        p['Spine'].scale.x=.17
        hand=b.data.objects['kacper Rig'].pose.bones['Fist-1'].matrix.translation
        book=p['Tome']
        book.rotation_mode='XYZ';book.rotation_euler=(radians(-13),radians(12),radians(-67))
        book.scale=(.30,)*3
        book.location=hand+V((-.069,-.204,-.152))-book.bone.head_local
    studio(name+'-'+str(frame)+'-'+str(size),size)
if 'export' in args:
    for name in ('kacper','crabPhoto'):export(name,args[1])
if 'beauty' in args:
    for name in args[4:]:
        if name!='book':beauty(name,args[1],int(args[2]),int(args[3]))




def verify(name,version):
    import numpy as np
    b.ops.wm.open_mainfile(filepath=str(src/(name+'-'+version+'.blend')))
    sc=b.context.scene
    obj=b.data.objects[name+' Skin']
    with gzip.open(here/'stage'/('Skin_'+name+'.bytes'),'rb') as f:
        def read(fmt):return struct.unpack('<'+fmt,f.read(struct.calcsize('<'+fmt)))
        tag,n,frames=read('iii')
        assert tag==20261217 and frames==144
        parents=[];bind=[]
        for i in range(n):
            key=f.read(read('B')[0]).decode()
            parent,x,y,z=read('i3f')
            parents.append(parent)
            bind.append(m.Matrix.Translation((-x,-y,-z)))
        anim=np.frombuffer(f.read(28*n*frames),dtype='<f4').reshape(frames,n,7)
        count=read('i')[0]
        vertices=np.frombuffer(f.read(50*count),dtype=[('p','<f4',11),('a','u1'),('b','u1'),('w','<f4')])
        for _ in range(read('i')[0]):
            face,length=read('?i')
            assert np.frombuffer(f.read(length*4),dtype='<u4').max()<count
        assert not f.read(1)
    data=np.ones((count,4))
    data[:,:3]=vertices['p'][:,:3]
    worst=0
    for frame in (1,22,42,62,82,104,125,144):
        sc.frame_set(frame)
        geo=obj.evaluated_get(b.context.evaluated_depsgraph_get()).data
        expected=np.empty(count*3,dtype='f')
        geo.vertices.foreach_get('co',expected)
        expected=expected.reshape(-1,3)[:,[0,2,1]]*[1,1,-1]
        world=[]
        for row,parent in zip(anim[frame-1],parents):
            mat=m.Matrix.Translation(row[:3])@m.Quaternion((row[6],*row[3:6])).to_matrix().to_4x4()
            world.append(world[parent]@mat if parent>=0 else mat)
        transforms=np.array([t@r for t,r in zip(world,bind)])[:,:3,:]
        def apply(field):return np.einsum('ijk,ik->ij',transforms[vertices[field]],data)
        w=vertices['w'][:,None]
        actual=apply('a')*w+apply('b')*(1-w)
        worst=max(worst,float(np.max(abs(actual-expected))))
    print('Reconstructed',name,count,'max deviation',worst,flush=True)
    assert worst<.00001
if 'verify' in args:
    for name in ('kacper','crabPhoto'):verify(name,args[1])

if 'compare' in args:
    for name in ('kacper','crabPhoto'):
        human=name=='kacper'
        b.ops.wm.open_mainfile(filepath=str(src/(name+'-'+args[1]+'.blend')))
        sc=b.context.scene
        sc.frame_set(1 if human else 42)
        delta=V((9,-2.7,0)).normalized()*(.89 if human else 1.74)
        b.data.objects[name+' Rig'].location+=delta
        with b.data.libraries.load(str(src/(name+'-00.blend'))) as (lib,loaded):
            loaded.objects=lib.objects
        for o in loaded.objects:
            sc.collection.objects.link(o)
            if not o.parent:o.location-=delta
            if human:
                if o.name in ('Vintage','Treat','Meal'):o.hide_render=True
            else:
                if o.name=='Tome':o.location.z=.577
                if o.name=='Body':o.location.z=.824
        studio(name+'-comparison',640)
