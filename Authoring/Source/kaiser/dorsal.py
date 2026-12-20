# Lamellar back with a protected pivot and paired hooked lames framing the spine.
T=M.Rotation(pi,4,'Z')
for i in (-1,1):
 for j in range(3):
  z=2.52+j*.126;u=.392+j*.127
  plate('Cape',[(i*.028,-.522,z-.12),(i*.356,-.491,z-.049),(i*u,-.335,z+.21),(i*.231,-.498,z+.115)],steel,iron if j else gold,.066)
  spear('Cape',(i*.101,-.528,z-.054),(i*u,-.387,z+.202),.034,.04,gold)
 for j in range(8):
  z=2.448-.184*j;u=.365+.021*j;k=('Cape','CapeMid','CapeEnd')[(j+1)//3]
  plate(k,[(i*(u-.233),-.501,z+.123),(i*(u-.056),-.544,z-.182),(i*(u+.148),-.364,z-.037),(i*(u+.09),-.391,z+.164)],blue if j%2 else steel,iron,.043)
  spear(k,(i*(u-.038),-.523,z+.013),(i*(u+.108),-.402,z-.281),.057,.052,blue,edge)
  bead(k,i*(u-.093),-.564,z-.037,.018,gold)
 for j in range(3):
  z=.416+.137*j
  plate('Knee'+str(-i),[(.275*i,.139,z-.086),(.405*i,.091,z+.07),(.275*i,.182,z+.127),(.145*i,.09,z+.07)],blue,iron)
seal('Cape',0,-.581,2.657,.161)
T=M.Identity(4)
for j in range(12):
 T=M.Rotation(j*pi/6,4,'Z')
 spear('Bell',(0,-.233,2.505),(0,-.037,2.725),.052,.029,steel,iron)
 bead('Bell',0,-.233,2.552,.02,edge)
T=M.Identity(4)

