# Evaluate alternative shoulder and range parameters with the same rig and head geometry.
import bpy as b,json,math,numpy as np,sys
from pathlib import Path
from mathutils import Quaternion as Q, Vector as V,Matrix as M
from math import *
root=Path(__file__).resolve().parent
s=b.context.scene
rig=b.data.objects['Regalia']
bones={k:(j.head_local,j.tail_local,j.parent.name if j.parent else None) for k,j in rig.data.bones.items()}
verts=[v.co for v in b.data.objects['Kingsbane'].data.vertices]
groups={('Bell',1):[v.index for v in b.data.objects['Kingsbane'].data.vertices if b.data.objects['Kingsbane'].vertex_groups[v.groups[0].group].name=='Bell']}
X,Y,Z=V((1,0,0)),V((0,1,0)),V((0,0,1))
def include(filename):
 exec((root/(filename+'.py')).read_text().replace("('Fault','Stomp','Leap','Crush','SweepL','SweepR')","('SweepL','SweepR')").replace("('Crown','Unhelm','Fault','Stomp','Leap','Crush','SweepL','SweepR')","('SweepL','SweepR')"),globals())
source=(root/'royal_motion_next.py').read_text().split('def local(name)')[0]
def evaluate():
 results=[]
 for c in ['SweepL','SweepR']:
  last={};worst=0;speed=0;clearance=100
  for f in range(25):
   solve(c,f/24)
   def pos(k):return point(k,bones[k][0])
   for tag in ('-1','1'):
    k='Hand'+tag;q=pose[k][0]
    v=pos('Elbow'+tag)-pos(k)
    worst=max(worst,degrees(v.angle(q@Y)))
    if f:speed=max(speed,degrees(2*acos(min(1,abs(last[k].dot(q))))))
    last[k]=q
   for z in [2.,2.27,2.54,2.78]:
    chest=point('Chest',(0,0,z))
    w=point('Mace',(0,0,0))
    delta=chest-w;axis=pose['Mace'][0]@Z
    clearance=min(clearance,(delta-axis*max(-1.65,min(1.5,delta.dot(axis)))).length)
  results.extend([round(worst,1),round(speed,1),round(clearance,3)])
 return results
for ratio in [.63,.68,.72]:
 for reach in [1.253,1.30]:
  for gap in [.44,.53]:
   exec(source.replace("127)","113)").replace("125)","113)").replace("(.203,39)","(.203,24)").replace("(.669,18)","(.669,8)").replace('.61*(az+5)',str(ratio)+'*(az+5)').replace('1.182-.039',str(reach)+'-.039').replace('1.17-.61*max','1.17-'+str(gap)+'*max'))
   print(ratio,reach,gap,evaluate(),flush=True)

