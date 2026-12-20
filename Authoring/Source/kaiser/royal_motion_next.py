from math import floor
def rot(x=0,y=0,z=0):return Q(Z,radians(z))@Q(Y,radians(y))@Q(X,radians(x))
def smooth(a,b,x):
 t=max(0,min(1,(x-a)/(b-a)));return t*t*(3-2*t)
def path(t,keys):
 for (a,p),(c,q) in zip(keys,keys[1:]):
  if t<=c:return p+(q-p)*smooth(a,c,t)
 return keys[-1][1]
def world(j,r,h):
 pose[j]=(r,V(h)-r@bones[j][0])
def child(j,r=Q()):
 p=bones[j][2];q,o=pose[p]
 world(j,q@r,q@bones[j][0]+o)
def point(j,v):
 q,o=pose[j];return q@V(v)+o
def ik(j,l,h,t,pole):
 u=t-h;d=u.length;u.normalize()
 A=bones[j][1]-bones[j][0];B=bones[l][1]-bones[l][0]
 x=(d*d+A.length_squared-B.length_squared)/(2*d)
 mid=h+u*x+(pole-u*pole.dot(u)).normalized()*sqrt(max(.00001,A.length_squared-x*x))
 world(j,A.rotation_difference(mid-h),h)
 world(l,B.rotation_difference(t-mid),mid)
 return mid
# The mass of the hammer extends beyond the grip. Contact is solved against
# every vertex in its striking head, not just an approximate sphere.
head=np.array([verts[i] for i in groups['Bell',1]],dtype='f')
def limit(h,v,length):
 return h+(v-h).normalized()*min(length,(v-h).length)
def weight(x,a,b,c,d):return smooth(a,b,x)*(1-smooth(c,d,x))
def solve(clip,t):
 global pose,gripOffset,gripGap
 pose={}
 tau=2*pi
 a=tau*t
 step=clip in ('Walk','Sprint','Retreat','Left','Right','Creep')
 sprint=clip=='Sprint'
 strafe=clip in ('Left','Right')
 slam=clip in ('Fault','Stomp','Leap','Crush')
 sweep=clip in ('SweepL','SweepR')
 transfer=clip in ('ShoulderUp','ShoulderDown')
 cast=clip in ('Gate','Drain','Ascend')
 helm=clip in ('Crown','Unhelm')
 # Contact is fixed at 60% of the spell, or practice frame 42.
 u=t
 if clip=='Stomp':
  u=.6*t/(42/78) if t<=42/78 else .6+.4*(t-42/78)/(1-42/78)
 if clip=='ShoulderDown':u=1-t
 p=t if clip!='Unhelm' else 1-t
 peak=sin(pi*t)**2
 fatigue=sin(2*a) if clip in ('Vigil','Masked') else 0
 listen=sin(a)**3 if clip in ('Vigil','Masked') else 0
 effort=weight(u,.012,.34,.728,.995) if slam else weight(t,.012,.226,.778,.971) if sweep else 0
 wind=weight(u,.018,.367,.414,.577) if slam else 0
 impact=weight(u,.431,.6,.72,.955) if slam else 0
 compression=weight(u,.575,.64,.652,.757) if slam else 0
 heave=weight(u,.698,.859,.88,1) if slam else 0
 lunge=weight(u,.118,.388,.76,.96) if slam else 0
 swing=weight(t,.08,.43,.54,.87) if sweep else 0
 recoil=peak if clip=='Recoil' else 0
 land=weight(t,0,.23,.31,1) if clip=='Land' else 0
 fall=smooth(.036,.924,t) if clip=='Fall' else 0
 jump=peak if clip=='Jump' else sin(pi*min(1,t/.55))**2 if clip=='Leap' else 0
 crouch=1 if clip in ('Crouch','Creep') else 0
 free=weight(t,.018,.28,.704,.98) if cast else weight(p,.02,.205,.776,.995) if helm else 0
 carry=1 if step else smooth(.127,.953,u) if transfer else 0
 release=1 if step else smooth(.018,.423,u) if transfer else free
 # The weight passes over the planted foot before its opposite side takes off.
 # The first boot plants at phase zero. Hips settle soon afterwards.
 shift=sin(a-.217) if step else 0
 stride=cos(a) if step else 0
 bob=(1+cos(2*a-1.327))*.5 if step else 0
 bodyDip=.055+.036*carry+.235*crouch+.176*land+.105*jump+.028*fatigue
 bodyDip+=(.10 if sprint else .068)*bob+.058*wind+.396*impact+.062*compression+.092*swing+.063*recoil+.045*heave+.671*fall
 bodyY=.117*impact+.09*heave+.069*crouch+.086*fall
 sideWeight=.036+.078*shift-.098*wind+.04*impact-.112*heave-.035*carry
 pitch=6+1.85*fatigue+4*carry+(14 if sprint else 0)+.93*bob+8*crouch+12*land+8*jump+53*fall
 pitch+=-16*wind+36*impact+5*compression+7*swing-11*recoil+8*heave
 twist=-6+6*stride+4*listen+7*carry+6*wind+13*impact-14*heave+7*recoil
 if sweep:
  # Turn the ribcage and pelvis into the cut rather than folding a wrist along the shaft.
  if clip=='SweepL':
   az=path(t,[(0,-5),(.143,-23),(.45,83),(.659,127),(.884,8),(1,-5)])
  else:
   az=path(t,[(0,-5),(.271,125),(.45,83),(.739,-18),(1,-5)])
  twist+=.61*(az+5)
 if cast:twist+=(-19 if clip=='Drain' else 15)*peak
 pelvisYaw=-6*stride+4*wind+4*impact+(.42*(twist+6) if sweep else 0)
 world('Root',Q(),V())
 world('Body',rot(0,3*shift,pelvisYaw),(sideWeight,bodyY,1.78-bodyDip))
 child('Spine',rot(.51*pitch,-1.9*shift,(twist-pelvisYaw)*.43))
 child('Chest',rot(.49*pitch,-1.75*carry-1.1*shift,(twist-pelvisYaw)*.57))
 child('Neck',rot(-.41*pitch,0,-twist*.24))
 child('Helm',rot(-.35*pitch-7*wind+10*impact+7*compression+15*fall+2*fatigue-14*free,2*listen,-twist*.58+12*listen))
 child('Gaze')
 child('Eclipse',rot(0,5*sin(a)))
 # A broad heavy cloak hangs vertically in guard. Follow-through is delayed
 # towards the hem. Compensation at the neck prevents a rigid board in a bend.
 for i,k in enumerate(('Cape','CapeMid','CapeEnd')):
  trailing=sin(a*2-.62*i-.48)*carry
  slack=sin(a-.71*i)*2
  tension=weight(u,.41+.046*i,.59+.045*i,.71+.03*i,.94+.017*i) if slam else 0
  flutter=1.2*trailing+slack+.7*fatigue
  bend=(-pitch*.69+14*carry+13*impact+18*jump+23*fall) if not i else (5*carry+4*jump+9*impact)
  child(k,rot(bend+flutter+8*tension-6*heave,2.1*shift-1.63*listen,-twist*(.36 if i==0 else .18)))
 for i,k in enumerate(('Tabard','TabardMid','TabardEnd')):
  child(k,rot(-14*carry-15*impact-12*jump if i==0 else -3*carry,shift))
 for side in (-1,1):
  sfx=str(side)
  child('Clavicle'+sfx)
  # Reach through the shoulder girdle as the pommel passes the breastplate.
  extension=weight(u,.316,.50,.799,.92) if slam else weight(u,.008,.125,.897,.985) if sweep else 0
  if extension:
   q,o=pose['Clavicle'+sfx]
   pose['Clavicle'+sfx]=q,o+pose['Chest'][0]@V((-side*.055,-.247,0))*extension
  child('Guard'+sfx,rot(-14*wind+4*impact-5*carry,side*(11*effort+2.5*bob+5*free)))
  child('Mantle'+sfx,rot(0,side*(sin(a)*4+free*8)))
  child('Infernal'+sfx)
  hip='Hip'+sfx;knee='Knee'+sfx
  ankle=V((.425*side,-.121*side,.18));toe=0
  if step:
   f=(t+(.5 if side<0 else 0))%1
   stance=.478 if sprint else .642 if clip=='Creep' else .591
   distance=1.005 if sprint else .592 if strafe else .57 if clip=='Creep' else .863
   swingPhase=max(0,(f-stance)/(1-stance))
   # Constant world counter-travel under load, toe roll into the swing.
   track=(f/stance-.5 if f<=stance else .5-smooth(0,1,swingPhase))*distance
   lift=sin(pi*swingPhase)**2
   ankle.x=side*(.35 if not strafe else .417)
   ankle.y=0
   if strafe:ankle.x+=track*(1 if clip=='Right' else -1)
   else:ankle.y=track*(-1 if clip=='Retreat' else 1)
   ankle.z+=lift*(.316 if sprint else .161)
   toe=lift*(-14 if sprint else -9)*cos(pi*swingPhase)
  if slam and side==1:
   ankle.y-=.278*lunge
   ankle.z+=(.269 if clip=='Stomp' else .136)*sin(pi*smooth(.118,.388,u))**2+.111*sin(pi*smooth(.76,.96,u))**2
  ankle.z+=jump*(.42 if side==-1 else .174)
  ankle.y+=side*.211*jump
  hipAt=point('Body',bones[hip][0])
  ik(hip,knee,hipAt,ankle,V((side*.26,-1,0)))
  world('Foot'+sfx,rot(toe,0,side*(12 if not step else 5)),ankle);child('Toe'+sfx)

 # Angles specify the shaft itself. Both grips are then reconstructed from
 # the same rigid pose and the sliding rear palm remains on the haft.
 nominal=V((-.672,-.73,1.711-.251*crouch+.022*fatigue-.083*land-.236*fall))
 grip=nominal+V((.053*listen,-.021*fatigue,.045*recoil))
 az=-5+1.5*listen;el=-19+1.2*fatigue+7*crouch+15*fall
 gripOffset=0.;gripGap=1.17
 if transfer or step:
  # Pull the lead gauntlet up close to the shoulder; the pommel swings out
  # in front and the mace falls back into the recess in the left pauldron.
  target=point('Chest',(-.925,-.789,2.779))
  grip=grip.lerp(target,carry)
  grip.z+=.203*sin(pi*carry)
  az=-5-61*carry
  el=-19+49*carry+24*sin(pi*carry)
  gripOffset=.063*carry
  if step:
   el+=.99*sin(a*2-.54)
   az+=1.73*sin(a+.28)
 elif slam:
  # Load, tip over, drop, linger on the floor, prise the head loose and
  # recover through a lateral arc rather than reversing the plunge.
  az=path(u,[(0,-5),(.095,-13),(.354,13),(.519,71),(.60,82),(.732,82),(.85,31),(.938,-6),(1,-5)])
  el=path(u,[(0,-19),(.088,-22),(.332,71),(.411,79),(.602,-21),(.73,-21),(.863,31),(.97,-15),(1,-19)])
  grip=path(u,[(0,nominal),(.094,V((-.714,-.671,1.612))),(.31,V((-.338,-.652,3.213))),(.412,V((-.246,-.748,3.318))),(.60,V((-.137,-1.006,1.477))),(.727,V((-.137,-1.006,1.477))),(.857,V((-.525,-.947,2.473))),(.966,V((-.685,-.762,1.762))),(1,nominal)])
  gripGap=1.17-.673*weight(u,.092,.301,.737,.98)
  grip.y-=.378*weight(u,.281,.464,.799,.863)
  gripOffset=path(u,[(0,0),(.153,-.116),(.393,-.797),(.513,-.998),(.774,-.998),(.885,-.263),(1,0)])
 elif sweep:
  if clip=='SweepL':
   az=path(t,[(0,-5),(.143,-23),(.45,83),(.659,127),(.884,8),(1,-5)])
   el=path(t,[(0,-19),(.189,10),(.472,-11),(.669,18),(.875,1),(1,-19)])
  else:
   az=path(t,[(0,-5),(.271,125),(.45,83),(.739,-18),(1,-5)])
   el=path(t,[(0,-19),(.203,39),(.45,-8),(.698,-18),(1,-19)])
  outside=weight(t,.207,.379,.709,.958) if clip=='SweepL' else weight(t,.009,.219,.55,.724)
  grip=grip.lerp(point('Chest',(-.298+.076*outside,-1.182-.039*outside,2.227+.213*outside+.129*cos(a))),max(effort,outside))
  gripOffset=-1.02*max(effort,outside)
  gripGap=1.17-.61*max(effort,outside)
 elif free>0 or helm:
  el+=12*free
  grip+=V((-.14,-.073,.14))*free
 az+=5*jump
 turn=rot(0,el-90,az)
 if step or transfer:turn=Q().slerp(pose["Chest"][0],carry)@turn
 axis=turn@Z
 # Exact ground support of the irregular hammer face, including studs.
 support=-float((head@np.array(turn.to_matrix()[2])).min())+gripOffset*axis.z
 if slam:
  grip.z+=(support-grip.z)*weight(u,.567,.60,.727,.773)
 grip.z=max(grip.z,support)
 # Intersect the two arm reach spheres by alternating projections.
 h0=point('Clavicle-1',bones['Arm-1'][0]);h1=point('Clavicle1',bones['Arm1'][0])
 def reach(sfx):
  return sum((bones[k+sfx][1]-bones[k+sfx][0]).length for k in ('Arm','Elbow'))-.005
 for _ in range(3):
  if release==0:grip=limit(h1,grip-axis*gripGap,reach('1'))+axis*gripGap
  grip=limit(h0,grip,reach('-1'))
 if slam and .60<=u<=.727:grip.z=support
 origin=grip-axis*gripOffset
 world('Mace',turn,origin);child('Bell');child('Impact')
 # Hang the bowl outside the animated tasset. Follow the outer thigh
 # on side steps and leave room for the full flared edge on a deep crouch.
 sway=sin(a-.7) if step else 0
 flare=max(0,(point('Hip1',(.313,0,1.155))-point('Body',(.313,0,1.155))).x-.074)
 helmet=point('Body',(1.079+(.045 if strafe else 0)+flare+.126*impact+.035*abs(sway),-.204+.096*sway-.054*impact,1.37+.043*sway*sway))
 helmetQ=pose['Body'][0]@rot(-22+8*sway+9*impact+7*compression,-13+4*shift,2+7*sway)
 wear=smooth(.238,.769,p) if helm else 1 if clip=='Masked' else 0
 if wear>0:
  helmet=helmet.lerp(point('Helm',(0,-.08,3.18)),wear)+V((.14,-.836,.274))*sin(pi*wear)
  helmetQ=helmetQ.slerp(pose['Helm'][0],wear)
 world('Visor',helmetQ,helmet)
 for side in (-1,1):
  tag=str(side);arm='Arm'+tag
  h=h0 if side<0 else h1
  palm=grip if side<0 else grip-axis*gripGap
  wrist=turn
  if side>0 and release>0:
   loose=point('Chest',(1.106,-.482+.263*stride,2.06+.178*abs(stride)))
   looseQ=rot(-13-17*stride,4,19)
   if cast:
    loose=point('Chest',(1.002,-.834,3.277 if clip=='Ascend' else 2.461))
    if clip=='Drain':loose=point('Chest',(.481+.236*cos(t*pi),-.953,2.08))
    if clip=='Gate':loose.y+=.491*smooth(.33,.7,t)
    looseQ=rot(-71,15,10)
   if helm:
    loose=helmet+helmetQ@V((.198,-.161,.208))
    loose+=V((.25,-.476,0))*sin(pi*release)*wear
   palm=limit(h,palm.lerp(loose,release),reach('1'));wrist=wrist.slerp(looseQ,release)
  pole=V((side*.95,.438,-.936))
  if side>0 and helm:
   # Keep the elbow in front of the shoulder while seating the visor.
   pole=pole.lerp(V((1.6,-1.31,-.42)),weight(p,.32,.645,.878,.996))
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
  pole=poles.get((clip,round(t*durations[clip]),tag),pole)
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

  key=clip,round(t*durations[clip]),tag
  wrist=overrides.get(key,wrist@twists.get(key,Q()))
  world('Hand'+tag,wrist,palm)
  for j in range(5):
   k='Digit'+tag+'_'+str(j)
   child(k,rot(0,0,-22*release if side>0 else 0));child(k+'Tip')
 return pose
# Bake the world IK solution into local channels. No constraints needed in Unity.
durations=dict(Vigil=120,Walk=38,Sprint=26,Retreat=43,Left=37,Right=37,Creep=47,Crouch=60,Jump=24,Land=12,SweepL=24,SweepR=24,Crush=30,Fault=40,Leap=40,Stomp=78,Gate=24,Drain=28,Ascend=36,Crown=46,Masked=90,Unhelm=46,Recoil=14,Fall=32,ShoulderUp=32,ShoulderDown=32)
twists={};overrides={}
include('royal_swivel')
def local(name):
 r,o=pose[name]
 parent=bones[name][2]
 if parent:
  par,offset=pose[parent]
  r=par.inverted()@r
  o=par.inverted()@(o-offset)
 h=bones[name][0];basis=data.bones[name].matrix_local.to_quaternion()
 return basis.inverted()@r@basis,basis.inverted()@(r@h+o-h)
def show(c,t):
 solve(c,t)
 for k,p in rig.pose.bones.items():
  p.rotation_mode='QUATERNION';p.rotation_quaternion,p.location=local(k)
 b.context.view_layer.update()
if 'test' in sys.argv:
 studio();s.cycles.samples=2
 for clip,t,cam in [('Fault',.6,(10,-2,1.5)),('Fault',.32,(2,-10,2)),('Walk',.25,(-6,-9,1.6)),('Crown',1,(2,-10,1.5))]:
  show(clip,t);render(name+clip+str(int(t*100)),460,460,5.9 if clip=='Fault' else 5.4,(0,-1.39 if t==.6 else 0,1.91),cam)
else:exec((root/'royal_bake.py').read_text())








