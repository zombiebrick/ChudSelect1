# Sculpt by oriented section lofts. Continuous UVs and shared vertices keep
# highlights flowing across the silhouettes. Sections are authored in metres.
from math import sin, cos, tau, pi
V=Vector
def grid(n,rows,c,closed=True,reverse=False,repeat=1):
 vs,fs,ts=mesh[n]
 start=len(vs);m=len(rows[0]);bands=len(rows)-1
 for row in rows:
  assert len(row)==m
  vs.extend([V(p)-points[n] for p in row])
 cells=m if closed else m-1
 for j in range(bands):
  for i in range(cells):
   k=start+j*m
   p=k+i;q=k+(i+1)%m
   face=(p,q,q+m,p+m)
   uv=[(i/cells,j/bands),((i+1)/cells,j/bands),((i+1)/cells,(j+1)/bands),(i/cells,(j+1)/bands)]
   if reverse:face=face[::-1];uv=uv[::-1]
   fs.append(face)
   if isinstance(c,int):
    x=(c%4)*512+16;y=(c//4)*512+16
    ts.extend([((x+u*480)/2048,1-(y+480*(1-w))/2048) for u,w in uv])
   else:
    x,y,x1,y1=c
    ts.extend([((x+u*(x1-x))/2048,1-(y+(y1-y)*(1-w))/2048) for u,w in uv])
def hull(n,sections,c,steps=16,shape=None):
 rows=[]
 for j,(z,x,y,rx,ry) in enumerate(sections):
  row=[]
  for i in range(steps):
   a=tau*i/steps+pi/2
   co=(x+rx*cos(a),y+ry*sin(a),z)
   row.append(shape(co,a,j) if shape else co)
  rows.append(row)
 grid(n,rows,c)
def orb(n,p,s,c,steps=10,rings=6):
 x,y,z=p;rx,ry,rz=s
 sections=[]
 for j in range(rings+1):
  a=(j/rings-.5)*3.128
  sections.append((z+rz*sin(a),x,y,rx*cos(a),ry*cos(a)))
 hull(n,sections,c,steps)
def cord(n,ps,rs,c,steps=7,flat=1):
 rows=[]
 pp=[V(v) for v in ps]
 for j,p in enumerate(pp):
  d=(pp[min(j+1,len(pp)-1)]-pp[max(0,j-1)]).normalized()
  if j==0:
   x=d.cross(V((0,1,0)) if abs(d.y)<.9 else V((0,0,1))).normalized()
  y=d.cross(x).normalized()
  x=y.cross(d).normalized()
  r=rs if isinstance(rs,(int,float)) else rs[j]
  rows.append([p+r*(cos(tau*i/steps)*x+sin(tau*i/steps)*y*flat) for i in range(steps)])
 grid(n,rows,c)
def arc(n,p,r,angles,size,c,steps=14,mode='xz'):
 x,y,z=p;rx,rz=r
 path=[]
 for i in range(steps+1):
  a=angles[0]+(angles[1]-angles[0])*i/steps
  path.append((x+cos(a)*rx,y,z+sin(a)*rz) if mode=='xz' else (x+cos(a)*rx,y+sin(a)*rz,z))
 cord(n,path,size,c,6)
pivot('Hip',(0,0,.65))
pivot('Chest',(0,0,.81),'Hip')
h='Head'
pivot(h,(0,-.03,1.24),'Chest')
pivot('Jaw',(0,-.18,1.535),h)
pivot('Bangs',(0,-.432,2.00),h)
pivot('Scarf',(0,-.399,1.302),'Chest')
pivot('Cape',(0,.326,.84),'Chest')
pivot('Heart',(.056,-.267,.972),'Chest')
pivot('Guts',(0,-.26,.83),'Chest')
pivot('Jar',(.275,-.312,.64),'Hip')
for a,side in [(-1,'R'),(1,'L')]:
 for nm in ['Eye','Lid']:
  pivot(nm+side,(-.139,-.297,1.692) if a<0 else (.14,-.291,1.68),h)
 pivot('Ear'+side,(a*.28,-.17,1.955),h)
 for n,p,parent in [('Leg',(.19*a,0,.65),'Hip'),('Knee',(.208*a,-.044,.36),'Leg'+side),('Foot',(.212*a,0,.12),'Knee'+side),('Arm',(.39*a,0,1.14),'Chest'),('Elbow',(.55*a,0,.826),'Arm'+side),('Hand',(.56*a,-.09,.641),'Elbow'+side)]:
  pivot(n+side,p,parent)
skinNames=list(objects)
def part(script):
 code=Path(__file__).parent/(script+'.py')
 exec(compile(code.read_text(),str(code),'exec'),globals())
part('flesh')
organic={n:len(mesh[n][1]) for n in skinNames}
part('limbs')
part('hood')
