"""Build in Blender 5.3 with -b --factory-startup -P Authoring/AramProps/relics.py.
Use -- --publish to export after preview. Existing source can be republished with -- --existing --publish."""
import bpy,sys,struct,math,json,random
from pathlib import Path
from mathutils import Vector as V
from math import sin,cos,pi,tau
here=Path(__file__).resolve().parent
blend=here.parent/'Source/AramProps/Relics.blend'
resources=here.parents[1]/'Assets/ChudSelect/Frontend/Match/Resources/AramProps'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
random.seed(319)
X,Y,Z=V((1,0,0)),V((0,1,0)),V((0,0,1))
O=V()
slate='383640';stone='747175';bone='c7b69a';iron='282128';gold='cc9046';edge='f4cf85'
ink='17151e';wood='633933';oak='9b6141';cloth='236663';trim='47a79c';fire='66ffdd';lamp='ffb45a'
stones=[slate,'4e4851','615a5d','696367','47434b']
points=[];faces=[];colors=[]
def xy(a):return cos(a)*X+sin(a)*Y
def tube(rings,c):
    n=len(rings[0]);i=len(points)
    def face(ids):
        faces.append(ids);colors.append(c)
    face([i+j for j in reversed(range(n))])
    for k,r in enumerate(rings):
        points.extend(r)
        if k:
            for j in range(n):
                s=i+j;t=i+(j+1)%n
                face([s,t,t+n,s+n])
            i+=n
    face([i+j for j in range(n)])
def lathe(p,rings,c,n=12,scale=1,a=0):
    tube([[p+Z*h+X*(r*cos(a+j*tau/n))+Y*(r*scale*sin(a+j*tau/n)) for j in range(n)] for h,r in rings],c)
def drum(p,r,h,c,n=12):
    lathe(p,[(0,r),(h,r)],c,n)
def box(p,w,d,h,c,a=0):
    u=xy(a)*w/2;v=xy(a+pi/2)*d/2
    tube([[p+o+Z*z for o in (-u-v,u-v,u+v,-u+v)] for z in (0,h)],c)
def rod(p,q,r,s,c,n=6):
    v=(q-p).normalized();u=v.orthogonal().normalized();w=v.cross(u)
    tube([[b+(u*cos(i*tau/n)+w*sin(i*tau/n))*f for i in range(n)] for b,f in [(p,r),(q,s)]],c)
def finish(name,pos):
    m=bpy.data.meshes.new(name)
    m.from_pydata(points,[],faces)
    assert not m.validate()
    cols=list(dict.fromkeys(colors))
    for c in cols:
        mat=bpy.data.materials.get(c) or bpy.data.materials.new(c)
        rgb=[(v/255)**2.2 for v in bytes.fromhex(c)]
        mat.diffuse_color=(*rgb,1)
        mat.use_nodes=True
        bs=mat.node_tree.nodes.get('Principled BSDF')
        bs.inputs['Base Color'].default_value=(*rgb,1)
        if c in (lamp,fire):
            bs.inputs['Emission Color'].default_value=(*rgb,1)
            bs.inputs['Emission Strength'].default_value=2
        m.materials.append(mat)
    for poly,c in zip(m.polygons,colors):poly.material_index=cols.index(c)
    ob=bpy.data.objects.new(name,m);ob.location=pos
    bpy.context.collection.objects.link(ob)
    points.clear();faces.clear();colors.clear()
def foundation(r):
    lathe(O,[(0,r),(.14,r),(.22,r-.08),(.24,r-.08),(.35,r-.19)],stone,16)
    drum(Z*.215,r-.064,.04,gold,16)
    lathe(Z*.34,[(0,r-.22),(.23,r-.28),(.29,r-.37)],slate,16)
    for i in range(16):
        a=tau*(i+.5)/16
        box(xy(a)*(r-.28)+Z*.36,.18,.35,.17,random.choice(stones),a)
    drum(Z*.55,r-.26,.045,gold,16)
def jewel(p,r,h):
    lathe(p,[(0,.018),(.34*h,r),(.59*h,r*.93),(h,.012)],fire,8)
    for i in range(8):
        v=xy(i*tau/8)
        rod(p+v*.014,p+Z*h*.34+v*r,.04,.025,gold,5)
def turret():
    foundation(1.73)
    lathe(Z*.58,[(0,1.22),(.19,1.14),(2.4,.89),(2.7,1.24)],slate)
    for j in range(6):
        for i in range(12):
            a=tau*(i+.5*(j%2))/12
            box(xy(a)*(1.065-j*.039)+Z*(.69+.367*j),.22,.535-.02*j,.347,random.choice(stones),a)
    for i in range(8):
        a=i*pi/4;v=xy(a);w=xy(a+pi/2)
        rod(v*1.36+Z*.5,v*.99+Z*3.24,.345,.175,bone,5)
        rod(v*1.48+Z*.67,v*1.16+Z*2.98,.14,.075,slate,5)
        box(v*1.46+Z*.63,.48,.52,.31,stone,a)
        box(v*1.47+Z*.94,.49,.54,.065,gold,a)
        box(v*1.37+Z*1.42,.12,.195,.56,cloth,a)
        box(v*1.445+Z*1.55,.04,.054,.32,fire,a)
    for z,r,h,c in [(2.91,1.19,.12,gold),(3.06,1.29,.14,stone),(3.21,1.34,.12,cloth),(3.33,1.42,.1,edge),(3.43,1.43,.3,slate),(3.73,1.42,.09,gold)]:
        drum(Z*z,r,h,c,16)
    for i in range(16):
        v=xy(i*pi/8)
        rod(v*1.33+Z*3.57,v*1.5+Z*3.57,.108,.025,fire,4)
    jewel(Z*3.82,.81,2.18)
    for i in range(6):
        a=i*pi/3;v=xy(a)
        lathe(v*1.18+Z*3.81,[(0,.27),(.25,.22),(.3,.155),(1.03,.13),(1.12,.18),(1.76,.01)],stone,6)
        for h in (4.05,4.86):drum(v*1.18+Z*h,.202,.08,gold,6)
        for s in (-1,1):
            p=v*1.18+Z*4.48;q=xy(a+s*pi/6)*1.11+Z*5.22
            rod(p,(p+q)/2+Z*.12,.087,.074,gold)
            rod((p+q)/2+Z*.12,q,.074,.038,edge)
    finish('turret',-X*5)
def nexus():
    foundation(1.98)
    lathe(Z*.6,[(0,1.4),(.33,1.22),(.55,1.48)],stone,16)
    drum(Z*1.12,1.54,.12,gold,16)
    drum(Z*1.24,1.37,.06,fire,16)
    jewel(Z*1.35,1.04,3.65)
    for i in range(8):
        a=i*pi/4;v=xy(a)
        rod(v*1.6+Z*.6,v*1.83+Z*1.94,.25,.18,slate)
        rod(v*1.84+Z*1.83,v*1.47+Z*3.24,.21,.016,gold)
        jewel(v*1.84+Z*1.59,.155,.66)
    for i in range(32):
        a=i*tau/32;b=a+tau/32
        for s in (-1,1):
            def at(t):return 1.39*xy(t)+Z*(2.78+s*.67*cos(t))
            rod(at(a),at(b),.062,.062,edge)
            if i%4==0:drum(at(a)-Z*.12,.12,.24,cloth,6)
    finish('nexus',-X*.53)
def monk(p):
    lathe(p+Z*.04,[(0,.405),(.53,.31),(.72,.355),(.94,.19)],cloth,10,.85)
    for z,r in [(.08,.412),(.6,.34),(.82,.343)]:drum(p+Z*z,r,.048,gold,10)
    box(p-Y*.32+Z*.14,.189,.072,.63,trim)
    box(p-Y*.36+Z*.154,.034,.023,.6,edge)
    for s in (-1,1):
        box(p+X*.17*s-Y*.12,.2,.39,.145,iron)
        rod(p+X*.265*s+Z*.88,p+X*.415*s-Y*.184+Z*.55,.154,.123,slate)
        rod(p+X*.416*s-Y*.19+Z*.575,p+X*.425*s-Y*.24+Z*.507,.13,.115,gold)
    lathe(p,[(.84,.34),(.94,.396),(1.28,.303),(1.44,.185),(1.55,.035)],cloth,9)
    for y,r,c in [(.237,.254,gold),(.261,.231,ink)]:
        lathe(p-Y*y,[(.911,r), (1.18,r*.92),(1.37,.021)],c,7,.38)
    for s in (-1,1):
        rod(p+X*.085*s-Y*.344+Z*1.102,p+X*.085*s-Y*.344+Z*1.183,.029,.021,fire)
    staff=p+X*.43-Y*.28
    drum(staff+Z*.04,.033,1.07,oak,6)
    drum(staff+Z*1.1,.092,.061,gold,6)
    jewel(staff+Z*1.16,.093,.313)
    shield=p-X*.429-Y*.318+Z*.512
    for i,(r,c) in enumerate([(.32,gold),(.281,iron),(.195,trim),(.077,fire)]):
        rod(shield-Y*i*.037,shield-Y*(i+1)*.037,r,r,c,8)
def shop():
    for i in range(16):box(X*(i-7.5)*.24,.23,2.39,.16,oak if i%3 else wood)
    monk(Z*.57)
    for s in (-1,1):
        for t in (-1,1):
            p=X*1.59*s+Y*.925*t
            box(p,.17,.17,2.66,wood)
            for h in [.2,1.08,2.18,2.45]:box(p+Z*h,.225,.225,.1,gold)
            rod(p+Z*1.92,p-X*.64*s+Z*2.56,.08,.084,oak)
        for h in [.48,1.42,2.32]:box(X*1.49*s+Z*h,.55,1.89,.094,wood)
        box(X*s*1.61,.1,1.93,.58,wood)
    for i in range(14):
        x=(i-6.5)*.276;c=cloth if i%2 else bone
        tube([[X*(x+d)+Y*y+Z*z for d,z in [(-.138,h),(.138,h),(.138,h+.087),(-.138,h+.087)]] for y,h in [(1.42,2.57),(.55,2.97),(0,3.41),(-.55,2.97),(-1.42,2.57)]],c)
        box(X*x-Y*1.42+Z*2.303,.274,.07,.337,c)
        rod(X*x-Y*1.426+Z*2.34,X*x-Y*1.426+Z*2.164,.145,.019,gold,4)
        box(X*x-Y*.84+Z*.17,.264,.45,.9,wood if i%2 else oak)
    for h in [.25,.89]:box(-Y*1.08+Z*h,3.91,.08,.088,gold)
    box(-Y*.84+Z*1.05,4,.67,.112,oak)
    for s in (-1,1):
        p=X*s*1.41-Y*1.25
        drum(p+Z*2,.028,.58,iron,6)
        lathe(p,[(1.56,.04),(1.69,.184),(2,.18),(2.16,.019)],iron,6)
        drum(p+Z*1.694,.189,.299,lamp,6)
        for j in range(6):drum(p+xy(j*pi/3)*.189+Z*1.69,.019,.32,iron,5)
        for j in range(5):
            q=X*s*(.71+.112*j)-Y*.88+Z*1.162
            h=random.uniform(.28,.53)
            box(q,.106,.319,h,random.choice([cloth,wood,'793340',iron]))
            for k in [.038,h-.068]:box(q+Z*k,.11,.33,.031,gold)
    for i in range(5):
        p=X*(i-2)*.22-Y*.91+Z*1.16
        lathe(p,[(0,.08),(.14,.105),(.182,.044),(.251,.041)],random.choice([fire,lamp,trim]),7)
        drum(p+Z*.246,.052,.055,oak,7)
    finish('shop',X*4)
if '--existing' in sys.argv:
    bpy.ops.wm.open_mainfile(filepath=str(blend))
else:
    turret();nexus();monk(O);finish('acolyte',X*1.77-Y*1.94);shop()
    bpy.ops.wm.save_as_mainfile(filepath=str(blend))
audit={}
for name,h in [('turret',6),('nexus',5),('acolyte',1.55),('shop',3.5)]:
    ob=bpy.data.objects[name]
    m=ob.data
    assert abs(ob.dimensions.z-h)<.06 and abs(min(v.co.z for v in m.vertices))<.002
    m.calc_loop_triangles()
    assert 0<len(m.loop_triangles)<19000
    buf=bytearray(struct.pack('<I',len(m.loop_triangles)))
    for tri in m.loop_triangles:
        c=m.materials[tri.material_index].name
        flag={cloth:1,trim:2,fire:3,lamp:4,gold:5,edge:5}.get(c,0)
        buf.extend(bytes.fromhex(c)+bytes([flag]))
        # Rotation (x,z,-y) preserves handedness and triangle normals.
        for i in tri.vertices:
            x,y,z=m.vertices[i].co
            buf.extend(struct.pack('<fff',x,z,-y))
    audit[name]=[list(ob.dimensions),len(m.loop_triangles)]
    if '--publish' in sys.argv:(resources/(name+'.bytes')).write_bytes(buf)
(here/'audit.json').write_text(json.dumps(audit,indent=2))
if '--publish' not in sys.argv:
    sc=bpy.context.scene
    sc.world=bpy.data.worlds.new('Night')
    sc.world.color=(.22,.26,.34)
    bpy.ops.object.light_add(type='SUN', rotation=(.5,-.63,-.23))
    bpy.context.object.data.energy=3
    bpy.ops.object.camera_add(location=(4,-20,9))
    cam=sc.camera=bpy.context.object
    cam.rotation_euler=(Z*2.57-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.type='ORTHO';cam.data.ortho_scale=14.3
    sc.render.engine='CYCLES';sc.cycles.samples=3;sc.cycles.max_bounces=2
    sc.render.resolution_x=1030;sc.render.resolution_y=540
    sc.render.filepath=str(here/'preview.png')
    bpy.ops.render.render(write_still=True)
