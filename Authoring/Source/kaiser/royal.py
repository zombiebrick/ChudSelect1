"""Crick, the bell keeper. Run on 03-Warden.blend, not on the game reference."""
import bpy as b,sys,math,json,numpy as np
from math import pi,sin,cos,sqrt,radians,atan2
from mathutils import Vector as V,Matrix as M,Quaternion as Q
from pathlib import Path
root=Path(__file__).resolve().parent
sys.path.insert(0,str(root))
from royal_studio import studio,render
mog='mog' in sys.argv
name='Mog' if mog else 'Warden'
s=b.context.scene
b.context.preferences.filepaths.save_version=0
b.context.preferences.filepaths.file_preview_type='NONE'
steel=(.076,.111,.162);blue=(.033,.045,.066);black=(.015,.017,.024);iron=(.24,.28,.32)
gold=(.67,.34,.084);edge=(.95,.625,.205);red=(.34,.012,.023);wine=(.135,.007,.015);ivory=(.72,.602,.411);leather=(.075,.033,.018)
fire=(1,.36,.035);gem=(.86,.038,.014)
X,Y,Z=V((1,0,0)),V((0,1,0)),V((0,0,1))
verts=[];faces=[];colors=[];groups={};smooth=[];bones={};T=M.Identity(4)
def bone(k,h,t,p=None):
 bones[k]=V(h),V(t),p
def vertex(k,p):
 i=len(verts);verts.append(T@V(p))
 for n,w in (k.items() if isinstance(k,dict) else [(k,1)]):
  if w>0:groups.setdefault((n,round(w,5)),[]).append(i)
 return i
def face(ids,c,sm=False):
 faces.append(ids);colors.append(c);smooth.append(sm)
def rings(k,rows,c,sm=True,cap=True):
 prev=None
 for i,row in enumerate(rows):
  ids=[vertex(k[i] if isinstance(k,list) else k,p) for p in row]
  if i==0 and cap:face(ids[::-1],c if type(c)!=list else c[0])
  if prev:
   for j in range(len(ids)):face([prev[j-1],prev[j],ids[j],ids[j-1]],c[min(i-1,len(c)-1)] if type(c)==list else c,sm)
  prev=ids
 if cap:face(ids,c if type(c)!=list else c[-1])
def loft(k,x,y,prof,c,n=24,sm=True,flute=0):
 rows=[]
 for z,w,d,*offset in prof:
  row=[]
  for j in range(n):
   a=2*pi*j/n;f=1+flute*cos(a*8)
   row.append((x+w*cos(a)*f+(offset[0] if offset else 0),y+d*sin(a)*f+(offset[1] if offset else 0),z))
  rows.append(row)
 rings(k,rows,c,sm)
def band(k,x,y,z,w,d,h=.04,c=gold):
 loft(k,x,y,[(z-h*.5,w*.96,d*.96),(z-h*.32,w,d),(z+h*.32,w,d),(z+h*.5,w*.96,d*.96)],[edge if c==gold else c,c,c],32)
def bar(k,a,bp,r,c,r2=None,n=10):
 a=V(a);bp=V(bp);v=(bp-a).normalized();u=v.orthogonal().normalized();w=v.cross(u)
 rings(k,[[p+rad*(u*cos(j*2*pi/n)+w*sin(j*2*pi/n)) for j in range(n)] for p,rad in [(a,r),(bp,r if r2==None else r2)]],c,False)
def pipe(k,pts,r,c):
 for a,d in zip(pts,pts[1:]):bar(k,a,d,r,c,n=7)
def bead(k,x,y,z,r,c,d=None,h=None,n=10):
 loft(k,x,y,[(z+(h or r)*sin(i*pi/6),r*max(.03,cos(i*pi/6)),(d or r)*max(.03,cos(i*pi/6))) for i in range(-3,4)],c,n)
def shield(k,pts,c,bulge=.025,trim=None):
 pts=[V(p) for p in pts]
 if (pts[1]-pts[0]).cross(pts[2]-pts[1]).y>0:pts.reverse()
 ctr=sum(pts,V())/len(pts)
 ids=[vertex(k,p) for p in pts];mid=vertex(k,ctr-Y*bulge)
 for j in range(len(ids)):face([ids[j-1],ids[j],mid],c)
 if trim:pipe(k,pts+[pts[0]],.011,trim)
def diamond(k,x,y,z,w,h,c,trim=None):
 shield(k,[(x-w,y,z),(x,y,z-h),(x+w,y,z),(x,y,z+h)],c,w*.52,trim)
def cross(k,x,y,z,w,h,c):
 for u,v,a,d in [(x,z,w*.21,h),(x,z+h*.15,w,h*.14)]:
  shield(k,[(u-a,y,v-d),(u+a,y,v-d),(u+a,y,v+d),(u-a,y,v+d)],c,.009)
def halo(k,center,r,th,c,n=64):
 center=V(center)
 rows=[]
 for j in range(n+1):
  v=Z*cos(2*pi*j/n)+X*sin(2*pi*j/n)
  rows.append([center+v*(r+th*cos(i*pi/4))+Y*th*sin(i*pi/4) for i in range(8)])
 rings(k,rows,c,True,False)

def include(filename):
 exec(compile((root/(filename+'.py')).read_text(),filename+'.py','exec'),globals())
include('royal_skeleton')
steel=(.087,.091,.091);blue=(.039,.043,.047);black=(.012,.012,.013);iron=(.261,.26,.238)
gold=(.45,.259,.084);edge=(.81,.537,.223);red=(.32,.009,.015);wine=(.123,.0035,.009);ivory=(.671,.535,.321);leather=(.067,.029,.014)
# independent vertex mask for cloth, leather and forged steel
mask=[];surface=.85
def face(ids,c,sm=False):
 faces.append(ids);colors.append(c);smooth.append(sm)
 mask.append(.19 if c in (red,wine,ivory) else .28 if c==leather else surface)
import bmesh,random
rng=random.Random(191)
old=next(o for o in s.objects if o.type=='MESH')
bm=bmesh.new();bm.from_mesh(old.data);g=bm.verts.layers.deform.active
todo={v for v in bm.verts if old.vertex_groups[list(v[g].keys())[0]].name in ('Helm','Gaze')}
surface=.47
while todo:
 part=[todo.pop()]
 for v in part:
  for e in v.link_edges:
   n=e.other_vert(v)
   if n in todo:todo.remove(n);part.append(n)
 k=old.vertex_groups[list(part[0][g].keys())[0]].name
 if len(part)<150 and k!='Gaze':continue
 lookup={v:vertex(k,(v.co-V((0,-.05,1.92)))*.69+V((0,-.073,3.001))) for v in part}
 for f in sorted({f for v in part for f in v.link_faces},key=lambda f:f.index):
  c=f.calc_center_median()
  col=(.292,.272,.246)
  if c.z>2.365+.039*cos(c.x*22) or (abs(c.x)>.222 and c.z>2.3):col=(.046,.038,.031)
  if c.z<2.09:col=(.196,.174,.149)
  if abs(c.z-2.233)<.026 and .04<abs(c.x)<.17 and c.y<-.14:col=(.067,.051,.034)
  if k=='Gaze':col=(.93,.582,.215)
  face([lookup[v] for v in f.verts],col,True)
bm.free()
for o in list(s.objects):b.data.objects.remove(o,do_unlink=True)
for act in list(b.data.actions):b.data.actions.remove(act)
surface=.86
for tag,start,end,d,par in [('Cape',2.824,.31,.346,'Chest'),('Tabard',1.95,.62,-.318,'Body')]:
 for idx,k in enumerate([tag,tag+'Mid',tag+'End']):
  bone(k,(0,d,start+(end-start)*idx/3),(0,d,start+(end-start)*(idx+1)/3),par);par=k
for side in (-1,1):
 q=str(side);x=.313*side
 bone('Hip'+q,(x,0,1.78),(x,-.081,.968),'Body')
 bone('Knee'+q,(x,-.081,.968),(x,0,.18),'Hip'+q)
 bone('Foot'+q,(x,0,.18),(x,-.29,.09),'Knee'+q)
 bone('Toe'+q,(x,-.29,.09),(x,-.453,.09),'Foot'+q)
 x=.70*side
 bone('Clavicle'+q,(.113*side,0,2.754),(x,0,2.72),'Chest')
 bone('Guard'+q,(x,0,2.72),(x,0,2.978),'Clavicle'+q)
 bone('Arm'+q,(x,0,2.72),(x,0,2.10),'Clavicle'+q)
 bone('Elbow'+q,(x,0,2.10),(x,0,1.50),'Arm'+q)
 bone('Hand'+q,(x,0,1.50),(x,0,1.31),'Elbow'+q)
 for j in range(5):
  z=1.407+j*.059;k='Digit'+q+'_'+str(j);t=side if j!=4 else -side
  bone(k,(x+t*.082,0,z),(x+t*.066,-.082,z),'Hand'+q)
  bone(k+'Tip',(x+t*.066,-.082,z),(x,-.101,z),k)
bone('Mace',(0,0,0),(0,0,1),'Root')
bone('Bell',(0,0,1.8),(0,0,2.33),'Mace')
bone('Impact',(0,0,2.15),(0,0,2.29),'Bell')
bone('Visor',(0,0,0),(0,0,.37),'Root')
bone('Eclipse',(0,.705,2.93),(0,.705,3.25),'Chest')
for i in (-1,1):
 bone('Mantle'+str(i),(.47*i,.196,2.66),(.83*i,.35,2.822),'Chest')
 bone('Infernal'+str(i),(.15*i,0,3.357),(.32*i,.03,3.55),'Helm')
def grades(a,c,t):
 t=max(0,min(1,t));return {a:1-t,c:t}
def tube(k,path,r,c,n=8):
 pts=list(map(V,path));rows=[];u=None
 for i,p in enumerate(pts):
  v=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized()
  u=v.orthogonal().normalized() if u is None else (u-v*v.dot(u)).normalized()
  w=v.cross(u)
  rows.append([p+(r if isinstance(r,(int,float)) else float(r[i]))*(u*cos(j*2*pi/n)+w*sin(j*2*pi/n)) for j in range(n)])
 rings(k,rows,c,True)
def stud(k,p,r,c):
 bead(k,*p,r,c,r*.75,r,7)
include('royal_boot')
include('royal_limbs')
include('royal_armor')
T=M.Identity(4)
include('royal_cloth')
include('royal_mask')
startMaul=len(verts)
include('royal_maul')
T=M.Identity(4)
include('royal_finish')



