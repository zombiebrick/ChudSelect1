"""Local Z runs from the turned counterweight to the crown of the forged head."""
def make_royal_maul():
    def mix(a,b,t):
        return tuple(x+(y-x)*t for x,y in zip(a,b))

    # Gunmetal, dark rolled leather, and brass confined to the owner's end.
    patina=mix(steel,leather,.26)
    oxide=mix(patina,black,.40)
    rubbed=mix(iron,patina,.29)
    bronze=mix(gold,leather,.48)
    gilt=mix(edge,gold,.48)
    leather_edge=mix(leather,gold,.15)

    def turn(k,profile,cols,n=28):
        loft(k,0,0,[(z,r,r) for z,r in profile],cols,n,True)

    k='Mace'
    # The grip continues under the socket. A spiralled seam shows how the
    # oxhide strips overlap without putting hard raised rings under a hand.
    turn(k,[(-1.526,.052),(-1.45,.060),(-.82,.059),(.47,.059),(.669,.061),(1.415,.080)],leather,16)
    turns=28
    rows=[]
    for j in range(turns*14+1):
        a=j*2*pi/14
        z=-1.469+j*(1.993/(turns*14))
        rows.append([(.0606*cos(a),.0606*sin(a),z+dz) for dz in (-.006,.002,.006)])
    for i,row in enumerate(rows):
        ids=[vertex(k,x) for x in row]
        if i:
            for j,c in enumerate((mix(leather,black,.68),leather_edge)):
                face([last[j],ids[j],ids[j+1],last[j+1]],c,True)
        last=ids

    # Dark faceted spine at the centre, tapered to a swelling steel socket.
    turn(k,[(-.915,.059),(-.88,.075),(-.84,.078),(-.827,.073),(-.405,.073),(-.38,.078),(-.358,.073),(-.344,.059)],
         [oxide,rubbed,patina,steel,rubbed,patina,oxide],8)
    turn(k,[(.51,.059),(.536,.073),(.553,.076),(.568,.068),(.965,.081),(1.095,.094),(1.147,.128),(1.183,.137),(1.203,.137),(1.227,.115),(1.35,.154),(1.391,.214),(1.511,.191)],
         [oxide,bronze,rubbed,steel,patina,steel,oxide,rubbed,oxide,steel,patina,oxide],16)
    # Inlaid langets and peened rivets tie the handle to the head.
    for i in range(4):
        a=pi/4+i*pi/2
        def at(z,r,u=0):
            return (r*cos(a)-u*sin(a),r*sin(a)+u*cos(a),z)
        rings(k,[[at(z,r+.006*cos(t*pi/3),w*sin(t*pi/3)) for t in range(6)]
                 for z,r,w in ((.631,.069,.002),(.753,.075,.024),(1.044,.092,.032),(1.147,.121,.041))],
              [patina,rubbed,steel],False)
        for z,r in ((.793,.081),(1.022,.096)):
            bead(k,*at(z,r),.011,bronze,n=6)

    # Pear-shaped counterweight with eight chased leaves and a dark central cut.
    turn(k,[(-1.82,.018),(-1.805,.046),(-1.759,.081),(-1.682,.138),(-1.636,.161),(-1.608,.161),(-1.596,.151),(-1.572,.14),(-1.529,.099),(-1.504,.083),(-1.492,.086),(-1.465,.085),(-1.451,.061)],
         [gilt,bronze,patina,patina,gold,oxide,bronze,steel,bronze,gilt,bronze,oxide],32)
    for i in range(8):
        a=i*pi/4
        seq=[(-1.785,.067,.002),(-1.751,.091,.023),(-1.7,.129,.034),(-1.658,.155,.022),(-1.635,.163,.003)]
        prev=None
        for z,r,w in seq:
            ids=[vertex(k,at(z,r+lift*w,w*x)) for x,lift in ((-1,-.03),(-.14,.18),(0,.05),(.14,.18),(1,-.03))]
            if prev:
                for j,c in enumerate((gold,oxide,bronze,gilt)):
                    face([prev[j],prev[j+1],ids[j+1],ids[j]],c)
            prev=ids
        bead(k,*at(-1.622,.16),.011,bronze,n=6)

    # Central forged billet cut into six long, heavy flanges. The wings sweep
    # into a forward tooth and a shorter rear hook. The edges are left broad
    # enough for the harder steel of the bevel to catch light at game scale.
    from random import Random
    rnd=Random(642)
    k='Bell'
    core=mix(steel,black,.30)
    slag=mix(steel,leather,.25)
    blade=mix(steel,iron,.20)
    grind=mix(steel,iron,.68)
    turn(k,[(1.369,.122),(1.408,.185),(1.467,.239),(1.53,.285),
            (1.998,.296),(2.149,.253),(2.206,.188),(2.239,.147)],
           [oxide,steel,core,slag,core,steel,oxide],12)
    # A single long square war pick drawn out of the cap, no finial.
    loft(k,0,0,[(2.172,.145,.145),(2.222,.147,.147),(2.258,.101,.101),
                (2.396,.009,.009)],[core,blade,rubbed],6,False)
    for wing in range(6):
        a=wing*pi/3+pi/12
        def pnt(r,w,z):
            return vertex(k,(r*cos(a)-w*sin(a),r*sin(a)+w*cos(a),z))
        # The edge is a continuous ridge. Interrupted bevels and staggered
        # hammer marks keep the tapered blades distinct from cast decoration.
        profile=[
          (1.332,.443,.191,.013), (1.490,.471,.198,.059),
          (1.548,.495,.198,.080), (1.622,.509,.200,.081),
          (1.708,.529,.205,.087), (1.789,.546,.205,.089),
          (1.888,.554,.206,.087), (1.951,.556,.206,.086),
          (2.027,.562,.205,.083), (2.113,.576,.198,.072),
          (2.181,.586,.211,.063), (2.241,.598,.308,.047),
          (2.295,.617,.421,.033), (2.367,.637,.621,.004)]
        nick=rnd.randrange(2,9)
        rows=[]
        for ii,(z,outer,inner,h) in enumerate(profile):
            if ii==0:inner=.436
            distance=.016 if ii==nick else rnd.uniform(-.003,.004)
            outer-=distance
            if ii in (0,len(profile)-1):
                row=[(inner,0),(inner+.001,-.002),(inner+.002,-.004),
                     (inner+.003,-.0044),(outer-.002,-.0025),(outer,0),
                     (outer-.002,.0025),(inner+.003,.0044),
                     (inner+.002,.004),(inner+.001,.002)]
            else:
                span=outer-inner
                row=[(inner,0),(inner+.061*span,-h*.84),
                     (inner+.28*span,-h),(inner+.56*span,-h*.91),
                     (inner+.853*span,-h*.55),(outer,0),
                     (inner+.853*span,h*.55),(inner+.56*span,h*.91),
                     (inner+.28*span,h),(inner+.061*span,h*.84)]
            ringslice=[]
            for j,(r,w) in enumerate(row):
                # Pull the inner heel up into the mounting socket.
                heel=(1-abs(5-j)/5)
                zz=z+(.113*(1-heel) if ii==0 else .033*(1-heel) if ii==1 else 0)
                if ii==0:r-=.292*(1-heel)
                ringslice.append(pnt(r,w,zz))
            rows.append(ringslice)
        face(rows[0][::-1],core)
        for ii,(prev,now) in enumerate(zip(rows,rows[1:])):
            for j,col in enumerate((oxide,core,slag,blade,grind,grind,blade,slag,core,oxide)):
                tone=rnd.uniform(.87,1.10)
                if ii==nick and j in (4,5):tone*=.53
                if ii==len(rows)-2:tone*=1.1
                face([prev[j],prev[(j+1)%10],now[(j+1)%10],now[j]],
                     tuple(v*tone for v in col),j in (0,1,2,7,8,9))
        face(rows[-1],rubbed)
        # The forged grooves between the flanges end in a short secondary fang.
        a+=pi/6
        seq=[]
        for z,r,h in [(1.48,.253,.031),(1.676,.292,.068),(1.883,.31,.066),
                      (2.013,.343,.047),(2.158,.431,.002)]:
            seq.append([pnt(r+h*cos(j*pi/3),h*sin(j*pi/3),z) for j in range(6)])
        face(seq[0][::-1],core)
        for prev,now in zip(seq,seq[1:]):
            for j in range(6):
                face([prev[j-1],prev[j],now[j],now[j-1]],blade if j in (0,1) else core)
        face(seq[-1],rubbed)

make_royal_maul()
