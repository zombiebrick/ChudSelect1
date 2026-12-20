maxError=0
for take in ('Fault','Walk','SweepL','SweepR','Crown','ShoulderUp','Stomp'):
 rig.animation_data.action=b.data.actions['Crick_'+take]
 for tick in range(durations[take]+1):
  s.frame_set(1+tick)
  solve(take,tick/durations[take])
  for label in ('Hand1','Hand-1','Elbow-1','Elbow1','Arm1','Arm-1','Mace','Bell','Visor','Foot1','Foot-1'):
   j=rig.pose.bones[label]
   for end,measured in enumerate((j.head,j.tail)):
    error=(measured-point(label,bones[label][end])).length
    maxError=max(error,maxError)
    assert error<.0001,(take,tick,label,error)
print('Baked endpoints',maxError,flush=True)
rig.animation_data.action=b.data.actions['Crick_Vigil']
s.frame_set(1)
