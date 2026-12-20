from pathlib import Path
folder=Path(__file__).resolve().parent
exec((folder/'clearance.py').read_text().split("(folder/'clearance.json')")[0].replace("['SweepL','SweepR','Fault','Ascend','Guard']","['Fall']"))
audit=check(folder/'RoyalFall.blend')
exec((folder.parent/'royal_studio.py').read_text().split("if __name__")[0])
out=folder
studio();s.cycles.samples=2
for tick in (5,19,40):
 s.frame_set(1+tick)
 render('Fall'+str(tick),360,360,5.45,(-.82,-.64,1.46),(6,-10,4))
assert not any(audit.values()),audit
