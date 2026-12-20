"""Blender -b --factory-startup --python-exit-code 1 -P Authoring/Champions/pickle/cuts.py -- --publish --blend"""
from pathlib import Path
# Same bind transforms, palm offsets and pole conventions as the locomotion rig.
source=(Path(__file__).parent/'weight.py').read_text()
exec(source.split('def curve(')[0])

# pitch, yaw, bank, squat, grip height above sternum, azimuth, elevation,
# edge roll, pelvis x/z, pelvis yaw. Stepping feet are keyed separately below.
guard=(16,25,-10,.14,-.31,82,-35,58,.04,-.05,12)
low=(41,-80,11,.286,-.39,-154,-36,87,-.1,-.025,-38)
high=(-14,13,-4,.08,.56,9,105,84,.03,-.06,2)
ready=(39,76,-14,.277,-.39,151,-37,86,.135,-.06,36)
# One shared crouched draw at 12. The two tap routes pull uphill twice
# while the held route goes directly to the overhead grip.
load=(36,71,-18,.268,-.32,148,-36,83,.154,-.08,32)
draw=(-20,20,-6,.137,.71,0,180,270,.063,-.146,6)
plant=(48,-7,2,.275,-.33,0,-42,270,-.05,.12,-12)
haul=(38,-18,6,.23,-.27,0,-40,270,-.08,.09,-16)
front=(23,-8,3,.17,-.27,0,-40,89,0,.055,-6)
wind=[(0,*guard),(6,38,42,-15,.308,-.4,98,-31,67,.109,-.051,21),(12,*load)]
finish=[(0,*ready),(5,51,80,-18,.351,-.43,151,-37,86,.151,-.08,38),(8,*ready),(12,*load)]
heave=[(18,23,75,-23,.177,-.201,148,-34,83,.164,-.107,38),
 (24,47,73,-19,.347,-.4,148,-36,83,.137,-.091,33)]
smash=[(49,39,-75,18,.292,-.36,-107,-31,68,-.171,.075,-48),
 (54,51,-85,16,.365,-.43,-151,-36,82,-.132,-.043,-43),
 (60,*low),(66,*low)]
returning=[(0,*low),(6,54,-83,16,.375,-.43,-154,-34,87,-.111,-.06,-42),
 (13,23,-75,22,.184,-.176,-154,-31,87,-.135,-.027,-31),
 (21,48,-82,19,.338,-.41,-154,-32,87,-.115,-.033,-39)]
settle=[(55,49,82,-19,.357,-.42,149,-31,82,.159,-.05,43),
 (60,*ready),(66,*ready)]
cuts={
'Crosscut':wind+heave+[
 (33,-17,61,-17,.086,.504,143,42,41,.139,-.141,18),
 (37,-5,36,-9,.125,.31,96,34,33,.049,-.014,-7),
 (42,24,-9,3,.174,-.097,0,3,31,-.075,.093,-18)]+smash,
'Furrow':returning+[
 (29,29,-74,16,.19,-.21,-129,-13,50,-.121,.03,-33),
 (36,22,-31,7,.132,-.162,-88,-9,44,-.019,.144,1),
 (42,12,12,-3,.14,-.098,0,0,44,.052,.123,23),
 (48,-6,65,-18,.087,.2,98,18,41,.142,.003,46)]+settle,
'Hammer':finish+heave+[
 (32,-25,56,-14,.06,.558,137,61,67,.132,-.149,21),
 (37,-8,36,-13,.101,.37,94,44,52,.082,-.038,6),
 (42,44,-19,6,.27,-.32,0,-34,64,-.084,.139,-19),
 (48,49,-69,17,.351,-.41,-87,-36,72,-.164,.079,-49),
 (55,54,-84,14,.369,-.44,-147,-37,87,-.149,-.02,-42),
 (61,37,-81,16,.24,-.33,-159,-36,86,-.124,-.029,-40),
 (69,47,-82,11,.33,-.42,-158,-35,86,-.114,-.036,-41),
 (76,32,-78,12,.21,-.28,-149,-31,80,-.106,.014,-37)],
'Deep cleave':[(j,*v[:5],v[5]-180,180-v[6],180+v[7],*v[8:]) for j,*v in finish]+[
 (18,-13,39,-9,.151,.665,-24,168,270,.096,-.119,16),
 (22,*draw),
 (30,-31,22,-8,.074,.65,0,157,270,.051,-.155,1),
 (35,-9,9,-3,.084,.52,0,100,270,-.012,-.01,-8),
 (39,27,-5,2,.173,.022,0,15,270,-.042,.107,-12),(41,*plant),
 (45,56,-12,6,.34,-.41,0,-42,270,-.084,.132,-16),(53,*haul),
 (59,49,-5,3,.299,-.36,0,-42,270,-.03,.119,-10),
 (67,35,-14,7,.197,-.29,0,-42,270,-.095,.071,-17),
 (72,47,-9,4,.298,-.37,0,-42,270,-.042,.112,-11),(79,*haul),
 (84,53,-12,5,.349,-.39,0,-42,270,-.069,.13,-13),
 (90,24,-17,8,.157,-.166,0,-36,270,-.082,.061,-15),
 (94,33,-4,3,.227,-.244,5,-33,270,-.029,.084,-6),
 (100,8,14,-6,.082,-.134,28,-4,266,.034,.01,5),
 (108,12,27,-11,.119,-.249,76,-15,262,.077,-.035,12),
 (115,16,25,-10,.14,-.31,112,-35,270,.04,-.05,12)],
'Plough':[(0,*guard),(9,38,32,-11,.25,-.36,54,-40,70,.077,.012,12),
 (17,48,11,-5,.292,-.39,14,-40,85,.024,.164,-4),
 (21,31,1,-1,.212,-.27,3,-21,87,-.035,.16,-9),
 (24,9,-13,5,.145,.025,-3,10,82,-.061,.107,-14),
 (31,-19,-28,12,.068,.53,-26,97,67,-.094,-.09,-19),(40,*high)],
'Uproot':[(0,*haul),(6,49,-7,6,.315,-.4,0,-40,270,-.03,.1,-12),
 (12,42,-14,9,.247,-.33,0,-40,270,-.092,.08,-13),
 (18,32,2,0,.19,-.24,0,-27,270,.01,.139,8),
 (22,-4,18,-6,.09,.14,4,23,261,.075,.067,17),
 (27,-28,38,-16,.053,.56,36,119,245,.139,-.113,23),(36,*high[:7],264,*high[8:])],
'Roundhouse':wind+heave+[
 (32,16,72,-23,.24,-.09,145,2,11,.161,-.108,31),
 (37,24,38,-12,.29,-.21,92,0,3,.072,.027,4),
 (42,26,-14,5,.226,-.16,0,2,2,-.074,.117,-19),
 (48,26,-78,19,.206,-.13,-104,4,12,-.166,.028,-52),
 (55,48,-85,17,.36,-.4,-157,-35,81,-.131,-.054,-43),
 (60,*low),(66,*low)],
'Reaping hook':returning+[
 (30,1,-83,19,.142,.285,-136,31,32,-.146,-.059,-38),
 (36,-7,-44,12,.09,.32,-101,35,29,-.086,-.007,-12),
 (42,29,12,-4,.219,-.18,0,-5,27,.072,.13,16),
 (48,40,67,-16,.301,-.39,96,-32,51,.148,.043,41)]+settle}

# Keep the edge level through one full revolution. Reverse by reflecting
# the targets before IK so each palm retains its own socket.
spins=('Whirl','Reverse whirl')
arc=[(0,*guard),(8,38,64,-16,.29,-.35,138,-26,64,.116,-.045,34),
 (15,22,88,-14,.238,-.17,155,0,0,.134,-.07,63),
 (22,14,46,-11,.16,-.108,104,0,0,.074,-.013,17),
 (28,16,-24,7,.173,-.131,0,0,0,-.04,.104,-58),
 (34,15,-128,13,.155,-.109,-107,0,0,-.118,-.021,-159),
 (41,19,-251,4,.198,-.121,-205,0,0,.087,-.08,-274),
 (48,32,-317,-9,.282,-.33,-242,-24,55,.13,-.02,-333),
 (54,16,-335,-10,.14,-.31,-278,-35,58,.04,-.05,-348)]
cuts[spins[0]]=arc
cuts[spins[1]]=[(t,p,-y,-b,s,h,-a,e,r,-x,z,-v) for t,p,y,b,s,h,a,e,r,x,z,v in arc]
cuts[spins[1]][0]=(0,*low)
cuts['Low pull']=[(0,*low),(5,51,-82,15,.351,-.419,-154,-36,87,-.104,-.02,-41),
 (10,29,-60,14,.208,-.258,-120,-12,80,-.132,-.018,-32),
 (15,18,-27,9,.13,-.22,-59,-16,76,-.097,.052,-11),
 (20,22,13,-4,.162,-.225,14,-16,77,.035,.076,6),
 (25,23,37,-12,.185,-.27,86,-19,82,.075,.01,15),
 (30,21,44,-16,.184,-.27,135,-31,84,.087,-.038,21)]
# Takeoff, double-knee tuck, first foot reach, then compression. Root
# displacement is entirely external. Only legs and trunk are layered in play.
cuts['Bound']=[(t,p,8,-4,s,-.31,113,-32,82,0,0,4)
    for t,p,s in [(0,18,.14),(5,9,.045),(15,29,.136),(22,32,.155),
                  (32,19,.089),(41,7,.03),(43,14,.086),(46,36,.285),(53,16,.14)]]
# Ankle height, forward distance and toe angle. Keep both feet tucked
# together through apex instead of cycling the lead leg like a stride.
jumpFeet=[
 (0,.11,.05,0,.11,-.14,0),(5,.31,.23,25,.17,-.31,49),
 (13,.59,.258,32,.427,.051,47),(21,.665,.205,30,.576,.195,39),
 (27,.63,.191,32,.551,.153,38),(34,.39,.258,13,.34,-.041,35),
 (41,.082,.207,-8,.144,-.154,18),(43,.11,.15,0,.11,-.124,0),
 (46,.11,.15,0,.11,-.124,0),(53,.11,.15,0,.11,-.124,0)]
# A linked Q can scoop directly from the left ground contact. Keep
# the right hand on the same socket through the reflected approach.
cuts['Left plough']=[(0,*low),(7,36,-67,14,.261,-.32,-124,-31,79,-.102,-.011,-29),
 (13,41,-44,13,.26,-.373,-71,-34,82,-.097,.08,-23),
 (18,44,-7,3,.27,-.37,-14,-37,89,-.032,.135,-7),*cuts['Plough'][3:]]

def sample(track,t):
    knots=[(-1,*track[0][1:]),*track,(t+100,*track[-1][1:])]
    i=next(i for i in range(1,len(knots)-2) if t<=knots[i+1][0])
    a,b,c,d=knots[i-1:i+3]
    span=c[0]-b[0];u=(t-b[0])/span
    def channel(k):
        def slope(a,b,c):
            l=(b[k]-a[k])/(b[0]-a[0]);r=(c[k]-b[k])/(c[0]-b[0])
            return 2*l*r/(l+r) if l*r>0 else 0
        return b[k]+(c[k]-b[k])*u*u*(3-2*u)+span*u*(1-u)*((1-u)*slope(a,b,c)-u*slope(b,c,d))
    return [channel(k) for k in range(1,len(b))]

# No wrist flip during the overhead arc. The opposite corner reaches
# the ground first and stays pinned through the empowered Q pickup.
def tip_offset(name,t):
    side=ease(t,32,38) if name=='Deep cleave' else int(name=='Uproot')
    return V((.439*(2*side-1),0,2.83))

def ease(t,a,b):
    u=max(0,min(1,(t-a)/(b-a)))
    return u*u*(3-2*u)

# Successive foot plants rotate the stance without orbiting both boots
# simultaneously. The trailing boot comes around as the blade breaks free.
opening=[(38,46,-23),(46,55,-43),(55,60,-38)]
pickup=[(14,21,-43),(21,29,-12),(29,39,18),(39,49,31),(49,59,36)]
unwind=[(7,12,0)]
footwork={'Crosscut':(0,opening),'Roundhouse':(0,opening),
    'Furrow':(-38,pickup),'Reaping hook':(-38,pickup),
    'Hammer':(36,unwind+[(36,46,-35),(46,55,-42),(55,65,-40),(65,75,-37)]),
    'Deep cleave':(36,unwind)}

steps=[(0,13,61),(13,21,23),(21,27,-45),(27,33,-141),(33,39,-245),(39,46,-321),(46,54,-348)]
footwork[spins[0]]=(0,steps)
footwork[spins[1]]=(-38,[(a,b,-angle) for a,b,angle in steps])
footwork['Low pull']=(-38,[(6,15,-13),(15,25,17)])

footwork['Left plough']=(-38,[(4,12,-22),(12,20,0)])

def boot(name,t,sign):
    if name=='Bound':
        y,z,angle=sample(jumpFeet,t)[:3] if sign==1 else sample(jumpFeet,t)[3:]
        return V((.248*sign,y,z)),sign*9
    start,steps=footwork.get(name,(0,[]))
    angle=start
    lift=0
    for i,(a,b,dest) in enumerate(steps):
        # Stagger the push and landing. Both boots settle by the handoff.
        lead=sign==(-1)**i
        u=ease(t,a if lead else a+2,b-2 if lead else b)
        angle+=(dest-angle)*u
        lift+=.167*sin(pi*u)
    return R(0,angle,0)@V((.31*sign,.11+lift,-.165*sign)),angle+sign*19

def support_offset(name,t):
    slide=ease(t,0,9)*(1-ease(t,10,22)) if name in ('Furrow','Reaping hook') else 0
    return (.04,.07,-.371+.125*slide)

def pose_cut(name,track,t,pin,align=True):
    pitch,yaw,bank,sink,height,az,el,roll,x,z,turn=sample(track,t)
    if name=='Deep cleave' and el>180:
        az,el,roll=az+180,180-el,roll-180
    W=[m.copy() for m in orig]
    chest=R(pitch,yaw,bank)
    W[27]=T((x,1.48-sink,z))@chest
    W[27].translation+=chest@V((0,.45,0))-V((0,.45,0))
    W[27].translation.y+=.29*(1-cos(radians(pitch)))
    for sign,a,b,c in [(1,33,31,29),(-1,39,37,35)]:
        W[a].translation=V((x,.88-sink,z))+R(0,turn,0)@V((.2*sign,0,0))
        foot,heading=boot(name,t,sign)
        ik(W,a,b,c,foot,R(0,turn,0)@V((.13*sign,0,1)))
        toe=sample(jumpFeet,t)[2 if sign==1 else 5] if name=='Bound' else 0
        W[c]=T(foot)@R(toe,heading,0)
    basic=name not in ('Plough','Left plough') and (name!='Uproot' or t<=12)
    overhead=max(0,(height-.42)/.29) if basic else 0
    side=sin(radians(az-yaw))*(cos(radians(el)) if basic else 1)
    grip=W[27].translation+R(0,yaw,0)@V((.06+.1*side,height,.54-.32*max(0,height)-.29*overhead))
    grip.y=max(.76,grip.y)
    # Read the velocity of the middle of the cutting edge, projected
    # into the plane normal to the blade. Rotate the bevel into the cut.
    if align and name in ('Crosscut','Roundhouse','Hammer','Furrow','Reaping hook') and 31<t<53:
        stroke=V((0,0,2.15))
        a,b=[world(pose_cut(name,track,j,None,False))[2]@stroke for j in (t-1,t+1)]
        v=R(-el,az,0).to_3x3().transposed()@(b-a)
        if name not in ('Furrow','Reaping hook'):v.negate()
        goal=math.degrees(math.atan2(v.y,v.x))
        roll+=(goal-roll)*ease(t,31,38)*(1-ease(t,46,53))
    edge=.439*abs(sin(radians(roll)))
    floor=math.degrees(math.atan2(edge,2.83)+math.asin((.035-grip.y)/math.hypot(2.83,edge)))
    rot=R(-max(floor,el),az,roll)
    if pin is not None:
        # Constrain the corner while the wrists rock about the buried stone.
        corner=tip_offset(name,t)
        axis=(pin-grip).normalized()
        rot=((rot@corner).rotation_difference(axis)).to_matrix().to_4x4()@rot
        grip=pin-rot@corner
    W[2]=T(grip)@rot
    for a,b,c,offset,pole in [(7,6,4,(-.011,-.041,-.054),(.8,-1,-.5)),
                              (14,13,11,support_offset(name,t),(-.9,-1,-.45))]:
        W[a]=W[27]@loc[a]
        hand=W[2]@T(offset)
        if a==14:hand=hand@R(0,0,180)
        ik(W,a,b,c,hand.translation,R(0,yaw,0)@V(pole))
        W[c]=hand
    L=[m.copy() for m in loc]
    for i in [2,4,6,7,11,13,14,27,29,31,33,35,37,39]:
        L[i]=W[parents[i]].inverted()@W[i]
    neck=T((0,.18,.018))
    if name in spins:yaw-=turn
    L[26]=neck@R(-pitch*.53,max(-46,min(46,-yaw*.59)),-bank*.48)@neck.inverted()@loc[26]
    if name in spins:yaw+=turn
    L[17]=loc[17]@R(-pitch*.35,-.21*(yaw-turn),-bank*.68)
    return L

rows={}
buf=io.BytesIO()
for index,(name,track) in enumerate(cuts.items()):
    length=track[-1][0]
    poses=rows[name]=[]
    buf.write(struct.pack('<i',length+1))
    tips=[]
    for j in range(length+1):
        pin=tips[41] if index==3 and 42<=j<=90 else None
        if index==10 and 1<=j<=5:pin=tips[0]
        if index==5 and j<=12:pin=charged_plant
        if index in (1,7) and 1<=j<=21:pin=tips[0]
        if index in (2,3) and 1<=j<=8:pin=tips[0]
        if index in (0,2,6) and 13<=j<=24:pin=tips[12]
        L=pose_cut(name,track,j,pin)
        poses.append(L)
        W=world(L)
        # Check both grips, sole anchors and all exported channels before publishing.
        for joint,offset in [(4,(-.011,-.041,-.054)),(11,support_offset(name,j))]:
            assert (W[joint].translation-W[2]@V(offset)).length<.0001
        for joint,sign in [(29,1),(35,-1)]:
            assert (W[joint].translation-boot(name,j,sign)[0]).length<.0001
        assert np.isfinite(np.asarray(L)).all()
        tips.append(W[2]@tip_offset(name,j))
        assert tips[-1].y>=.0349
        for m in L:
            v=m.translation;q=m.to_quaternion()
            buf.write(struct.pack('<10f',*v,q.x,q.y,q.z,q.w,*m.to_scale()))
    print(name, 'impact',tips[[42,42,42,41,24,22,42,42,28,28,17,21,24][index]], 'max step',max((a-b).length for a,b in zip(tips,tips[1:])))
    if index in (0,1,2,6,7):
        b=[world(p)[2] for p in poses]
        stroke=V((0,0,2.15))
        v=b[43]@stroke-b[41]@stroke
        d=b[42].to_3x3().transposed()@v
        alignment=abs(d.x)/math.hypot(d.x,d.y)
        steps=[math.degrees((a.to_3x3().transposed()@c.to_3x3()).to_quaternion().angle) for a,c in zip(b,b[1:])]
        print('Edge alignment',name,alignment,'max rotation',max(steps),steps.index(max(steps)))
        assert alignment>.975
        tail=tips[60]
        print(name,'rear plant',tail)
        assert tail.z < -2 and tail.y<.036
        if index!=2:assert max((v-tail).length for v in tips[60:])<.0001
    if index in (0,2,6):
        assert max((v-tips[12]).length for v in tips[12:25])<.0001
    if index in (1,7):
        assert max((v-tips[0]).length for v in tips[:22])<.0001
        yaw=[math.degrees(math.atan2(m[0][2],m[2][2])) for m in (world(p)[27] for p in poses)]
        print(name,'pickup degrees',yaw[44]-yaw[0])
        assert 95<yaw[44]-yaw[0]<125
    if index in (1,2,7):
        assert max((v-tips[0]).length for v in tips[:8])<.0001
    if index==3:
        charged_plant=tips[41]
        assert max((v-tips[41]).length for v in tips[41:91])<.0001
        # A constant normal means zero twist about the blade during the fall.
        normals=[world(p)[2].to_3x3()@V((0,1,0)) for p in poses[22:42]]
        drift=max((n-normals[0]).length for n in normals)
        print('Blade normal drift',drift)
        assert drift<.0001
    if index==5:
        assert np.allclose(rows['Deep cleave'][79],poses[0],atol=.0001)
        assert max((v-charged_plant).length for v in tips[:13])<.0001
    if name in spins:
        axes=[world(p)[2].to_3x3()@V((0,0,1)) for p in poses[15:42]]
        degrees=math.degrees(sum(math.atan2(a.cross(b).y,a.dot(b)) for a,b in zip(axes,axes[1:])))
        assert abs(abs(degrees)-360)<.01 and max(abs(a.y) for a in axes)<.001
        print(name, degrees)
assert np.allclose(rows['Low pull'][0],rows['Crosscut'][-1])
assert len(buf.getvalue())==1271052
assert np.allclose(rows['Left plough'][24],rows['Plough'][24],atol=.0001)
for frame in (5,21,41,46):
    pose=world(rows['Bound'][frame])
    print('Jump',frame,'hips knees boots',*[round(pose[i].translation.y,3) for i in (33,31,37,29,35)])
    if frame==21:
        assert min(pose[i].translation.y for i in (29,35))>.55
        assert min(pose[i].translation.y for i in (31,37))>.78
for bone in (29,31,35,37):
    positions=[world(p)[bone].translation.copy() for p in rows['Bound']]
    assert max((a-b).length for a,b in zip(positions,positions[1:]))<.15
pull=[world(p)[2] for p in rows['Low pull']]
print('Pull maximum corner height',max((b@V((x,0,2.83))).y for x in (-.439,.439) for b in pull))
assert max((b@V((x,0,2.83))).y for x in (-.439,.439) for b in pull)<1.5
for name in ['Crosscut','Roundhouse','Hammer']:
    assert np.allclose(rows[name][12],rows['Deep cleave'][12],atol=.0001)
for left in ['Crosscut','Roundhouse']:
    for right in ['Furrow','Reaping hook']:
        assert np.allclose(rows[left][-1],rows[right][0])
        assert np.allclose(rows[right][-1],rows['Hammer'][0])
blade=world(rows['Deep cleave'][22])[2]
assert (blade.to_3x3()@V((0,0,1))+V((0,0,1))).length<.0001
print('Hold',blade.translation,blade@tip_offset('Deep cleave',22))
for name in ('Deep cleave',):
    for j in range(18,23):
        blade=world(rows[name][j])[2].to_3x3()
        edge=blade@V((-1,0,0))
        assert edge.y<-.97 and abs((blade@V((0,1,0))).y)<.0001
        print(name,j,'cutting edge Y',edge.y)
if '--publish' in sys.argv:
    (root/'Assets/ChudSelect/Champions/pickle/Resources/BriarCuts.bytes').write_bytes(buf.getvalue())
if '--blend' in sys.argv:
    bpy.ops.wm.open_mainfile(filepath=str(out/'11-Broccosloan.blend'))
    arm=bpy.data.objects['BriarRig']
    arm.animation_data_create()
    basis=Matrix(convert.tolist()).to_4x4()
    C={}
    for bone in arm.pose.bones:
        inv=bone.bone.matrix_local.inverted()
        if bone.parent:inv=inv@bone.parent.bone.matrix_local
        C[ix(bone.name)]=inv@basis
    for name,poses in rows.items():
        action=bpy.data.actions.new('Sloan '+name);action.use_fake_user=True
        arm.animation_data.action=action
        last={}
        for j,L in enumerate(poses):
            for i,change in C.items():
                b=arm.pose.bones[names[i]]
                b.matrix_basis=change@L[i]@basis.transposed()
                if i in last and last[i].dot(b.rotation_quaternion)<0:b.rotation_quaternion.negate()
                last[i]=b.rotation_quaternion.copy()
                for path in ['location','rotation_quaternion','scale']:
                    b.keyframe_insert(path,frame=j)
    s=bpy.context.scene;s.render.fps=60;s.frame_start=0;s.frame_end=115;arm.animation_data.action=bpy.data.actions["Sloan Deep cleave"];s.frame_set(41)
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(out/'13-BriarCuts.blend'))
