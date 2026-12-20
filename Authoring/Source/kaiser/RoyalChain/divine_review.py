from pathlib import Path
folder=Path(__file__).resolve().parent
exec((folder/'clearance.py').read_text().split("(folder/'clearance.json')")[0].replace("['SweepL','SweepR','Fault','Ascend','Guard']","['DivineL','DivineR','DivineQ']"))
audit=check(folder/'RoyalDivine.blend')
(folder/'divine_clearance.json').write_text(json.dumps(audit,indent=2))
if 'preview' in __import__('sys').argv:
 exec((folder.parent/'royal_studio.py').read_text().split("if __name__")[0])
 out=folder
 studio();s.cycles.samples=2
 for clip,frames in [('DivineL',[10,18,24]),('DivineR',[13,18,24]),('DivineQ',[16,24])]:
  rig.animation_data.action=b.data.actions['Crick_'+clip]
  for tick in frames:
   s.frame_set((tick if clip=="DivineQ" else 2*tick)+1)
   if clip=='DivineQ':target,cam,size=((0,0,3.2),(-10,-2,2),7.5) if tick==16 else ((0,-1.8,1.6),(-10,-2,2),7.7)
   else:target,cam,size=((0,-1.6,1.69),(6,-9,4.5),5.7) if tick==18 else ((1 if (clip=='DivineL')==(tick==24) else -1,-.56,2.41),(1,-10,3),7.7)
   render(clip+str(tick),376,376,size,target,cam)
assert not any(audit.values()),audit

