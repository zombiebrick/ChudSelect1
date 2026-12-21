# Alley Cat garment. Units in metres. Coordinates are bind-space before skinning.
def hoodie():
    cloth,lining,edge,thread=10,3,15,9
    # 1. Deep cowl with a rolled lip, gently peaked forehead and tucked chin folds.
    # Start behind the face, turn through the lining, then over the outside.
    profiles=[
        (-.105,.317,.335),(-.31,.375,.359),(-.428,.399,.367),
        (-.49,.416,.383),(-.504,.439,.408),(-.474,.46,.423),
        (-.416,.477,.429),(-.383,.465,.417),(-.312,.50,.444),
        (-.19,.536,.458),(-.04,.528,.46),(.052,.503,.435),
        (.153,.478,.419),(.251,.412,.36),(.32,.324,.285),
        (.365,.209,.19),(.389,.105,.093),(.397,.001,.001)]
    def ring(i,a):
        y,rx,rz=profiles[i]
        u,v=cos(a),sin(a)
        e=1.0 if i<=9 else min(1,rx*2.4)
        dr=e*(.014*sin(4*a+y*9)+.012*cos(5*a-y*4)+.006*sin(9*a+y*3))
        fold=e*max(0,-v)*sin(a*12+y*25)
        x=(rx+dr+.012*fold)*u*(1-.075*v)
        z=1.655+(rz+dr)*v+.026*max(0,v)**8*e+.023*fold
        return (x,y+e*(.06*u*u-.023*v+.013*sin(3*a)),z)
    N=44
    rows=[[ring(j,tau*i/N) for i in range(N)] for j in range(len(profiles))]
    # Inside backing is visible beyond the temples and under the mobile jaw.
    # Its surface faces the player, preventing a view through the cowl.
    inner=[[(x*.997,y-.002,z) for x,y,z in rows[0]]]
    for r in (.92,.62,.34,.002):
        inner.append([(.32*r*cos(tau*i/N),-.104+.095*(1-r),1.655+.343*r*sin(tau*i/N)) for i in range(N)])
    grid('Head',inner,4,True)
    grid('Head',rows[:4],lining,True,True)
    # Unwrap the entire outside as a disk. Duplicate loop vertices use
    # identical polar UVs on both sides of the old horizontal seam.
    vs,fs,ts=mesh['Head']
    base,first,begin=len(vs),len(fs),len(ts)
    grid('Head',rows[3:],cloth,True,True)
    radii=(492,480,466,448,433,407,372,334,305,266,222,169,111,55,.55)
    assert len(radii)==len(rows)-3
    for k,vi in enumerate(index for face in fs[first:] for index in face):
        band,q=divmod(vi-base,N)
        angle=tau*q/N
        r=radii[band]
        # The second UDIM is already mapped to the packed albedo by paint_uv.
        ts[begin+k]=(1+(1536-r*cos(angle))/2048,1-(512-r*sin(angle))/2048)

    # 2. Worn bindings and topstitch on the boned edge, across the crown and back.
    def loop(n,row,r,c,steps=6):
        cord(n,row+[row[0]],r,c,steps)
    loop('Head',rows[4],.014,edge)
    loop('Head',rows[5],.005,thread,5)
    # Keep the short crown darts above the print. A slender stitched rim
    # catches light when one ear bobs or the player looks down.
    cord('Head',[ring(i,pi/2) for i in range(5,14)],.006,edge,5)
    for i in range(1,21,2):
        angle=i*pi/22
        cord('Head',[ring(5,angle-.033),ring(5,angle+.033)],.006,7,4)
    # 3. Soft crescent fold over the forehead. Only the secondary crest floats.
    crest=[ring(6,.48+i*.109) for i in range(21)]
    cord('Bangs',crest,[.012+.027*sin(pi*i/20) for i in range(21)],cloth,8,.75)
    # 4. Open jacket wraps the curved trunk. Bellow folds are deepest at the hip.
    sections=[(.536,.453,.345),(.549,.473,.37),(.614,.46,.356),
              (.641,.454,.348),(.668,.503,.371),(.733,.516,.375),
              (.822,.496,.359),(.858,.498,.366),(.912,.47,.36),
              (.964,.458,.348),(1.004,.466,.358),(1.057,.455,.343),
              (1.107,.463,.339),(1.18,.484,.332),(1.235,.473,.33),
              (1.29,.418,.318),(1.322,.306,.256)]
    def jacket(j,t):
        z,w,d=sections[j]
        a=.795+.026*sin(z*9)
        theta=-pi/2+a+(tau-2*a)*t
        x,y=cos(theta),sin(theta)
        bias=(.021*sin(6*theta+z*10)+.01*sin(11*theta+z*21))*(.68+abs(y)*.32)
        return (x*(w+bias),y*(d+bias)+.024-.098*max(-y,0)**2,
                z+.021*sin(4*theta+z*7)+.023*sin(theta*2)+.029*y)
    coat=[[jacket(j,i/28) for i in range(29)] for j in range(len(sections))]
    grid('Chest',coat,cloth,False)
    # A half-rolled hood yoke drapes low over the shoulder blades. Vary the
    # thickness along each fold and gather the ends inside the shoulder seam.
    def cowl(t):
        u=2*t-1
        return (.466*u,.417-.237*u*u+.019*cos(10*t),
                1.04+.172*u*u+.036*sin(6*t+.4))
    roll=[cowl(i/24) for i in range(25)]
    cord('Chest',roll,[.04+.041*sin(pi*i/24) for i in range(25)],cloth,9)
    cord('Chest',[(x,y+.044,z+.1) for x,y,z in roll],
         [.018+.044*sin(pi*i/24) for i in range(25)],cloth,8)
    cord('Chest',[(x,y+.035+.032*sin(pi*i/24),z-.038) for i,(x,y,z) in enumerate(roll)],
         .009,edge,5)
    # Small, intermittent cream embroidery runs along the raised piping.
    for i in range(3,22,2):
        x,y,z=roll[i]
        cord('Chest',[(x-.011,y+.079,z-.042),(x+.012,y+.079,z-.03)],.005,7,4)
    # 5. Split and weight the rolled rear hem. Shorter in front to expose the belly.
    flap=[]
    for j in range(6):
        row=[]
        for i in range(21):
            a=-.17+(pi+.34)*i/20
            t=j/5
            wide=sin(i*pi/20)
            fray=(.056 if i in (3,14) else -.029 if i in (4,9,15) else 0)*(1-t)**5
            row.append(((.536-.108*t)*cos(a),(.443-.137*t)*sin(a)+.025+.023*sin(7*a-4*t),
                        .497+.344*t-.064*wide+.028*sin(5*a+t*6)+.014*sin(8*a-t*3)+fray))
        flap.append(row)
    grid('Cape',flap,cloth,False)
    grid('Cape',flap,lining,False,True)
    cord('Cape',flap[0],.022,edge,6)
    cord('Cape',flap[1],.008,thread,5)
    for i in (3,4,10,14,15):
        x,y,z=flap[0][i]
        cord('Cape',[(x,y,z),(x+.018,y+.013,z-.053),(x+.027,y,z-.065-.021*sin(i))],
             [.014,.008,.001],edge if i%2 else cloth,5)
    for a,side in [(-1,'R'),(1,'L')]:
        def p(x,y,z):return (a*x,y,z)
        # 6. Stuffed ears, folded roots and double stitched inner seams.
        ear='Ear'+side
        hull(ear,[(1.898,.268*a,-.165,.103,.098),(1.956,.291*a,-.18,.142,.128),
                  (2.028,.305*a,-.18,.143,.113),(2.091,.338*a,-.185,.117,.091),
                  (2.166,.375*a,-.18,.086,.071),(2.232,.411*a,-.167,.055,.041),
                  (2.285,.437*a,-.147,.026,.026),(2.296,.442*a,-.133,.003,.003)],cloth,16,
                  lambda q,b,j:(q[0],q[1]+.011*sin(3*b+j),q[2]+.01*cos(b*2)))
        cord(ear,[p(.188,-.21,1.972),p(.257,-.199,2.112),p(.386,-.185,2.249),
                  p(.44,-.154,2.289),p(.459,-.173,2.213),p(.46,-.205,2.097),p(.45,-.18,2.014)],
             [.005,.009,.009,.007,.009,.01,.006],edge,6)
        # 7. Quilt the sleeves into soft compression folds at the elbow.
        arm='Arm'+side
        # Sleeve lining curls inward to meet the forearm in the raised paw pose.
        sleeve=[(.857,.55,0,.002,.002),(.847,.55,0,.081,.085),(.779,.545,-.004,.124,.129),(.756,.545,-.004,.129,.132),(.775,.546,-.009,.158,.17),
                (.801,.546,-.016,.174,.181),(.84,.548,-.018,.17,.183),
                (.858,.548,-.012,.166,.175),(.88,.54,-.018,.195,.199),
                (.927,.533,-.011,.205,.21),(.952,.523,-.018,.184,.194),
                (.993,.511,-.011,.215,.223),(1.039,.492,.005,.201,.197),
                (1.069,.478,.003,.192,.198),(1.114,.466,.003,.218,.222),
                (1.173,.448,-.006,.199,.213),(1.225,.41,.006,.157,.181),
                (1.258,.383,.006,.097,.116),(1.265,.365,.009,.012,.022)]
        hull(arm,[(z,x*a,y,rx,ry) for z,x,y,rx,ry in sleeve],cloth,20,
             lambda q,b,j:(q[0]+.012*sin(4*b+j*.6),q[1]+.012*cos(3*b+j*.6),
                           q[2]+.039*cos(b+j*.26)+.012*sin(3*b+j*.31)))
        arc(arm,p(.546,-.009,.785),(.157,.173),(0,tau),.017,edge,18,'xy')
        # Inside-out sleeve edge with a pale torn lining, thread and rolled fold.
        cuff=[p(.546+.169*cos(u),-.009+.187*sin(u),.782+.026*cos(u+.3)+.022*sin(6*u))
              for u in (tau*i/18 for i in range(18))]
        loop(arm,cuff,.016,15,5)
        loop(arm,[(x,y,z+.023) for x,y,z in cuff],.009,7,5)
        for i in (0,3,14):
            x,y,z=cuff[i]
            cord(arm,[(x,y,z),(x+.012*a,y-.012,z-.036),(x+.002*a,y-.009,z-.062)],
                 [.022,.012,.001],edge,5,.55)
        # Raglan seam from the rear neck across the round cap of the sleeve.
        cord(arm,[p(.303,.162,1.242),p(.426,.176,1.203),p(.523,.221,1.125),
                  p(.631,.171,1.047),p(.693,.102,1.009),p(.707,.017,.961)],
             [.005,.012,.014,.012,.01,.004],edge,5)
        # 8. Folded facing, exposed zipper on old brown tape with brass teeth.
        lip=[r[0 if a==1 else -1] for r in coat]
        cord('Chest',lip,.033,edge,7,.86)
        zipline=[(x-.018*a,y-.023,z) for x,y,z in lip]
        cord('Chest',zipline,.011,thread,5)
        for i in range(0,14,1):
            x,y,z=zipline[i]
            cord('Chest',[(x-.013*a,y,z),(x+.022*a,y-.01,z+.004)],.009,thread,4)
        # Oversized brass slider and rectangular pull, latched to the tape.
        x,y,z=zipline[2 if a==-1 else 1]
        orb('Chest',(x,y-.025,z),(.028,.02,.026),thread,7,4)
        loop('Chest',[(x-.017,y-.033,z-.01),(x+.017,y-.033,z-.01),
                      (x+.024,y-.054,z-.069),(x-.017,y-.054,z-.074)],.009,thread,5)
        # 9. Patch pockets fold into the side seams.
        pouch=[]
        for j in range(5):
            t=j/4
            pouch.append([p(.346+.148*i/6,-.337+.165*(i/6)**2-.026*sin(t*pi),
                            .561+.206*t+.042*(i/6)*(1+t)) for i in range(7)])
        # Register only the pocket panels to the painted badges. The rest
        # of the jacket keeps the fleece tile even when the fabric stretches.
        badge=(2214,1543,2136,1625) if a<0 else (2501,1559,2548,1631)
        grid('Chest',pouch,badge,False,a<0)
        # Close the bag into the coat so that side cameras see a lining.
        grid('Chest',[[(x*.84,y+.075,z+.004) for x,y,z in row]
                      for row in pouch],lining,False,a>0)
        for q in (0,-1):
            seam=[r[q] for r in pouch]
            grid('Chest',[seam,[(x*.84,y+.075,z+.004) for x,y,z in seam]],
                 cloth,False,(q==0)==(a>0))

        cord('Chest',pouch[4],.019,edge,6)
        cord('Chest',pouch[0],.016,cloth,5)
        for r in (pouch[0],pouch[-1]):
            x,y,z=r[1]
            orb('Chest',(x,y-.018,z),(.011,.009,.011),thread,6,4)
        cord('Chest',[r[-1] for r in pouch],.009,edge,5)
        # 10. Braided pull cords with brass eyelets and knotted leather aglets.
        start=p(.309,-.399,1.302)
        arc('Chest',start,(.026,.026),(0,tau),.009,thread,12)
        end=.923+.052*a
        cord('Scarf',[start,p(.316,-.431,1.273),p(.309,-.452,1.23),p(.342,-.448,1.127),
                      p(.351,-.43,end+.062),p(.339,-.438,end)],
             [.014,.018,.015,.015,.016,.015],edge,7)
        orb('Scarf',p(.339,-.438,end),(.024,.022,.028),edge,8,5)
        cord('Scarf',[p(.339,-.438,end),p(.333,-.44,end-.059)],.016,thread,6)
hoodie()
