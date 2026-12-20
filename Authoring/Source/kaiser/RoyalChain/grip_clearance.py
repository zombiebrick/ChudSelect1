"""Load both pairs on the corresponding shipping rig and check sampled contact."""
from pathlib import Path
import sys
folder=Path(__file__).resolve().parent
mog="divine" in sys.argv
prefix='Divine' if mog else 'Sweep'
name='RoyalDivine' if mog else 'RoyalMotion'
source=(folder/'clearance.py').read_text().split("(folder/'clearance.json')")[0]
source=source.replace(" exec(test,globals())",""" actions={}
 for key,f in [('', 'RoyalDivine' if mog else 'RoyalChain'),('2',name+'Pair')]:
  with b.data.libraries.load(str(folder/(f+'.blend'))) as (src,out):
   out.actions=['Crick_'+prefix+side+key for side in ['L','R']]
  for side,act in zip(['L','R'],out.actions):actions[prefix+side+key]=act
 exec(test,globals())""").replace("b.data.actions['Crick_'+clip]","actions[clip]").replace("['SweepL','SweepR','Fault','Ascend','Guard']","actions")
exec(source)
report=check(folder.parent/('13-Mog.blend' if mog else '13-Warden.blend'))
(folder/(name+'_clearance.json')).write_text(json.dumps(report,indent=2))
assert not any(report.values()),report
