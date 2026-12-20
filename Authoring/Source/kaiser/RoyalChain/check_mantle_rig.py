"""Play the final strikes on the shipping 13-Warden armature and measure hard contacts."""
from pathlib import Path
folder=Path(__file__).resolve().parent
testFile=folder/'clearance.py'
source=testFile.read_text().split("(folder/'clearance.json')")[0]
source=source.replace(" exec(test,globals())",""" with b.data.libraries.load(str(folder/'RoyalChain.blend')) as (src,out):
  out.actions=['Crick_'+n for n in ['SweepL','SweepR','Fault','Ascend','Guard']]
 actions=list(out.actions)
 exec(test,globals())""").replace("b.data.actions['Crick_'+clip]","next(a for a in actions if a.name.startswith('Crick_'+clip))")
exec(source)
report=check(folder.parent/'13-Warden.blend')
(folder/'mantle_clearance.json').write_text(json.dumps(report,indent=2))
assert not any(report.values()),report

