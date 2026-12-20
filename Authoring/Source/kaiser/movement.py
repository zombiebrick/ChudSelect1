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
head=np.array([verts[i] for i in groups['Bell',1]],dtype='f')
def limit(h,v,length):
 return h+(v-h).normalized()*min(length,(v-h).length)
def solve(clip,t):
 global pose
 pose={}
 a=2*pi*t
 step=clip in ('Walk','Sprint','Retreat','Left','Right','Creep')
 slam=clip in ('Crush','Fault','Leap','Stomp')
 sweep=clip in ('SweepL','SweepR')
 sign=-1 if clip in ('SweepR','Right') else 1
 sprint=clip=='Sprint'
 breathe=sin(2*a) if clip=='Vigil' else 0
 travel=sin(a) if step else 0
 strafe=clip in ('Left','Right')
 # Re-map the shared lift, strike, settle and over-centre return to each contact clock.
 u=t
 if clip=='Stomp':u=t*.6/(42/78) if t<=42/78 else .6+(t-42/78)*.4/(1-42/78)
 peak=sin(pi*t)**2
 wind=path(u,[(0,0),(.32,1),(.422,1),(.6,0),(.72,0),(.886,.67),(1,0)]) if slam else 0
 hit=path(u,[(0,0),(.406,0),(.6,1),(.714,1),(.869,0),(1,0)]) if slam else 0
 attack=path(u,[(0,0),(.32,1),(.746,1),(.94,.45),(1,0)]) if slam else 0
 if sweep:attack=path(t,[(0,0),(.245,.63),(.45,1),(.59,1),(.82,.51),(1,0)])
 crouch=1 if clip in ('Crouch','Creep') else 0
 jump=peak if clip=='Jump' else sin(pi*min(t/.6,1))**2 if clip=='Leap' else 0
 land=peak if clip=='Land' else 0
 flinch=peak if clip=='Recoil' else 0
 fall=smooth(.08,.93,t) if clip=='Fall' else 0
 cast=peak if clip in ('Gate','Drain','Ascend','Point','Block','Roar') else 0
 twist=path(t,[(0,0),(.21,-29),(.45,4),(.625,38),(1,0)])*sign if sweep else 0
 settle=sin(pi*smooth(.6,.72,u)) if slam else 0
 dip=.034+.052*settle+.039*(travel**2)+.448*hit+.34*crouch+.18*land+.56*fall+.052*attack+.024*flinch
 if step:dip+=.049+(.034 if sprint else 0)
 pitch=2+2*breathe+hit*37-11*wind+14*crouch+land*17+fall*50+flinch*16+attack*3+(13 if sprint else 4 if step else 0)
 yaw=twist+travel*5+(-14*wind-5*hit if slam else 0)
 world('Root',Q(),V())
 world('Body',rot(0,1.5*travel,-travel*3),(.042*travel,.11*hit,1.78-dip))
 child('Spine',rot(pitch*.48,0,yaw*.4));child('Chest',rot(pitch*.52,0,yaw*.6))
 child('Neck',rot(-pitch*.41));child('Helm',rot(-pitch*.24-8*wind+9*hit-13*cast,2*breathe,(11*sin(a)**3 if clip=='Vigil' else 0)-twist*.53))
 child('Gaze')
 child('Eclipse',rot(0,8*sin(a) if not slam else 0))
 for i,k in enumerate(['Cape','CapeMid','CapeEnd']):
  child(k,rot((6+4*i)*abs(travel)+(-.42*pitch if i==0 else 0)+sin(a-i)*3+4*jump,2*travel))
 for i,k in enumerate(['Tabard','TabardMid','TabardEnd']):
  child(k,rot((-17 if i==0 else -2)*abs(travel)-hit*6-9*jump,3*travel))
 for side in [-1,1]:
  tag=str(side);hip='Hip'+tag;knee='Knee'+tag
  child('Clavicle'+tag);child('Guard'+tag,rot(-wind*11,side*attack*9))
  child('Mantle'+tag,rot(0,side*(sin(a)*4+cast*14)));child('Infernal'+tag)
  ankle=V((.314*side,0,.18));toe=0
  if step:
   f=(t+(.5 if side<0 else 0))%1
   stance=.51 if sprint else .6
   length=.92 if sprint else .54 if strafe else .67
   stride=length*(f/stance-.5 if f<=stance else .5-smooth(stance,1,f))
   ankle+=(-X*sign if strafe else -Y if clip=='Retreat' else Y)*stride
   swing=sin(pi*max(0,(f-stance)/(1-stance)))**2
   ankle.z+=swing*(.32 if sprint else .165);toe=-14*swing
  ankle.z+=jump*(.46 if side==-1 else .24)+(.263*wind if side==1 and clip=='Stomp' else 0)
  ankle.y+=jump*side*.29
  if slam and side==1:
   ankle.y-=.34*smooth(.13,.42,u)*(1-smooth(.78,.98,u))
   ankle.z+=.129*(sin(pi*smooth(.13,.42,u))**2+sin(pi*smooth(.78,.98,u))**2)
  h=point('Body',bones[hip][0])
  ik(hip,knee,h,ankle,V((.22*side,-1,0)))
  world('Foot'+tag,rot(toe,0,side*7),ankle);child('Toe'+tag)
 # Carry the bell at a fixed angle relative to the pauldron.
 grip=point('Chest',(-.639,-.85,2.586))
 start=pose['Chest'][0]@V((-.492,.806,.417)).normalized()
 axis=start
 if slam:
  angle=path(u,[(0,-63),(.31,-8),(.401,0),(.6,114),(.71,114),(.864,-7),(.908,-21),(1,-63)])
  axis=rot(angle)@Z;axis.x=-.492*(1-attack)-.039*attack;axis.normalize();axis=start.lerp(axis,smooth(0,.12,u)*(1-smooth(.89,1,u))).normalized()
  aim=V((-.296,-.487,3.237)).lerp(V((-.102,-.951,1.5)),hit)
  grip=grip.lerp(aim,attack)
  if hit>.92:
   floorZ=-float((head@np.array(Z.rotation_difference(axis).to_matrix()[2])).min())
   grip.z+=(floorZ-grip.z)*smooth(.92,1,hit)
 if sweep:
  turn=radians(path(t,[(0,-117),(.184,-99),(.45,0),(.648,89),(.84,127),(1,160)])*sign)
  dest=V((sin(turn),-cos(turn),-.25+.54*(1-attack))).normalized()
  axis=start.lerp(dest,attack).normalized()
  grip=grip.lerp(V((.315*sin(turn)-.15,-.826,2.062+.26*cos(a))),attack)
 shoulder=point('Clavicle-1',bones['Arm-1'][0])
 grip=limit(shoulder,grip,1.164)
 turn=Z.rotation_difference(axis)
 world('Mace',turn,grip);child('Bell');child('Impact')
 helmet=point('Body',(.558,-.345,1.574))
 helmetQ=rot(9+11*travel+6*hit+9*settle,-11+4*travel,21+5*travel)
 wear=smooth(.28,.79,t) if clip=='Crown' else 1-smooth(.21,.72,t) if clip=='Unhelm' else 1 if clip=='Masked' else 0
 if wear>0:
  helmet=helmet.lerp(point('Helm',(0,-.075,3.167)),wear)+V((.23,-.396,0))*sin(pi*wear)
  helmetQ=helmetQ.slerp(pose['Helm'][0],wear)
 world('Visor',helmetQ,helmet)
 for side in [-1,1]:
  tag=str(side);arm='Arm'+tag
  h=point('Clavicle'+tag,bones[arm][0])
  hand=grip
  handQ=turn
  if side>0:
   hand=point('Chest',(1.016,-.164+.246*travel,1.718+.09*abs(travel)))
   handQ=rot(-7,4,18)
   if cast:
    hand=hand.lerp(point('Chest',(.992,-.814,3.32 if clip in ('Ascend','Roar') else 2.48)),cast)
    if clip=='Drain':hand=hand.lerp(point('Chest',(.38+.3*cos(t*pi),-.878,2.06)),cast)
    if clip=='Gate':hand.y+=.457*cast*smooth(.35,.7,t)
    handQ=rot(-7-58*cast,4+11*cast,18-8*cast)
   if clip in ('Crown','Unhelm'):
    hand=hand.lerp(helmet+helmetQ@V((.249,0,.052)),smooth(0,.19,t)*(1-smooth(.81,1,t)))
   if attack:
    hand=hand.lerp(grip-axis*(.255 if slam else .255),attack);handQ=handQ.slerp(turn,attack)
   hand=limit(h,hand,1.164)
  ik(arm,'Elbow'+tag,h,hand,V((side*.86,.41,-1)))
  world('Hand'+tag,handQ,hand)
  for j in range(5):
   key='Digit'+tag+'_'+str(j)
   child(key,rot(0,0,-side*cast*24 if side>0 else 0));child(key+'Tip')
 return pose

# Bake the world IK solution into local channels. No constraints needed in Unity.
durations=dict(Vigil=120,Walk=38,Sprint=26,Retreat=43,Left=37,Right=37,Creep=47,Crouch=60,Jump=24,Land=12,SweepL=24,SweepR=24,Crush=30,Fault=40,Leap=40,Stomp=78,Gate=24,Drain=28,Ascend=36,Crown=46,Masked=90,Unhelm=46,Recoil=14,Fall=32)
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
else:exec((root/'bake.py').read_text())





