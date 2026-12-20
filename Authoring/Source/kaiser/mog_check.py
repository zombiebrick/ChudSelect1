"""Review against the independently authored Sip and Flex takes on the shared skeleton."""
import bpy as b,sys,struct,numpy as np,io
from pathlib import Path
from mathutils import Matrix, Vector
from math import radians
root=Path(__file__).resolve().parent
sys.path.insert(0,str(root))
import royal_studio
royal_studio.out=root/'Refined'
src=root/'MogStyle.bytes'
assert src.read_bytes()==(root.parents[2]/'Assets/ChudSelect/Champions/kaiser/Resources/Kaiser/MogStyle.bytes').read_bytes()
data=io.BytesIO(src.read_bytes())
for i in range(4):
    n,m=struct.unpack('<ii',data.read(8))
    stride=60 if i==0 else 28
    x=np.frombuffer(data.read(n*stride),dtype='<f4').reshape(n,-1)
    assert np.isfinite(x[:,:6]).all() and np.isfinite(x[:,7:]).all()
    if not i:
        print('Diameter, height',np.ptp(x[:,:3],axis=0),'crush',np.ptp(x[:,-3:],axis=0))
        assert abs(np.ptp(x[:,1])-.425)<.001 and np.ptp(x[:,-2])<.11 and np.ptp(x[:,-3])>.3
    idx=np.frombuffer(data.read(m*2),dtype='<u2')
    assert idx.max()<n and m%3==0
assert data.read()==b''
with b.data.libraries.load(str(root/'RoyalSip.blend')) as (source,target):
    target.actions=['Crick_Sip','Crick_Flex']
s=b.context.scene
rig=b.data.objects['Regalia']
rig.data.pose_position='POSE'
drink=b.data.objects['Ultra']
drink.data.shape_keys.animation_data_clear()
royal_studio.studio()
s.cycles.samples=3
def ease(a,b,t):
    u=min(1,max(0,(t-a)/(b-a)))
    return u*u*(3-2*u)
def interval(t,a,b,c,d):return ease(a,b,t)*(1-ease(c,d,t))
def lowGrip(t):
    return .160*(1-ease(.154,.193,t)+interval(t,.23,.266,.323,.391)+interval(t,.687,.747,.786,.82))
for clip,f in [('Sip',14),('Sip',27),('Sip',74),('Sip',81),('Sip',86)]:
    rig.animation_data.action=b.data.actions['Crick_'+clip]
    s.frame_set(f+1)
    for label,k in [('Jaw','Helm'),('Cinch','Body'),('Chain','Chest'),('Ultra','Hand1')]:
        obj=b.data.objects[label]
        pb=rig.pose.bones[k]
        q=pb.matrix@pb.bone.matrix_local.inverted()
        if label=='Ultra':
            q.translation=pb.head
            q=q@Matrix.Rotation(radians(77),4,'Z')@Matrix.Translation((0,0,lowGrip(f/96)))
            obj.hide_render=clip!='Sip'
        else:obj.hide_render=clip=='Sip'
        obj.matrix_world=q
    keys=drink.data.shape_keys.key_blocks
    t=f/96
    weight=.17*ease(.82,.843,t)+.83*ease(.843,.89,t)
    keys['Crush'].value=weight
    keys['Open'].value=ease(.202,.225,t)*(1-weight)
    target=drink.matrix_world.translation+Vector((0,0,.025+.05*weight))
    royal_studio.render('Grip'+str(f),416,416,.68,target,(0,-10,.9))

