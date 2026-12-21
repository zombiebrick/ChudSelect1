# Alley Cat. Units are metres, Z up. These surfaces share the single skinned body.
def alley_limbs():
    # 1. Underslung waistband supporting overlong cutoffs
    hull('Hip',[(.442,0,0,.16,.15),(.51,0,.012,.327,.219),
                (.588,0,.015,.36,.261),(.685,0,0,.353,.258),(.719,0,0,.32,.239)],12,24)
    hull('Hip',[(.592,0,0,.361,.264),(.603,0,0,.374,.28),(.665,0,0,.373,.276),
                (.681,0,0,.362,.26)],15,26)
    for s,side in [(-1,'R'),(1,'L')]:
        thigh,shin,shoe,arm,palm=[key+side for key in ('Leg','Knee','Foot','Elbow','Hand')]
        def P(x,y,z):return (s*x,y,z)
        def profile(k,rows,tile,res=16,shape=None):
            hull(k,[(z,s*x,y,w,d) for z,x,y,w,d in rows],tile,res,shape)
        # 2. Ragged rolled hem. Lower the outside edge, exposing the patella.
        def hem(p,a,j):
            x,y,z=p
            return x,y,z+(1-j/6)**2*(.017*sin(6*a+s)+.016*cos(11*a)-.036*sin(a)-s*.021*cos(a))
        profile(thigh,[(.414,.197,0,.124,.145),(.395,.197,0,.175,.185),
                       (.423,.198,0,.176,.19),(.443,.198,0,.157,.176),(.481,.197,0,.178,.193),
                       (.551,.173,.005,.18,.23),(.64,.174,0,.166,.2)],12,24,hem)
        profile(thigh,[(.401,.197,0,.175,.19),(.409,.197,0,.183,.196),(.43,.197,0,.177,.19)],15,24,hem)
        # Turn the outer cuff down into overlapping, uneven frayed points.
        for j in range(5):
            a=-1.42+j*.45
            x,y=.197+.176*cos(a),.195*sin(a)
            end=.363+.028*sin(9*a+s)
            cord(thigh,[P(x,y,.452),P(x+.009,y-.01,.41),P(x-.009,y-.004,end)],
                 [.028,.019,.001],12 if j%2==0 else 15,6,.33)
        # 3. Exposed knee and shin taper into a bulky padded collar
        profile(thigh,[(.289,.212,-.04,.069,.086),(.334,.21,-.05,.119,.124),
                       (.396,.207,-.036,.124,.148),(.472,.201,-.007,.127,.138),
                       (.549,.19,0,.115,.139)],0)
        profile(shin,[(.125,.212,0,.072,.075),(.224,.212,-.01,.094,.116),
                      (.31,.209,-.039,.114,.12),(.373,.208,-.045,.118,.134),
                      (.404,.206,-.033,.106,.11)],1)
        orb(shin,P(.209,-.157,.349),(.074,.035,.063),13,12)
        cord(shin,[P(.167,-.18,.346),P(.184,-.192,.357),P(.203,-.193,.352),
                   P(.222,-.193,.372),P(.257,-.18,.363)],[.002,.009,.012,.007,.001],5,6)
        # 4. Crossed linen bindings in two opposing planes
        for direction in (-1,1):
            def wrap(p,a,j):
                x,y,z=p
                return x,y,z+.031*direction*cos(a)+.005*sin(6*a+j*.8)
            radius=.112+.006*direction
            profile(shin,[(.229,.21,-.023,radius,.121),(.238,.21,-.023,radius+.006,.129),
                          (.284,.21,-.031,radius+.01,.135),(.292,.21,-.031,radius,.13)],7,16,wrap)
        for j in range(2):
            cord(shin,[P(.312,-.112,.316),P(.331,-.128,.294),P(.35,-.155,.258+j*.019),
                       P(.381-j*.026,-.126,.207+j*.022)],[.022,.018,.013,.002],7,5,.33)
        # 5. Curved sole, spring toe, scuffed lip and two layers of vulcanised rubber.
        def sole(p,a,j):
            x,y,z=p
            front=max(0,-sin(a))
            return (x+s*.021*front**2,y,z+.023*front**8+.008*max(0,sin(a))**6)
        profile(shoe,[(.001,.211,-.083,.001,.001),(.001,.211,-.083,.155,.243),
                      (.009,.211,-.083,.17,.256),(.032,.211,-.083,.175,.256)],15,22,sole)
        profile(shoe,[(.028,.211,-.083,.174,.257),(.039,.211,-.083,.177,.262),
                      (.074,.211,-.083,.174,.257),(.082,.211,-.083,.159,.238)],7,22,sole)
        # Moulded lower rim with square-edged tread blocks and a foxing stripe.
        for j in range(18):
            a=tau*j/18
            pad=[]
            for z,r in [(.003,.985),(.012,1.038),(.036,1.02)]:
                pad.append([sole((s*.211+.173*r*cos(t),-.083+.259*r*sin(t),z),t,0)
                            for t in [a-.13,a+.13]])
            grid(shoe,pad,7 if j%3 else 15,False)
        cord(shoe,[sole((s*.211+.176*cos(a),-.083+.261*sin(a),.066),a,0)
                   for a in (tau*i/26 for i in range(27))],.004,15,5)
        # 6. Purple high-top with toe cap, raised heel and tongue
        profile(shoe,[(.063,.211,-.083,.162,.248),(.109,.211,-.079,.157,.238),
                      (.142,.211,-.057,.148,.209),(.156,.211,-.01,.136,.167),
                      (.19,.211,-.003,.126,.148),(.226,.211,0,.116,.136)],10,22,sole)
        profile(shoe,[(.173,.211,0,.121,.14),(.206,.211,0,.141,.157),
                      (.241,.211,0,.133,.149),(.246,.211,0,.101,.122)],15,18)
        orb(shoe,P(.229,-.239,.112),(.147,.106,.055),7,16)
        # Arched seam between the painted shell toe and the tongue.
        cord(shoe,[P(.229+.14*cos(t),-.25-.026*sin(t),.109+.052*sin(t))
                   for t in (pi*j/14 for j in range(15))],.006,15,5)
        for j in range(3):
            cord(shoe,[P(.182+.032*j,-.338,.094),P(.189+.031*j,-.344,.114),
                       P(.197+.031*j,-.329,.135)],[.001,.004,.001],15,4)
        # Heel pull tab and a pair of thick canvas side panels.
        cord(shoe,[P(.21,.135,.172),P(.21,.178,.231),P(.21,.172,.26),
                   P(.21,.127,.251),P(.21,.119,.212)],.026,10,6,.4)
        for d in (-1,1):
            cord(shoe,[P(.215+d*.114,-.204,.105),P(.213+d*.142,-.142,.137),
                       P(.212+d*.144,-.045,.119),P(.213+d*.135,.004,.152),
                       P(.21+d*.107,.097,.176)],[.012,.022,.019,.022,.01],11,6,.55)
        cord(shoe,[P(.233,-.25,.158),P(.218,-.161,.193),P(.212,-.153,.248),P(.21,-.149,.267)],
             [.084,.087,.083,.055],10,12,.33)
        # 7. Real overlapping laces and a loose bow
        for i in range(3):
            y=-.241+.028*i
            z=.167+.018*i
            for d in (-1,1):
                cord(shoe,[P(.223+d*.099,y,z-.029),P(.22+d*.051,y-.017,z+.004),
                           P(.219-d*.04,y+.002,z+.015),P(.214-d*.101,y+.024,z-.009)],.013,7,6)
                orb(shoe,P(.223+d*.099,y,z-.029),(.019,.014,.017),9,7,4)
        for d in (-1,1):
            cord(shoe,[P(.218,-.198,.212),P(.217+d*.089,-.219,.237),P(.218+d*.115,-.235,.212),
                       P(.214+d*.092,-.244,.192),P(.217,-.201,.215),P(.221+d*.049,-.252,.198),
                       P(.217+d*.094,-.268,.154)],.011,7,6)
        # Rotate about each ankle. Preserve ground contact through vertical scaling.
        angle=s*.245
        for v in mesh[shoe][0]:
            x,y,z=v
            v.x=1.1*(x*cos(angle)-y*sin(angle))
            v.y=1.1*(x*sin(angle)+y*cos(angle))
            v.z=(z+points[shoe].z)*1.085-points[shoe].z
        # 8. Forearm muscle volume, wrist and metacarpal arch.
        profile(arm,[(.604,.56,-.102,.063,.063),(.655,.558,-.094,.074,.08),
                     (.722,.554,-.061,.089,.103),(.788,.551,-.044,.103,.112),
                     (.842,.544,-.014,.107,.113),(.921,.501,-.007,.086,.088)],0,18)
        profile(palm,[(.514,.56,-.114,.061,.047),(.54,.56,-.114,.093,.064),
                      (.584,.56,-.103,.092,.073),(.616,.56,-.092,.078,.069),
                      (.657,.56,-.085,.067,.06)],1)
        # 9. Four distinct knuckles and tapered individually curved fingers
        for j in range(4):
            x=.487+j*.048
            low=[.445,.429,.438,.463][j]
            cord(palm,[P(x,-.105,.565),P(x,-.126,.531),P(x+.003*(j-2),-.147,low+.037),
                       P(x+.003*(j-2),-.138,low+.006),P(x,-.108,low),P(x,-.091,low+.015)],
                 [.026,.029,.024,.023,.018,.003],1,9)
            orb(palm,P(x,-.151,.522),(.021,.011,.021),13,7,4)
        cord(palm,[P(.518,-.105,.604),P(.49,-.134,.579),P(.46,-.153,.551),
                   P(.445,-.177,.52),P(.452,-.178,.506)], [.037,.041,.031,.023,.006],0,10)
    # 10. Brass cap, hanging loop, green brine and enamel kitty medallion
    arc('Jar',(.275,-.319,.626),(.024,.038),(0,tau),.009,9,12)
    hull('Jar',[(.435,.275,-.334,.003,.003),(.438,.275,-.334,.053,.053),
                (.451,.275,-.334,.067,.067),(.546,.275,-.334,.067,.067),
                (.57,.275,-.334,.052,.052),(.585,.275,-.334,.048,.048)],14,16)
    hull('Jar',[(.57,.275,-.334,.05,.05),(.575,.275,-.334,.06,.06),
                (.595,.275,-.334,.06,.06),(.601,.275,-.334,.002,.002)],9,16)
    orb('Jar',(.275,-.396,.532),(.042,.009,.026),11,10,5)
    for dx in (-.018,.018):
        orb('Jar',(.275+dx,-.403,.535),(.005,.005,.008),4,6,4)
alley_limbs()
