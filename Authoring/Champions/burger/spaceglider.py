"""Blender -b Authoring/Source/burger/Ben_07_Weights.blend -P this file.
Use inspect_export.py on Ben_08_Spaceglider.blend to audit and export."""
import bpy as b, bmesh, random, sys
from math import *
from mathutils import Vector as V
from pathlib import Path
here=Path(__file__).resolve().parent
root=here.parents[2]
docs=root/'Docs/Champions/burger/Previews'
scene=b.context.scene
rig=b.data.objects['BenRig']
base,alt=[b.data.objects[k] for k in ('BenEveryday','BenGlider')]
steel=(.042,.061,.089)
edge=(.125,.164,.209)
dark=(.009,.012,.019)
gold=(.73,.35,.08)
wood=(.25,.061,.019)

def point(p,c,group):
 v=m.verts.new(p);v[color]=(*c,1);v[weights][group]=1
 return v

def surface(rings,c,group,smooth=True):
 rows=[[point(p,c if not callable(c) else c(i,j),group) for j,p in enumerate(row)] for i,row in enumerate(rings)]
 def face(vs,soft):
  f=m.faces.new(vs);f.material_index=1;f.smooth=soft
 for a,d in zip(rows,rows[1:]):
  for j in range(len(a)):face((a[j-1],a[j],d[j],d[j-1]),smooth)
 face(rows[0][::-1],False);face(rows[-1],False)

def barrel(y0,y1,r,c,x=0,z=1.64,n=32):
 bevel=min(.003,(y0-y1)*.24,r*.2)
 surface([[(-.383+x+s*cos(t*tau/n),y,z+s*sin(t*tau/n)) for t in range(n)]
          for y,s in [(y0,r-bevel),(y0-bevel,r),(y1+bevel,r),(y1,r-bevel)]],c,gun)

def block(x,y,z,w,l,h,c,tilt=0):
 rings=[]
 for f in (1,-1):
  r=[]
  for i,j in ((1,1),(-1,1),(-1,-1),(1,-1)):
   r.append((x-.383+i*w/2,y+f*l/2,z+j*h/2+tilt*f))
  rings.append(r)
 surface(rings,c,gun,False)

def thompson():
 block(0,-.444,1.642,.092,.48,.102,steel)
 block(0,-.443,1.686,.099,.49,.018,edge)
 block(0,-.421,1.591,.078,.389,.023,dark)
 block(0,-.354,1.536,.058,.077,.157,wood,.025)
 block(0,-.173,1.608,.082,.19,.084,wood,-.032)
 block(0,-.056,1.538,.083,.121,.146,wood,-.021)
 block(0,.009,1.513,.088,.016,.154,edge)
 block(0,-.475,1.702,.028,.065,.019,dark)
 block(0,-.47,1.716,.042,.023,.014,gold)
 block(0,-.261,1.713,.069,.05,.039,steel)
 block(0,-.26,1.733,.029,.055,.012,dark)
 barrel(-.665,-.948,.024,dark)
 for i in range(12):barrel(-.688-i*.012,-.694-i*.012,.033,edge if i%4==0 else steel)
 barrel(-.836,-.845,.027,gold)
 barrel(-.89,-.96,.035,steel)
 barrel(-.948,-.957,.036,gold)
 barrel(-.958,-.962,.022,dark)
 block(0,-.91,1.689,.012,.031,.047,edge)
 block(0,-.91,1.714,.013,.014,.006,gold)
 for i in range(4):block(0,-.927+i*.009,1.674,.042,.004,.005,dark)
 block(0,-.752,1.597,.057,.158,.043,wood)
 block(0,-.746,1.529,.054,.074,.137,wood,-.021)
 block(0,-.737,1.465,.061,.075,.024,edge)
 for s in (-1,1):
  block(.047*s,-.441,1.642,.006,.373,.034,dark)
  block(.051*s,-.436,1.652,.005,.358,.004,gold)
  for i in range(6):block(.051*s,-.563-i*.013,1.635,.005,.006,.019,edge,.004)
  for i in range(3):block(.052*s,-.311-i*.018,1.638,.005,.009,.009,gold)
  block(.029*s,-.747,1.54,.005,.047,.009,gold)
 # Concentric drum, pressed flutes and winding key
 for s in (1,-1):
  for a,d,r,c in [(0,.065,.129,steel),(.056,.069,.133,dark),(.069,.073,.119,edge),(.073,.075,.11,steel),(.075,.077,.082,gold),(.077,.08,.075,dark),(.08,.084,.048,edge),(.084,.089,.023,gold)]:
   surface([[(-.383+s*k,-.561+r*cos(j*tau/48),1.489+s*r*sin(j*tau/48)) for j in range(48)] for k in (a,d)],c,gun)
  for i in range(16):
   t=i*tau/16
   surface([[(-.383+s*k,-.561+r*cos(t+u*s),1.489+r*sin(t+u*s)) for r,u in ((.087,-.041),(.107,-.041),(.107,.041),(.087,.041))] for k in (.075,.079)],edge,gun,False)
  block(.09*s,-.561,1.489,.01,.12,.013,gold)

def tube(path,width,c,n=7):
 rings=[]
 for i,p in enumerate(path):
  axis=(path[min(len(path)-1,i+1)]-path[max(0,i-1)]).normalized()
  side=axis.cross(V((0,1,0))).normalized() if i==0 else axis.cross(up).normalized()
  up=side.cross(axis).normalized()
  r=width(i/(len(path)-1))
  rings.append([p+r*(side*cos(j*tau/n)-up*sin(j*tau/n)) for j in range(n)])
 surface(rings,c,head)

def curls():
 rng=random.Random(49)
 # Curved, tapered locks with a copper ridge, swept from the crown.
 for i in range(128):
  a=i*2.4
  extent=.32+1.46*sqrt((i+.5)/128)
  phase=rng.random()*tau
  tint=rng.uniform(.64,1.33)
  path=[]
  for j in range(16):
   t=j/15;u=extent-.68*(1-t)
   h=a+.23*(1-t)+.25*sin(phase+7*t)
   r=.173+.013*sin(phase+t*8)+.021*sin(pi*t)
   path.append(V((r*sin(u)*sin(h),-.044-1.06*r*sin(u)*cos(h)-.022*max(0,cos(h)),2.371+.15*cos(u)+.019*sin(phase+7*t)-.036*t**4)))
  copper=(.158,.039,.009)
  tube(path,lambda t:.001+.019*sin(pi*t**.8)**.72,lambda j,k:tuple(v*tint*(1.37 if k==2 else .74)*(.62+.38*j/15) for v in copper))
  for strand in range(2):
   ridge=[]
   for j,p in enumerate(path):
    t=j/15
    normal=(p-V((0,-.044,2.35))).normalized()
    across=normal.cross(path[min(15,j+1)]-path[max(0,j-1)]).normalized()
    ridge.append(p+normal*(.002+.017*sin(pi*t**.8)**.72)+across*((strand-.5)*.009+.006*sin(t*9+phase)))
   tube(ridge,lambda t:.0002+.0016*sin(pi*t),tuple(v*tint*(.52+.85*strand) for v in copper),4)

for o in [base,alt]:
 m=bmesh.new();m.from_mesh(o.data)
 weights=m.verts.layers.deform.active;color=m.verts.layers.float_color['Color']
 uv=m.loops.layers.uv.active
 head=o.vertex_groups['Head'].index;gun=o.vertex_groups['Vintage'].index
 remove=[]
 for v in m.verts:
  if gun in v[weights] or (o==base and head in v[weights] and v.index>=19696):
   remove.append(v);continue
  if head not in v[weights]:continue
  x,y,z=v.co
  # Broaden lower cheeks, shorten the profile and raise smiling cheeks.
  v.co.x*=1.046+.087*exp(-((z-2.15)/.073)**2)
  if y<-.12:
   v.co.y+=.028*exp(-(x/.041)**2-((z-2.211)/.047)**2)
   v.co.y-=.013*exp(-((abs(x)-.064)/.041)**2-((z-2.19)/.06)**2)
   if o==alt:v.co.z+=.007*exp(-((abs(x)-.057)/.04)**2-((z-2.168)/.033)**2)
  if o==alt:
   for l in v.link_loops:
    if l.face.material_index==2:l[uv].uv.x+=.5
 bmesh.ops.delete(m,geom=remove,context='VERTS')
 thompson()
 if o==base:curls()
 tube([V((-.026+.012*cos(t*.36),-.222+.004*sin(t*.36),2.198+.014*sin(t*.36))) for t in range(18)],lambda t:.0023,dark)
 m.to_mesh(o.data);m.free();o.data.update()
 assert not o.data.validate()
 print(o.name,len(o.data.vertices))
scene.frame_set(1)
b.ops.wm.save_as_mainfile(filepath=str(root/'Authoring/Source/burger/Ben_08_Spaceglider.blend'),copy=True)
scene.render.engine='CYCLES';scene.cycles.samples=5 if '--quick' in sys.argv else 10
scene.cycles.use_denoising=True;scene.cycles.max_bounces=3
scene.render.resolution_percentage=60 if '--quick' in sys.argv else 100
scene.world=b.data.worlds.new('Softbox');scene.world.color=(.19,.205,.25)
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
def light(p,e,size,c):
 b.ops.object.light_add(type='AREA',location=p);o=b.context.object;o.data.energy=e;o.data.size=size;o.data.color=c
 o.rotation_euler=(V((0,0,1.32))-o.location).to_track_quat('-Z','Y').to_euler()
light((-3,-4,5),510,3.3,(1,.86,.75));light((4,-2,3),290,3,(.65,.81,1));light((1,2,4),470,2.4,(.8,.91,1))
b.ops.mesh.primitive_plane_add(size=200);floor=b.context.object
m=b.data.materials.new('Slate');m.use_nodes=True;m.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.043,.06,.087,1);floor.data.materials.append(m)
b.ops.object.camera_add();cam=scene.camera=b.context.object;cam.data.type='ORTHO'
def render(name,yaw=17,frameNo=1,width=800,height=1040,span=3.04,center=(0,-.06,1.32),elev=.205):
 scene.frame_set(frameNo);scene.render.resolution_x=width;scene.render.resolution_y=height
 cam.location=V(center)+V((sin(radians(yaw)),-cos(radians(yaw)),elev))*8
 cam.rotation_euler=(V(center)-cam.location).to_track_quat('-Z','Y').to_euler()
 cam.data.ortho_scale=span;scene.render.filepath=str(docs/(name+'.png'));b.ops.render.render(write_still=True)
def show(coat):
 base.hide_render=coat;alt.hide_render=not coat

show(False);render('Ben08',14,40)
render('Curls',-11,85,680,680,.84,(0,-.08,2.23),.095)
render('Tommy',-68,40,880,600,1.43,(-.38,-.48,1.56),.18)
rig.animation_data.action=b.data.actions['BEN_GliderIdle']
show(True);render('Spaceglider',-23,146)
render('Grin',12,146,680,680,.84,(0,-.08,2.23),.095)


