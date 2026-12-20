# Faulted slate spires and deep sea stacks, grouped by azimuth.
for i in range(48):
    a=tau*i/48
    x,y,_=polar(a,rand(62,88),0)
    h=rand(6,27)
    for j in range(4):
        u=x+rand(-9,9); v=y+rand(-8,8)
        r=rand(2,6); H=h*rand(.46,1.25)
        rows=[]
        profile=[(-3,1.3),(.17*H,1.1),(.73*H,.86),(.94*H,.68),(H,.32)]
        for height,scale in profile:
            row=[]
            for k in range(7):
                t=tau*k/7
                radius=r*scale*rand(.83,1.1)
                row.append((u+cos(t)*radius+height*.23,v-sin(t)*radius,height+rand(-1,1)*min(.68,.022*H)))
            rows.append(row)
        loft(rows,[pick(['364451','394952','465457','485456']) for k in range(7)])
    if i%6==5: finish('Reef%02d'%(i//6))
# Riveted, double-sided practice shield on a turned iron pedestal.
turned(0,0,[(-1,.72,deep),(-.94,.76,blue),(-.9,.73,gold),(-.87,.68,blue),
    (-.81,.39,deep),(-.72,.25,gold),(-.65,.22,blue),(-.06,.135,blue)],24)
start=len(V)
turned(0,0,[(-.185,.04,gold),(-.166,.11,'aa482b'),(-.141,.27,blue),
    (-.133,.32,gold),(-.13,.34,'713731'),(-.115,.56,blue),(-.115,.61,deep),
    (-.1,.63,gold),(-.125,.66,blue),(-.122,.77,gold),(-.07,.805,deep),
    (.07,.805,gold),(.122,.77,blue),(.125,.66,gold),(.1,.63,deep),
    (.115,.61,blue),(.115,.56,'713731'),(.13,.34,gold),(.133,.32,blue),
    (.141,.27,'aa482b'),(.166,.11,gold),(.185,.04,gold)],40)
for j in range(12):
    x,y,z=polar(j*tau/12,.713,-.145)
    post(x,y,z,.034,.29,gold,6)
for k in range(start,len(V)):
    x,y,z=V[k]
    V[k]=(x,-z,y+.35)
finish('Effigy')
