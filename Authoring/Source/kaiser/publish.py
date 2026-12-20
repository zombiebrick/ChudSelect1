# Generate a runtime skin plus the four-second gallery idle. Preserve all actions in source.
fbx=root/('Iron'+name+'.fbx')
s.frame_set(1)
expected=len(mesh.vertices)
triangles=sum(len(f.vertices)-2 for f in mesh.polygons)
weighted=sum(len(v.groups)>1 for v in mesh.vertices)
assert weighted>1000 and all(abs(report[c+'Contact'][0])<.001 and report[c+'Contact'][1]<.001 for c in ('Stomp','Fault','Crush','Leap'))
b.ops.export_scene.fbx(filepath=str(fbx),axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,colors_type='LINEAR',path_mode='STRIP')
# Separate animation workspace with switchable arm and leg IK and editable pole controls.
b.context.view_layer.objects.active=rig
rig.show_in_front=True
b.ops.object.mode_set(mode='EDIT')
edit=data.edit_bones
targets=[]
for side in (-1,1):
 for kind,a,c,end,offset in [('Gauntlet','Arm','Elbow','Hand',(side*.53,.67,-.4)),('Sole','Hip','Knee','Foot',(side*.12,-.79,0))]:
  tag=str(side);a+=tag;c+=tag;end+=tag
  target='IK_'+kind+tag;pole='Pole_'+kind+tag
  for key,h in [(target,bones[end][0]),(pole,bones[c][0]+V(offset))]:
   e=edit.new(key);e.head=h;e.tail=h+Y*.143;e.use_deform=False
  targets.append((c,end,target,pole))
b.ops.object.mode_set(mode='OBJECT')
collection=data.collections.new('IK handles')
for c,end,target,pole in targets:
 for key in [target,pole]:
  collection.assign(data.bones[key]);data.bones[key].color.palette='THEME04' if key==target else 'THEME03'
 ikc=rig.pose.bones[c].constraints.new('IK');ikc.name='IK override'
 ikc.target=rig;ikc.subtarget=target;ikc.pole_target=rig;ikc.pole_subtarget=pole;ikc.chain_count=2;ikc.use_stretch=False;ikc.influence=0
 rig.pose.bones[c].ik_stretch=0
# Match IK targets to the authored motion so editing starts at the visible soles and palms.
for clip,count in durations.items():
 rig.animation_data.action=b.data.actions['Crick_'+clip]
 for f in range(count+1):
  solve(clip,f/count)
  for c,end,target,pole in targets:
   elbow=point(c,bones[c][0]);wrist=point(end,bones[end][0])
   a=bones[c][2];h=point(a,bones[a][0]);axis=(wrist-h).normalized()
   v=elbow-h;v-=axis*v.dot(axis)
   for key,pos in [(target,wrist),(pole,elbow+v.normalized()*.72)]:
    pb=rig.pose.bones[key];pb.location=data.bones[key].matrix_local.to_quaternion().inverted()@(pos-data.bones[key].head_local)
    pb.keyframe_insert(data_path='location',frame=f+1,group=key)
rig.animation_data.action=b.data.actions['Crick_Vigil']
data.display_type='STICK'
s.frame_set(1)
save('07-')
b.ops.wm.read_factory_settings(use_empty=True)
b.context.scene.render.fps=30
b.ops.import_scene.fbx(filepath=str(fbx),colors_type='LINEAR',anim_offset=0)
o,=[o for o in b.context.scene.objects if o.type=='MESH']
m=o.data;arm=o.find_armature()
assert m.color_attributes and m.uv_layers and len(arm.data.bones)==len(bones)
assert all(1<=len(v.groups)<=4 and abs(sum(g.weight for g in v.groups)-1)<.0001 for v in m.vertices)
assert weighted==sum(len(v.groups)>1 for v in m.vertices)
assert sum(len(f.vertices)-2 for f in m.polygons)==triangles and len(m.vertices)==expected
first,last=arm.animation_data.action.frame_range
assert last-first==120
def coordinates(f):
 b.context.scene.frame_set(f)
 evaluated=o.evaluated_get(b.context.evaluated_depsgraph_get())
 v=np.empty(3*expected,'f')
 evaluated.data.vertices.foreach_get('co',v)
 T=np.array(evaluated.matrix_world)
 return v.reshape(-1,3)@T[:3,:3].T+T[:3,3]
start=coordinates(int(first));feet=start[:,2]<.125;drift=peak=0
for i in range(1,121):
 coords=coordinates(int(first)+i)
 assert np.isfinite(coords).all()
 drift=max(drift,float(abs(coords[feet]-start[feet]).max()))
 peak=max(peak,float(abs(coords-start).max()))
assert drift<.001 and peak>.02 and abs(coords-start).max()<.001
audit=dict(vertices=expected,triangles=triangles,weighted=weighted,bones=len(bones),actions=len(durations),drift=drift,peak=peak,closure=float(abs(coords-start).max()))
print(audit,flush=True)
(root/('Iron'+name+'.json')).write_text(json.dumps(audit,indent=2))
b.ops.wm.open_mainfile(filepath=str(root/('06-'+name+'.blend')))
s=b.context.scene
rig=next(o for o in s.objects if o.type=='ARMATURE')
studio()
s.frame_set(7);s.cycles.samples=4
render('Iron'+name,820,860,5.56 if mog else 5.06,(-.27,0,2.185),(2.6,-10,1.07))
s.cycles.samples=3
render('Iron'+name+'Back',560,560,5.72,(-.28,0,2.115),(-5,10,2.5))
if not mog:
 for c,f,cam in [('Fault',24,(9,-5,2)),('Fault',13,(2,-10,2)),('Masked',12,(2,-10,1.1))]:
  rig.animation_data.action=b.data.actions['Crick_'+c];s.frame_set(f+1)
  render('Iron'+c+str(f),640,640,6.65 if f==13 else 5.42,(0,-1.34 if f==24 else 0,2.84 if f==13 else 1.962),cam)
