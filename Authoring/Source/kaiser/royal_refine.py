"""Run Blender on 03-Warden.blend -P royal.py -- refine [mog].
Build the replacement skin only, retaining the exact 09 rig actions.
"""
with b.data.libraries.load(str(root/('09-'+name+'.blend'))) as (source,target):
 target.actions=list(source.actions)
 target.armatures=list(source.armatures)
prior=next(a for a in target.armatures if a and 'Visor' in a.bones)
assert list(prior.bones.keys())==list(data.bones.keys())
for joint in data.bones:
 assert joint.matrix_local==prior.bones[joint.name].matrix_local
b.data.armatures.remove(prior)
s.render.fps=30;s.frame_start=1;s.frame_end=121
for act in target.actions:act.use_fake_user=True
rig.animation_data_create()
rig.animation_data.action=b.data.actions['Crick_Vigil']
s.frame_set(1)
assert not any(g.group==obj.vertex_groups['Visor'].index for vtx in mesh.vertices for g in vtx.groups)
assert all(any(g.group==grp.index for vtx in mesh.vertices for g in vtx.groups)
           for grp in obj.vertex_groups if grp.name.startswith('Digit'))
out=root/'Refined'
out.mkdir(exist_ok=True)
fbx=out/('Royal'+name+'.fbx')
b.ops.wm.save_as_mainfile(filepath=str(root/('12-'+name+'.blend')))
b.ops.export_scene.fbx(filepath=str(fbx),axis_forward='-Z',axis_up='Y',apply_unit_scale=True,
 add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=False,
 bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,colors_type='LINEAR',path_mode='STRIP')
expected=len(mesh.vertices)
triangles=sum(len(f.vertices)-2 for f in mesh.polygons)
weighted=sum(len(v.groups)>1 for v in mesh.vertices)
durations=list(target.actions)
import royal_studio
royal_studio.out=out
studio();s.cycles.samples=3
render(name,780,720,5.16 if not mog else 5.8,(-.38,0,1.92),(2,-10,2.1))
if not mog:
 render('Gauntlet',620,540,.66,rig.pose.bones['Hand1'].head,(6,-8,3))
 render('Pauldron',620,540,1.65,rig.pose.bones['Guard1'].head,(6,-8,3))
# Run the existing FBX round-trip tests, keeping the report beside this export.
check=(root/'royal_publish.py').read_text()
root=out
exec(check[check.index('b.ops.wm.read_factory_settings'):check.index('b.ops.wm.open_mainfile')])
