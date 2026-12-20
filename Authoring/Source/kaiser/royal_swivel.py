# Choose elbow swivels along the whole arc. Each candidate lies on the same
# two-link IK circle. Penalize wrist deviation and discontinuous roll on the shaft.
poles={}
def planSwivel(clip,count):
 tracks=[[],[]]
 for i in range(count+1):
  solve(clip,i/count)
  shaft=np.array(pose['Mace'][0]@Z)
  for side,track in zip(('-1','1'),tracks):
   h,e,p=[np.array(point(k+side,bones[k+side][0])) for k in ('Arm','Elbow','Hand')]
   ray=p-h;d=np.linalg.norm(ray);ray/=d
   along=(d*d+.62**2-.6**2)/(2*d)
   center=h+along*ray;radius=sqrt(max(.00001,.62**2-along**2))
   norm=np.array([float(side)*.95,.438,-.936])
   norm-=ray*norm.dot(ray);norm/=np.linalg.norm(norm)
   phi=np.linspace(-1.59,1.59,55)[:,None]
   candidates=norm*np.cos(phi)+np.cross(ray,norm)*np.sin(phi)
   if i==0 or i==count:candidates[:]=(e-center)/radius
   elbow=center+radius*candidates
   fore=(elbow-p)/.6
   cross=np.cross(fore,shaft)
   cross/=np.maximum(1e-8,np.linalg.norm(cross,axis=1)[:,None])
   deviation=np.abs(fore@shaft)
   expense=.11*phi[:,0]**2+deviation**2+8*np.maximum(0,deviation-.54)**2
   # Keep the inside of the elbow clear of the cuirass.
   expense+=16*np.maximum(0,.56-elbow[:,0]*float(side))**2*np.clip((elbow[:,1]+.88)*3,0,1)
   state=np.hstack([elbow*1.65,fore*.52,cross*.85,np.cross(shaft,cross)*.55])
   track.append((state,None,expense,candidates))
 # Accumulate per-arm temporal costs separately.
 for side,track in zip(('-1','1'),tracks):
  back=[]
  for i,(state,_,loss,candidates) in enumerate(track):
   if i:
    cost=total[:,None]+3.4*np.sum((last[:,None,:]-state[None,:,:])**2,axis=2)
    back.append(cost.argmin(0))
    total=loss+cost.min(0)
   else:total=loss
   last=state
  j=total.argmin()
  for i in range(count,-1,-1):
   poles[clip,i,side]=V(track[i][3][j])
   if i:j=back[i-1][j]
for c in ('Fault','Stomp','Leap','Crush','SweepL','SweepR'):planSwivel(c,durations[c])
# Dampen fast changes of roll while preserving the grip axis exactly.
def soften(c,n):
 qs=[[],[]]
 for i in range(n+1):
  solve(c,i/n)
  for track,suffix in zip(qs,['-1','1']):
   q=pose['Hand'+suffix][0]
   if c in ('Crown','Unhelm'):
    if track and track[-1].dot(q)<0:q=-q
    track.append(q)
   else:
    v=pose['Mace'][0].inverted()@(q@Y)
    track.append(atan2(-v.x,v.y))
 for track,suffix in zip(qs,['-1','1']):
  if c in ('Crown','Unhelm'):
   for i in range(2,n-1):
    if suffix=='1':
     out=sum((np.array(q)*w for q,w in zip(track[i-2:i+3],[1,2,3,2,1])))
     overrides[c,i,suffix]=Q(out).normalized()
  else:
   a=np.unwrap(track)
   for i in range(2,n-1):
    delta=np.dot(a[i-2:i+3],[1,2,3,2,1])/9-a[i]
    twists[c,i,suffix]=Q(Z,float(delta))
for c in ('Crown','Unhelm','Fault','Stomp','Leap','Crush','SweepL','SweepR'):soften(c,durations[c])
