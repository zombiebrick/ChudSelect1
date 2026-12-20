"""Bake the editable Stomp action as bind-relative joint turns for the procedural Warden."""
import bpy,struct
from pathlib import Path
root=Path(__file__).resolve().parent
assert Path(bpy.data.filepath).name=='04-Stomp.blend'
rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
assert rig.animation_data.action.name=='Warden_Stomp'
joints=[p for p in rig.pose.bones if p.name in {
    'Body','Spine','Helm','Cape','Hem','Arm1','Elbow1','Arm-1','Elbow-1','Hand-1',
    'Hip1','Knee1','Foot1','Hip-1','Knee-1','Foot-1'}]
assert len(joints)==16
with (root/'Stomp.bytes').open('wb') as stream:
    stream.write(struct.pack('<ii',79,len(joints)))
    for p in joints:
        key=p.name.encode('ascii')
        stream.write(bytes([len(key)])+key)
    for f in range(1,80):
        bpy.context.scene.frame_set(f)
        body=rig.pose.bones['Body']
        stream.write(struct.pack('<f',body.head.z-body.bone.head_local.z))
        for p in joints:
            basis=p.bone.matrix_local.to_quaternion()
            turn=basis @ p.rotation_quaternion @ basis.inverted()
            assert abs(turn.magnitude-1)<.001
            stream.write(struct.pack('<4f',turn.x,turn.y,turn.z,turn.w))
