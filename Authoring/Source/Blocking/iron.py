"""Build independent catch, resistance and separation actions on the live Warden rig."""
from pathlib import Path
import bpy as b
folder=Path(__file__).resolve().parent
studio=folder.parent/'kaiser'
b.ops.wm.open_mainfile(filepath=str(studio/'11-Warden.blend'))
b.context.preferences.filepaths.save_version=0
# Load character solver definitions only. Never run its generator or publish.
__file__=str(studio/'RoyalChain/bake.py')
exec(Path(__file__).read_text().split('# Plan elbow swivel')[0])
swivel=(studio/'royal_swivel.py').read_text()
exec(swivel[:swivel.index('for c in (')])
exec(swivel[swivel.index('def soften('):swivel.rindex('for c in (')])
s.frame_start=0;s.frame_end=108;s.render.fps=60
for p in rig.pose.bones:
 for c in p.constraints:c.mute=True
# Floor, pelvis and rib cage load into the stopped head, then release in sequence.
for label in ('Swing','Breaker'):
 heavy=label=='Breaker'
 guardBody=[(0,*base),(.2,-.076,.046,1.554,8,-19,.38,.55,.04,0),
  (.322,-.076,-.081,1.61,-4 if heavy else 11,-4 if heavy else -16,.71,.54,.14,.14),
  (43/108,.224,-.222,1.414,20 if heavy else 17,9,.96,.56,.38,.36),
  (48/108,.234,-.24,1.33,25,12,.94,.56,.38,.42),
  (57/108,.205,-.2,1.416,19,6,.92,.56,.38,.36),
  (65/108,.223,-.234,1.37,22,10,.97,.56,.38,.39),
  (72/108,.226,-.239,1.364,23,11,.94,.56,.38,.4),
  (.749,-.025,-.08,1.576,5,-9,.54,.51,.3,.08),
  (.896,-.06,.044,1.474,12,-20,.3,.6,.03,0),(1,*base)]
 def hold(i,az,el,station,gap):
  axis=rot(0,el-90,az)@Z
  target=V((.009*sin(i*.56),-2.55-.009*cos(i*.56),2.24+.012*sin(i*.47)))
  return (i/108,az,el,*(target-axis*(1.8-station)),station,gap)
 guardHaft=[(0,*rest),(.197,12,18,-.54,-.85,2.15,.07,.86),
  (.327,43 if heavy else 23,47 if heavy else 8,-.24,-1.29,2.53 if heavy else 2.04,.17,.68),
  hold(43,57,18 if heavy else 14,.64,.65),
  hold(48,56,21 if heavy else 17,.60,.69),
  hold(57,58,17 if heavy else 14,.65,.66),
  hold(65,57,19 if heavy else 15,.63,.68),
  hold(72,57,18 if heavy else 14,.63,.68),
  (.756,32,26 if heavy else 13,-.32,-1.233,2.06,.21,.73),
  (.89,4,2,-.64,-.875,1.93,.1,.89),(1,*rest)]
 changes['Guard']=108
 poles={};twists={}
 planSwivel('Guard',108);soften('Guard',108)
 rig.animation_data_clear()
 buf=bytearray(struct.pack('<ii',109,len(names)))
 for k in names:buf+=bytes([len(k)])+k.encode()
 points=[];errors=[];wrist=[];positions=[]
 for i in range(109):
  solve('Guard',i/108)
  q,o=pose['Guard1']; pose['Guard1']=q,o+V((0,.147,.18))*smooth(23,36,i)*(1-smooth(80,94,i))
  def loc(k):return point(k,bones[k][0])
  axis=pose['Mace'][0]@Z
  for side in ('-1','1'):
   wrist.append(degrees((pose['Hand'+side][0]@Y).angle(loc('Elbow'+side)-loc('Hand'+side))))
   errors.append((loc('Hand'+side)-loc('Mace')).cross(axis).length)
  points.append(list(loc('Bell')))
  positions.append([loc(k) for k in names])
  for name in names:
   q,d=pose[name];pos=loc(name)
   buf+=struct.pack('<7f',*pos,q.x,q.y,q.z,q.w)
   p=rig.pose.bones[name]
   r,shift=local(name)
   if p.rotation_quaternion.dot(r)<0:r.negate()
   p.rotation_mode='QUATERNION';p.rotation_quaternion=r;p.location=shift
   p.keyframe_insert(data_path='rotation_quaternion',frame=i,group=name)
   p.keyframe_insert(data_path='location',frame=i,group=name)
 rig.animation_data.action.name='Clash_'+label
 s.timeline_markers.clear()
 s.timeline_markers.new('Catch',frame=43)
 s.timeline_markers.new('Release',frame=72)
 err=0
 for i,frame in enumerate(positions):
  s.frame_set(i)
  err=max(err,max((rig.pose.bones[k].head-p).length for k,p in zip(names,frame)))
 s.frame_set(43)
 w=np.array(wrist).reshape(-1,2)
 print(label,len(names),points[43],max(errors),'roundtrip',err,'wrist',w[36:90].max(0),'hold',w[43:72].max(0),'limits',np.array(points[43:72]).min(0),np.array(points[43:72]).max(0),flush=True)
 assert max(errors)<.001 and err<.001
 b.ops.wm.save_as_mainfile(filepath=str(folder/(label+'.blend')))
 (folder/(label+'.bytes')).write_bytes(buf)
 (folder/(label+'.json')).write_text(json.dumps(dict(joints=names,trajectory=points,gripError=max(errors),roundtripError=err)))



