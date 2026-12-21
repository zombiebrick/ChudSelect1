"""Blender 5 background, editable ventricle and two-axis relay. Review the geometry before publishing."""
import bpy,bmesh,struct,math,random,json,sys
from pathlib import Path
from math import sin,cos,pi,tau
from mathutils import Vector as V
path=Path(__file__).resolve().parent
random.seed(721)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.read_factory_settings(use_empty=True)
mats=[]
for title,color in zip(['Atrium','Gill','Sinew','Graphite','Brass','Ram','Relay','Slough','Spur','Glass','Serum','Lightning','Efflux'],[(.54,.035,.04),(.32,.012,.06),(.9,.23,.12),(.04,.04,.05),(.53,.26,.09),(.67,.71,.75),(.015,.53,1),(.08,.19,.13),(.69,.031,.01),(.02,.13,.27),(.03,.42,1),(1,.75,.14),(.2,.8,1)]):
 m=bpy.data.materials.new(title);m.diffuse_color=(*color,1);mats.append(m)
out=bytearray(b'VEN1')
audit={}
def group(name):
 global objs
 objs=[]
def shape(kind,verts,faces):
 mesh=bpy.data.meshes.new(mats[kind].name)
 mesh.from_pydata([(x,-z,y) for x,y,z in verts],[],faces)
 bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.00001)
 bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
 if bm.calc_volume(signed=True)<0:bmesh.ops.reverse_faces(bm,faces=bm.faces[:])
 bm.to_mesh(mesh);bm.free();mesh.update()
 obj=bpy.data.objects.new(mesh.name,mesh);bpy.context.collection.objects.link(obj)
 mesh.materials.append(mats[kind])
 for p in mesh.polygons:p.use_smooth=True
 objs.append((kind,obj))
def tube(kind,points,radii,n=10):
 pts=list(map(V,points));v=[];f=[]
 prev=None
 for i,p in enumerate(pts):
  d=(pts[min(len(pts)-1,i+1)]-pts[max(i-1,0)]).normalized()
  a=(d.orthogonal() if prev is None else prev-d*prev.dot(d)).normalized()
  prev=a;b=d.cross(a)
  for j in range(n):
   ang=j*tau/n
   v.append(p+radii[i]*(cos(ang)*a+sin(ang)*b))
   if i:
    k=i*n+j;l=i*n+(j+1)%n;f.append((k-n,l-n,l,k))
 f.extend([list(range(n)),list(range(len(v)-n,len(v)))])
 shape(kind,v,f)
def bulb(kind,at,size,taper=0):
 v=[];f=[];n=14
 for i in range(11):
  a=pi*(i/10-.5)
  for j in range(n):
   b=tau*j/n;d=cos(a)*(1+taper*sin(a))*(1+.066*cos(4*b+.7*a))
   v.append((at[0]+size[0]*sin(a),at[1]+size[1]*cos(b)*d,at[2]+size[2]*sin(b)*d))
   if i:
    k=i*n+j;l=i*n+(j+1)%n;f.append((k-n,l-n,l,k))
 shape(kind,v,f)
def pack(name):
 vv=[];ii=[]
 for kind,o in objs:
  me=o.data;me.calc_loop_triangles()
  start=len(vv);mid=sum((v.co for v in me.vertices),V())/len(me.vertices)
  seed=random.random()
  for v in me.vertices:
   x,y,z=v.co;a,b,c=v.normal
   vv.append((x,z,-y,a,c,-b,kind,seed,mid.x,mid.z,-mid.y))
  for t in me.loop_triangles:ii.extend(start+i for i in t.vertices)
 assert len(vv)<65535 and all(math.isfinite(x) for row in vv for x in row) and max(ii)<len(vv)
 audit[name]={'vertices':len(vv),'triangles':len(ii)//3,'parts':len(objs)}
 out.extend(struct.pack('<ii',len(vv),len(ii)))
 for row in vv:out.extend(struct.pack('<11f',*row))
 out.extend(struct.pack('<%dH'%len(ii),*ii))
from math import exp
U=random.uniform
def patch(kind,fn,n,m):
 # Closed bilayer patch. Sparse backface grid for the keratin underside.
 verts=[];faces=[]
 for layer in [0,1]:
  start=len(verts)
  for j in range(m+1):
   for i in range(n+1):
    verts.append(fn(i/n,j/m,layer))
    k=len(verts)-1
    if i and j:faces.append((k-n-2,k-n-1,k,k-1))
    if layer:
     for step,test in [(1,i and j in (0,m)),(n+1,j and i in (0,n))]:
      if test:faces.append((k-step,k,k-start,k-start-step))
 shape(kind,verts,faces)
def husk(kind,side,split):
 # Angular and axial boundaries turn back on themselves like a cracked nail.
 for band,(left,right) in enumerate(zip(split,split[1:])):
  N=random.choice([5,6,7]) if not side else 3
  angles=[(j+(.0 if j in (0,N) else U(-.23,.23)))/N for j in range(N+1)]
  offset=band*.51+kind*.07
  for j in range(N):
   span=angles[j+1]-angles[j]
   tooth=U(.27,.75);hook=U(.48,1.61);curl=U(.18,.67)
   chip=U(.12,.81);twist=U(-.17,.17);high=U(.27,1.1)
   def plate(u,v,inner):
    # v runs around the shell, u runs wrist to tip.
    t=angles[j]+v*span
    a=(t-.5)*3.69 if side else offset+t*tau
    a+=.13*sin(2.7*a+band)+twist*(u-.5)+.04*sin(7*u+band+j)
    thorn=max(0,1-abs(v-tooth)*3.3)**2
    crack=exp(-((v-chip)*15)**2)
    line=left+.74*sin(3*a+band*.87)-hook*(1.6*thorn+.29*sin(v*9))+.89*crack
    end=right+.74*sin(3*a+(band+1)*.87)+.13*sin(24*v)
    x=line*(1-u)+end*u
    bevel=min(1,min(u,1-u,v,1-v)*9)
    ridge=(thorn+.16*max(0,sin(v*14+u*2)))*high
    lift=(1-u)**2*(curl+ridge*1.5)+ridge*.47+bevel*.19-.43*u
    if inner:lift-=.36+bevel*.28+ridge*.33
    if side:
     progress=max(0,min(.98,(x-11)/19))
     gap=(1-exp(-5*progress))*(4.45-2.45*progress**4)
     width=(1-progress)**.65
     h=2.72*width
     if side<0:gap*=.77;h*=.71
     return x,side*(gap+h+(h+.29+lift)*cos(a)),(2.61*width+.29+lift)*sin(a)+side*.56*sin(progress*pi)
    rise=sin(pi*min(12,max(0,x))/13)
    if kind==7:return x,(4.84+1.44*rise+.63*lift)*cos(a),(4.07+1.24*rise+.63*lift)*sin(a)
    return x,(5.13+1.03*rise+lift)*cos(a),(4.96+1.03*rise+lift)*sin(a)
   patch(kind,plate,5,10)
def lobe(s,x0,x1,a0,a1):
 phase=U(0,tau);twist=U(-.63,.63);bloat=U(.41,1.12)
 def surface(u,v,inner):
  a=a0+(a1-a0)*v+.075*sin(phase+4*u)+.044*sin(7*v)
  x=x0+(x1-x0)*u+twist*(v-.5)+.43*sin(v*4.1+phase)
  roll=sin(pi*u)**.65*sin(pi*v)**.52
  crease=sin(26*u+3.1*sin(v*4+phase)+phase)
  folds=.15*crease-.19*max(0,-crease)**4
  swell=.93*sin(pi*x/13)+(.14+roll*(bloat+folds))*(1-inner)-inner*.82
  return x,(5.11+swell)*sin(a),s*(4.39+swell)*cos(a)
 patch(random.choice((0,1)),surface,20,11)
 def vascular(u,v):
  x,y,z=surface(u,v,0)
  return V((x,y,z+s*.076))
 vs=[vascular(.41+.19*sin(i*.4+phase),.04+i*.064) for i in range(15)]
 tube(2,vs,[.036+.106*sin(pi*i/14) for i in range(15)],6)
 for j in [4,7,10]:
  u=.41+.19*sin(j*.4+phase)
  pts=[vascular(u+(1-u)*i*.136,.04+j*.064+.019*i*sin(phase+j)) for i in range(7)]
  tube(1 if j==7 else 2,pts,[.096,.075,.057,.051,.043,.027,.009],5)
group('Heart')
for s in [-1,1]:
 for x0,x1,a0,a1 in [(.22,4.6,-1.23,.29),(.14,5.6,.16,1.38),(4.2,8.9,-1.38,-.32),(3.95,7.56,-.46,.58),(5.18,9.74,.45,1.38),(8.47,11.82,-1.13,.17),(7.21,11.67,.06,.54),(9.37,11.76,.49,1.21)]:
  lobe(s,x0,x1,a0,a1)
 pts=[(.6+i*.67,1.39+.53*sin(i*.66),s*(5.24+1.04*sin(i*.21)+.23*cos(i*.77)-2.1*(i/16)**9-1.5*(1-i/16)**10)) for i in range(17)]
 tube(3,pts,[.145]*17,8);tube(6,[(x,y,z+s*.129) for x,y,z in pts],[.057]*17,6)
 # A single telescoping brace nested between the lower ventricles.
 def rod(kind,a,b,r):
  tube(kind,[(3.3+t,-1.79+t*.33,s*(5.97+.03*t)) for t in [a,a+.05,b-.05,b]],[r*.78,r,r,r*.78],12)
 rod(5,0,5.8,.218);rod(3,-.2,2.95,.37)
 for u in [0,.38,2.53,2.87,5.53]:rod(4,u,u+.18,.42)
 for u in [0,5.64]:bulb(3,(3.3+u,-1.79+.33*u,s*5.27),(.59,.61,1.28))
 for k in [-1,1]:
  pts=[(8.4+i*.49,k*(2.49+2.39*sin(i*.092)),s*(4.48-i*.145+.22*sin(i*.69))) for i in range(21)]
  tube(1,pts,[.51-i*.016 for i in range(21)],8)
  tube(2,[(x,y+.12,z+s*.28) for x,y,z in pts],[.16-i*.005 for i in range(21)],6)
husk(7,0,[.5,3.98,6.62,10.98])
husk(8,0,[.1,4.68,8.78,11.41])
husk(8,1,[11.86,16.82,20,24.28,26.9])
husk(8,-1,[11.86,15.33,20.28,25.49])
pack('Heart')
group('Relay')
for k in [-1,1]:
 y=k*.8
 tube(3,[(0,y-.17,0),(0,y-.1,0),(0,y+.1,0),(0,y+.17,0)],[.57,.69,.69,.56],24)
 tube(4,[(0,y-.057,0),(0,y+.057,0)],[.715,.715],24)
 for j in range(8):bulb(5,(.67*cos(j*pi/4),y,.67*sin(j*pi/4)),(.085,.104,.085))
tube(10,[(0,-.74,0),(0,.74,0)],[.52,.52],24)
for j in range(4):
 x=.54*sin(.7+pi*j/2);z=.54*cos(.7+pi*j/2)
 tube(4,[(x,-.8,z),(x,.8,z)],[.074,.074])
pts=[(.53*cos(i*.44),-.74+i*.031,.53*sin(i*.44)) for i in range(49)]
tube(11,pts,[.044]*49,8)
for i in range(18):
 a=tau*i/18
 bulb(12,(.5*cos(a),-.39,.5*sin(a)),(.08,.23,.08))
pack('Relay')
for _,o in objs:o.location.x+=17
bpy.ops.wm.save_as_mainfile(filepath=str(path/'Ventricle.blend'))
(path/'Ventricle.bytes').write_bytes(out)
(path/'audit.json').write_text(json.dumps(audit,indent=2))
print(audit)



