studio();s.cycles.samples=3
for clip,t,cam in [('Vigil',0,(1.6,-10,1.25)),('Masked',0,(2,-10,1.42)),('Walk',.25,(3,-10,1.25)),('Fault',.6,(9,-4,1.5))]:
 show(clip,t)
 render('KingTest'+clip,650,600,5.95 if clip!='Fault' else 7.24,(-.73,-.12,1.937) if clip!='Fault' else (0,-1.68,1.8),cam)

