 # Raked guard ridges with a split outer profile, clear the shaft on the loaded side.
 loft(guard,x,0,[(2.463,.231,.258),(2.66,.349,.321),(2.799,.384,.35),(2.881,.29,.26),(2.937,.19,.204)],blue,24,False)
 for j in range(3):
  z=2.436+.149*j;w=.947+j*.099
  plate(guard,mirror([(.481,-.297,z+.156),(.602,-.399,z-.02),(.807,-.376,z-.097),(w,-.169,z+.003),(w+.066,-.084,z+.24),(.742,-.327,z+.264)]),steel,iron if j<2 else gold,.058)
  spear(guard,(side*.768,-.369,z+.016),(side*(w+.074),-.102,z+.235),.066,.042,blue)
 for j in range(3):
  t=.192*j
  spear(guard,(side*(.567+t*.732),-.045+t,2.813),(side*(.773+.245*j),-.09+t*1.51,3.088+.104*j),.128,.104,steel,edge)
  spear(guard,(side*(.593+t*.732),-.106+t,2.847),(side*(.761+.199*j),-.178+t*1.51,3.026+.095*j),.046,.026,jade)
 plate(guard,mirror([(.387,-.31,2.861),(.53,-.401,2.629),(.762,-.467,2.56),(.925,-.374,2.856),(.822,-.272,3.023),(.58,-.284,2.97)]),blue,gold,.068)
 diamond(guard,x*1.08,-.474,2.808,.101,.158,gold,edge)
 diamond(guard,x*1.08,-.521,2.808,.062,.112,jade)
 diamond(guard,x*1.08,-.552,2.808,.023,.072,soul)

