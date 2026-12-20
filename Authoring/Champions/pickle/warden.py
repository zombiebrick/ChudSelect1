"""The Heartwood Warden. Branch centres in metres, +Z forward, Y up."""
import bpy, math, random, struct
from mathutils import Vector as V
from math import sin,cos,pi
from pathlib import Path
root=Path(__file__).resolve().parents[3]
out=root/'Authoring/Source/pickle'
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
s.render.threads_mode='FIXED';s.render.threads=2
random.seed(127)
bark=(.149,.059,.021);grain=(.31,.147,.045);dark=(.048,.018,.011)
jade=(.028,.146,.057);lime=(.26,.49,.054);gold=(.71,.36,.064);sap=(.38,1,.085)
def begin(name,pivot,parent=-1):
    global P,C,T,origin
    P=[];C=[];T=[];origin=V(pivot)
    groups.append((name,parent,pivot,P,C,T))
def tube(path,radii,color,n=9,stretch=1):
    points=list(map(V,path));axis=V((0,0,1))
    for j,(p,r) in enumerate(zip(points,radii)):
        d=(points[min(j+1,len(points)-1)]-points[max(0,j-1)]).normalized()
        if abs(axis.dot(d))>.94:axis=V((1,0,0))
        y=d.cross(axis).normalized();axis=y.cross(d)
        start=len(P)
        for k in range(n):
            a=k*2*pi/n
            P.append(tuple(p+(axis*cos(a)*stretch+y*sin(a))*r*(1+.058*sin(k*17+j*.87))-origin))
            shade=.87+.17*cos(k*21)+.08*sin(j*2+k)
            C.append(tuple(max(.002,x*shade) for x in color))
            if j:
                a=start+k;b=start+(k+1)%n
                T.extend([(a-n,b-n,b),(a-n,b,a)])
        if j==0 or j==len(points)-1:
            for k in range(1,n-1):T.append((start,start+k+1,start+k) if not j else (start,start+k,start+k+1))
def bud(x,y,z,r,col,h=1):
    tube([(x,y+r*h*d,z) for d in (-1,-.52,.23,.73,1)],[r*i for i in (.18,.87,1,.65,.12)],col,7)
def leaves(x,y,z,r):
    for i in range(23):
        a=i*2.4;k=random.uniform(.18,.94)*r
        bud(x+cos(a)*k,y+random.uniform(-.23,.22)*r,z+sin(a)*k,r*random.uniform(.23,.47),random.choice([lime,jade,(.08,.28,.048),(.135,.34,.03)]),.82)
def log(start,end,r1,r2,col=bark):
    a=V(start);b=V(end);d=(b-a).normalized()
    u=d.orthogonal().normalized();v=d.cross(u)
    tube([a,a.lerp(b,.28),a.lerp(b,.66),b],[r1,r1*1.06,r2*1.08,r2],col,13)
    for i in range(10):
        path=[]
        for j in range(6):
            t=j/5;k=i*pi/5+.31*t+.1*sin(j+i)
            path.append(a.lerp(b,t)+(u*cos(k)+v*sin(k))*((1-t)*r1+t*r2)*.982)
        tube(path,[.01,r1*.16,r1*.21,r2*.2,r2*.16,.005],random.choice([grain,bark,dark]),6)
groups=[]
begin('Trunk',(0,1.67,0))
tube([(0,1.27,0),(0,1.72,0),(0,2.32,0),(0,3.18,0),(0,3.67,-.17),(0,4.12,-.3)],[.66,.86,.71,1.36,1.07,.49],bark,21,.74)
for side in (-1,1):
    d=side
    for i in range(6):
        a=i*.112
        tube([(d*.16,1.28,-.28+a),(d*(.4+a*.36),1.82,.48-a),(d*(.49+a*.49),2.56,.6-a),(d*(.85+a),3.2,.61-a),(d*(1.32+a),3.88,.1-a),(d*(1.39+a),4.33,-.28-a)],[.12,.16,.19,.24,.15,.008],grain if i%2 else bark)
    for i in range(4):
        tube([(d*.075,1.48+i*.19,.55),(d*.39,1.65+i*.18,.58),(d*.72,1.72+i*.2,.2)],[.043,.118,.036],grain)
    log((d*.67,3.44,-.28),(d*1.47,4.53,-.55),.23,.079)
    for i in range(3):
        tube([(d*1.35,4.18,-.5),(d*(1.43+.26*i),4.58,-.36),(d*(1.22+.43*i),5.02+.2*cos(i),-.31)],[.104,.067,.004],grain)
    leaves(d*1.49,3.93,-.21,.81)
    leaves(d*1.64,4.64,-.43,.42)
    for i in range(3):
        x=d*(.3+i*.13)
        tube([(x,3.22,.77),(x*1.4,2.91,.85),(x*.74,2.4,.74),(x*.5,2.2,.64)],[.015,.034,.023,.003],lime)
begin('Mask',(0,3.54,.36),0)
bud(0,3.88,.55,.574,dark,1.2)
for d in (-1,1):
    tube([(d*.068,3.87,1.124),(d*.255,3.943,1.082),(d*.43,4.06,.953)],[.021,.083,.004],sap)
    tube([(0,3.94,1.145),(d*.31,4.096,1.05),(d*.62,4.32,.657),(d*.67,4.69,.55)],[.09,.18,.16,.013],grain)
    for i in range(3):
        x=d*(.1+i*.142)
        tube([(x,3.86,1.02-i*.066),(x*.92,3.62,1.04-i*.076),(x*.68,3.32+i*.067,.978)],[.097,.124,.006],bark if i%2 else grain)
    log((d*.31,4.16,.32),(d*.81,5.18,.02),.17,.011)
    leaves(d*.48,4.51,.23,.53)
tube([(0,4.06,1.11),(0,3.77,1.23),(0,3.59,1.13)],[.067,.126,.013],grain)
begin('Heart',(0,2.92,.92),0)
bud(0,2.92,.865,.55,dark)
for i in range(8):
    a=2*pi*i/8
    tube([(.52*cos(t),2.92+.55*sin(t),1.18) for t in (a,a+pi/8,a+pi/4)],[.054,.062,.054],gold)
for d in (-1,0,1):
    tube([(0,2.6,1.39),(0,2.83,1.43),(d*.215,3,1.43)],[.076,.092,.047],sap)
    bud(d*.2,3.042+.083*(1-abs(d)),1.42,.154,sap)
    for i in range(7):bud(d*.2+.113*cos(i*2.4),3.042+.083*(1-abs(d))+.1*sin(i*2.4),1.53,.057,lime)
for d in (-1,1):
    begin('Bough'+str(d),(d*1.08,3.37,0),0)
    log((d*1.15,3.39,0),(d*1.98,2.54,.05),.618,.417)
    begin('Maul'+str(d),(d*1.96,2.53,.05),len(groups)-1)
    log((d*1.96,2.56,.05),(d*2.29,1.24,.76),.56,.676)
    for i in range(4):
        x=d*(1.83+i*.265)
        tube([(x,1.57,1.08),(x,1.08,1.27),(x,.771,1.06),(x,.85,.78)],[.13,.191,.147,.063],grain if i%2 else bark)
    log((d*1.92,1.63,.91),(d*1.61,1.21,1.03),.21,.149)
    leaves(d*2.34,2.28,.193,.53)
    for i in range(3):tube([(d*2.29,1.5,.69),(d*2.81,1.97+i*.18,.42),(d*(3.11-.08*i),2.52+i*.18,.23)],[.21,.133,.008],bark)
    begin('Root'+str(d),(d*.49,1.59,0))
    log((d*.46,1.61,0),(d*.66,.78,.11),.372,.319)
    log((d*.66,.83,.11),(d*.74,.23,0),.32,.244)
    for i in range(4):
        x=d*(.45+i*.195)
        tube([(d*.71,.48,.05),(x,.22,.36),(x,.114,.79),(x,.04,.95)],[.201,.184,.104,.009],bark if i%2 else grain)
def vec(p):return V((p[0],-p[2],p[1]))
mat=bpy.data.materials.new('Living bark');mat.use_nodes=True
nt=mat.node_tree
attr=nt.nodes.new('ShaderNodeVertexColor');attr.layer_name='Sap'
nt.links.new(attr.outputs[0],nt.nodes.get('Principled BSDF').inputs[0])
obs=[]
with (out/'Heartwood.bytes').open('wb') as f:
    for name,parent,pivot,p,c,t in groups:
        print(name,len(p))
        f.write(struct.pack('<i3fii',parent,*pivot,len(p),len(t)))
        for point,color in zip(p,c):f.write(struct.pack('<6f',*point,*color))
        for face in t:f.write(struct.pack('<3H',*face))
        m=bpy.data.meshes.new(name);m.from_pydata([vec(v) for v in p],[],t)
        a=m.color_attributes.new(name='Sap',type='FLOAT_COLOR',domain='POINT')
        for v,x in zip(a.data,c):v.color=(*x,1)
        m.materials.append(mat)
        o=bpy.data.objects.new(name,m);s.collection.objects.link(o)
        if parent>=0:o.parent=obs[parent];o.location=vec(pivot)-vec(groups[parent][2])
        else:o.location=vec(pivot)
        obs.append(o)
s.world=bpy.data.worlds.new('Grove');s.world.color=(.035,.06,.08)
def aim(o):o.rotation_euler=(V((0,0,2.57))-o.location).to_track_quat('-Z','Y').to_euler()
for pos,power,color in [((-4,-5,8),1150,(1,.76,.43)),((5,-4,5),630,(.55,.83,1)),((1,4,7),1800,(.47,1,.65))]:
    bpy.ops.object.light_add(type='AREA',location=pos)
    o=bpy.context.object;o.data.energy=power;o.data.color=color;o.data.size=4;aim(o)
bpy.ops.object.light_add(type='POINT',location=(0,-1.85,3))
o=bpy.context.object;o.data.energy=19;o.data.color=(.4,1,.08)
bpy.ops.mesh.primitive_plane_add(size=100)
o=bpy.context.object;m=bpy.data.materials.new('Ground');m.use_nodes=True;m.node_tree.nodes.get('Principled BSDF').inputs[0].default_value=(.021,.036,.055,1);o.data.materials.append(m)
bpy.ops.object.camera_add(location=(4,-15,6));cam=s.camera=bpy.context.object;aim(cam)
cam.data.type='ORTHO';cam.data.ortho_scale=7.7
s.render.engine='CYCLES';s.cycles.samples=6;s.render.resolution_x=920;s.render.resolution_y=784
s.render.filepath=str(root/'Docs/Champions/pickle/Previews/Heartwood.png')
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Heartwood01.blend'))
bpy.ops.render.render(write_still=True)
