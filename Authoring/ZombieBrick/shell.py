# Six planar courses of cut clay, each brick has its own closed hexahedron.
# All UVs use the continuous mural elevation, including staggered vertical joints.
items=[]
def course(kind,j,N,edges,anchor,group):
 for k,(lo,hi) in enumerate(zip(edges,edges[1:])):
  def pos(u,v,rear):
   if kind=='face':
    w=[.266,.393,.404,.35,.22][round(v*N)]
    x=u*w;z=1.987-.65*v
    depth=-.536+.12*u*u+.058*(v*2-1)**2
    return (x,depth+.15*rear,z)
   if kind=='heart':
    w=[.238,.313,.317,.259][round(v*N)]
    return (u*w,-.432+.1*u*u+.05*(v*2-1)**2+.144*rear,1.245-v*.585)
   w=[.125,.197,.192,.139][round(v*N)]
   return (points[anchor].x+u*w,-.301+.373*v,.333+.043*u*u+.028*(v*2-1)**2+.258*rear)
  rank=group+k
  if kind=='heart' and j==0 and k==1:rank=13
  if kind=='face' and j==2 and k==1:rank=100
  if kind=='face' and j==3:rank=14
  x0,y0=(0,0) if kind=='face' else (1024,0) if kind=='heart' else (0,1024)
  vs=[Vector(pos(u,v,r)) for r in [0,1] for v in [(j+1)/N,j/N] for u in [lo,hi]]
  cen=sum(vs,Vector())/8
  uv=(x0+10+502*(lo+1),y0+10+j*1004/N,x0+10+502*(hi+1),y0+10+(j+1)*1004/N)
  items.append((rank,anchor,vs,cen,uv,kind))
for j,splits in enumerate([[-1,.03,1],[-1,-.14,1],[-1,-.52,.53,1],[-1,1]]):
 course('face',j,4,splits,'Head',[9,11,17,14][j])
for j in range(3):
 course('heart',j,3,[-1,[.115,-.12,.07][j],1],'Chest',[7,15,6][j])
 for name,base in [('HandR',0),('HandL',3)]:
  course('paw',j,3,[-1,1],name,base+j)
ordered=[]
for i,(rank,anchor,vs,p,uv,kind) in enumerate(sorted(items,key=lambda v:(v[0],v[3].x))):
 n='Brick%02d'%i
 pivot(n,p,anchor)
 size=[max(v[a] for v in vs)-min(v[a] for v in vs) for a in range(3)]
 ordered.append((p,size,anchor,uv,None,rank==100))
 for j,indices in enumerate(['0132','5467','1573','4026','2376','4510']):
  x=1032+(i*41+j*17)%118;y=1550+(i*73+j*19)%187
  patch=(x,y,x+312,y+164)
  poly(n,[p+(vs[int(v)]-p)*.98 for v in indices],uv if j==0 else patch)
reportGroups=[k[-1] for k in sorted(items,key=lambda v:(v[0],v[3].x))]

