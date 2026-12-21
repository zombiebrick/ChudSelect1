# Register the actual Alley Cat turnaround in bind space, with distinct islands
# for facial features, hood badges, pockets, charm and the recurrent tile set.
def register(n):
 vs,faces,uv=mesh[n]
 j=0
 for i,f in enumerate(faces):
  ctr=sum((vs[v] for v in f),Vector())/len(f)+points[n]
  cx,cy,cz=ctr
  u,v=uv[j];tile=int(u*4)+4*int((1-v)*4)
  if u>1:
   for k in range(j,j+len(f)):uv[k]=(uv[k][0]-1,uv[k][1])
   j+=len(f);continue
  def decal(p):
   x,y,z=p
   if i<organic[n]:
    if n in ('Head','Jaw') and cy<-.132 and (n!='Head' or i<organic[n]-160):
     fx=min(abs(x),.19)*278+max(0,abs(x)-.19)*64
     return (1354+math.copysign(fx,x),224-(min(z,1.851)-1.655)*303-max(0,z-1.851)*65)
    if n in ('Chest','Heart') and cy<-.09:
     return (1345+x*317,486-(z-.936)*425)
   if n.startswith('Ear') and cy<-.219 and tile==10:
    return ((183 if x<0 else 370)+(x+(.334 if x<0 else -.334))*360,95-(z-2.112)*365)
   if n.startswith('Knee') and tile in (1,13) and cy<-.064:
    return (192+(abs(x)-.208)*308,693-(z-.35)*310)
   if n=='Jar' and cy<-.345:
    return (391+(x-.275)*337,697-(z-.514)*421)
   return None
  for k,index in enumerate(f):
   xy=decal(vs[index]+points[n])
   a,b0=uv[j+k]
   uv[j+k]=(xy[0]/2048,.5-xy[1]/2048) if xy else (.5*a,.5+.5*b0)
  j+=len(f)
for name in skinNames:register(name)
# The ultimate pad reuses the small palette.
mesh['Paw'][2][:]=[(.5*u,.5+.5*v) for u,v in mesh['Paw'][2]]

