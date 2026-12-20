# Limb overlays, assembled in bind space. Keep the joints free of rigid bridges.
def warden_limb(side):
    suffix=str(side)
    fore='Elbow'+suffix
    hand='Hand'+suffix
    shin='Knee'+suffix
    foot='Foot'+suffix
    toe='Toe'+suffix
    def at(p):
        return (side*p[0],p[1],p[2])
    def shell(joint,points,metal=steel,lip=iron,ridge=.03):
        plate(joint,[at(p) for p in points],metal,lip,ridge)
    def quill(joint,start,tip,w,d,metal=blue):
        spear(joint,at(start),at(tip),w,d,metal,gold)
    # Scutes over the outside of the forearm and a hooked elbow guard.
    for i in range(3):
        z=1.659+.118*i
        w=.816+.041*i
        shell(fore,[(.605,-.135,z+.022),(.742,-.144,z-.028),
                    (w,-.079,z+.058),(w+.046,.012,z+.221),
                    (.755,-.137,z+.162),(.579,-.163,z+.137)],
              steel if i!=1 else blue,gold if i==2 else iron,.038)
        quill(fore,(.748,-.144,z+.055),(w+.043,-.014,z+.203),.031,.023,iron)
    quill(fore,(.771,-.041,2.037),(.966,.069,2.347),.082,.061)
    shell(fore,[(.536,-.145,2.044),(.604,-.193,2.145),(.748,-.17,2.106),
                (.766,-.152,1.922),(.649,-.155,1.658),(.528,-.149,1.86)],blue,gold,.064)
    quill(fore,(.646,-.227,2.092),(.642,-.169,1.708),.072,.04,steel)
    diamond(fore,side*.645,-.251,2.006,.034,.087,jade)
    diamond(fore,side*.645,-.266,2.017,.012,.052,soul)
    for x in (.569,.723):
        bead(fore,side*x,-.203,2.053,.012,edge,n=7)
    # A narrow raised bridge on each proximal segment, independent of the palm.
    for j in range(5):
        joint='Digit'+suffix+'_'+str(j)
        z=1.5+.049*j
        x=.725 if j!=4 else .554
        shell(joint,[(x-.04,-.112,z),(x-.011,-.127,z-.021),
                     (x+.03,-.108,z-.015),(x+.047,-.072,z),
                     (x+.015,-.109,z+.019),(x-.014,-.128,z+.02)],
              iron,gold if j in (0,4) else steel,.014)
    # Lateral knee deflectors sit outside the articulation envelope.
    shell(shin,[(.334,-.227,.959),(.406,-.153,.822),(.493,-.03,.976),
                (.547,.028,1.163),(.381,-.111,1.077)],steel,gold,.036)
    quill(shin,(.424,-.147,.954),(.542,-.017,1.16),.049,.026,iron)
    shell(shin,[(.103,-.235,1.024),(.275,-.337,.798),(.447,-.237,1.022),
                (.276,-.29,1.161)],blue,iron,.052)
    diamond(shin,.275*side,-.352,.997,.067,.13,steel,gold)
    diamond(shin,.275*side,-.384,1.007,.022,.069,jade)
    for i in range(2):
        z=.394+.165*i
        shell(shin,[(.297,-.196,z),(.43,-.129,z+.081),(.507,-.029,z+.29),
                    (.392,-.154,z+.212),(.289,-.228,z+.163)],steel,iron,.023)
    shell(shin,[(.151,-.171,.812),(.275,-.19,.241),(.407,-.164,.817),
                (.275,-.264,.915)],steel,gold,.042)
    quill(shin,(.275,-.263,.796),(.275,-.209,.291),.047,.035,blue)
    quill(shin,(.275,-.286,.785),(.275,-.252,.549),.018,.012,jade)
    # Fluted sabaton lames. A separate flattened toe cap preserves the sole plane.
    for i in range(3):
        y=-.105-.085*i
        z=.267-.031*i
        shell(foot,[(.117,y,z-.111),(.275,y-.108,z-.014),(.433,y,z-.111),
                    (.405,y+.066,z-.052),(.275,y+.047,z+.022),(.145,y+.066,z-.052)],
              steel,iron if i!=0 else gold,.028)
    loft(toe,.275*side,-.367,[(.023,.147,.108),(.042,.154,.117),
                              (.092,.156,.118),(.132,.129,.099),(.165,.043,.069)],
         [black,blue,iron,steel],12,False)
    quill(toe,(.275,-.394,.168),(.275,-.49,.063),.042,.017,iron)
    bead(foot,.425*side,-.048,.147,.049,gold,.056,.056)
    bead(foot,.448*side,-.049,.146,.036,blue,.038,.038)
for limb_side in (-1,1):
    warden_limb(limb_side)
