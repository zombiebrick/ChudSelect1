# Generate a runtime skin plus the four-second gallery idle. Preserve all actions in source.
fbx=root/('Royal'+name+'.fbx')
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
save('10-')
b.ops.wm.read_factory_settings(use_empty=True)
b.context.scene.render.fps=30
b.ops.import_scene.fbx(filepath=str(fbx),colors_type='LINEAR',anim_offset=0)
meshes=[o for o in b.context.scene.objects if o.type=='MESH']
o,w=sorted(meshes,key=lambda item:-len(item.data.vertices))
assert w.find_armature()==o.find_armature() and w.data.color_attributes and w.data.uv_layers
assert all(len(v.groups)==1 and abs(v.groups[0].weight-1)<.0001 for v in w.data.vertices)
assert len(w.data.vertices)==len(verts)-startMaul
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
start=coordinates(int(first));feet=np.array([any(o.vertex_groups[g.group].name.startswith(("Toe","Foot")) for g in v.groups) for v in m.vertices]);assert feet.sum()>100;drift=peak=0
for i in range(1,121):
 coords=coordinates(int(first)+i)
 assert np.isfinite(coords).all()
 drift=max(drift,float(abs(coords[feet]-start[feet]).max()))
 peak=max(peak,float(abs(coords-start).max()))
print('Idle',drift,peak,abs(coords-start).max(),start.min(0),start.max(0),flush=True)
assert drift<.001 and peak>.02 and abs(coords-start).max()<.001
audit=dict(mace=len(w.data.vertices),vertices=expected,triangles=triangles,weighted=weighted,bones=len(bones),actions=len(durations),drift=drift,peak=peak,closure=float(abs(coords-start).max()))
print(audit,flush=True)
(root/('Royal'+name+'.json')).write_text(json.dumps(audit,indent=2))
b.ops.wm.open_mainfile(filepath=str(root/('09-'+name+'.blend')))
s=b.context.scene
rig=next(o for o in s.objects if o.type=='ARMATURE')
if not mog:
 include('royal_clearance')
 rig.animation_data.action=b.data.actions['Crick_Vigil']
if 'quick' in sys.argv:sys.exit(0)
studio()

s.frame_set(7);s.cycles.samples=4
render('Royal'+name,980,824,5.83 if not mog else 6.61,(-.72,0,1.843 if not mog else 2.184),(1.72,-10,1.37))
s.cycles.samples=3
render('Royal'+name+'Back',600,520,6.55,(-.64,0,2.04),(-4,10,2.41))
if not mog:
 for c,f,cam,target,size in [('Fault',24,(10,-3,1.3),(0,-1.236,1.56),7.72),('Masked',10,(1.35,-10,1.27),(-.705,0,1.943),5.77),('Walk',8,(-4,-10,1.6),(-.12,-.12,2.22),6.07)]:
  rig.animation_data.action=b.data.actions['Crick_'+c];s.frame_set(f+1)
  s.cycles.samples=5 if c=='Masked' else 3
  render('Royal'+c,1040,662 if c=='Fault' else 864,size,target,cam)




