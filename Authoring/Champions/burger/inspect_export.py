"""Standalone on a saved tailored .blend, safe to rerun after edits."""
import bpy as b,sys,json,numpy as np,shutil
from pathlib import Path
here=Path(__file__).resolve().parent
stage=here/'Build'
dest=here.parents[2]/'Assets/ChudSelect/Champions/burger/Resources/Ben'
fbx=stage/'Tailored.fbx'
names=['BenEveryday','BenGlider']
def report():
 rig=b.data.objects['BenRig']
 for q in rig.pose.bones:q.matrix_basis.identity()
 rig.animation_data_create().action=next(a for a in b.data.actions if a.name.endswith('BEN_Idle'))
 b.context.scene.frame_set(1)
 data={'bones':{q.name:q.parent.name if q.parent else None for q in rig.data.bones}}
 for name in names:
  o=b.data.objects[name]
  assert o.find_armature()==rig and o.data.uv_layers and o.data.color_attributes
  if o.data.shape_keys:
   shapes=[k.name for k in o.data.shape_keys.key_blocks][1:]
   assert shapes==['Feast','Hungry','Inhale','Stuffed'],shapes
   data[name+'Forms']=shapes
  sums=[sum(g.weight for g in v.groups) for v in o.data.vertices]
  error=max(abs(x-1) for x in sums)
  assert error<.0001 and max(len(v.groups) for v in o.data.vertices)<=4,(name,error)
  blended=sum(len(v.groups)>1 for v in o.data.vertices)
  assert blended>500
  data[name]={'vertices':len(sums),'blended':blended,'error':error,'slots':[m.name for m in o.data.materials]}
  assert data[name]['slots']==['Twill','BenPaint','BenFaceSkin']
  assert 2.44<o.dimensions.z<2.62,o.dimensions
 actions=[a.name.split('BEN_')[-1] for a in b.data.actions if 'BEN_' in a.name and not a.name.startswith('Key')]
 if 'Fire' in actions:
  assert set('Walk Sprint Low Skate Fire Sixth Jump Land Toss Chud Pull Alarm Launch Fall'.split())<=set(actions)
 assert all(k+suffix in actions for k in ['Walk','Sprint','Low','Skate'] for suffix in ['','Back','Left','Right'])
 assert all('Brake'+s in actions for s in ['Forward','Back','Left','Right']) and 'Eat' in actions
 data['actions']=sorted(actions)
 data['loops']={}
 for suffix in ['BEN_Idle','BEN_GliderIdle']:
  action=next(a for a in b.data.actions if not a.name.startswith("Key") and a.name.endswith(suffix))
  rig.animation_data_create().action=action
  first,last=map(round,action.frame_range);assert last-first==180
  frames=[]
  for i in range(first,last+1,6):
   b.context.scene.frame_set(i)
   frames.append(np.array([q.matrix for q in rig.pose.bones]))
  frames=np.array(frames);assert np.isfinite(frames).all()
  seam=float(np.max(abs(frames[-1]-frames[0])))
  stationary=max(float(np.max(abs(frames[:,rig.pose.bones.find(k)]-frames[0,rig.pose.bones.find(k)]))) for k in ['Root','Foot1','Foot-1'])
  assert seam<.0002 and stationary<.0002,(seam,stationary)
  animated=int(np.sum(np.max(abs(frames-frames[0]),axis=(0,2,3))>.005))
  assert animated>=10,animated
  data['loops'][suffix]=dict(start=first,end=last,seam=seam,feet=stationary,moving=animated)
 return data
for o in b.data.objects:o.hide_set(False);o.hide_render=False
audit={'source':report()}
b.context.scene.frame_set(1)
b.data.images['BenTwill'].save(filepath=str(stage/'Twill.png'),save_copy=True)
b.ops.export_scene.fbx(filepath=str(fbx),axis_forward='-Z',axis_up='Y',colors_type='LINEAR',apply_unit_scale=True,use_mesh_modifiers=False,global_scale=1,add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_step=1,bake_anim_simplify_factor=0,path_mode='STRIP')
b.ops.wm.read_factory_settings(use_empty=True)
b.context.scene.render.fps=30
b.ops.import_scene.fbx(filepath=str(fbx),colors_type='LINEAR',use_image_search=False)
audit['roundtrip']=report()
assert audit['source']['actions']==audit['roundtrip']['actions']
assert audit['source']['bones']==audit['roundtrip']['bones']
for name in names:
 assert audit['source'].get(name+'Forms')==audit['roundtrip'].get(name+'Forms')
 for key in ('vertices','blended','slots'):assert audit['source'][name][key]==audit['roundtrip'][name][key]
exec((here/'deformation.py').read_text())
(stage/'Tailored.json').write_text(json.dumps(audit,indent=2),newline='\n')
print('Verified',audit['roundtrip'])
if '--publish' in sys.argv:
 for path in [fbx,stage/'Twill.png']:shutil.copyfile(path,dest/path.name)


