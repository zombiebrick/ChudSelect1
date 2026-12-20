"""Run on the saved preview in background Blender."""
import bpy,json
from pathlib import Path
from mathutils import Matrix
scene=bpy.context.scene
rig=bpy.data.objects['Rig']
obj=bpy.data.objects['Daniel']
mesh=obj.data
assert len(mesh.vertices)==121017 and len(mesh.materials)==11
assert len(mesh.shape_keys.key_blocks)==7 and len(rig.pose.bones)==60
assert len([a for a in bpy.data.actions if a.name.startswith('RAT_')])==9
assert bpy.data.images.get('face_rat') or any('face_rat' in im.name for im in bpy.data.images)
weight=max(abs(sum(g.weight for g in v.groups)-1) for v in mesh.vertices)
assert weight<1e-5
def error(a,b):
    return max(abs(x) for row in (a-b) for x in row)
samples=[]
feet={}
ears={}
tails=[b for b in rig.pose.bones if b.name.startswith('RatTail')]
assert len(tails)==18
for i in range(25):
    scene.frame_set(i+1)
    samples.append([b.matrix.copy() for b in rig.pose.bones])
    for b in tails:
        assert error(b.matrix_basis,Matrix.Identity(4))<1e-6
    for s in 'LR':
        ear=rig.pose.bones['Ear'+s]
        ears.setdefault(s,[]).append(ear.rotation_quaternion.angle)
        for pair in ['Fore','Rear']:
            name=pair+s+'Paw'
            b=rig.pose.bones[name]
            phase=(i/24+(.5 if s=='L' else 0)+(.43 if pair=='Rear' else 0))%1
            if phase<.38:
                feet.setdefault(name,[]).append(abs(b.head.z-b.bone.head_local.z))
seam=max(error(a,b) for a,b in zip(samples[0],samples[-1]))
contact={k:max(v) for k,v in feet.items()}
assert seam<1e-5 and max(contact.values())<1e-5
report=dict(seamMatrixError=seam,stanceVerticalError=contact,weightError=weight,
            earRangeRadians={k:max(v)-min(v) for k,v in ears.items()},tailBonesAtRest=len(tails))
print(report)
Path(__file__).with_name('audit.json').write_text(json.dumps(report,indent=2))
