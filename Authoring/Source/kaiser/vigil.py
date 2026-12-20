pose=rig.pose.bones
def rot(x=0,y=0,z=0):
 return Q(Z,radians(z))@Q(Y,radians(y))@Q(X,radians(x))
def line(j,d):
 a,c,_=bones[j]
 return (c-a).rotation_difference(V(d))
def setp(k,r=None,h=None):
 a,c,parent=bones[k]
 if h is None:h=a
 if r is None:r=Q()
 pose[k].matrix=M.Translation(h)@r.to_matrix().to_4x4()@data.bones[k].matrix_local.to_quaternion().to_matrix().to_4x4()
 b.context.view_layer.update()
def ik(j,l,h,t,pole):
 u=(t-h);d=u.length;u.normalize()
 a=(bones[j][1]-bones[j][0]).length;c=(bones[l][1]-bones[l][0]).length
 x=(d*d+a*a-c*c)/(2*d)
 mid=h+u*x+(pole-u*pole.dot(u)).normalized()*sqrt(max(.0001,a*a-x*x))
 setp(j,line(j,mid-h),h);setp(l,line(l,t-mid),mid)
grip=V((-.639,-.85,2.586))
axis=V((-.39,.82,.411)).normalized()
turn=Z.rotation_difference(axis)
setp('Mace',turn,grip)
ik('Arm-1','Elbow-1',bones['Arm-1'][0],grip,V((-.63,0,-1)))
setp('Hand-1',turn,grip)
setp('Visor',rot(7,-11,22),V((.582,-.267,1.591)))
studio();render(name+'Plate',780,780,5.13,(-.29,0,2.04),(3,-10,1.1))
