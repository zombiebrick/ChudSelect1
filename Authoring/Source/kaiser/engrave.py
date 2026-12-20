# Serrated breast-keel, suspended links and oxidized mantle scales.
for i in (-1,1):
 for j in range(6):
  u=j/5
  x=i*(.184+.256*u);y=-.444+.113*u*u;z=2.694+.132*u**1.8
  halo('Chest',(x,y,z),.03,.0075,edge if j%2 else gold,12)
  bead('Chest',x,y-.004,z,.012,iron)
 for j in range(3):
  x=i*(.23+.036*j)
  spear('Chest',(i*.172,-.396,2.768),(x,-.292+.016*j,2.967+.026*j),.041,.027,steel,iron)
 for j in range(4):
  z=2.089+j*.139
  spear('Spine',(i*.197,-.26,z),(i*.366,-.141,z+.133),.07,.042,steel)
 for j in range(6):
  t=j/5
  y=-.26-.104*sin(t*pi)
  halo('Body',(i*(.154+.246*t),y,1.94-.145*sin(t*pi)-t*.047),.029,.008,gold,12)
 for j in range(2):
  a=i*(.22+j*.051)
  bar('Neck',(i*.097,-.127,3.137),(a,-.152,2.863),.034,steel,.047)
for i in range(8):
 k=['Cape','CapeMid','CapeEnd'][i//3]
 z=2.71-.19*i
 T=M.Rotation(pi,4,'Z')
 plate(k,[(0,-.531,z-.233),(.102,-.446,z+.043),(0,-.436,z+.136),(-.102,-.446,z+.043)],steel,gold)
 diamond(k,0,-.508,z-.009,.038,.066,jade)
 T=M.Identity(4)
for i in range(5):
 t=i/4
 halo('Body',(.32+.177*t,-.19-.129*t,1.978-.054*t-.068*sin(t*pi)),.034,.009,edge,12)

