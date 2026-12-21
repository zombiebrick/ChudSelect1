"""Replace Treat in the current tailored file. Dimensions in millimetres, colours linear."""
import bpy as b
from math import sin,cos,pi,tau,sqrt,exp,radians
from mathutils import Vector as V, Matrix
from random import Random
from pathlib import Path
import sys

rng=Random(712)
root=Path(__file__).resolve().parents[3]
obj=b.data.objects['Treat']
verts,faces,colours,tex=[],[],[],[]
def lathe(rows,n=48,deform=None):
    start=len(verts)
    for j,(r,z,c) in enumerate(rows):
        for i in range(n):
            a=i*tau/n
            p=V((r*cos(a),r*sin(a),z))
            p,k=deform(p,a,j) if deform else (p,1)
            verts.append(p*.001)
            colours.append((*[max(0,min(1,val*k)) for val in c],1))
            tex.append((i/n,j/(len(rows)-1)))
    faces.append(tuple(reversed(range(start,start+n))))
    for j in range(len(rows)-1):
        for i in range(n):
            k=start+j*n+i
            h=start+j*n+(i+1)%n
            faces.append((k,h,h+n,k+n))
    k=start+(len(rows)-1)*n
    faces.append(tuple(range(k,k+n)))

# Toasted brioche and golden crust.
brown=(.42,.095,.015);gold=(.73,.19,.016);rim=(1,.52,.11);crumb=(1,.69,.26)
def bread(p,a,j):
    p.x*=1+.007*sin(3*a)
    p.y*=1+.009*cos(4*a)
    return p,1+.035*sin(5*a)+rng.uniform(-.025,.025)
lathe([(94,-103,brown),(112,-102,brown),(122,-97,gold),(125,-87,rim),(124,-76,rim),(121,-71,crumb),(110,-69,brown)],deform=bread)

# A fluted lettuce skirt protrudes beyond the bun.
leaf=(.16,.49,.016);edge=(.47,.78,.04)
def lettuce(p,a,j):
    s=(0,.4,.9,1,1,.7,0)[j]
    p.xy*=1+s*(.044*sin(9*a)+.038*cos(23*a))
    p.z+=s*(6*sin(10*a)+3*sin(22*a)+5*cos(5*a))
    return p,.86+.18*cos(10*a)+.09*cos(25*a)
lathe([(84,-74,leaf),(114,-74,leaf),(132,-78,leaf),(143,-75,edge),(143,-71,edge),(128,-65,leaf),(90,-52,leaf)],96,lettuce)

# Coarse beef with charred fringes.
char=(.049,.009,.003);beef=(.21,.053,.011)
def patty(p,a,j):
    p.xy*=1+.023*sin(9*a)+rng.uniform(-.022,.022)
    p.z+=rng.uniform(-1.5,1.5)
    return p,rng.uniform(.49,1.25)+.14*cos(13*a)
lathe([(96,-70,char),(124,-67,char),(131,-61,beef),(134,-54,beef),(132,-46,(.29,.083,.026)),(133,-38,beef),(129,-29,beef),(118,-24,char)],80,patty)
cheddar=(1,.48,.013)
def melt(p,a,j):
    corner=(.5+.5*cos(4*a+2.8))**2
    droop=corner**3*(.79+.21*cos(3*a))
    s=(0,.96,1,1,.30,0)[j]
    p.xy*=1+s*(.067+.133*corner+.01*sin(7*a))
    p.z-=s**3*(29*droop+2*sin(8*a))
    return p,1+.065*sin(6*a)
lathe([(91,-32,gold),(125,-32,gold),(127,-29,cheddar),(126,-23,cheddar),(121,-20,rim),(88,-17,cheddar)],80,melt)

# Tomatoes, pickle chips, then a ring of dripping sauce below the top bun.
def slices(p,a,j):
    p.xy*=1+.035*cos(9*a)
    return p+origin,1+.13*cos(7*a)
for i in range(3):
    a=i*tau/3
    origin=V((47*cos(a),47*sin(a),i*2))
    lathe([(75,-24,(.37,.011,.002)),(83,-21,(.79,.024,.002)),(84,-10,(1,.073,.008)),(77,-6,(.87,.026,.004))],36,slices)
for i in range(7):
    a=i*tau/7+.16
    origin=V((93*cos(a),93*sin(a),sin(i)*2))
    lathe([(36,-9,(.071,.14,.003)),(44,-6,(.126,.28,.009)),(44,4,(.23,.39,.008)),(38,7,(.53,.64,.03))],28,slices)
def sauce(p,a,j):
    drip=sum(h*exp((cos(a-phase)-1)*115) for phase,h in ((.3,16),(2.4,21),(3.8,11),(4.7,27),(5.8,19)))
    s=(0,.9,1,.48,0)[j]
    p.z-=drip*s+3*sin(a*6)
    p.xy*=1+.016*sin(9*a)+drip*s*.003
    return p,1
cream=(1,.65,.28)
lathe([(110,3,gold),(127,0,gold),(132,5,cream),(131,12,cream),(111,14,cream)],96,sauce)
lathe([(104,5,brown),(126,10,crumb),(135,18,rim),(137,30,gold),(134,45,gold),(125,60,gold),(111,73,gold),(90,86,(.59,.144,.01)),(63,96,(.49,.097,.009)),(31,102,(.42,.085,.007)),(7,104,(.37,.072,.004))],64,bread)
# Spread sesame over the dome in a jittered golden-angle sequence.
for i in range(56):
    a=i*2.39996+rng.uniform(-.05,.05)
    r=121*sqrt((i+.5)/56)
    z=27+77*sqrt(1-(r/137)**2)
    centre=V((r*cos(a),r*sin(a),z+1.5))
    normal=V((centre.x/137**2,centre.y/137**2,(z-27)/77**2)).normalized()
    rot=V((0,0,1)).rotation_difference(normal).to_matrix()@Matrix.Rotation(rng.uniform(0,pi),3,'Z')
    def seed(p,a,j):
        p.x*=2.5
        return centre+rot@p,1
    lathe([(1.8,-2,rim),(2.45,0,crumb),(1.45,1.6,(1,.87,.54))],7,seed)
mesh=b.data.meshes.new('Sesame')
for v in verts:v.xy*=.92
mesh.from_pydata(verts,[],faces)
mesh.materials.append(obj.data.materials[0])
uv=mesh.uv_layers.new(name='UVMap')
for l in mesh.loops:uv.data[l.index].uv=tex[l.vertex_index]
attr=mesh.color_attributes.new(name='Color',domain='POINT',type='FLOAT_COLOR')
for d,c in zip(attr.data,colours):d.color=c
for f in mesh.polygons:f.use_smooth=len(f.vertices)==4
assert not mesh.validate()
mesh.update()
old=obj.data
obj.data=mesh
if old.users==0:b.data.meshes.remove(old)
mesh.name='Treat'
b.context.view_layer.update()
print(len(verts),obj.dimensions[:])
assert .267<obj.dimensions.x<.32 and .195<obj.dimensions.z<.22
b.ops.wm.save_as_mainfile(filepath=str(root/'Authoring/Source/burger/Ben_16_Feast.blend'),copy=True)

if '--review' in sys.argv:
    scene=b.context.scene
    for o in scene.objects:o.hide_render=o!=obj
    obj.hide_set(False)
    scene.render.engine='CYCLES'
    scene.cycles.samples=6
    scene.cycles.use_denoising=True
    scene.world=b.data.worlds.new('Studio')
    scene.world.color=(.12,.15,.21)
    for p,w in [((-.45,-.35,.58),12),((.4,-.4,.16),5),((0,.4,.5),14)]:
        b.ops.object.light_add(type='AREA',location=p)
        o=b.context.object
        o.data.energy=w;o.data.size=.44
        o.rotation_euler=(-o.location).to_track_quat('-Z','Y').to_euler()
    b.ops.object.camera_add(location=(.34,-.9,.43))
    cam=scene.camera=b.context.object
    cam.rotation_euler=(-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.type='ORTHO';cam.data.ortho_scale=.36
    scene.render.resolution_x=540;scene.render.resolution_y=470;scene.render.resolution_percentage=100
    scene.render.filepath=str(root/'Docs/Champions/burger/Previews/FeastProp.png')
    b.ops.render.render(write_still=True)
