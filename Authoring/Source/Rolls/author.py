"""Blender 5.3.1, run -b -P author.py. One editable rotation control per champion,
X somersault / Y shoulder lean in degrees, Z location for vertical contact offset.
The simulation owns all horizontal translation. Rig-space bends retarget in RollPose."""
from pathlib import Path
from math import radians,degrees
import bpy as b
d=Path(__file__).resolve().parent
b.ops.wm.read_factory_settings(use_empty=True)
b.context.preferences.filepaths.save_version=0
s=b.context.scene
s.render.fps=60
s.frame_start=1;s.frame_end=32
out=['// Sampled by Authoring/Source/Rolls/author.py.','namespace ChudSelect.Frontend','{','    partial class RollPose','    {']
for ix,(hero,keys) in enumerate({
 'Rat':[(1,0,0,0,0),(4,29,-7,.45,-.28),(8,86,-19,1,.04),(14,189,-16,1,.05),(20,286,3,.91,.12),(25,345,9,.63,-.15),(29,365,2,.24,-.14),(32,360,0,0,0)],
 'Pickle':[(1,0,0,0,0),(4,19,8,.49,-.23),(9,87,22,.89,.03),(15,175,19,1,.11),(21,272,5,.96,.07),(26,343,-6,.72,-.08),(29,364,-5,.33,-.15),(32,360,0,0,0)],
 'Kaiser':[(1,0,0,0,0),(5,22,-13,.57,-.3),(10,80,-27,.99,-.07),(16,175,-21,1,.04),(22,281,-7,.97,-.02),(26,339,6,.78,-.16),(29,368,4,.43,-.23),(32,360,0,0,0)]
}.items()):
 obj=b.data.objects.new(hero,None);s.collection.objects.link(obj)
 obj.empty_display_type='ARROWS';obj.location.x=ix*2
 for f,x,y,t,z in keys:
    obj.rotation_euler=(radians(x),radians(y),0);obj.location.z=z;obj['tuck']=float(t)
    for path in ['rotation_euler','location','["tuck"]']:obj.keyframe_insert(data_path=path,frame=f)
 out.append('        static readonly UnityEngine.Vector4[] '+hero+' = {')
 for i in range(1,33):
    s.frame_set(i)
    row=(degrees(obj.rotation_euler.x),degrees(obj.rotation_euler.y),obj['tuck'],obj.location.z)
    assert -.001<=row[2]<=1.001
    if i in [1,32]:assert abs(row[0]-(360 if i==32 else 0))<.001 and abs(row[2])<.001
    out.append('            new UnityEngine.Vector4('+','.join('%.4ff'%v for v in row)+'),')
 out.append('        };')
out.extend(['    }','}'])
s.frame_set(1); b.ops.wm.save_as_mainfile(filepath=str(d/'Rolls.blend'))
(d.parents[2]/'Assets/ChudSelect/Frontend/Match/RollCurves.cs').write_text('\n'.join(out)+'\n',newline='\n')
