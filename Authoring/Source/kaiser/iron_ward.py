"""Bake the butt strike independently of the attack bank from 12-Warden.blend."""
from pathlib import Path
from math import *
from mathutils import Quaternion as Q, Vector as V, Matrix as M
import bpy as b, sys, struct, io, numpy as np
root=Path(__file__).resolve().parent
s=b.context.scene
rig=b.data.objects['Regalia']
data=rig.data
weapon=b.data.objects['Kingsbane']
verts=[v.co for v in weapon.data.vertices]
groups={('Bell',1):[v.index for v in weapon.data.vertices if weapon.vertex_groups[v.groups[0].group].name=='Bell']}
X,Y,Z=V((1,0,0)),V((0,1,0)),V((0,0,1))
stream=io.BytesIO((root/'RoyalWardenMotion.bytes').read_bytes())
nj,nc=struct.unpack('<ii',stream.read(8))
names=[stream.read(stream.read(1)[0]).decode() for _ in range(nj)]
bones={k:(j.head_local,j.tail_local,j.parent.name if j.parent else None) for k,j in data.bones.items() if k in names}
assert len(bones)==nj==60
def include(file):
 assert file=='royal_swivel'
 durations['Gate']=42
 code=(root/'royal_swivel.py').read_text().split("include('royal_anatomy')")[0]
 exec(code.replace("('Fault','Stomp','Leap','Crush','SweepL','SweepR')","['Gate']").replace("('Crown','Unhelm','Fault','Stomp','Leap','Crush','SweepL','SweepR')","['Gate']"),globals())
source=(root/'royal_motion.py').read_text().split('def show(')[0]
source=source.replace(' if cast:twist',""" if clip=='Gate':
  pound=weight(t,.32,.50,.605,.87)
  bodyDip+=.27*pound
  pitch+=15*pound-8*weight(t,.02,.28,.33,.48)
  release=0
 if cast:twist""").replace(' elif free>0 or helm:',""" elif clip=='Gate':
  stand=weight(t,0,.34,.68,1)
  el=path(t,[(0,-19),(.16,27),(.34,83),(.5,90),(.68,90),(.86,23),(1,-19)])
  gripGap-=.65*stand
  gripOffset=.73*stand
  grip=nominal.lerp(V((-.26,-.91,path(t,[(0,2),(.3,2.91),(.35,2.89),(.5,2.395),(.68,2.395),(.78,2.32),(1,2)]))),stand)
 elif free>0 or helm:""").replace(' origin=grip-axis*gripOffset',""" if clip=='Gate':
  grip.z=max(grip.z,-min((turn@v).z for v in verts)+axis.z*gripOffset)
 origin=grip-axis*gripOffset""")
exec(source)
act=b.data.actions.new('Iron Ward')
rig.animation_data.action=act
raw=bytearray(struct.pack('<i',43))
heights=[]
for i in range(43):
 solve('Gate',i/42)
 heights.append(min(point('Mace',v).z for v in verts))
 for k in names:
  r=pose[k][0]
  raw+=struct.pack('<7f',*point(k,bones[k][0]),r.x,r.y,r.z,r.w)
  p=rig.pose.bones[k]
  r,d=local(k)
  if p.rotation_quaternion.dot(r)<0:r.negate()
  p.rotation_mode='QUATERNION';p.rotation_quaternion=r;p.location=d
  for prop in ('rotation_quaternion','location'):p.keyframe_insert(data_path=prop,frame=i+1,group=k)
print('Pommel clearance', [round(h,3) for h in heights])
assert min(heights)>-.001 and heights[21]<.025
assert np.isfinite(np.frombuffer(raw[4:],dtype='<f4')).all()
(root/'IronWard.bytes').write_bytes(raw)
s.frame_start=1;s.frame_end=43;s.frame_set(22)
b.context.preferences.filepaths.save_version=0
b.ops.wm.save_as_mainfile(filepath=str(root/'IronWard.blend'))
