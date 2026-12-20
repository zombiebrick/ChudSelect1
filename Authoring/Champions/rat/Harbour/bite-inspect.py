import bpy
rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
for n in ('Head','Jaw','Muzzle','SocketMouth','Body','Spine2'):
    b=rig.data.bones[n]
    print(n,b.parent.name if b.parent else None,b.head_local,b.tail_local)
for n in ('RAT_BiteL','RAT_BiteR','RAT_Lunge'):
    action=bpy.data.actions[n]
    rig.animation_data.action=action
    rig.animation_data.action_slot=action.slots[0]
    print(n,action.frame_range,action.slots[0].identifier)
    for i in range(7):
        bpy.context.scene.frame_set(round(action.frame_range[0]+(action.frame_range[1]-action.frame_range[0])*i/6))
        b=rig.pose.bones['Jaw']
        print(i,tuple(round(a*57.3,1) for a in b.matrix_basis.to_euler()),tuple(round(x,2) for x in b.head))
