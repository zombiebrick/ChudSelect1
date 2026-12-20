# Swivel about the shoulder-palm line to reduce deviation without moving either grip.
  load=1 if side<0 else 1-release
  ray=(palm-h).normalized()
  normal=(pole-ray*pole.dot(ray)).normalized()
  tangent=ray.cross(normal)
  d=(palm-h).length
  along=(d*d+.62**2-.6**2)/(2*d)
  height=sqrt(max(.00001,.62**2-along**2))
  base=(d-along)*ray.dot(axis)
  c=height*normal.dot(axis);sn=height*tangent.dot(axis)
  angle=0
  for _ in range(5):
   residual=base-c*cos(angle)-sn*sin(angle)
   derivative=c*sin(angle)-sn*cos(angle)
   angle=max(-1.18,min(1.18,angle-(residual*derivative+.018*angle)/(.033+derivative**2)))
  pole=normal*cos(angle*load)+tangent*sin(angle*load)
  mid=ik(arm,'Elbow'+tag,h,palm,pole)
  # Local +Y is the heel of the gauntlet. Roll each hand independently on the haft.
  back=(mid-palm).normalized()
  across=back.cross(axis)
  if across.length>.0001:
   across.normalize()
   hold=M((across,axis.cross(across),axis)).transposed().to_quaternion()
   if load<1:
    looseAxis=looseQ@Z
    freeX=back.cross(looseAxis).normalized()
    freeHand=M((freeX,back,freeX.cross(back))).transposed().to_quaternion()
    wrist=hold.slerp(freeHand,1-load)
   else:wrist=hold
