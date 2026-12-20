# A heavy reliquary. A floating soul is visible between the four blunt striking jaws.
bone('Mace',(0,0,0),(0,0,1),'Root')
bone('Bell',(0,0,1.94),(0,0,2.57),'Mace')
bone('Impact',(0,0,2.13),(0,0,2.3),'Bell')
k='Mace'
loft(k,0,0,[(-.658,.016,.016),(-.524,.108,.108),(-.458,.08,.08),(.666,.067,.067),(1.36,.092,.092),(1.565,.186,.186)],[gold,iron,leather,blue,gold],12,False)
for i in range(14):
 z=-.421+i*.079
 band(k,0,0,z,.078,.078,.017,blue if i%4 else gold)
for i in range(4):
 T=M.Rotation(pi*i/2,4,'Z')
 spear(k,(0,-.071,1.448),(0,-.083,.682),.059,.045,steel)
 bar(k,(0,-.101,.866),(0,-.116,1.338),.011,jade)
T=M.Identity(4)
k='Bell'
loft(k,0,0,[(1.34,.082,.082),(1.475,.264,.264),(1.594,.336,.336),(1.706,.271,.271),(1.781,.16,.16)],[blue,gold,steel,iron],8,False)
loft(k,0,0,[(2.308,.183,.183),(2.373,.361,.361),(2.498,.386,.386),(2.547,.266,.266),(2.59,.121,.121)],[gold,blue,iron,gold],8,False)
bead(k,0,0,2.043,.24,jade,.24,.318,24)
for i in range(4):
 T=M.Rotation(pi*i/2,4,'Z')
 halo(k,(0,-.262,2.057),.181,.027,blue,32)
 for j in (-1,1):
  # Overlapping stepped cheeks, two reliefs and a raised striking edge on each jaw.
  outline=[(.161,1.521),(.36,1.475),(.482,1.638),(.422,1.87),(.39,2.087),(.517,2.421),(.452,2.563),(.229,2.481),(.222,2.31),(.284,2.086),(.251,1.84)]
  pts=[(j*x,-x*.73-.028,z) for x,z in outline]
  plate(k,pts,steel,gold,.055)
  spear(k,(j*.414,-.376,2.449),(j*.314,-.324,1.803),.073,.068,blue,edge)
  spear(k,(j*.437,-.353,1.63),(j*.316,-.332,1.916),.066,.046,iron)
  for z in (1.61,2.439):bead(k,j*.43,-.394,z,.033,edge)
 T=M.Rotation(pi*i/2+pi/4,4,'Z')
 loft(k,0,0,[(1.469,.079,.091,0,-.39),(1.601,.133,.123,0,-.506),(1.908,.092,.076,0,-.417),(2.099,.086,.083,0,-.418),(2.416,.143,.122,0,-.524),(2.56,.102,.079,0,-.478)],[gold,blue,steel,blue,iron],8,False)
 diamond(k,0,-.551,2.278,.091,.204,gold)
 diamond(k,0,-.599,2.278,.049,.134,soul)
T=M.Identity(4)

# Hooked corner teeth, vented outer rails and split core.
for i in range(4):
 T=M.Rotation(pi*i/2+pi/4,4,'Z')
 for j in range(3):
  z=1.822+j*.119
  plate(k,[(-.091,-.529,z+.06),(0,-.586,z-.056),(.091,-.529,z+.06),(0,-.512,z+.166)],steel,iron)
 spear(k,(0,-.52,2.328),(0,-.624,2.723),.106,.082,iron,gold)
 spear(k,(0,-.507,1.688),(0,-.531,1.307),.092,.075,steel,edge)
 for z in [1.661,2.416]:
  bead(k,0,-.636,z,.044,gold)
 T=M.Rotation(pi*i/2,4,'Z')
 for j in (-1,1):
  bar(k,(j*.19,-.319,1.641),(j*.21,-.362,1.953),.034,iron,.013)
  bar(k,(j*.216,-.352,2.216),(j*.179,-.331,2.437),.024,edge,.049)
  pipe(k,[(j*.237,-.342,2.38),(j*.325,-.348,2.464),(j*.401,-.415,2.422)],.016,gold)
 halo(k,(0,-.299,2.061),.229,.013,gold,32)
 diamond(k,0,-.309,2.064,.073,.164,soul)
 diamond(k,0,-.348,2.064,.021,.089,black)
T=M.Identity(4)
loft(k,0,0,[(2.525,.162,.162),(2.631,.117,.117),(2.808,.007,.007)],[gold,iron],8,False)

