import struct,json,numpy as np
from pathlib import Path
root=Path(__file__).resolve().parent
for label in ['Breaker','Swing']:
 with open(root/(label+'.bytes'),'rb') as f:
  n,k=struct.unpack('<ii',f.read(8))
  names=[f.read(f.read(1)[0]).decode() for _ in range(k)]
  data=np.frombuffer(f.read(),dtype='<f4').reshape(n,k,7)
 assert names==json.loads((root/(label+'.json')).read_text())['joints']
 assert n==109 and k==60 and np.isfinite(data).all()
 assert np.max(abs(np.linalg.norm(data[:,:,3:],axis=2)-1))<.001
 pos=lambda name:data[:,names.index(name),:3]
 dist=lambda v:np.linalg.norm(v,axis=1)
 bell=pos('Bell')
 grip=pos('Mace')
 axis=(bell-grip)/1.8
 assert max(abs(dist(grip-bell)-1.8))<.001
 gap=dist(pos('Hand1')-pos('Hand-1'))
 assert min(gap[43:73])>.60
 for side in ('1','-1'):
  err=dist(np.cross(pos('Hand'+side)-grip,axis))
  assert max(err)<.0001
  print(label,side,'Max deviation from shaft',max(err))
 print(label,'Held hand gap',min(gap[43:73]),max(gap[43:73]),'Bell',bell[43])
 assert np.all(abs(bell[43:73,2]-2.24)<.11)
