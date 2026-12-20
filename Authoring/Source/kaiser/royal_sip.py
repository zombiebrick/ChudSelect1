"""Blender 5.3 -b -noaudio 12-Warden.blend -P royal_sip.py -- save

The two shots share the Warden rest rig, IK and wire format with royal_stride.
No old actions are sampled. All coordinates are in Blender armature metres.
"""
from pathlib import Path
source=(Path(__file__).with_name('royal_stride.py')).read_text(encoding='utf-8-sig')
setup=source[:source.index('def solve(')]
setup=setup[:setup.index('durations=')]+'durations=dict(Sip=96,Flex=45)\n'+setup[setup.index('clips=list'): ]
exec(setup.replace('RoyalStride.bytes','RoyalSip.bytes'))
s=b.context.scene
s.render.fps=30
def interval(t,a,b,c,d):return ease(a,b,t)*(1-ease(c,d,t))
def arc(t,keys):
 for (a,x),(b,y) in zip(keys,keys[1:]):
  if t<=b:return V(x).lerp(V(y),ease(a,b,t))
 return V(keys[-1][1])
def lowGrip(t):
 # Edge of the palm underneath the base, then a short regrip for the tab.
 return .160*(1-ease(.154,.193,t)+interval(t,.23,.266,.323,.391)+interval(t,.687,.747,.786,.82))
def digits(tag,spread=0,crush=0,tab=0,pointing=0,display=False):
 for i in range(5):
  k='Digit'+tag+'_'+str(i)
  if i==4:
   attach(k,rot(0,0,-(14 if display else 12)*spread*(1-tab)+31*crush),V((0,0,.014))*tab)
   # Roll the thumb tip over the pull ring, using the glove's actual pad.
   pad=V((.7,-.132,1.542))-bones[k+'Tip'].head_local
   ring=rot(0,0,77)@V((0,-.02,.211))-(bones[k+'Tip'].head_local-bones['Hand1'].head_local)-.014*Z
   curl=pad.rotation_difference(ring)
   attach(k+'Tip',rot(0,0,38*crush).slerp(curl,tab))
  else:
   extended=pointing if i==3 else 0
   attach(k,rot(-9*extended,3*spread,((16 if display else 14)+i)*spread-(33+2*i)*crush+24*extended))
   attach(k+'Tip',rot(-4*extended,0,(14 if display else 11)*spread-39*crush+58*extended))
def solve(clip,t):
 global pose,gripOffset,contact,target
 pose={}
 sip=clip=='Sip'
 # Downbeat at the tab, two independent swallows, then a final high lift.
 reachUp=interval(t,.312,.402,.686,.756) if sip else 0
 drink=interval(t,.402,.655,.683,.747) if sip else 0
 inspect=interval(t,.03,.178,.236,.37) if sip else 0
 pop=interval(t,.192,.222,.225,.257) if sip else 0
 grasp=interval(t,.009,.121,.938,1) if sip else interval(t,.01,.24,.812,1)
 swallow=(sin(t*2*pi*9)*.5+.5)*interval(t,.42,.49,.63,.67) if sip else 0
 crush=ease(.819,.886,t) if sip else 0
 chop=interval(t,.793,.877,.927,.993) if sip else 0
 flick=interval(t,.914,.956,.96,1) if sip else 0
 # Flex. Dip the knees, roll the chest up, turn the chin past the index finger.
 dip=interval(t,0,.145,.157,.37) if not sip else 0
 pride=interval(t,.138,.43,.738,.99) if not sip else 0
 trace=interval(t,.23,.473,.665,.84) if not sip else 0
 stroke=ease(.426,.697,t) if not sip else 0
 taut=interval(t,.50,.579,.733,.845) if not sip else 0
 lift=reachUp+pride
 lean=6.3+5*inspect-5*reachUp-6*drink-6*chop+10*dip-10*pride
 twist=-6-7*inspect-3*reachUp+6*drink+14*chop-13*pride+8*taut
 world('Root',Q(),V())
 world('Body',rot(0,-1.4*lift,-4-5*pride),(.018-.054*lift-.039*chop,.04*dip,1.704-.035*inspect-.034*chop-.176*dip+.021*pride))
 attach('Spine',rot(.48*lean,0,.44*(twist+4+5*pride)))
 attach('Chest',rot(.52*lean,0,.56*(twist+4+5*pride)),V((0,-.036,.035))*pride)
 look=9*inspect-10*reachUp-27*drink+1.6*swallow+7*chop+8*dip-16*pride
 yaw=13*inspect+21*chop-17*pride-12*taut+6*reachUp
 attach('Neck',rot(.37*(look-lean),-3*pride,.46*(yaw-twist)))
 attach('Helm',rot(.63*(look-lean),-3*pride,.54*(yaw-twist)),Z*(.012*swallow))
 attach('Gaze');attach('Eclipse',rot(0,4*pride))
 for i,k in enumerate(('Cape','CapeMid','CapeEnd')):
  attach(k,rot(-lean*.71 if not i else 3*pride+2*reachUp,0,-.22*twist))
 for k in ('Tabard','TabardMid','TabardEnd'):attach(k,rot(-5*dip))
 for side in (-1,1):
  tag=str(side)
  shoulder=(.078*reachUp+.035*trace) if side>0 else 0
  attach('Clavicle'+tag,rot(0,-side*4*pride),V((-.38,-1,.3))*shoulder)
  attach('Guard'+tag,rot(-8*lift,side*(6*pride+3*reachUp)))
  attach('Mantle'+tag,rot(0,side*5*pride));attach('Infernal'+tag)
  h=point('Body',bones['Hip'+tag].head_local)
  ankle=V((side*.39,-side*.144,.18))
  chain('Hip'+tag,'Knee'+tag,h,ankle,V((side*.22,-1,0)))
  world('Foot'+tag,rot(0,0,side*10),ankle);attach('Toe'+tag)
 world('Visor',pose['Body'][0]@rot(-21,-14,0),point('Body',(1.14,-.162,1.38)))
 # The counterweight clears the drinking arm. The lead fist never leaves the haft.
 gripOffset=-.12*grasp
 shaft=rot(0,-109+8*grasp+9*pride+2*pop,-5+16*grasp+6*pride)
 axis=shaft@Z
 hs={s:point('Clavicle'+s,bones['Arm'+s].head_local) for s in ('-1','1')}
 grip=V((-.672-.198*grasp,-.73+.164*grasp,1.711-.102*grasp+.291*pride+.031*reachUp-.05*dip))
 grip=reach(hs['-1'],grip,1.209)
 world('Mace',shaft,grip-axis*gripOffset);attach('Bell');attach('Impact')
 def hold(tag,palm,pole):
  elbow=chain('Arm'+tag,'Elbow'+tag,hs[tag],palm,pole)
  if tag=='1':
   axisRef=V((-.46,-1,.12)).normalized()
   world('Elbow1',axisRef.rotation_difference(palm-elbow)@(-Z).rotation_difference(axisRef),elbow)
  x=(elbow-palm).cross(axis).normalized()
  return M((x,axis.cross(x),axis)).transposed().to_quaternion()
 world('Hand-1',hold('-1',grip,V((-.86,.55,-.99))),grip);digits('-1')
 contact=0
 if sip:
  tilt=69*reachUp+48*drink+2.3*swallow+5*pop+4*chop+21*flick
  can=rot(-tilt,-7*chop,3*chop)
  target=point('Helm',(0,-.314,3.075))
  # Contact follows the opening, not the center of the cylinder.
  seal=target-can@V((0,.066,.2125))
  # Two deliberate displays bracket the chug. During the squeeze the
  # gauntlet retracts from extension to just in front of the breastplate.
  loose=arc(t,[(0,(.54,-.824,2.05)),(.085,(.984,-.707,2.12)),
    (.136,(.713,-1.075,2.698)),(.193,(.693,-1.072,2.69)),
    (.225,(.674,-1.043,2.738)),(.26,(.643,-1.071,2.725)),(.313,(.62,-1.083,2.742)),
    (.36,(.32,-.879,2.93)),(.689,(.292,-.817,2.981)),
    (.751,(.631,-1.096,2.742)),(.796,(.633,-1.103,2.73)),
    (.821,(.64,-1.128,2.735)),(.864,(.85,-.714,2.654)),
    (.885,(.936,-.59,2.738)),(.901,(.914,-.636,2.692)),
    (.928,(.924,-.647,2.718)),(.951,(1.281,-.769,2.385)),(1,(.64,-.854,2.103))])
  contact=interval(t,.334,.396,.684,.746)
  loose=loose.lerp(seal,contact)-can@Z*lowGrip(t)
  orientation=can@rot(0,0,-77)
 else:
  # Reach beneath the chin, then slide the long knuckle to the jaw angle.
  chin=point('Helm',(.102+.208*stroke,-.426+.232*stroke,2.914+.127*stroke))
  loose=arc(t,[(0,(.51,-.84,2.057)),(.18,(.81,-.79,2.006)),(.34,(.491,-.843,2.68)),(.69,(.727,-.831,2.722)),(.8,(1.06,-.736,2.827)),(.894,(.864,-.87,2.3)),(1,(.49,-.85,2.107))])
  loose=loose.lerp(chin,trace)
  orientation=rot(-21+18*trace,-11-23*trace,-64+34*trace)
 palm=reach(hs['1'],(grip-axis*1.17).lerp(loose,grasp),1.211)
 wrist=hold('1',palm,V((.86+.39*lift,.49-1.05*lift,-.96-.28*lift)))
 # Let the overlapping shoulder plate ride up as the elbow folds.
 if sip and grasp:
  q,g=pose['Guard1']
  e=pose['Elbow1'][1]
  d=palm-e
  u=min(1,max(0,(g-e).dot(d)/d.length_squared))
  out=g-e-d*u
  slide=min(.176,max(0,.661-out.length))*grasp
  world('Guard1',q,g+out.normalized()*slide)
 world('Hand1',wrist.slerp(orientation,grasp),palm)
 digits('1',grasp*(1-crush),grasp*crush,interval(t,.139,.196,.225,.281) if sip else 0,trace,sip)
# Check every joint origin, segment, grip and lip contact before publishing.
exec(source[source.index('def region('):source.index('bad=0')])
maxLip=0
for clip in clips:
 count=durations[clip]
 act=b.data.actions.new('Crick_'+clip);act.use_fake_user=True;rig.animation_data.action=act
 frames=[];errors=[];collisions=[]
 for i in range(count+1):
  solve(clip,i/count)
  frame=[]
  for k in names:
   r=pose[k][0];frame.append((*pose[k][1],r.x,r.y,r.z,r.w))
   p=rig.pose.bones[k]
   r,d=local(k)
   if p.rotation_quaternion.dot(r)<0:r.negate()
   p.rotation_mode='QUATERNION';p.rotation_quaternion=r;p.location=d
   for prop in ('rotation_quaternion','location'):p.keyframe_insert(data_path=prop,frame=i+1,group=k)
  for suffix in ('1','-1'):
   for start,end in (('Hip','Knee'),('Knee','Foot'),('Arm','Elbow'),('Elbow','Hand')):
    k=start+suffix
    assert (point(k,bones[k].tail_local)-pose[end+suffix][1]).length<.0001,(clip,i,k)
  frames.append(frame)
  shaft=pose['Mace'][0]@Z
  assert (pose['Hand-1'][1]-point('Mace',V())-shaft*gripOffset).length<.0001
  if clip=='Sip' and .196<=i/count<=.225:
   ring=pose['Hand1'][1]+pose['Hand1'][0]@rot(0,0,77)@V((0,-.02,.211))
   pad=point('Digit1_4Tip',(.7,-.132,1.542))
   print('thumb gap',i,(ring-pad).length)
  if contact==1:
   rim=pose['Hand1'][1]+pose['Hand1'][0]@rot(0,0,77)@V((0,.066,.2125+lowGrip(i/count)))
   gap=(rim-target).length
   maxLip=max(maxLip,gap)
   if gap>.001:print('lip',i,gap)
 arr=np.array(frames,dtype='<f4')
 assert np.isfinite(arr).all()
 changes=np.degrees(2*np.arccos(np.minimum(1,np.abs(np.sum(arr[1:,:,3:]*arr[:-1,:,3:],axis=2)))))
 i,j=np.unravel_index(changes.argmax(),changes.shape)
 print(clip,'max turn',changes[i,j],names[j],i,'max opening error',maxLip,flush=True)
 for i,frame in enumerate(arr):
  s.frame_set(i+1)
  errors.append(max((rig.pose.bones[k].head-V(p[:3])).length for k,p in zip(names,frame)))
  surface=guard()
  if surface.overlap(haft()) or surface.overlap(bell()):collisions.append(i)
 print(clip,len(frames),'err',max(errors),'overlap',collisions,flush=True)
 assert max(errors)<.0001 and not collisions
 bank+=bytes([len(clip)])+clip.encode()+struct.pack('<i',len(arr))+arr.tobytes()
if 'save' in sys.argv:
 assert maxLip<.001
 rig.animation_data.action=b.data.actions['Crick_Sip'];s.frame_set(62)
 b.context.preferences.filepaths.save_version=0
 b.ops.wm.save_as_mainfile(filepath=str(root/'RoyalSip.blend'))
 output.write_bytes(bank)
 print(output,len(bank))

