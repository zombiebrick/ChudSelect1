"""Additive weight shifts on the original 60 Hz contact timeline, in glTF axes."""
from math import sin,cos,pi,radians
from mathutils import Quaternion
import numpy as np
def rotate(angles):
    x,y,z=map(radians,angles)
    return Quaternion((1,0,0),x)@Quaternion((0,1,0),y)@Quaternion((0,0,1),z)
def offset(bone,frame):
    side=-1 if '-' in bone else 1
    shift=[0.,0.,0.]
    angles=[0.,0.,0.]
    if frame<94:
        # Gather low before throwing the arms open.
        t=frame/93
        coil=sin(pi*t)**2
        if bone=='Body':
            angles=[14*coil*cos(pi*t),-10*coil,0]
            shift[1]=-.12*coil
        if bone.startswith('Arm'):angles=[-17*coil,5*side*coil,18*side*coil]
        if bone.startswith('Knee'):angles=[22*coil,0,0]
    elif frame>=96:
        seq=(frame-96)//41
        t=((frame-96)%41)/40
        swing=seq in [0,1,2,5,6,7]
        weight=sin(pi*t)**2
        sign=-1 if seq in (1,6,3) else 1
        turn=sin(2*pi*t)*weight*sign
        if bone=='Body':
            if seq==4: # stomps
                angles=[6*weight,0,7*turn]
                shift[1]=.087*sin(2*pi*t)
            elif seq==9: # spin
                angles=[6*weight,-12*turn,7*weight]
            else:
                angles=[(12 if seq in [2,7,8] else 5)*weight,(21 if swing else 12)*turn,-6*sign*weight]
                shift=[.07*turn,-.073*weight,.095*weight]
        if bone.startswith('Arm'):angles=[4*turn,side*5*weight,side*7*turn]
        if bone.startswith('Hip'):angles=[-9*weight+side*9*turn,0,side*4*weight]
        if bone.startswith('Knee'):angles=[15*weight,0,0]
        if bone=='FloretCaster' and seq>=5:
            # Recover the wide carry as the edge clears its contact frame.
            carry=(1-weight)**2
            angles=[-14*carry,32*carry,-50*carry+14*turn]
    return shift,rotate(angles)
def gait(name,t,big):
    phase=t*2*pi+(-pi if '-' in name else 0)
    swing=sin(phase);lift=max(0,cos(phase))
    angles=[0,0,0];shift=[0,0,0]
    if name.startswith('Hip'):angles=[(24 if big else 34)*swing-14*lift,0,0]
    if name.startswith('Knee'):angles=[(38 if big else 53)*lift**2,0,0]
    if name.startswith('Foot'):angles=[-14*lift-8*swing,0,0]
    if name=='Body':
        shift=[(.057 if big else .032)*swing,.035*cos(2*phase)-.032,.05]
        angles=[(9 if big else 7)+2*cos(2*phase),-7*swing,4*swing]
    if name.startswith('Arm'):angles=[(-19 if big else -7 if '-' in name else -26)*swing,0,4*swing]
    if name.startswith('Glove'):angles=[-8*lift,4*swing,0]
    if name=='FloretCaster':angles=[5*swing,-7*lift,6*swing]
    return shift,rotate(angles)
def bake(nodes,tracks):
    for i,n in enumerate(nodes):
        for key,default in [('rotation',[0,0,0,1]),('translation',[0,0,0])]:
            arr=tracks.get((i,key),np.tile(n.get(key,default),(547,1))).copy().astype(float)
            for j in range(547):
                d,q=offset(n['name'],j)
                if key=='rotation':
                    x,y,z,w=arr[j]
                    a=Quaternion((w,x,y,z))@q
                    arr[j]=[a.x,a.y,a.z,a.w]
                else:arr[j]+=d
            if not np.allclose(arr,arr[0]):tracks[i,key]=arr
