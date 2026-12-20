"""Sample keyed body and weapon surface intersections in both source and bake."""
from pathlib import Path
import bpy as b,json
folder=Path(__file__).resolve().parent
test=(folder.parent/'royal_clearance.py').read_text().split('audit={}')[0]
def check(file):
 b.ops.wm.open_mainfile(filepath=str(file))
 exec(test,globals())
 skull=region(obj,lambda k:k in ('Helm','Neck','Chest','Spine'))
 hammer=region(weapon,lambda k:k in ('Bell','Mace'))
 lion2=region(obj,lambda k:k=='Guard1')
 audit={}
 for clip in ['SweepL','SweepR','Fault','Ascend','Guard']:
  if clip=='Guard' and file.name=='11-Warden.blend':continue
  rig.animation_data.action=b.data.actions['Crick_'+clip]
  hits={}
  for tick in range(int(rig.animation_data.action.frame_range.y)):
   s.frame_set(1+tick)
   v=coords(obj);w=coords(weapon)
   shaft=pole(w)
   for part,a,c in [('visor-hip',helmet(v),dress(v)),('guardL-shaft',lion(v),shaft),('guardR-shaft',lion2(v),shaft),('skullTorso-hammer',skull(v),hammer(w))]:
    if a.overlap(c):hits.setdefault(part,[]).append(tick)
  audit[clip]=hits
  print(clip,hits,flush=True)
 return audit
(folder/'clearance.json').write_text(json.dumps(dict(before=check(folder.parent/'11-Warden.blend'),after=check(folder/'RoyalChain.blend')),indent=2))

