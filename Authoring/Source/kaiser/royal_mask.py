# Ascension regalia only. Visor remains an unweighted channel for old clips.
surface=.86
if mog:
 center=V((0,.785,2.921));k='Eclipse'
 for r,w,c in [(1.054,.012,edge),(1.097,.031,gold),(1.15,.014,edge),(1.203,.008,gold)]:
  halo(k,center,r,w,c,80)
 for j in range(48):
  a=j*pi/24;v=X*sin(a)+Z*cos(a)
  bar(k,center+v*1.08,center+v*(1.562 if j%12==0 else 1.362 if j%3==0 else 1.236),.031,gold,.001,8)
  stud(k,center+v*1.103-Y*.026,.019,edge)
 for side in (-1,1):
  k='Infernal'+str(side)
  tube(k,[(side*.178,0,3.192),(side*.307,.024,3.351),(side*.367,.04,3.522),(side*.335,.096,3.708)],[.079,.073,.044,.001],gold,16)
  k='Mantle'+str(side)
  for j in range(5):
   u=V((.876+j*.075,0,.92-.299*j));o=V((.451,.381,2.617-.105*j))
   pts=[o+u*t-Z*.297*sin(t*pi) for t in np.linspace(0,1,9)]
   for p in pts:p.x*=side
   tube(k,pts,[.094,.129,.147,.149,.138,.116,.088,.049,.002],[blue,steel,steel,gold,steel,iron,gold,edge],10)
