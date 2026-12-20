"""Blender 5.3 -b --factory-startup -P warden2.py -- --publish
Heartwood V2, all design coordinates in Unity metres. Single welded character."""
import bpy, bmesh, math, random, struct, sys
from mathutils import Vector as V
from mathutils.kdtree import KDTree
from math import sin, cos, pi
from pathlib import Path
root=Path(__file__).resolve().parents[3]
out=root/'Authoring/Source/pickle'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
s=bpy.context.scene
s.render.threads_mode='FIXED'
s.render.threads=5
rng=random.Random(2454)
rand=rng.uniform
def b(p): return V((p[0],-p[2],p[1]))
def u(p): return V((p[0],p[2],-p[1]))
bones=[('Hips',-1,(0,1.46,0)),('Spine',0,(0,1.96,0)),('Chest',1,(0,2.8,0)),('Head',2,(0,3.66,.41))]
for d,side in [(1,'.R'),(-1,'.L')]:
    i=len(bones)
    bones.extend([('Bough'+side,2,(d*1.19,3.35,0)),('Maul'+side,i,(d*1.85,2.4,.07)),('Claws'+side,i+1,(d*2.07,1.37,.46))])
for d,side in [(1,'.R'),(-1,'.L')]:
    i=len(bones)
    bones.extend([('Thigh'+side,0,(d*.47,1.53,0)),('Shin'+side,i,(d*.68,.85,.18)),('Roots'+side,i+1,(d*.78,.23,0))])

P=[];T=[];B=[]
def wood(joint,path,radii,lobes=0,twist=0,n=10):
    pts=list(map(V,path))
    axis=V((0,0,1))
    for j,(p,r) in enumerate(zip(pts,radii)):
        tangent=(pts[min(j+1,len(pts)-1)]-pts[max(j-1,0)]).normalized()
        if abs(axis.dot(tangent))>.93:axis=tangent.orthogonal().normalized()
        y=tangent.cross(axis).normalized()
        axis=y.cross(tangent)
        a0=len(P)
        for k in range(n):
            a=k*2*pi/n
            q=(1+.135*cos(lobes*a)+.038*sin(3*a+j)) if lobes else 1
            a+=twist*j
            P.append(b(p+(axis*cos(a)+y*sin(a))*r*q))
            B.append(joint[j] if isinstance(joint,list) else joint)
            h=a0+k;g=a0+(k+1)%n
            if j:T.append((h-n,g-n,g,h))
        if j==0:T.append(tuple(reversed(range(a0,a0+n))))
        if j==len(pts)-1:T.append(tuple(range(a0,a0+n)))
# A fluted hollow trunk with asymmetric root ribs framing the sap fissure.
wood([0,0,0,1,1,2,2,2,2],[(0,1.12,0),(0,1.36,0),(0,1.7,0),(0,2,0),(.03,2.36,-.09),(0,2.85,-.19),(0,3.24,-.21),(0,3.65,-.26),(0,4,-.34)],[.24,.57,.6,.51,.57,.76,.91,.72,.25],9,.21,36)
wood(2,[(.02,2.31,.28),(-.08,2.68,.42),(.04,3.03,.54),(0,3.38,.42),(.05,3.62,.22)],[.16,.26,.27,.28,.22],5,.25,20)
# Recessed face between buttresses
wood([2,3,3,3,3],[(0,3.62,.18),(0,3.8,.57),(0,4.02,.68),(0,4.21,.56),(.06,4.36,.41)],[.38,.39,.365,.29,.08],6,.34,24)
wood(3,[(0,3.44,.99),(0,3.71,.97),(0,3.98,.99),(0,4.22,.82),(0,4.47,.62)],[.025,.085,.074,.113,.012])
for d in (1,-1):
    def limb(i,path,r,*args):
        wood(i,[(d*x,y,z) for x,y,z in path],r,*args)
    limb(3,[(.085,3.51,.93),(.24,3.75,.93),(.33,3.99,.79),(.34,4.25,.59),(.53,4.61,.37)],[.018,.085,.14,.095,.012])
    limb(3,[(.025,3.94,1),(.17,4.05,.982),(.37,4.15,.76),(.46,4.36,.59),(.68,4.45,.44)],[.062,.079,.112,.069,.01])
    for i in range(3):
        a=i*.14
        limb([0,1,1,2,2,2,2],[(.18,1.41,.21),(.4+a,1.94,.34-a),(.39+a,2.46,.4-a),(.54+a,2.91,.34),(.84+a,3.43,.19),(1.1+a,3.71,-.22),(1.35+a,4.02,-.38)],[.095,.118,.183,.222,.323,.21,.037],5,.29,20)
    limb([1,1,2,2,2,2],[(.04,1.84,.46),(.12,2.36,.66),(.34,2.89,.75),(.26,3.2,.81),(.42,3.48,.58),(1.26,3.72,.04)],[.04,.116,.163,.108,.164,.09],5,.26,20)
    for i in range(4):
        y=1.73+i*.312
        limb(1 if i<2 else 2,[(.05,y,.5+i*.07),(.29,y+.14,.52+i*.04),(.58+.06*i,y+.37,.24),(.67+i*.06,y+.43,-.21),(.56,y+.69,-.54)],[.024,.092,.116,.117,.042])
    # Canopy of broken antlers, with forked shoots
    for i in range(3):
        h=([.75,1.38,.49] if d>0 else [1.04,.43,.67])[i]
        x=.36+.39*i
        z=-.47-.16*i
        limb(2,[(x*.67,3.22,-.23),(x,3.76,z),(x+.39,3.84+h*.41,z-.1),(x+.54,3.8+h*.87,z+.19),(x+.8,3.79+h,z+.21)],[.27,.185,.124,.072,.013],4,.32,16)
        limb(2,[(x+.35,3.82+h*.4,z-.1),(x+.69,3.94+h*.48,z-.22),(x+1,4.02+h*.54,z-.18),(x+1.16,4.09+h*.76,z-.27)],[.101,.065,.042,.009])
        if i!=2:
            limb(2,[(x+.56,3.82+h*.81,z+.16),(x+.48,3.95+h*.91,z+.09),(x+.52,4.03+h,z+.04)],[.048,.042,.008])
    a0=4 if d>0 else 7
    # Sinews wrapping down from the raised shoulder to the leading knuckles
    for i in range(4):
        a=i*.085
        limb([2,2,2,2,a0,a0,a0],[(.25,2.92+a,.75),(.56,3.24+a,.62),(.98,3.47+a,.48-a*.54),(1.33,3.58+a,.43-a*.71),(1.61,3.48-a*.45,.34-a),(1.76,3.06-a,.28-a),(1.81,2.71,.19-a)],[.024,.052,.074,.098,.084,.069,.014])
    arm=4 if d>0 else 7
    leg=10 if d>0 else 13
    a=arm
    limb([2,a,a,a,a,a+1,a+1,a+1,a+1,a+2,a+2],[(.67,3.31,-.12),(1.2,3.4,0),(1.46,3.16,.02),(1.63,2.88,.13),(1.78,2.6,.09),(1.85,2.4,.07),(2,2.19,.17),(2.04,1.88,.31),(2.07,1.5,.42),(2.07,1.21,.51),(2.06,.98,.51)],[.39,.52,.51,.39,.333,.32,.46,.465,.363,.43,.32],8,.221*d,32)
    for i in range(7):
        theta=i*2*pi/7
        path=[(x+r*cos(theta+t),y,z+r*sin(theta+t)) for x,y,z,r,t in [(1.82,2.59,.07,.27,0),(1.89,2.32,.09,.37,.25),(2.02,2.14,.22,.46,.56),(2.08,1.71,.35,.388,.8),(2.09,1.3,.48,.33,.96)]]
        limb([a,a+1,a+1,a+1,a+2],path,[.029,.09,.138,.111,.038])
    for i in range(4):
        z=.18+i*.202
        h=rand(-.09,.08)
        limb(a+2,[(2.11,1.27,z),(2.25,1.01,z),(2.21,.76+h,z),(2.03,.608+h,z),(1.91,.72+h,z)],[.16,.144,.129,.088,.014],4,.28,16)
    limb(a+2,[(2.08,1.23,.66),(1.83,1.14,.74),(1.75,.93,.71),(1.87,.79,.7)],[.167,.159,.093,.029])
    for i in range(3):
        limb(a+1,[(2.28,1.71,.28-i*.21),(2.43,2.2,.13-i*.22),(2.48+i*.08,2.59,-.14-i*.22),(2.39+i*.16,2.72-i*.18,-.21-i*.23)],[.083,.126,.071,.012])
    k=leg
    limb([k,k,k,k+1,k+1,k+2,k+2],[(.4,1.56,0),(.55,1.29,0),(.64,1.06,.11),(.68,.85,.18),(.73,.56,.03),(.78,.24,0),(.78,.085,.02)],[.364,.386,.316,.297,.257,.296,.25],7,.34,28)
    for i in range(4):
        x=.431+i*.228
        limb(k+2,[(.78,.31,.015),(x,.165,.263),(x,.104,.61),(x,.046,.79+rand(-.09,.08))],[.132,.151,.106,.022])
    limb(k+2,[(.78,.24,.02),(.86,.16,-.31),(1,.04,-.54)],[.209,.146,.017])
    limb(k+1,[(.73,.32,.22),(.73,.83,.44),(.76,1.08,.53)],[.052,.146,.014])

model=Path(__file__).with_name('warden_model.py')
exec(compile(model.read_text(encoding='utf-8'),str(model),'exec'),globals().copy())
m=bpy.data.meshes.new('Storm oak')
m.from_pydata(P,[],T)
o=bpy.data.objects.new('Hollow Saint',m);s.collection.objects.link(o)
bpy.context.view_layer.objects.active=o;o.select_set(True)
m.remesh_voxel_size=.025
m.use_remesh_preserve_volume=False
bpy.ops.object.voxel_remesh()
bm=bmesh.new();bm.from_mesh(o.data)
unseen=set(bm.verts)
islands=[]
while unseen:
    q=[unseen.pop()];island=set(q)
    while q:
        v=q.pop()
        for e in v.link_edges:
            w=e.other_vert(v)
            if w in unseen:
                unseen.remove(w);island.add(w);q.append(w)
    islands.append(island)
for island in sorted(islands,key=len,reverse=True)[1:]:
    bmesh.ops.delete(bm,geom=list(island),context='VERTS')
bm.to_mesh(o.data);bm.free()
def apply(typ,**kv):
    mod=o.modifiers.new(typ,typ)
    for key,value in kv.items():setattr(mod,key,value)
    bpy.ops.object.modifier_apply(modifier=mod.name)
apply('SMOOTH',factor=.68,iterations=3)
apply('DECIMATE',ratio=min(1.,18800/len(o.data.polygons)),use_collapse_triangulate=True)
m=o.data
m.calc_loop_triangles()
tree=KDTree(len(P))
for i,p in enumerate(P):tree.insert(p,i)
tree.balance()
# Diffuse bone influences over the welded surface, retaining woody ridges.
neigh=[[] for _ in m.vertices]
for e in m.edges:
    i,j=e.vertices;neigh[i].append(j);neigh[j].append(i)
weights=[]
for v in m.vertices:
    w={}
    for p,i,dist in tree.find_n(v.co,10):
        w[B[i]]=w.get(B[i],0)+1/(.0007+dist**2)
    weights.append({i:a/sum(w.values()) for i,a in w.items()})
for _ in range(8):
    new=[]
    for i,ns in enumerate(neigh):
        blend={}
        for j in ns+[i,i]:
            for k,v in weights[j].items():blend[k]=blend.get(k,0)+v
        blend={j:t for j,t in blend.items() if t>.006}
        new.append({j:t/sum(blend.values()) for j,t in blend.items()})
    weights=new
groups=[o.vertex_groups.new(name=name) for name,*_ in bones]
attr=m.color_attributes.new(name='Bark',type='FLOAT_COLOR',domain='POINT')
light=m.attributes.new(name='Embers',type='FLOAT',domain='POINT')
attr=m.color_attributes['Bark']
triangles=m.loop_triangles
payload=bytearray(struct.pack('<i',len(bones)))
for name,parent,pivot in bones:
    payload+=struct.pack('<i3f',parent,*pivot)
payload+=struct.pack('<ii',len(m.vertices),len(triangles))
from mathutils.noise import noise
for i,v in enumerate(m.vertices):
    pos=u(v.co);x,y,z=pos
    normal=u(v.normal)
    values=sorted(weights[i].items(),key=lambda a:-a[1])[:4]
    total=sum(t for _,t in values)
    ids=[];ws=[]
    for joint,value in values:
        ids.append(joint);ws.append(value/total)
        groups[joint].add([i],value/total,'REPLACE')
    ids+=[0]*(4-len(ids));ws+=[0]*(4-len(ws))
    def sat(t):return max(0.,min(1.,t))
    edge=sum((v.co-m.vertices[j].co).normalized().dot(v.normal) for j in neigh[i])/max(1,len(neigh[i]))
    grain=noise(V((x*9,y*2,z*9)))
    n=noise(pos*2.35)
    hue=.8+.57*n+.34*grain+.22*noise(pos*23)+min(.55,max(-.65,edge*2.2))
    moss=sat((normal.y-.25+noise(pos*3)*.85)*2.15)*sat(2*(y-1))
    col=V((.125,.071,.042)).lerp(V((.109,.14,.032)),moss)*max(.11,hue)
    heart=0
    if z>.57 and y<3.41:
        scar=abs(x-.065*sin(9*y)-.027*sin(21*y))
        heart=sat((1-abs(y-2.91)*1.88-scar*6.7)*2.7)*sat((z-.58)*9)
    if y>3.69 and z>.907:
        heart=max(heart,sat((.061-abs(y-3.847-.46*abs(x)))*28)*sat((abs(x)-.069)*25)*sat((.285-abs(x))*25))
    col=col.lerp(V((.9,.255,.017)),heart)
    attr.data[i].color=(*col,1)
    light.data[i].value=heart
    payload+=struct.pack('<10f4i4f',*pos,*normal,*col,heart,*ids,*ws)
for tri in triangles:payload+=struct.pack('<3i',*tri.vertices)
# Root emergence in actor space. Key the chest first, then solve the
# pelvis backwards so the rib cage follows the engulfed champion.
from mathutils import Matrix,Quaternion
def rot(degrees,axis='X'):
    return Matrix.Rotation(math.radians(degrees),3,axis)
def ease(t,a,c):
    q=max(0,min(1,(t-a)/(c-a)))
    return q*q*(3-2*q)
def track(t,values):
    for (a,*x),(c,*y) in zip(values,values[1:]):
        if t<=c:
            q=ease(t,a,c)
            return [f+(g-f)*q for f,g in zip(x,y)]
    return values[-1][1:]
bind=[V(p) for _,_,p in bones]
def joint_solve(p,r,i,goal,pole,end):
    a=bind[i+1]-bind[i];b=bind[i+2]-bind[i+1]
    delta=goal-p[i];axis=delta.normalized()
    d=min(a.length+b.length-.002,max(.12,delta.length))
    along=(d*d+a.length_squared-b.length_squared)/(2*d)
    side=(pole-axis*axis.dot(pole)).normalized()
    elbow=axis*along+side*math.sqrt(max(0,a.length_squared-along*along))
    def orientation(vec):
        z=vec.normalized()
        x=V((1,0,0)).cross(z).normalized()
        return Matrix((x,z.cross(x),z)).transposed()
    r[i]=orientation(elbow)@orientation(a).transposed()
    r[i+1]=orientation(axis*d-elbow)@orientation(b).transposed()
    r[i+2]=end
    p[i+1]=p[i]+elbow;p[i+2]=p[i]+d*axis
def emerge(t):
    # Shoulder line, forward lean, depth and opposing weight transfer.
    h,lean,z,bank=track(t,[
      (116,-3.42,2,-.08,0),(130,-2.10,1,.19,2),
      (143,-.53,3,.09,-3),(149,-.34,6,.02,1),
      (158,.48,15,-.16,-2),(167,1.44,22,-.25,1),
      (173,1.65,28,-.06,-3),(176,1.48,33,.1,-1),
      (181,1.42,37,.19,2),(189,2.18,28,.26,-3),
      (194,2.67,19,.38,0),(205,3.43,-5,-.04,0),(212,3.3,1,0,0)])
    p=bind.copy()
    r=[Matrix.Identity(3) for _ in bones]
    r[0]=rot(lean*.28)
    r[1]=rot(lean*.65)
    r[2]=rot(lean)@rot(bank,'Z')
    r[3]=rot(lean*.38+32*(1-ease(t,167,193))-12*ease(t,190,205)*(1-ease(t,205,212)))
    p[2]=V((0,h,z))-r[2]@V((0,.55,0))
    for j in [1,0]:p[j]=p[j+1]-r[j]@(bind[j+1]-bind[j])
    for j in [3,4,7,10,13]:
        a=bones[j][1];p[j]=p[a]+r[a]@(bind[j]-bind[a])
    for side,i,j in [(1,4,10),(-1,7,13)]:
        # Break the surface, cup the vessel and draw both palms to the breast.
        f=t-(0 if side>0 else 3)*(1-ease(t,132,143))
        x,y,z,pitch,curl=track(f,[
          (116,1.48,-2.54,.49,-173,0),(126,1.62,-.86,.55,-163,4),
          (130,1.63,.1,.63,-147,16),(137,1.57,.69,1.08,-122,35),
          (143,1.19,.9,1.50,-97,66),(148,1.04,.79,1.39,-86,77),
          (158,.96,1.26,.89,-62,86),(167,1.1,1.62,.54,-56,78),
          (171,1.64,1.63,1.09,-36,22),(175,1.59,.816,1.17,0,0),
          (194,1.59,.816,1.17,0,0),(200,1.79,1.06,.97,-15,2),
          (205,2.20,1.55,.36,-18,7),(212,2.05,1.35,.46,0,0)])
        joint_solve(p,r,i,V((side*x,y,z)),V((side*.79,0,-1)),rot(pitch)@rot(-side*curl,'Z'))
        if 143<=t<=194:assert (p[i+2]-V((side*x,y,z))).length<.001,(t,p[i+2])
        goal=p[j]+V((side*.31,-1.30,-.17))
        goal=goal.lerp(bind[j+2],ease(t,182,202))
        joint_solve(p,r,j,goal,V((side*.34,0,1)),Matrix.Identity(3))
    if t in [130,143,158,167,175,194,205]:
        print('Rise',t,'scar',p[2]+r[2]@V((0,.16,.72)),'hands',p[6],p[9],flush=True)
    return p,r
start=116
frames=[emerge(t) for t in range(start,213)]
payload+=struct.pack('<ii',start,len(frames))
for p,r in frames:
    payload+=struct.pack('<3f',*p[0])
    for i,(_,parent,_) in enumerate(bones):
        q=(r[parent].transposed()@r[i] if parent>=0 else r[i]).to_quaternion()
        payload+=struct.pack('<4f',q.x,q.y,q.z,q.w)
# Local additive action library. Degrees in Unity axes, in fixed channel
# order. Posture leads the shoulder, then forearm, then the heavy wrist.
#             lean yaw bank sink head  R draw fan cuff  L draw fan cuff  peak
takes=[
 ('Listen',      6,-13,  5,.04,-15,  -9,  8, 18,  13, -6,-14,.34),
 ('Roar',      -11,  5, -3,.03,-21, -29, 24,-32, -32, 22,-25,.48),
 ('Scratch',    10, 16, -6,.09,  9, -59,-34,-33,  11,  9, 17,.55),
 ('Survey',     -4,-21, -6,.02, -5,  23,  2, 15, -12,  7,-11,.61),
 ('Slump',      13, -5,  6,.14, 13,  -5, -7, -8, -19,-10,-22,.45),
 ('Shake dew',   4, 10, -8,.06,-12, -12, 13, 33, -27, 17, 30,.31),
 ('Low prowl',   6, -8,  4,.08,  4, -19,  3,  9,   7,  9,-12,.27),
 ('Hitch',      -5,  8, -7,.02, -6,  18, 15, 29, -23,  0, 16,.44),
 ('Long bound', -8,  2,  3,-.06, 6, -24, -8,-27, -19, -5,-35,.35),
 ('Barge',       4,-12, -5,.06, -9,  -9, 14,-17,  16,  7, 26,.63),
 ('Scatter',    -3,  4,  8,.04,  8,   9, 20, 17, -21, 15,-29,.48),
 ('Dig in',      9,  6, -3,.11,-10, -26, -7,-24,   6,  9,  7,.56),
 ('High chop',  -9,  7, -3,.06,  8, -18, -8,-24,  26, 13, 12,.32),
 ('Backhand',    4,-16,  9,.09, -6,  26, 34, 31, -24,  2,-13,.37),
 ('Hook',        7, 12,  6,.13, -8,  33, 25, 11,  29, 11, 17,.28),
 ('Hammer',    -12, -5, -7,.03,-13, -28,-13,-32, -17, 23, -9,.39),
 ('Crosscut',    3, 19,-11,.08, 12,  17,-28, 29,   2, 13,-26,.35),
 ('Fell',       -6,-11, 12,.05, -7, -11, 14,-14,  32, 19, 26,.31),
 ('Earthsplit', -9,  7,  0,.05,-10, -12, 17,-30, -11, 17,-30,.41),
 ('Thunder',     8,-13,  8,.13,  6,  22, 25,  8, -23,  4,-22,.30),
 ('Anvil',     -11,  2, -4,.01,-17, -22,-12, 10, -15, -8, 13,.44),
 ('Avalanche',   5, 15, -9,.08, -9, -19,  9,-23,  25, 21, 21,.37),
 ('Sling',       5, 18, -8,.07,  6,  18, 37, 14, -22, 12,-18,.37),
 ('Pitch',      -9, -6,  6,.03,-12, -27,  4,-16,  17, 23, 19,.40),
 ('Catapult',  -12, 11, -2,.01, -9, -16, -9,-26, -25, -2,  5,.44),
 ('Skim',       11,-16, 10,.14,  8,  39, 28, 23,  12,  6, 21,.32),
 ('Vault',      -9, -8,  4,.04,-18, -21,  8,-26,  24, 21, 20,.37),
 ('Dive',       15, 14, -4,.13,-11, -24,-11, 13, -18, -8, 14,.54),
 ('Soar',      -12,  2,  0,.02,-15,  28, 28, 32,  29, 27, 32,.48),
 ('Twist',       4,-24,-11,.08, 12,  30, 11, 18, -31, 14,-32,.41)]
samples=33
payload+=struct.pack('<ii',len(takes),samples)
actions=[]
for index,(name,*spec,peak) in enumerate(takes):
    keys=[]
    for frame in range(samples):
        u=frame/(samples-1)
        def envelope(delay):
            stop=.52 if 12<=index<26 else .92
            apex=min(stop-.036,peak+delay)
            pull=ease(u,.02+delay,apex)*(1-ease(u,apex,stop))
            bounce=ease(u,stop,stop+.14)*(1-ease(u,stop+.14,1)) if stop<.9 else 0
            if index<12:
                pull-=.51*ease(u,apex,apex+.19)*(1-ease(u,apex+.19,1))
            return pull-.38*bounce
        values=[v*envelope(delay) for v,delay in zip(spec,[0,.02,.04,0,.088,.035,.043,.105,.069,.078,.13])]
        payload+=struct.pack('<11f',*values)
        lean,yaw,bank,sink,nod,a,bk,c,d,e,f=values
        local=[Matrix.Identity(3) for _ in bones]
        local[1]=rot(lean*.42)@rot(yaw*.38,'Y')
        local[2]=rot(lean*.58)@rot(yaw*.62,'Y')@rot(bank,'Z')
        local[3]=rot(nod)@rot(-yaw*.43,'Y')
        for arm,draw,fan,cuff in [(4,a,bk,c),(7,d,-e,f)]:
            local[arm]=rot(draw)@rot(fan,'Z')
            local[arm+1]=rot(cuff*.39)
            local[arm+2]=rot(cuff*.61)
        keys.append((sink,local))
    actions.append((name,keys))
assert len(actions)==30
# Load-bearing cycles. Sample in distance space so each support moves backwards
# exactly one metre per metre travelled until release. Uniform sampling also
# lets the runtime change stride length continuously on a bank or into a sprint.
cycles=[]
steps=64
payload+=struct.pack('<ii',2,steps+1)
for fast,name,period in [(0,'Timber march',5.65),(1,'Root charge',6.50)]:
    keys=[]
    worst=0
    for tick in range(steps+1):
        u=tick/steps
        # Iron knuckles land at 0 and 1/2. A rear foot drives through the
        # rebound a quarter cycle later. Delay the crown behind the chest.
        sink,pitch,nod=track(u%.5,[(0,.355,38,-2),(.075,.493,43,2),
            (.145,.437,42,6),(.25,.385,38,2),(.31,.404,38,-1),
            (.426,.319,36,-5),(.5,.355,38,-2)])
        sink+=.035*fast
        pitch+=3*fast
        yaw=cos(2*pi*(u-.033))
        bank=sin(2*pi*(u+.046))
        def plant(f,stance):
            if f<=stance:return stance*.5-f,0,0
            v=(f-stance)/(1-stance)
            # Slow pull off the soil, float the limb, drive it down fast.
            clear=ease(v,0,.54)*(1-ease(v,.65,1))
            return -.5*stance+ease(v,0,1)-(1-stance)*v,clear,clear*cos(pi*v)
        def signals(t):
            return (*plant(t,(25-3*fast)/64),*plant((t+.75)%1,(18-3*fast)/64))
        values=(sink,pitch,nod,yaw,bank,*signals(u%1))
        payload+=struct.pack('<11f',*values)
        p=bind.copy()
        r=[Matrix.Identity(3) for _ in bones]
        p[0]=bind[0]+V((.04*bank,-sink,-.13))
        r[0]=rot(pitch*.25+5)@rot(4*yaw,'Y')@rot(bank*2,'Z')
        r[1]=r[0]@rot(.36*pitch)@rot(-7*yaw,'Y')@rot(-2*bank,'Z')
        r[2]=r[1]@rot(.39*pitch-5)@rot(-6*yaw,'Y')@rot(-2*bank,'Z')
        r[3]=r[2]@rot(nod-.53*pitch-11)@rot(7*yaw,'Y')
        for i in [1,2,3,4,7,10,13]:
            a=bones[i][1];p[i]=p[a]+r[a]@(bind[i]-bind[a])
        for side,i,j in [(1,4,10),(-1,7,13)]:
            reach,lift,rake,stride,passage,heel=signals((u+(.5 if side<0 else 0))%1)
            hand=V((side*(1.45+.24*lift),.816+(.86+.21*fast)*lift,1.04+period*reach-.15*rake))
            foot=V((side*.78,.23+(.48+.12*fast)*passage,-.13+period*stride))
            joint_solve(p,r,i,hand,V((.91*side,0,-1)),rot(32*rake-9*lift)@rot(-12*side,'Y'))
            joint_solve(p,r,j,foot,V((.32*side,0,1)),rot(13*passage+32*heel)@rot(5*side,'Y'))
            if not lift:worst=max(worst,(p[i+2]-hand).length)
            if not passage:worst=max(worst,(p[j+2]-foot).length)
        keys.append((sink,[r[parent].transposed()@r[i] if parent>=0 else r[i] for i,(_,parent,_) in enumerate(bones)],p[0]-bind[0]))
    print('Support target error',name,worst,flush=True)
    assert worst<.035
    cycles.append((name,keys))
# Validate the serialized weights and topology before publishing a replacement.
records=struct.iter_unpack('<10f4i4f',payload[12+16*len(bones):12+16*len(bones)+72*len(m.vertices)])
used=set()
for record in records:
    assert all(math.isfinite(x) for x in record)
    assert abs(sum(record[-4:])-1)<1e-5 and min(record[-4:])>=0
    assert min(record[10:14])>=0 and max(record[10:14])<len(bones)
    used.add(record[10])
assert len(used)==len(bones)
seen=set()
pending=[0]
while pending:
    i=pending.pop()
    if i not in seen:
        seen.add(i)
        pending.extend(neigh[i])
assert len(seen)==len(m.vertices)
bm=bmesh.new()
bm.from_mesh(m)
assert bm.calc_volume(signed=True)>0 and all(e.is_manifold and e.is_contiguous for e in bm.edges)
bm.free()
print('Connected body',len(m.vertices),len(triangles),len(payload),flush=True)
(out/'HeartwoodV2.bytes').write_bytes(payload)
if '--publish' in sys.argv:
    (root/'Assets/ChudSelect/Champions/pickle/Resources/HeartwoodV2.bytes').write_bytes(payload)
mat=bpy.data.materials.new('Lichen and fire');mat.use_nodes=True
nt=mat.node_tree
node=nt.nodes.get('Principled BSDF')
c=nt.nodes.new('ShaderNodeVertexColor');c.layer_name='Bark'
nt.links.new(c.outputs[0],node.inputs[0])
a=nt.nodes.new('ShaderNodeAttribute');a.attribute_name='Embers'
node.inputs['Emission Color'].default_value=(6,1,.05,1)
nt.links.new(a.outputs['Fac'],node.inputs['Emission Strength'])
node.inputs['Roughness'].default_value=.76
# Grain in object coordinates, matching the runtime material's longitudinal ridges.
coord=nt.nodes.new('ShaderNodeTexCoord')
stretch=nt.nodes.new('ShaderNodeVectorMath');stretch.operation='MULTIPLY'
stretch.inputs[1].default_value=(1,1,.26)
nt.links.new(coord.outputs['Object'],stretch.inputs[0])
grain=nt.nodes.new('ShaderNodeTexNoise')
grain.inputs['Scale'].default_value=11
grain.inputs['Detail'].default_value=5
grain.inputs['Distortion'].default_value=.36
nt.links.new(stretch.outputs[0],grain.inputs[0])
ramp=nt.nodes.new('ShaderNodeValToRGB')
ramp.color_ramp.elements[0].position=.31
ramp.color_ramp.elements[1].position=.67
nt.links.new(grain.outputs['Fac'],ramp.inputs[0])
multiply=nt.nodes.new('ShaderNodeMixRGB');multiply.blend_type='MULTIPLY'
multiply.inputs[0].default_value=.92
nt.links.new(c.outputs[0],multiply.inputs[1])
nt.links.new(ramp.outputs[0],multiply.inputs[2])
nt.links.new(multiply.outputs[0],node.inputs[0])
bump=nt.nodes.new('ShaderNodeBump')
bump.inputs['Strength'].default_value=.64
bump.inputs['Distance'].default_value=.038
nt.links.new(ramp.outputs[0],bump.inputs['Height'])
nt.links.new(bump.outputs[0],node.inputs['Normal'])
m.materials.append(mat)
bpy.ops.object.shade_smooth()
bpy.ops.object.armature_add(enter_editmode=True)
rig=bpy.context.object;rig.name='Storm oak rig'
eb=rig.data.edit_bones;eb.remove(eb[0])
for name,parent,pivot in bones:
    bone=eb.new(name);bone.head=b(pivot);bone.tail=b(pivot)+V((0,0,.29))
    if parent>=0: bone.parent=eb[bones[parent][0]]
bpy.ops.object.mode_set(mode='OBJECT')
o.modifiers.new('Root joints','ARMATURE').object=rig;o.parent=rig
# Match the serialized pose in the editable rig.
s.render.fps=60;s.frame_start=start;s.frame_end=212
basis=Matrix(((1,0,0),(0,0,-1),(0,1,0)))
previous={}
for t,(pos,rotation) in enumerate(frames,start):
    for i,(name,parent,_) in enumerate(bones):
        pb=rig.pose.bones[name]
        rest=pb.bone.matrix_local.to_3x3()
        local=rotation[parent].transposed()@rotation[i] if parent>=0 else rotation[i]
        q=(rest.transposed()@basis@local@basis.transposed()@rest).to_quaternion()
        if i in previous and previous[i].dot(q)<0:q.negate()
        previous[i]=q.copy()
        pb.rotation_quaternion=q
        pb.keyframe_insert('rotation_quaternion',frame=t)
        if i==0:
            pb.location=rest.transposed()@b(pos[0]-bind[0])
            pb.keyframe_insert('location',frame=t)
rig.animation_data.action.name='Buried titan'
rise=rig.animation_data.action
rise.use_fake_user=True
for name,keys in actions+cycles:
    rig.animation_data.action=None
    for t,(sink,local,*travel) in enumerate(keys):
        for i,(joint,_,_) in enumerate(bones):
            pb=rig.pose.bones[joint]
            rest=pb.bone.matrix_local.to_3x3()
            pb.rotation_quaternion=(rest.transposed()@basis@local[i]@basis.transposed()@rest).to_quaternion()
            pb.keyframe_insert('rotation_quaternion',frame=t+1)
            if i==0:
                pb.location=rest.transposed()@b(travel[0] if travel else (0,-sink,0))
                pb.keyframe_insert('location',frame=t+1)
    rig.animation_data.action.name=('Stride - ' if travel else 'Layer - ')+name
    rig.animation_data.action.use_fake_user=True
rig.animation_data.action=rise
rig.animation_data.action_slot=rise.slots[0]
s.frame_set(212)
s.world=bpy.data.worlds.new('Grove');s.world.color=(.095,.115,.127)
def aim(o):o.rotation_euler=(V((0,0,2.51))-o.location).to_track_quat('-Z','Y').to_euler()
for pos,power,color in [((-4,-5,7),1200,(1,.83,.62)),((5,-4,5),420,(.55,.76,1)),((1,4,7),2200,(.77,1,.91))]:
    bpy.ops.object.light_add(type='AREA',location=pos)
    l=bpy.context.object;l.data.energy=power;l.data.color=color;l.data.size=4;aim(l)
bpy.ops.object.light_add(type='POINT',location=(0,-1.09,3))
l=bpy.context.object;l.data.energy=14;l.data.color=(1,.19,.02)
bpy.ops.mesh.primitive_plane_add(size=100)
g=bpy.context.object;mat=bpy.data.materials.new('Ground');mat.use_nodes=True;mat.node_tree.nodes.get('Principled BSDF').inputs[0].default_value=(.045,.053,.056,1);g.data.materials.append(mat)
bpy.ops.object.camera_add(location=(3,-15,5));cam=s.camera=bpy.context.object;aim(cam)
cam.data.type='ORTHO';cam.data.ortho_scale=6.94
s.render.engine='CYCLES';s.cycles.samples=5;s.render.resolution_x=920;s.render.resolution_y=784
s.render.filepath=str(root/'Docs/Champions/pickle/Previews/HeartwoodV2.png')
bpy.ops.wm.save_as_mainfile(filepath=str(out/'HeartwoodV2.blend'))
bpy.ops.render.render(write_still=True)

