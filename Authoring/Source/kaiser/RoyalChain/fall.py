"""Bake one original Royal Fall action on the shipping rig, into a standalone bank."""
from pathlib import Path
import bpy as b,struct,io
out=Path(__file__).resolve().parent
code=(out/'bake.py').read_text()
# Use only the blank rig controls and joint solver. The death has its own timing,
# two independently collapsing legs, head slump, cape and rigid weapon tracks.
code=code[:code.index('for side in ("1","-1"):')]+code[code.index('new={}'):code.index('for clip,a in old.items():')]
code=code.replace('changes=dict(SweepL=80,SweepR=80,Fault=40,Ascend=40,Guard=24)','changes=dict(Fall=40)')
code=code.replace("body,weapon={'Fault':","body,weapon={'Fall':(fallBody,fallHaft),'Fault':")
code=code.replace('toe=heel','toe=heel').replace('   ankle.y-=.843*stride','''   toe=36*stride
   pivot=V((0,-.55,-.171))
   ankle+=rot(0,0,12)@(pivot-rot(toe)@pivot)
   ankle.y+=.654*stride''')
code=code.replace('child(\'Helm\',rot(-.356*pitch+9*brace','child(\'Helm\',rot(-.356*pitch+33*stride')
code=code.replace('if clip==\'Fault\':bow+=','if clip=="Fall":bow+=(-16 if i==0 else -6)*stride+')
code=code.replace('def solve(clip,t):','''
fallBody=[
 (0,*base),(.11,-.094,.13,1.646,-14,-18,.028,.51,0,0),
 (.225,.022,.057,1.683,-9,1,.116,.55,0,.053),
 (.358,-.114,-.077,1.377,16,11,.486,.547,0,.731),
 (.47,-.21,-.086,1.016,26,13,.76,.682,.205,1),
 (.568,-.08,.039,1.129,16,7,.68,.586,.612,1),
 (.703,.064,-.082,.953,49,4,.839,.665,.986,1),
 (.85,.049,-.158,.88,79,1,.936,.768,1,1),
 (.909,.034,-.126,.918,74,1,.922,.742,1,1),
 (1,.033,-.139,.899,77,1,.91,.766,1,1)]
fallHaft=[
 (0,*rest),(.116,-21,-6,-.733,-.69,1.944,-.106,1.062),
 (.235,0,-10,-.588,-.808,1.833,-.119,1.039),
 (.397,3,-7,-.424,-1.078,1.518,-.209,.851),
 (.482,5,-6,-.282,-1.293,1.174,-.297,.826),
 (.573,6,-9,-.386,-1.168,1.283,-.264,.784),
 (.715,3,-6,-.397,-1.384,.935,-.214,.862),
 (.831,8,0,-.391,-1.444,.609,-.206,.911),
 (1,8,0,-.391,-1.444,.609,-.206,.911)]
def solve(clip,t):''')
exec(code.replace('new={}', '''for tag in ('1','-1'):poles['Fall',40,tag]=poles['Fall',39,tag]
new={}'''))
arr=new['Fall']
for side in ('1','-1'):
 def dist(a,c):return np.linalg.norm(arr[:,names.index(a+side),:3]-arr[:,names.index(c+side),:3],axis=1)
 for j,k,expected in [('Hip','Knee',hypot(.812,.081)),('Knee','Foot',hypot(.788,.081)),('Arm','Elbow',.62),('Elbow','Hand',.60)]:
  assert max(abs(dist(j,k)-expected))<1e-4,(j,k,side)
angles=[]
for i,row in enumerate(arr):
 s.frame_set(i+1)
 for k,v in zip(names,row):assert (rig.pose.bones[k].head-V(v[:3])).length<1e-4
 for side in ('-1','1'):
  H=row[names.index('Hand'+side)]
  E=row[names.index('Elbow'+side)]
  angles.append(degrees((Q(H[[6,3,4,5]])@Y).angle(V(E[:3]-H[:3]))))
print("Peak wrist",max(angles),angles.index(max(angles))//2)
assert max(angles)<48
bank=bytearray(struct.pack('<ii',len(names),1))
for label in names+['Fall']:bank+=bytes([len(label)])+label.encode()
bank+=struct.pack('<i',len(arr))+arr.tobytes()
(out/'RoyalFall.bytes').write_bytes(bank)
b.context.preferences.filepaths.save_version=0
b.ops.wm.save_as_mainfile(filepath=str(out/'RoyalFall.blend'))




