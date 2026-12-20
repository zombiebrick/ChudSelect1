"""Blender 5.3 -b --factory-startup -P Authoring/AramProps/wave3.py [-- --crab].
Regenerates one rig. Use -- --existing for proof only. Publish both through skins.py."""
import bpy,bmesh,sys,ast,json,math
from pathlib import Path
from mathutils import Vector as V,noise
from mathutils.bvhtree import BVHTree
from math import sin,cos,tau,pi,sqrt
here=Path(__file__).resolve().parent
sources=here.parent/'Source/AramProps'
crab='--crab' in sys.argv
name='Chuddle3' if crab else 'Knight3'
out=sources/(name+'.blend')
ctx=bpy.context
bpy.ops.wm.read_factory_settings(use_empty=True)
ctx.preferences.filepaths.save_version=0
X,Y,Z=V((1,0,0)),V((0,1,0)),V((0,0,1))
O=V()
pts=[];fs=[];tags=[];bones={}
def bone(n,h,t,parent=None):
    global joint
    bones[n]=(V(h),V(t),parent)
    joint=n
def use(n):
    global joint
    joint=n
def skin(rows,c):
    k=len(pts);n=len(rows[0])
    for r in rows:pts.extend(r)
    fs.append(tuple(k+i for i in reversed(range(n))))
    for _ in rows[1:]:
        for i in range(n):
            a=k+i;b=k+(i+1)%n
            fs.append((a,b,b+n,a+n))
        k+=n
    fs.append(tuple(k+i for i in range(n)))
    tags.extend([(joint,c)]*(len(fs)-len(tags)))
def form(p,rows,c,n=16):
    skin([[p+V((cos(i*tau/n)*r,sin(i*tau/n)*d,h)) for i in range(n)] for h,r,d in rows],c)
def taper(a,b,r,t,c,n=10):
    d=(b-a).normalized();u=d.orthogonal().normalized();v=d.cross(u)
    skin([[p+s*(u*cos(tau*j/n)+v*sin(tau*j/n)) for j in range(n)] for p,s in ((a,r),(b,t))],c)
def emboss(p,shape,d,c):
    skin([[p+V((x,-y,z)) for x,z in shape] for y in [0,d]],c)
def bead(p,r,c):
    form(p,[(r*sin(t),r*cos(t),r*cos(t)) for t in [-1.54,-1,-.5,0,.5,1,1.54]],c,10)
brass='d59a49';gold='fee591';red='97342b';garnet='5d141e';rust='ac5434';iron='333242';mail='212030';steel='68616b';blade='bbe2ec';void='0e0b14';ember='ff9720';soul='ffe371'
def knight():
    bone('root',(0,0,.73),(0,0,.81))
    bone('spine',(0,0,.81),(0,-.04,1.41),'root')
    # Fluted breastplate with sloping pauldrons, tabard and double fauld.
    form(O,[(.653,.307,.218),(.837,.259,.19),(.98,.302,.225),(1.18,.415,.281),(1.316,.37,.228),(1.422,.182,.16)],rust)
    form(O,[(.628,.333,.245),(.658,.351,.253),(.77,.309,.216),(.84,.293,.22)],iron)
    form(O,[(.76,.327,.25),(.797,.329,.25),(.876,.302,.233)],garnet)
    form(O,[(.849,.32,.244),(.895,.319,.24)],brass)
    form(O,[(1.308,.296,.255),(1.355,.298,.25),(1.487,.194,.176)],mail)
    form(O,[(1.363,.296,.248),(1.401,.285,.239)],brass)
    for j in range(3):
        z=.914+j*.069
        form(O,[(z,.332+.023*j,.247+.012*j),(z+.066,.316+.023*j,.232+.012*j)],iron if j<2 else brass)
    for s in [-1,1]:
        taper(V((.293*s,-.11,1.33)),V((0,-.266,1.117)),.038,.033,brass)
    bead(V((0,-.28,1.175)),.092,gold)
    bead(V((0,-.345,1.175)),.053,ember)
    bone('cloak',(0,.128,1.337),(0,.43,.56),'spine')
    skin([[V((x*w,y+.032*cos(x*14)+dy,z+.083*abs(x))) for x,dy in [(i/10,-.032) for i in range(-10,11)]+[(i/10,.032) for i in range(10,-11,-1)]] for z,w,y in [(.29,.437,.552),(.64,.434,.377),(1.07,.34,.253),(1.36,.34,.113)]],red)
    bone('head',(0,-.04,1.406),(0,-.113,1.903),'spine')
    h=V((0,-.078,1.40))
    form(h,[(0,.173,.17),(.117,.278,.287),(.303,.278,.31),(.436,.242,.268),(.50,.124,.133),(.514,.06,.062)],iron,24)
    form(h,[(.189,.297,.332),(.337,.302,.348)],void,24)
    form(h,[(.326,.323,.361),(.373,.31,.343)],brass,24)
    form(h,[(.367,.31,.34),(.467,.278,.303),(.517,.213,.226),(.56,.091,.098)],rust,24)
    for s in [-1,1]:
        taper(h+V((s*.035,-.345,.234)),h+V((s*.204,-.265,.292)),.029,.048,ember)
        taper(h+V((s*.06,-.362,.244)),h+V((s*.177,-.308,.284)),.018,.021,soul)
        bead(h+X*.283*s+Z*.265,.086,brass)
        # Cast leaf-shaped ear guards.
        taper(h+X*.29*s+Z*.28,h+X*.398*s+Y*.103+Z*.573,.073,.009,brass,6)
        taper(h+X*.294*s+Z*.222,h+X*.409*s+Y*.135+Z*.425,.07,.005,rust,6)
    form(h-Y*.044,[(.012,.144,.192),(.062,.235,.295),(.182,.303,.324),(.211,.306,.326)],steel,12)
    form(h-Y*.044,[(.186,.314,.334),(.214,.318,.335)],brass)
    taper(h-Y*.354+Z*.348,h-Y*.359+Z*.122,.044,.026,brass,5)
    bone('plume',(0,-.08,1.913),(0,.382,2.094),'head')
    for i in range(9):
        a=i/9
        def crest(t):return V((.043*sin(4*t),-.075+.69*t,1.919+.213*sin(t*pi)-.089*t*t))
        taper(crest(a),crest(a+1/9),.108*(1-a*.73),.108*(1-(a+1/9)*.73),red)
    for s,side in [(1,'.L'),(-1,'.R')]:
        hip=X*.178*s+Z*.742;k=X*.216*s-Y*.076+Z*.405;ank=X*.226*s+Z*.126
        bone('thigh'+side,hip,k,'root')
        taper(k,hip,.132,.142,mail)
        form(k,[(.075,.158,.153),(.145,.168,.157),(.247,.148,.132)],rust)
        bone('shin'+side,k,ank,'thigh'+side)
        taper(ank,k,.092,.138,iron)
        form(ank,[(.035,.119,.126),(.171,.143,.142),(.237,.153,.15)],rust)
        form(ank,[(.05,.128,.138),(.087,.13,.137)],brass)
        bead(k-Y*.072,.143,brass)
        bead(k-Y*.108,.127,iron)
        bone('foot'+side,ank,ank-Y*.25,'shin'+side)
        form(ank-Y*.085,[(-.125,.146,.224),(-.076,.156,.254),(-.023,.146,.247),(.058,.125,.158)],iron)
        form(ank-Y*.125,[(-.065,.157,.22),(-.026,.157,.222),(.021,.115,.14)],steel)
        # Gilt enamel, vambraces and cuff.
        shoulder=X*.414*s+Z*1.289;elbow=X*.55*s+Z*.996;hand=X*.594*s-Y*.369+Z*.943
        bone('arm'+side,shoulder,elbow,'spine')
        taper(elbow,shoulder,.132,.151,iron)
        for j in range(3):
            p=shoulder+Z*(j*.088-.14)
            form(p,[(0,.232,.242),(.029,.235,.245),(.125,.207,.218)],brass,14)
            form(p,[(.027,.238,.249),(.118,.209,.219),(.19,.137,.142),(.206,.071,.073)],rust,14)
        for y in [-.147,0,.147]:
            bead(shoulder+X*.178*s+Y*y+Z*.104,.037,gold)
        bone('forearm'+side,elbow,hand,'arm'+side)
        taper(elbow,hand,.151,.102,iron)
        taper(elbow.lerp(hand,.22),elbow.lerp(hand,.81),.151,.124,rust)
        taper(elbow.lerp(hand,.73),elbow.lerp(hand,.838),.131,.143,brass)
        bead(hand,.133,iron)
        if s>0:
            bone('aegis',hand,hand-Y*.23,'forearm.L')
            p=hand-Y*.087
            for i,c in enumerate([brass,iron,garnet]):
                f=1-i*.087
                emboss(p-Y*(i*.046),[(x*f,z*f) for x,z in [(0,-.526),(.215,-.325),(.307,-.118),(.341,.288),(0,.438),(-.341,.288),(-.307,-.118),(-.215,-.325)]],.057,c)
            a=p-Y*.146
            for i in range(8):
                axis=X*cos(i*tau/8)+Z*sin(i*tau/8)
                taper(a+axis*.078,a+axis*(.327 if i==6 else .211 if i%2 else .252),.044,.006,brass,4)
            taper(a+Y*.027,a-Y*.062,.119,.078,brass)
            bead(a-Y*.05,.063,ember)
        else:
            bone('sword',hand,hand-Y*.34,'forearm.R')
            axis=(-Y+1.02*Z-.49*X).normalized();v=axis.cross(X).normalized();u=v.cross(axis)
            v,u=(v*.766+u*.643),(u*.766-v*.643)
            taper(hand-axis*.253,hand+axis*.25,.041,.049,garnet)
            bead(hand-axis*.246,.083,brass)
            p=hand+axis*.204
            taper(p-v*.237,p+v*.237,.047,.047,brass)
            for k in [-1,1]:taper(p+v*.22*k,p+axis*.119+v*.254*k,.062,.007,gold)
            skin([[p+axis*z+t for t in [u*.041,v*w,-u*.041,-v*w]] for z,w in [(0,.091),(.148,.128),(.69,.082),(.913,.004)]],blade)
            bead(p,.087,brass)
            for sign in [-1,1]:taper(p+sign*u*.041+axis*.093,p+sign*u*.041+axis*.67,.022,.009,gold)
def build():
    m=bpy.data.meshes.new(name);m.from_pydata(pts,[],fs)
    tree=BVHTree.FromPolygons(pts,fs)
    ob=bpy.data.objects.new(name,m)
    ctx.collection.objects.link(ob)
    ctx.view_layer.objects.active=ob;ob.select_set(True)
    m.remesh_voxel_size=.0096
    m.use_remesh_preserve_volume=True
    bpy.ops.object.voxel_remesh()
    smooth=ob.modifiers.new('Wear','SMOOTH');smooth.iterations=3
    bpy.ops.object.modifier_apply(modifier=smooth.name)
    d=ob.modifiers.new('Carve','DECIMATE');d.ratio=min(1,31300/(2*len(m.polygons)));d.use_collapse_triangulate=True
    bpy.ops.object.modifier_apply(modifier=d.name)
    bm=bmesh.new();bm.from_mesh(m)
    groups=[]
    pool=set(bm.verts)
    while pool:
        q=[pool.pop()]
        for v in q:
            for e in v.link_edges:
                u=e.other_vert(v)
                if u in pool:pool.remove(u);q.append(u)
        groups.append(q)
    groups.sort(key=len,reverse=True)
    print('components',list(map(len,groups[:10])))
    for g in groups[1:]:bmesh.ops.delete(bm,geom=g,context='VERTS')
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    assert all(v.is_manifold for v in bm.verts)
    bm.to_mesh(m);bm.free()
    dz=min(v.co.z for v in m.vertices)
    for v in m.vertices:v.co.z-=dz
    m.update()
    col=m.color_attributes.new(name='Color',type='FLOAT_COLOR',domain='POINT')
    neighbors=[[] for v in m.vertices]
    for e in m.edges:
        a,b=e.vertices;neighbors[a].append(b);neighbors[b].append(a)
    weights=[]
    for v in m.vertices:
        p=v.co+Z*dz
        _,_,i,_=tree.find_nearest(p)
        j,c=tags[i]
        x,y,z=p
        if j=='spine' and z<.831:j='root'
        patch=noise.noise(p*12)+.44*noise.noise(p*36)
        if j=='head' and 1.452<z<1.567 and y<-.308 and abs(x)<.21:
            if abs((abs(x)+.033)%.072-.036)<.015:c=void
        if c==rust and patch>.67 and v.normal.z>0:c='507045'
        if j=='cloak' and abs(x)>.33:c=brass
        recess=sum((m.vertices[b].co-v.co).normalized().dot(v.normal) for b in neighbors[v.index])/len(neighbors[v.index])
        k=1+patch*.127-.88*max(0,min(.58,recess))
        if c in (soul,ember):k=1
        col.data[v.index].color_srgb=(*(min(1,t*k/255) for t in bytes.fromhex(c)),0 if c in (soul,ember) else 1)
        weights.append({j:1})
    for _ in range(5):
        nxt=[]
        for i,links in enumerate(neighbors):
            w={}
            for j in links+[i]:
                for key,t in weights[j].items():w[key]=w.get(key,0)+t
            strongest=sorted(w.items(),key=lambda pair:-pair[1])[:4]
            total=sum(t for _,t in strongest if t>.004)
            nxt.append({key:t/total for key,t in strongest if t>.004})
        weights=nxt
    for f in m.polygons:f.use_smooth=True
    rig(ob,weights)
    return ob
def rig(ob,weights):
    arm=bpy.data.armatures.new(name+' skeleton')
    rig=bpy.data.objects.new(name+' rig',arm);ctx.collection.objects.link(rig)
    ctx.view_layer.objects.active=rig;rig.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    for n,(a,b,parent) in bones.items():
        e=arm.edit_bones.new(n);e.head=a;e.tail=b
        if parent:e.parent=arm.edit_bones[parent]
    bpy.ops.object.mode_set(mode='OBJECT')
    ob.parent=rig
    mod=ob.modifiers.new('Skin','ARMATURE');mod.object=rig
    groups={key:ob.vertex_groups.new(name=key) for key in bones}
    for i,w in enumerate(weights):
        for key,t in w.items():groups[key].add([i],t,'REPLACE')
    print('bone use',{key:sum(w.get(key,0)>.45 for w in weights) for key in bones})
    mat=bpy.data.materials.new('Enamel')
    mat.use_nodes=True;tree=mat.node_tree
    bs=tree.nodes.get('Principled BSDF')
    bs.inputs['Roughness'].default_value=.57
    vc=tree.nodes.new('ShaderNodeVertexColor');vc.layer_name='Color'
    tree.links.new(vc.outputs[0],bs.inputs['Base Color'])
    rim=tree.nodes.new('ShaderNodeMath');rim.operation='SUBTRACT';rim.inputs[0].default_value=1
    tree.links.new(vc.outputs['Alpha'],rim.inputs[1])
    tree.links.new(rim.outputs[0],bs.inputs['Emission Strength'])
    tree.links.new(vc.outputs[0],bs.inputs['Emission Color'])
    ob.data.materials.clear();ob.data.materials.append(mat)
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True);ctx.view_layer.objects.active=ob
def chuddle():
    # Use the existing continuous skin as a sculpt cage. Give the creature a
    # larger pincer arc and pronounced wave ridges along the dorsal plates.
    bpy.ops.wm.open_mainfile(filepath=str(sources/'Chuddle2.blend'))
    ob=bpy.data.objects['Chuddle']
    old=ob.parent
    m=ob.data
    col=m.color_attributes['Color']
    for b in old.data.bones:bone(b.name,b.head_local,b.tail_local,b.parent.name if b.parent else None)
    for s,side in [(1,'L'),(-1,'R')]:
        for i in range(3):
            n='Leg'+side+str(i)
            k=V((.647*s,-.26+.35*i,.293))
            bone('Tarsus'+side+str(i),k,bones[n][1],n)
        bone('Hand'+side,(.524*s,-.613,.321),(.605*s,-.91,.289),'Claw'+side)
        bone('Nip'+side,(.49*s,-.81,.323),(.41*s,-1.054,.218),'Hand'+side)
        bone('Tip'+side,(.664*s,-.429,1.198),(.902*s,-.335,1.404),'Antenna'+side)
    bone('Jaw',(0,-.651,.632),(0,-.91,.495),'Root')
    def smooth(a,b,t):
        t=max(0,min(1,(t-a)/(b-a)))
        return t*t*(3-2*t)
    weights=[]
    for v in m.vertices:
        x,y,z=v.co;u=abs(x)
        s='L' if x>0 else 'R'
        w={}
        for group in v.groups:
            j=ob.vertex_groups[group.group].name
            t=0
            if j.startswith('Leg'):t=smooth(.568,.737,u);child='Tarsus'+j[-2:]
            if j.startswith('Claw'):t=smooth(.514,.744,-y);child='Hand'+s
            if j.startswith('Antenna'):t=smooth(.586,.727,u);child='Tip'+s
            if j=='Root':t=smooth(.57,.776,-y)*smooth(.67,.539,z);child='Jaw'
            w[j]=group.weight*(1-t)
            if t:w[child]=group.weight*t
        nip=smooth(.512,.437,u)*smooth(.796,.928,-y)*w.get('Hand'+s,0)
        if nip:
            w['Hand'+s]-=nip
            w['Nip'+s]=nip
        weights.append({key:t for key,t in w.items() if t>0})
        r,g,b,a=col.data[v.index].color_srgb
        color=V((r,g,b))
        noise1=noise.noise(v.co*26)
        force=w.get('Hand'+s,0)+nip
        if force:
            p=V((.517*(1 if x>0 else -1),-.61,.31))
            v.co+=(v.co-p)*(.414*force)
            v.co.x+=(1 if x>0 else -1)*(.088*force-.119*nip)
            if y<-.956:color=color.lerp(V((.80,.91,.397)),smooth(-.946,-1.115,y))
            else:color=color.lerp(V((.125,.471,.337)),.52*force)
            if abs(y+.719)<.023:color=V((.727,.869,.408))
        if u>.39 and z>.424 and y>-.469 and w.get('Root',0)>.9:
            ridge=(y+.053*cos(u*8)+.043*cos(z*10)+.578)%.337
            v.co+=v.normal*(.047*smooth(.178,.338,ridge))
            if ridge>.284:color=color.lerp(V((.543,.855,.506)),.56)
            if ridge<.032:color*=.59
            if abs(ridge-.154)<.035 and abs(z-.732)<.034:
                color=V((.392,.963,.757));a=.12
        if w.get('Root',0)>.95 and z>.915 and y>-.465:
            d=abs(u-.179-.069*sin(18*y))
            if d<.068:
                color=color.lerp(V((.46,.95,.73)),.82*(1-d/.068));a=min(a,.66)
            v.co.z+=.083*smooth(.858,1.121,z)*(1-smooth(.08,.48,u))
        if z<.246 and y>-.68 and u>.813:
            color=color.lerp(V((.239,.511,.362)),.53)
        if z>1.31 and u>.775:
            v.co.z+=.082*smooth(1.31,1.56,z)
        if z>.524 and y<-.79 and u<.31:color*=1.11
        if a>.69:color*=1+.118*noise1
        col.data[v.index].color_srgb=(*[min(1,v) for v in color],a)
    ob.modifiers.clear();ob.vertex_groups.clear();ob.parent=None
    bpy.data.objects.remove(old,do_unlink=True)
    ob.name='Chuddle3';m.name=ob.name
    rig(ob,weights)
    return ob
def proof(ob):
    sc=ctx.scene;sc.world=bpy.data.worlds.new('Dusk');sc.world.color=(.22,.31,.42)
    bpy.ops.object.light_add(type='SUN',rotation=(.7,-.49,-.3))
    ctx.object.data.energy=3.4
    bpy.ops.object.camera_add(location=(-3.09 if crab else 2.87,-7.2,3.05))
    cam=sc.camera=ctx.object
    cam.rotation_euler=(Z*(.78 if crab else 1.09)-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.type='ORTHO';cam.data.ortho_scale=2.85 if crab else 2.68
    sc.render.engine='CYCLES';sc.cycles.samples=5;sc.cycles.max_bounces=2
    sc.render.resolution_x=752;sc.render.resolution_y=752
    sc.render.filepath=str(here/(name+'.png'))
    bpy.ops.render.render(write_still=True)
if '--existing' in sys.argv:
    bpy.ops.wm.open_mainfile(filepath=str(out));ob=next(o for o in ctx.scene.objects if o.type=='MESH')
else:
    if crab:ob=chuddle()
    else:knight();ob=build()
    bpy.ops.wm.save_as_mainfile(filepath=str(out))
proof(ob)
