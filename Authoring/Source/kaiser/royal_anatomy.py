from math import degrees,asin
def measure():
 results={}
 for clip,n in durations.items():
  values=[]
  for i in range(n+1):
   solve(clip,i/n)
   row=[]
   def pt(k):return point(k,bones[k][0])
   for suffix in ('-1','1'):
    a,e,h=[pt(k+suffix) for k in ('Arm','Elbow','Hand')]
    u,v=e-a,h-e
    axis=pose['Hand'+suffix][0]@Z
    row.extend([abs(u.length-.62),abs(v.length-.60),degrees(u.angle(v)),degrees(asin(np.clip(v.normalized().dot(axis),-1,1))),degrees((pose['Hand'+suffix][0]@Y).angle(-v))])
   values.append(row)
  results[clip]=values
  if clip in ('Vigil','Fault','Walk','SweepL','ShoulderUp'):
   print(clip,flush=True)
   for i,row in enumerate(values):
    if i%4==0 or max(row[0],row[1],row[5],row[6])>.002:print(i,np.round(row,2),flush=True)
 (root/'RoyalArms.json').write_text(json.dumps(results))
measure()
