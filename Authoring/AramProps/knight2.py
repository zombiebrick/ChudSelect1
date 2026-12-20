import bpy,struct,random,sys
from pathlib import Path
from mathutils import Vector as V, Matrix
from math import cos,sin,tau
here=Path(__file__).resolve().parent
root=here.parents[1]
blend=root/'Authoring/Source/AramProps/Knight2.blend'
proof=root/'Library/AramAugments'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
X,Y,Z=V((1,0,0)),V((0,1,0)),V((0,0,1))
rng=random.Random(704)
pick=rng.choice
rand=rng.uniform
clay=['944939','a95236','743831','af6148','7d3c2c','b27951','80423b']
moss=['3c8123','6dba24','b0e33b','2f6615','83bb24']
iron='34303a';steel='655953';rust='89462e';brass='cb9244';pale='ddbf89';black='120e19'
pts=[];faces=[];mats=[];flags=[]
flag=0
def skin(rows,c):
    n=len(rows[0]);k=len(pts)
    for r in rows:
        pts.extend(r);flags.extend([flag]*n)
    faces.append(tuple(k+j for j in reversed(range(n))))
    for i in range(len(rows)-1):
        for j in range(n):
            a=k+j;b=k+(j+1)%n
            faces.append((a,b,b+n,a+n))
        k+=n
    faces.append(tuple(k+j for j in range(n)))
    mats.extend([c]*(len(faces)-len(mats)))
def pole(a,b,r,t,c,n=6):
    d=(b-a).normalized();u=d.orthogonal().normalized();v=d.cross(u)
    skin([[p+s*(u*cos(tau*j/n)+v*sin(tau*j/n)) for j in range(n)] for p,s in ((a,r),(b,t))],c)
def ring(p,w,d,h,c,n=10):
    skin([[p+Z*z+X*w*cos(tau*j/n)+Y*d*sin(tau*j/n) for j in range(n)] for z in (0,h)],c)
def brick(p,w,d,h,c,a=0):
    u=X*cos(a)+Y*sin(a);v=Z.cross(u)
    cuts=[rand(.07,.34) for _ in range(4)]
    loop=[]
    for j,(x,y) in enumerate(((1,-1),(1,1),(-1,1),(-1,-1))):
        t=cuts[j]
        loop.extend([u*(x+y*t)*w*.5+v*y*d*.5,u*x*w*.5+v*(y-x*t)*d*.5])
    skin([[p+vtx*s+Z*h*z for vtx in loop] for z,s in ((0,.91),(.13,1),(.9,.99),(1,.89))],c)
def lichen(p,n=5):
    for j in range(n):
        a=p+X*rand(-.065,.065)+Y*rand(-.054,.054)
        pole(a-Z*.022,a+Z*.04,.064,.032,pick(moss),5)
        pole(a,a+Z*rand(.06,.17)+X*rand(-.081,.081)+Y*rand(-.086,.086),.029,.001,pick(moss[1:3]),3)
def build():
    global flag
    for s in (1,-1):
        flag=20 if s==1 else 21
        foot=X*.246*s+Y*.135*s
        knee=X*.198*s-Y*.113+Z*.417
        brick(foot-Y*.083,.236,.38,.086,iron,s*.22)
        brick(foot-Y*.119+Z*.079,.239,.327,.098,pick(clay),s*.22)
        pole(foot+Z*.144,knee,.084,.099,steel)
        pole(knee,knee-X*.036*s+Y*.12+Z*.344,.098,.134,iron)
        brick(knee-Y*.05-Z*.07,.259,.25,.175,pick(clay),s*.19)
        ring(foot-Y*.048+Z*.237,.134,.126,.054,brass,8)
        lichen(knee+Z*.108-Y*.103,3)
        flag+=2
        shoulder=X*s*.410+Z*(1.32-.028*s)
        elbow=X*s*.554+Y*.03+Z*(.982-.06*s)
        wrist=X*s*.586-Y*.343+Z*(.915-.105*s)
        pole(shoulder,elbow,.116,.091,iron)
        pole(elbow,wrist,.088,.094,steel)
        ring(wrist-Z*.09,.095,.095,.171,iron,7)
        pole(elbow-Y*.071,wrist+Y*.077,.123,.106,pick(clay))
        pole(wrist+Y*.111,wrist+Y*.073,.123,.112,brass)
        for j in range(4):
            tip=wrist+X*.08*s+Y*(.047-.039*j)
            pole(tip+Z*.061,tip-Z*.046,.03,.022,"939263")
            pole(tip-Z*.045,tip-Z*.077-X*.057*s,.022,.015,"b8b580")
        for j in range(3):
            brick(shoulder+Z*(j*.088-.087),.33-.04*j,.389-.032*j,.079,pick(clay),s*.19)
        lichen(shoulder+X*s*.061+Z*.17,14)
        for j in range(3):
            a=shoulder+X*s*.132+Y*rand(-.117,.117)+Z*.155
            pole(a,a+X*s*.076-Z*rand(.18,.391),.055,.009,pick(moss),4)
        if s==1:
            # Pointed heater shield, two-layer gilded edge, broken sun badge.
            p=wrist-Y*.078+Z*.061
            for i,c in enumerate((brass,iron,'772a24')):
                scale=1-i*.09
                skin([[p-Y*y+scale*(X*x+Z*z) for x,z in ((0,-.46),(.232,-.2),(.28,.226),(0,.34),(-.28,.226),(-.232,-.2))] for y in (i*.045,i*.045+.046)],c)
            a=p-Y*.147
            for i in range(8):
                axis=X*cos(i*tau/8)+Z*sin(i*tau/8)
                pole(a+axis*.095,a+axis*(.26 if i==6 else .173),.028,.003,brass,4)
            pole(a+Y*.03,a-Y*.036,.1,.064,pale,8)
            lichen(p+Z*.316-Y*.05,4)
        else:
            axis=(-Y+.59*Z-.27*X).normalized();v=axis.cross(X).normalized();u=v.cross(axis)
            pole(wrist-axis*.26,wrist+axis*.22,.047,.045,rust)
            pole(wrist-axis*.31,wrist-axis*.23,.074,.053,brass)
            p=wrist+axis*.197
            pole(p-v*.205,p+v*.205,.04,.04,brass,5)
            skin([[p+axis*z+t for t in (u*.035,v*w,-u*.035,-v*w)] for z,w in ((0,.07),(.126,.105),(.601,.087),(.801,.012))], 'b0a295')
            pole(p+v*.103+axis*.08,p+v*.089+axis*.49,.016,.008,rust)
    flag=0
    ring(Z*.668,.242,.163,.705,iron)
    pole(Z*1.24,-Y*.12+Z*1.62,.184,.102,"65714a")
    for s in (-1,1):
        pole(Z*1.29+X*.12*s,Z*1.32+X*.414*s,.116,.091,iron)
    for j in range(5):
        ring(Z*(1.344+j*.042)-Y*(j*.024),.151,.134,.027,steel)
    for i in range(6):
        for j in range(9):
            a=tau*(j+.5*(i%2))/9
            p=X*(.194+i*.014)*cos(a)+Y*((.135+i*.007)*sin(a)-.011*i)+Z*(.691+.108*i)
            brick(p,.135,.149 if i<3 else .167,rand(.089,.106),pick(clay),a+rand(-.116,.116))
            if ((j+2*i)%7==0):
                lichen(p+Z*.085,4)
    ring(Z*.841,.303,.224,.077,iron)
    brick(-Y*.224+Z*.81,.164,.071,.129,brass)
    for j in range(5):
        p=X*(j-2)*.057-Y*.218+Z*.807
        pole(p,p-Z*rand(.21,.411)-Y*.061,.045,.026,'902e26' if j!=2 else brass,4)
    for s in (-1,1):
        pole(X*s*.267-Y*.232+Z*1.314,-Y*.295+Z*1.147,.023,.022,brass)
    pole(-Y*.301+Z*1.143,-Y*.343+Z*1.143,.079,.051,pale,4)
    lichen(Y*.117+Z*1.323)
    # Off-axis great helm with spalled mortar, visor, rusted finial and green crest.
    start=len(pts)

    flag=6
    p=V((-.045,-.182,1.422))
    # The broken visor reveals a split jaw and hollow eye sockets.
    ring(p+Z*.047,.203,.189,.326,iron)
    ring(p+Z*.089-Y*.059,.168,.158,.208,'5e7348')
    ring(p+Z*.042-Y*.121,.136,.099,.115,black,10)
    pole(p-Y*.221+Z*.023,p-Y*.221+Z*.063,.096,.102,'849364',8)
    for s in (1,-1):
        pole(p+X*s*.153-Y*.1+Z*.201,p+X*s*.109-Y*.197+Z*.056,.063,.048,'778153')
        cheek=p+X*s*.127-Y*.203+Z*.161
        pole(cheek+X*.052*s,cheek-X*.052*s,.027,.04,'a2a86e')
        pole(p+X*.04*s-Y*.211+Z*.212,p+X*.136*s-Y*.191+Z*.235,.064,.055,black)
        pole(p+X*.056*s-Y*.264+Z*.218,p+X*.115*s-Y*.243+Z*.231,.027,.031,'90ff46')
        pole(p+X*s*.039-Y*.25+Z*.248,p+X*s*.158-Y*.22+Z*.288,.031,.029,'8d975f')
        for i in range(2):
            x=s*(.022+i*.037)
            tip=p+X*x-Y*.235+Z*.155
            pole(tip,tip-Y*.008-Z*rand(.044,.078),.023,.011,'d5c393')
            pole(tip-Z*.107,tip-Z*rand(.066,.095),.02,.013,'c2b47f')
        # Flared cheek guards with stamped rivets
        a=p+X*s*.186+Z*.245
        pole(a,a+X*.033*s-Z*.18,.078,.052,steel)
        pole(a-Y*.062,a-Y*.089,.034,.027,brass)
    pole(p-Y*.236+Z*.208,p-Y*.236+Z*.14,.017,.043,black)
    ring(p+Z*.277,.254,.27,.043,brass,12)
    for i in range(9):
        a=tau*i/9
        brick(p+X*.155*cos(a)+Y*.179*sin(a)+Z*.312,.139,.133,rand(.071,.104),pick(clay),a)
    ring(p+Z*.397,.203,.202,.034,steel)
    pole(p+Z*.42,p+Z*.515,.194,.057,iron,10)
    lichen(p+X*.115+Z*.403,16)
    for i in range(7):
        a=p+Z*.48+X*rand(-.056,.056)
        b=a+Y*.172+Z*rand(.089,.146)
        pole(a,b,.056,.043,pick(moss),5)
        pole(b,b+Y*.221-Z*rand(.17,.283),.043,.008,pick(moss),5)
    for i in range(start,len(pts)):
        pts[i]=p+Matrix.Rotation(-.216,3,'Y')@(pts[i]-p)
    # Low-frequency warp and surface erosion keep the block courses uneven.
    for j,v in enumerate(pts):
        x,y,z=v
        v.x+=.007*sin(y*23+z*31)+rand(-.004,.004)
        v.y+=.006*sin(x*36+z*41)+rand(-.004,.004)
        if z>.003:v.z+=rand(-.005,.005)

import bmesh,json
from mathutils.bvhtree import BVHTree
from mathutils import noise
proof.mkdir(exist_ok=True,parents=True)
build()
bvh=BVHTree.FromPolygons(pts,faces)
m=bpy.data.meshes.new('Mossbound Sentinel')
m.from_pydata(pts,[],faces)
obj=bpy.data.objects.new('knight',m)
sc=bpy.context.scene
sc.collection.objects.link(obj)
bpy.context.view_layer.objects.active=obj
obj.select_set(True)
m.remesh_voxel_size=.009
m.use_remesh_preserve_volume=True
bpy.ops.object.voxel_remesh()
bm=bmesh.new()
bm.from_mesh(obj.data)
def islands(bm):
    pool=set(bm.verts)
    groups=[]
    while pool:
        q=[pool.pop()]
        for v in q:
            for e in v.link_edges:
                u=e.other_vert(v)
                if u in pool:
                    pool.remove(u);q.append(u)
        groups.append(q)
    return sorted(groups,key=len,reverse=True)
for small in islands(bm)[1:]:
    bmesh.ops.delete(bm,geom=small,context='VERTS')
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
bm.to_mesh(obj.data)
bm.free()
m=obj.data;m.update();m.calc_loop_triangles()
dec=obj.modifiers.new('Retain chipped edges','DECIMATE')
dec.ratio=min(1,25800/len(m.loop_triangles))
dec.use_collapse_triangulate=True
bpy.ops.object.modifier_apply(modifier=dec.name)
m=obj.data
zmin=min(v.co.z for v in m.vertices)
for v in m.vertices:v.co.z-=zmin
m.update()
bm=bmesh.new();bm.from_mesh(m)
assert len(islands(bm))==1
bad=sum(not e.is_manifold or not e.is_contiguous for e in bm.edges)
print('mesh audit',len(bm.faces),'nonmanifold',bad, 'volume',bm.calc_volume())
assert not bad
bm.free()
colour=m.color_attributes.new(name='Color',type='FLOAT_COLOR',domain='POINT')
mat=bpy.data.materials.new('Kiln brick and living moss')
mat.use_nodes=True
tree=mat.node_tree
bs=tree.nodes.get('Principled BSDF')
vc=tree.nodes.new('ShaderNodeVertexColor');vc.layer_name='Color'
tree.links.new(vc.outputs['Color'],bs.inputs['Base Color'])
bs.inputs['Roughness'].default_value=.79
m.materials.append(mat)
for poly in m.polygons:poly.use_smooth=False
labels=[]
for v in m.vertices:
    pos,n,i,dist=bvh.find_nearest(v.co)
    c=mats[i]
    tag=flags[faces[i][0]]
    labels.append(tag)
    patch=noise.noise(pos*9)+.45*noise.noise(pos*27)
    if c in clay and patch>.35 and v.normal.z>-.05:c=moss[0]
    if c==steel and patch<-.24:c=rust
    k=.97+patch*.24+rand(-.066,.066)
    if c=='90ff46':k=1.14
    colour.data[v.index].color_srgb=(*(min(1,t*k/255) for t in bytes.fromhex(c)),0 if c=="90ff46" else 1)

arm=bpy.data.armatures.new('Parish Guard')
rig=bpy.data.objects.new('Guard Rig',arm)
sc.collection.objects.link(rig)
bpy.context.view_layer.objects.active=rig
rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
def bone(name,a,b,parent=None):
    j=arm.edit_bones.new(name)
    j.head=a;j.tail=b
    if parent:j.parent=arm.edit_bones[parent]
bone('root',(0,0,.715),(0,0,.79))
bone('spine',(0,0,.79),(-.045,-.14,1.406),'root')
bone('head',(-.045,-.14,1.406),(-.05,-.17,1.958),'spine')
for s,side in [(1,'.L'),(-1,'.R')]:
    knee=(.198*s,-.113,.417)
    elbow=(.554*s,.03,.982-.06*s)
    bone('thigh'+side,(.162*s,0,.74),knee,'root')
    bone('shin'+side,knee,(.246*s,.135*s,.1),'thigh'+side)
    bone('arm'+side,(.41*s,0,1.32-.028*s),elbow,'spine')
    bone('forearm'+side,elbow,(.586*s,-.343,.915-.105*s),'arm'+side)
bpy.ops.object.mode_set(mode='OBJECT')
groups={b.name:obj.vertex_groups.new(name=b.name) for b in arm.bones}
def blend_pair(a,b,t):
    t=max(0,min(1,t))
    return {a:1-t,b:t}
weights=[]
for v,tag in zip(m.vertices,labels):
    x,y,z=v.co
    side='.L' if tag in (20,22) else '.R'
    if tag==6:w=blend_pair('spine','head',(z-1.371)/.112)
    elif tag in (20,21):w=blend_pair('shin'+side,'thigh'+side,(z-.352)/.135)
    elif tag in (22,23):
        lower=1 if tag==22 else -1
        w=blend_pair('forearm'+side,'arm'+side,(z+.06*lower-1.003+min(0,y+.06)*2.55)/.114)
    else:w=blend_pair('root','spine',(z-.756)/.174)
    weights.append(w)
adj=[set() for _ in m.vertices]
for e in m.edges:
    i,j=e.vertices
    adj[i].add(j);adj[j].add(i)
for _ in range(6):
    nxt=[]
    for i,links in enumerate(adj):
        w={}
        for j in links|{i}:
            for key,t in weights[j].items():
                w[key]=w.get(key,0)+t
        strongest=sorted(w.items(),key=lambda pair:-pair[1])[:4]
        total=sum(t for _,t in strongest if t>.004)
        nxt.append({key:t/total for key,t in strongest if t>.004})
    weights=nxt
for i,w in enumerate(weights):
    assert abs(sum(w.values())-1)<.00001 and 1<=len(w)<=4
    for k,t in w.items():groups[k].add([i],t,'REPLACE')
obj.parent=rig
mod=obj.modifiers.new('Skin','ARMATURE')
mod.object=rig
m.calc_loop_triangles()
print('triangles',len(m.loop_triangles),obj.dimensions)
assert 14000<=len(m.loop_triangles)<=28000
audit=dict(vertices=len(m.vertices),triangles=len(m.loop_triangles),islands=1,nonManifold=bad,
           weights=max(map(len,weights)),size=list(obj.dimensions),bones={k:sum(k in w for w in weights) for k in groups})
print(audit)
(proof/'Knight2.json').write_text(json.dumps(audit,indent=2))
bpy.ops.wm.save_as_mainfile(filepath=str(blend))
sc.world=bpy.data.worlds.new('Fog')
sc.world.color=(.48,.55,.66)
bpy.ops.object.light_add(type='SUN',rotation=(.6,.32,-.17))
bpy.context.object.data.energy=4.2
bpy.ops.object.camera_add(location=(2.1,-7,2.7))
cam=sc.camera=bpy.context.object
cam.rotation_euler=(Z*1.046-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO';cam.data.ortho_scale=2.32
sc.render.engine='CYCLES';sc.cycles.samples=4;sc.cycles.max_bounces=2
sc.render.resolution_x=sc.render.resolution_y=720
sc.render.filepath=str(proof/'Knight2.png')
bpy.ops.render.render(write_still=True)

