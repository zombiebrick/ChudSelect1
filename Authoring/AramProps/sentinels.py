"""Blender 5.3.1 -b --factory-startup -P Authoring/AramProps/sentinels.py
Review Sentinels.png and Sentinels.json. Repeat with -- --existing --publish."""
import bpy,bmesh,sys,math,struct,json,random
from mathutils import Vector as V,noise
from mathutils.bvhtree import BVHTree
from math import sin,cos,pi,tau
from pathlib import Path
here=Path(__file__).resolve().parent
source=here.parent/'Source/AramProps/Sentinels.blend'
output=here.parents[1]/'Assets/ChudSelect/Frontend/Match/Resources/AramProps'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
X,Y,Z=V((1,0,0)),V((0,1,0)),V((0,0,1))
O=V()
pts=[];fs=[];palette=[]
gold='c59447';brass='99612e';rim='f8d986';wood='673f2b';root='433431';twig='97613c'
lichen='94be47';leaf='397752';jade='24685a';deep='173f41';mint='97feda'
black='27253a';iron='434555';tile='57403a';stone='7b7071';sand='b69b77';bone='e9d4ab'
flame='ff9129';light='ffe78e';aqua='28ecce';glass='36a5bb'
emission={flame:3,light:4,aqua:3,mint:4,glass:2}
def xy(a):return X*cos(a)+Y*sin(a)
def form(rings,key):
    n=len(rings[0]);k=len(pts)
    for r in rings:pts.extend(r)
    fs.append(tuple(k+i for i in reversed(range(n))))
    for _ in rings[1:]:
        for i in range(n):
            a=k+i;b=k+(i+1)%n
            fs.append((a,b,b+n,a+n))
        k+=n
    fs.append(tuple(k+i for i in range(n)))
    palette.extend([key]*(len(fs)-len(palette)))
def turn(p,profile,key,n=32,ripple=0):
    form([[p+xy(a)*(r+ripple*cos(a*8))+Z*z for a in [tau*i/n for i in range(n)]] for z,r in profile],key)
def branch(ps,color,sides=9):
    spans=[]
    u=(ps[1][0]-ps[0][0]).orthogonal()
    for j,(p,r) in enumerate(ps):
        d=(ps[min(len(ps)-1,j+1)][0]-ps[max(0,j-1)][0]).normalized()
        v=d.cross(u).normalized();u=v.cross(d)
        spans.append([p+r*(u*cos(tau*k/sides)+v*sin(tau*k/sides)) for k in range(sides)])
    form(spans,color)
def rod(p,q,r,t,key,n=9):branch([(p,r),(q,t)],key,n)
def orb(p,w,h,key):
    turn(p,[(h*sin(i*1.56/8),w*cos(i*1.56/8)) for i in range(-8,9)],key,24)
def pad(r):
    turn(O,[(0,r-.1),(.116,r),(.25,r-.04),(.33,r-.23),(.47,r-.25),(.52,r-.3)],iron,16)
    turn(O,[(.221,r-.041),(.279,r-.07)],brass,16)
    turn(O,[(.349,r-.22),(.438,r-.221)],stone,16)
def calyx(a,h,profile,c,vein):
    # Rolled edges and a raised central ridge.
    v=xy(a);w=xy(a+pi/2)
    ring=[(-1,.03),(-.65,-.052),(0,-.12),(.65,-.052),(1,.03),(.65,.075),(0,.208),(-.65,.075)]
    form([[v*(r+b)+w*(f*u)+Z*(h+z) for f,b in ring] for z,r,u in profile],c)
    branch([(v*(r+.2)+Z*(h+z),.055 if i<len(profile)-1 else .022) for i,(z,r,u) in enumerate(profile)],vein)
def grove(core):
    pad(1.88 if core else 1.63)
    height=1.1 if core else 3.43
    turn(O,[(.39,1.2),(.69,1.12),(height*.77,.76),(height,.91)],wood,48,.082)
    for i in range(9):
        a=tau*i/9
        d=1.69 if core else 1.52
        branch([(xy(a-.41)*d+Z*.17,.255),(xy(a-.29)*(d-.15)+Z*.57,.267),(xy(a-.07)*1.01+Z*(.42+height*.41),.234),(xy(a+.26)*.841+Z*height*.75,.173),(xy(a+.53)*.893+Z*height,.187)],twig if i%2 else root)
        if not core:
            branch([(xy(a)*.97+Z*.48,.076),(xy(a-.18)*1.16+Z*.96,.11),(xy(a)*1.016+Z*1.65,.093),(xy(a+.48)*.928+Z*2.42,.064),(xy(a+.68)*.94+Z*3.44,.035)],lichen)
            v=xy(a+.2)
            calyx(a+.2,.5,[(0,1.06,.073),(.33,1.17,.193),(.83,1.15,.206),(1.26,.921,.042)],leaf,gold)
    if core:
        turn(O,[(.91,1.12),(1.21,1.315),(1.35,1.253)],gold)
        orb(Z*2.71,1.204,1.726,aqua)
        for i in range(9):
            a=tau*i/9
            calyx(a,.55,[(0,.893,.393),(.48,1.275,.516),(1.18,1.464,.556),(1.7,1.636,.333),(2.19,1.778,.015)],leaf if i%2 else jade,lichen)
            calyx(a+.31,.855,[(0,1.055,.33),(.49,1.201,.395),(1.41,1.384,.449),(2.21,1.26,.334),(3.08,1.414,.021)],deep,gold)
            branch([(xy(a)*1.166+Z*2.35,.077),(xy(a+.3)*1.186+Z*3.07,.064),(xy(a+.58)*.95+Z*3.82,.052),(xy(a+.77)*.433+Z*4.316,.034)],mint)
        for i in range(3):
            a=i*tau/3+.23
            branch([(xy(a)*1.288+Z*2.53,.18),(xy(a+.23)*1.398+Z*3.52,.125),(xy(a+.38)*1.05+Z*4.31,.135),(xy(a+.57)*1.024+Z*5,.014)],gold)
            orb(xy(a+.38)*1.05+Z*4.31,.16,.22,mint)
    else:
        turn(O,[(2.88,.922),(3.287,1.226),(3.552,1.058)],deep,12)
        turn(O,[(3.12,1.166),(3.263,1.248)],gold,12)
        orb(Z*4.24,.868,.953,aqua)
        for j in range(6):
            a=j*tau/6
            calyx(a,2.43,[(0,.777,.18),(.59,.925,.381),(.981,1.281,.472),(1.55,1.441,.014)],leaf,gold)
            v=xy(a+.55)
            calyx(a+.55,3.11,[(0,.873,.337),(.41,1.07,.337),(.924,1.097,.26),(1.879,.89,.012)],jade,lichen)
            branch([(v*1.009+Z*3.6,.23),(v*1.101+Z*4.59,.141),(v*.989+Z*5.027,.126),(v*.517+Z*5.475,.095),(Z*5.507,.075)],twig)
            orb(v*.99+Z*5.02,.115,.14,mint)
        turn(O,[(5.203,.052),(5.483,.285),(5.609,.183),(6,.015)],gold)
def city(core):
    pad(1.97 if core else 1.725)
    if core:
        # Brass astrolabe riding on a stepped, fluted rotunda.
        turn(O,[(.47,1.56),(.64,1.41),(.871,1.387),(1.042,1.539),(1.158,1.348)],tile,48,.041)
        turn(O,[(.895,1.514),(1.014,1.635)],gold)
        hub=2.667*Z
        orb(hub,.913,1.125,flame)
        for i in range(3):
            u=xy(i*pi/3)
            branch([(hub+1.592*(u*cos(a*tau/48)+Z*sin(a*tau/48)),.082) for a in range(50)],gold)
            branch([(hub+1.39*(u*cos(a*tau/48)+Z*sin(a*tau/48)),.036) for a in range(50)],iron)
            for k in [-1,1]:
                v=u*k
                rod(v*1.491+Z*.484,v*1.491+Z*2.652,.257,.13,iron,8)
                rod(v*1.552+Z*.428,v*1.552+Z*2.33,.141,.073,sand,6)
                orb(v*1.608+Z*2.67,.233,.23,gold)
                orb(v*1.729+Z*2.67,.162,.149,light)
                rod(hub+v*.786,hub+v*1.616,.143,.094,brass)
                for j in range(-4,5):
                    d=(v*cos(j*pi/14)+Z*sin(j*pi/14))
                    rod(hub+d*1.367,hub+d*(1.84 if j%2 else 1.71),.067,.026,gold,5)
        for i in range(2):
            branch([(hub+1.291*xy(a*tau/48)+.527*Z*sin(i*pi+a*tau/48),.068) for a in range(50)],brass)
        turn(O,[(4.009,.124),(4.263,.277),(4.422,.19),(5,.014)],gold)
    else:
        turn(O,[(.406,1.373),(.692,1.284),(.988,1.058),(2.807,.823),(3.133,1.174),(3.472,1.213)],tile,8)
        for i in range(8):
            a=tau*i/8
            v=xy(a);u=xy(a+pi/2)
            branch([(v*1.409+Z*.31,.266),(v*1.29+Z*.845,.234),(v*1.075+Z*1.428,.214),(v*.989+Z*2.616,.158),(v*1.191+Z*3.198,.13)],sand,6)
            rod(v*1.485+Z*.342,v*1.213+Z*1.409,.155,.029,iron,6)
            v=xy(a+pi/8);u=xy(a+pi/8+pi/2)
            turn(v*.85,[(1.136,.209),(2.351,.165),(2.742,.014)],flame,10)
            for s in [-1,1]:
                branch([(v*1.015+u*s*.207+Z*1.139,.087),(v*.971+u*s*.186+Z*2.329,.07),(v*.901+Z*2.742,.076)],stone)
        for z,r,c in [(.714,1.314,brass),(1.036,1.182,stone),(2.96,1.073,gold),(3.128,1.262,iron),(3.319,1.301,sand),(3.481,1.252,gold)]:
            turn(O,[(z,r),(z+.129,r)],c,16)
        turn(O,[(3.452,.743),(3.704,.938),(3.818,.931),(4.068,.703),(4.654,.593),(4.931,.414),(4.929,.121)],gold,20)
        turn(O,[(3.682,.943),(3.825,.946)],light,20)
        for i in range(4):
            a=tau*(i+.5)/4
            v=xy(a)
            branch([(v*1.214+Z*3.391,.214),(v*1.184+Z*4.48,.133),(v*.876+Z*4.991,.128),(Z*5.232,.207)],iron)
            turn(v*1.214,[(3.487,.227),(3.806,.196),(4.479,.137),(4.697,.178),(5.352,.018)],sand,8)
            orb(v*1.214+Z*4.671,.201,.148,flame)
        turn(O,[(4.777,.431),(4.924,1.023),(5.072,1.084),(5.509,.29),(5.611,.136)],iron,12)
        turn(O,[(4.889,1.013),(5.013,1.147)],gold,12)
        turn(O,[(5.409,.114),(5.615,.211),(6,.019)],gold)
def ruins(core,isCity):
    """Fallen lower masonry, hooked creepers, damaged courses and bell tracery."""
    rng=random.Random(7843+int(isCity)*144+int(core))
    r=rng.uniform
    ash=['463e3d','574f4b','716762','464441','35363c','66554a']
    bronze='776143'
    def lintel(a,d,z,w,b,h,col):
        u=xy(a);v=xy(a+pi/2)
        corners=[(-1,-.8),(-.67,-1),(.82,-1),(1,-.78),(1,.71),(.7,1),(-.72,1),(-1,.77)]
        corners=[u*(x+r(-.125,.125))*b+v*(y+r(-.14,.14))*w for x,y in corners]
        form([[u*d+v*r(-.02,.02)+p*scale+Z*(z+h*(t+r(-.07,.07))) for p in corners] for t,scale in [(0,.82),(.13,1),(.87,.97),(1,.78)]],col)
    for j in range(3):
        for i in range(23):
            if rng.random()<.11+j*.101:continue
            a=(i+j*.42)*tau/23
            d=(1.871 if core else 1.58)-j*.094+r(-.08,.028)
            lintel(a,d,j*.155+.038,r(.174,.27),r(.139,.239),r(.147,.283),rng.choice(ash))
    if isCity:
        for i in range(6 if core else 8):
            a=tau*i/(6 if core else 8)
            v=xy(a);w=xy(a+pi/2)
            for j in range(9):
                z=.449+j*.242
                d=(1.623-.056*z if core else 1.737-.392*min(z,1.51))
                if rng.random()<.19:continue
                lintel(a+r(-.038,.038),d,z,r(.144,.24),r(.171,.233),r(.197,.257),rng.choice(ash))
            for side in [-1,1]:
                p=v*(1.68 if core else 1.42)
                branch([(p+w*.147*side+Z*.376,.13),(p+w*.204*side+Z*1.055,.119),(p+w*.148*side+Z*1.412,.081),(v*(1.51 if core else 1.048)+Z*1.836,.049)],rng.choice(ash),6)
            if core:
                for s in [-1,1]:
                    branch([(v*1.618+Z*1.441,.117),(v*1.504+w*.333*s+Z*1.91,.083),(v*1.294+w*.752*s+Z*2.23,.054)],bronze)
                lintel(a,1.539,2.273,.286,.218,.155,stone)
                for j in range(3):
                    angle=a+.242+j*.217
                    rod(xy(angle)*1.557+Z*1.086,xy(angle)*1.619+Z*r(1.223,1.476),.072,.03,bronze,5)
            else:
                lintel(a,1.191,2.944,.279,.212,.148,stone)
                for j in range(3):
                    angle=a+.136+j*.25
                    lintel(angle,1.281,3.361,.109,.117,r(.145,.339),rng.choice(ash))
                rod(v*.889+Z*4.982,v*.299+Z*5.545,.092,.056,bronze)
                rod(v*.916+Z*3.811,v*.618+Z*4.469,.076,.048,bronze)
                if i%2:
                    for s in [-1,1]:
                        branch([(v*1.273+Z*3.725,.124),(v*1.255+w*.24*s+Z*4.38,.096),(v*1.094+w*.471*s+Z*4.641,.096),(v*.748+w*.734*s+Z*4.933,.055)],'584e43')
                    for j in range(6):
                        if rng.random()<.16:continue
                        lintel(a,1.245,3.575+j*.181,.153,.17,.176,rng.choice(ash))
                    if i!=3:rod(v*1.231+Z*4.59,v*1.321+Z*r(5.37,5.796),.183,.027,'483d44',5)
        if not core:
            for z,d in [(3.929,.841),(4.395,.671),(4.628,.619)]:
                turn(O,[(z,d),(z+.078,d-.013)],bronze)
        else:
            # A fallen equatorial ring and copper meridian engraved across the core.
            for j in [-1,1]:
                branch([(xy(tau*k/48)*1.74+Z*(2.682+.327*sin(tau*k/48)+j*.069),.054) for k in range(50)],bronze)
            for j in range(9):
                v=xy(tau*j/9)
                branch([(v*(.905*cos(t))+Z*(2.667+1.09*sin(t)),.055) for t in [-1.56,-1.2,-.72,-.29,.29,.72,1.2,1.56]],bronze,6)
    else:
        for i in range(15):
            a=tau*i/15+r(-.11,.11)
            length=r(1.24,3.99) if core else r(1.86,5.23)
            drift=r(-.43,.92)
            path=[]
            for j in range(10):
                t=j/9;z=.21+t*length
                d=1.485-.415*min(1,z*.65)+.159*sin(t*7+a)+(.297 if core else 0)
                if j==0:d+=.192
                angle=a+t*drift+.093*sin(t*12+a)
                p=xy(angle)*d+Z*z
                path.append((p,.174*(1-t)+.031))
                if j in [3,5,6,8]:
                    v=xy(angle+r(-.24,.24))
                    tip=p+v*r(.163,.361)+Z*r(.214,.51)
                    branch([(p,.064),(p.lerp(tip,.61)+v*.054,.086),(tip,.006)],rng.choice(['46672b','7a974a','3c6928']),5)
            branch(path,rng.choice(['594831','42362d','664732','556839']),7)
            branch([(p+xy(a)*f*.87,f*.36) for p,f in path[:-1]],'906941',6)
        for j in range(6):
            a=tau*(j+.51)/6
            v=xy(a)
            z=2.53 if core else 3.56
            d=1.328 if core else 1.133
            branch([(v*d+Z*z,.112),(v*(d+.131)+Z*(z+.435),.118),(xy(a+.231)*(d+.283)+Z*(z+.772),.113),(xy(a+.36)*(d+.316)+Z*(z+.963),.035)],'504332')
            for k in range(4):
                p=xy(a+.126*k)*(d+.23)+Z*(z+.59+k*.089)
                rod(p,p+xy(a-.291)*.104-Z*r(.287,1.264),.061,.013,'719337',5)
def cook(name,index):
    ctx=bpy.context
    pts.clear();fs.clear();palette.clear()
    isCity=name.endswith('City');core=name.startswith('nexus')
    (city if isCity else grove)(core)
    ruins(core,isCity)
    tree=BVHTree.FromPolygons(pts,fs)
    bpy.ops.object.select_all(action='DESELECT')
    m=bpy.data.meshes.new(name);m.from_pydata(pts,[],fs)
    ob=bpy.data.objects.new(name,m);ctx.collection.objects.link(ob)
    ctx.view_layer.objects.active=ob;ob.select_set(True)
    m.remesh_voxel_size=.042
    m.use_remesh_preserve_volume=True
    bpy.ops.object.voxel_remesh()
    smooth=ob.modifiers.new('Wear','SMOOTH');smooth.iterations=1
    bpy.ops.object.modifier_apply(modifier=smooth.name)
    d=ob.modifiers.new('Carve','DECIMATE');d.ratio=min(1,42800/(2*len(m.polygons)));d.use_collapse_triangulate=True
    bpy.ops.object.modifier_apply(modifier=d.name)
    bm=bmesh.new();bm.from_mesh(m)
    groups=[];pool=set(bm.verts)
    while pool:
        q=[pool.pop()]
        for v in q:
            for e in v.link_edges:
                u=e.other_vert(v)
                if u in pool:pool.remove(u);q.append(u)
        groups.append(q)
    groups.sort(key=len,reverse=True)
    print(name,'components',list(map(len,groups[:7])),flush=True)
    for g in groups[1:]:bmesh.ops.delete(bm,geom=g,context='VERTS')
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    assert all(v.is_manifold for v in bm.verts)
    bm.to_mesh(m);bm.free()
    dz=min(v.co.z for v in m.vertices);height=max(v.co.z for v in m.vertices)-dz
    attr=m.color_attributes.new(name='Color',type='FLOAT_COLOR',domain='POINT')
    for v in m.vertices:
        p=v.co.copy();k=palette[tree.find_nearest(p)[2]]
        p1=noise.noise(p*2.8)+.48*noise.noise(p*12)
        if k not in emission and p.z<3.3 and p1+v.normal.z*.23>(.52 if isCity else .33):k='4b5b35' if isCity else '668336'
        f=.887+p1*.287+.156*noise.noise(p*28)
        if k in [gold,sand,brass]:f*=.813
        if k not in emission:
            chip=max(0,-.158-noise.noise(p*6))
            v.co+=v.normal*(.017*noise.noise(p*12)-.062*chip)
            f*=1-.39*chip
        if isCity:
            v.co.x+=.031*noise.noise(p*1.044)
            v.co.y+=.023*noise.noise(p*.932)
        else:
            v.co.x+=.127*noise.noise(p*.817)+.078*sin(p.z*2)
            v.co.y+=.111*noise.noise(p*.994)
            v.co.z+=.16*noise.noise(p*.767)*min(p.z,1)
        if k in emission:f=.923+.153*sin(p.z*4+p1)
        attr.data[v.index].color_srgb=(*(min(1,f*t/255) for t in bytes.fromhex(k)),1-emission.get(k,0)*.25)
    dz=min(v.co.z for v in m.vertices);height=max(v.co.z for v in m.vertices)-dz
    for v in m.vertices:v.co.z=(v.co.z-dz)*(5 if core else 6)/height
    mat=bpy.data.materials.new(name);mat.use_nodes=True
    tree=mat.node_tree;bs=tree.nodes.get('Principled BSDF')
    vc=tree.nodes.new('ShaderNodeVertexColor');vc.layer_name='Color'
    tree.links.new(vc.outputs[0],bs.inputs['Base Color'])
    rim=tree.nodes.new('ShaderNodeMath');rim.operation='SUBTRACT';rim.inputs[0].default_value=1
    tree.links.new(vc.outputs['Alpha'],rim.inputs[1]);tree.links.new(rim.outputs[0],bs.inputs['Emission Strength'])
    tree.links.new(vc.outputs[0],bs.inputs['Emission Color'])
    m.materials.append(mat)
    for f in m.polygons:f.use_smooth=True
    ob.location.x=(index-1.5)*4.54
    m.update()
names=['turret','nexus','nexusCity','turretCity']
if '--existing' in sys.argv:bpy.ops.wm.open_mainfile(filepath=str(source))
else:
    for index,name in enumerate(names):cook(name,index)
    bpy.ops.wm.save_as_mainfile(filepath=str(source))
report={}
for name in names:
    m=bpy.data.objects[name].data
    bm=bmesh.new();bm.from_mesh(m)
    pool=set(bm.verts);q=[pool.pop()]
    for v in q:
        for e in v.link_edges:
            u=e.other_vert(v)
            if u in pool:pool.remove(u);q.append(u)
    assert not pool and all(v.is_manifold for v in bm.verts) and all(e.is_contiguous for e in bm.edges)
    bm.free()
    col=m.color_attributes['Color'].data
    m.calc_loop_triangles()
    report[name]=dict(vertices=len(m.vertices),triangles=len(m.loop_triangles),connected=True,dimensions=list(bpy.data.objects[name].dimensions))
    buf=bytearray(struct.pack('<ii',-len(m.vertices),len(m.loop_triangles)))
    for v in m.vertices:
        p=v.co
        buf.extend(struct.pack('<fff',p.x,p.z,-p.y))
        buf.extend(bytes(round(max(0,min(1,t))*255) for t in col[v.index].color_srgb))
    for tri in m.loop_triangles:buf.extend(struct.pack('<HHH',*tri.vertices))
    if '--publish' in sys.argv:(output/(name+'.bytes')).write_bytes(buf)
(here/'Sentinels.json').write_text(json.dumps(report,indent=2))
if '--publish' not in sys.argv:
    sc=bpy.context.scene;sc.world=bpy.data.worlds.new('Dusk');sc.world.color=(.22,.31,.42)
    bpy.ops.object.light_add(type='SUN',rotation=(.7,-.49,-.3))
    bpy.context.object.data.energy=3.4
    bpy.ops.object.camera_add(location=(3,-30,10))
    cam=sc.camera=bpy.context.object
    cam.rotation_euler=(Z*2.89-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.type='ORTHO';cam.data.ortho_scale=18.5
    sc.render.engine='CYCLES';sc.cycles.samples=4;sc.cycles.max_bounces=2
    sc.render.resolution_x=1250;sc.render.resolution_y=536
    sc.render.filepath=str(here/'Sentinels.png')
    bpy.ops.render.render(write_still=True)

