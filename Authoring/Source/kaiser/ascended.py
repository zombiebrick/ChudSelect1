if mog:
 k='Eclipse';center=V((0,.767,2.91))
 for radius,r,c in [(1.018,.014,fire),(1.068,.032,edge),(1.125,.044,blue),(1.163,.019,gold),(1.214,.008,soul)]:halo(k,center,radius,r,c,96)
 for i in range(48):
  t=i*pi/24;v=X*sin(t)+Z*cos(t);u=Z*sin(t)-X*cos(t)
  p=center+v*1.124
  for sign in (-1,1):
   q=p+Y*.048*sign
   bar(k,q-u*.031-v*.031,q+v*.031,.009,edge)
   if not i%2:bar(k,q+v*.031,q+u*.031-v*.031,.009,edge)
  if i%3==0:
   length=.42 if i%12==0 else .239 if i%6==0 else .134
   spear(k,p,p+v*length,.054,.041,gold,iron)
   bead(k,*p,.045,soul)
  else:bar(k,p+v*.037,p+v*.143,.019,edge,.001)
 for i in [-1,1]:
  for j in range(5):
   k='Mantle'+str(i)
   base=V((.32*i,.292,2.594-j*.093))
   end=V((i*(1.58+.086*j),.449,3.757-.481*j-(.395-.086*j if i<0 else 0)))
   v=end-base;u=V((v.z,0,-v.x)).normalized()
   rows=[]
   for f,w in [(0,.053),(.29,.169),(.486,.189),(.531,.193),(.693,.136),(.762,.14),(.84,.103),(.994,.004)]:
    p=base+f*v-Z*.30*sin(f*pi)
    rows.append([p+w*(u*cos(t*pi/4)+Y*.65*sin(t*pi/4)) for t in range(8)])
   rings(k,rows,[blue,steel,gold,blue,gold,iron,edge],False)
   for sg in [-1,1]:
    p=base-Y*.127*sg
    pipe(k,[p+v*f-Z*.30*sin(f*pi) for f in (.28,.41,.54,.66,.78)],.013,soul)
    spear(k,p+v*.45-Z*.29,p+v*.81-Z*.289+u*.085,.067,.038,steel,gold)
  k='Infernal'+str(i)
  rows=[]
  for x,y,z,w in [(.148,.01,3.34,.092),(.224,.051,3.446,.11),(.264,.051,3.494,.104),(.336,.102,3.592,.071),(.355,.128,3.729,.052),(.323,.186,3.91,.001)]:
   rows.append([(x*i+w*cos(t*pi/6),y+w*sin(t*pi/6),z) for t in range(12)])
  rings(k,rows,[blue,gold,steel,iron,edge],False)


