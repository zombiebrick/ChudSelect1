import struct
s.render.fps=30;s.frame_start=1;s.frame_end=121
rig.animation_data_create()
def writeword(f,k):
 f.write(bytes([len(k)])+k.encode())
report={}
def animate():
 with open(root/(name+'Motion.bytes'),'wb') as f:
  f.write(struct.pack('<ii',len(bones),len(durations)))
  for k in bones:writeword(f,k)
  for clip,count in durations.items():
   writeword(f,clip);f.write(struct.pack('<i',count+1))
   act=b.data.actions.new('Crick_'+clip);act.use_fake_user=True;rig.animation_data.action=act
   low=100;dataPoints=[];error=[];reach=[]
   for i in range(count+1):
    solve(clip,i/count)
    pts=[]
    for k in bones:
     q,d=pose[k];p=point(k,bones[k][0]);pts.append(tuple(p))
     f.write(struct.pack('<7f',*p,q.x,q.y,q.z,q.w))
     if k.startswith(('Impact','Bell','Toe','Gaze','Clavicle')):continue
     r,shift=local(k)
     j=rig.pose.bones[k]
     if j.rotation_quaternion.dot(r)<0:r.negate()
     j.rotation_mode='QUATERNION';j.rotation_quaternion=r;j.location=shift
     j.keyframe_insert(data_path='rotation_quaternion',frame=i+1,group=k)
     if k in ('Mace','Hand-1','Hand1','Body','Visor','Knee1','Knee-1','Elbow1','Elbow-1','Foot1','Foot-1'):
      j.keyframe_insert(data_path='location',frame=i+1,group=k)
    dataPoints.append(pts)
    p=point('Mace',V());q=pose['Mace'][0]
    h=float((head@np.array(q.to_matrix()[2])).min())+p.z
    low=min(low,h)
    if clip in ('Fault','Crush','Leap','Stomp') and i==(42 if clip=='Stomp' else int(.6*count)):
     report[clip+'Contact']=[h,(point('Hand1',bones['Hand1'][0])-(p-q@Z*.255)).length]
    if clip in ('Fault','Crush','Leap','Stomp') and .32<=i/count<=.71:
     error.append((point('Hand1',bones['Hand1'][0])-(p-q@Z*.255)).length)
   arr=np.array(dataPoints)
   assert np.isfinite(arr).all()
   report[clip]=dict(low=round(low,4),end=round(float(abs(arr[-1]-arr[0]).max()),4),grip=round(max(error or [0]),4))
   print(clip,report[clip],flush=True)
 rig.animation_data.action=b.data.actions['Crick_Vigil']
 s.frame_set(1)
 (root/(name+'Report.json')).write_text(json.dumps(report,indent=2))
animate()
def save(prefix):b.ops.wm.save_as_mainfile(filepath=str(root/(prefix+name+'.blend')))
save('06-')
if 'draft' in sys.argv:
 studio();s.cycles.samples=2
 for clip,fr,cam in [('Fault',24,(10,-1,1)),('Fault',24,(1,-10,2)),('Walk',11,(2,-10,1.5)),('Fault',13,(1,-10,1))]:
  rig.animation_data.action=b.data.actions['Crick_'+clip];s.frame_set(fr+1)
  render(name+clip+str(fr)+'Cam'+str(cam[0]),510,510,6.72 if fr==13 else 5.6,(0,-1.32 if fr==24 else 0,2.8 if fr==13 else 1.94),cam)
else:exec((root/'publish.py').read_text())

