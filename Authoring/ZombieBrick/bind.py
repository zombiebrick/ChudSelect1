# Skin in metres with aligned positive-Y rest axes. Control objects are retained
# in the editable scene only. The FBX contains one deforming mesh, plus props.
b.ops.object.select_all(action='DESELECT')
skel=b.data.armatures.new('AlleyCatRig')
rig=b.data.objects.new('AlleyRig',skel)
scene.collection.objects.link(rig)
rig.select_set(True)
b.context.view_layer.objects.active=rig
b.ops.object.mode_set(mode='EDIT')
for name in skinNames:
 bone=skel.edit_bones.new(name)
 bone.head=points[name]
 bone.tail=bone.head+Vector((0,.095,0))
 parent=objects[name][0]
 if parent:bone.parent=skel.edit_bones[parent]
b.ops.object.mode_set(mode='OBJECT')
verts=[];polys=[];coords=[];weights=[]
for name in skinNames:
 v,f,t0=mesh[name]
 base=len(verts)
 for co in v:
  p=co+points[name]
  verts.append(p)
  # Blend sleeve roots, shoulders, waist, hood lining and hanging cloth pins.
  a=0.;parent=objects[name][0]
  x,y,z=p
  if name=='Cape':a=(z-.704)*7.4
  elif name=='Scarf':a=(z-1.21)*11
  elif name=='Bangs':a=.27
  elif name=='Chest' and z<.77:a=(.77-z)*4.8
  elif name.startswith('Arm'):a=(z-1.15)*6
  elif name.startswith('Ear'):a=(2.025-z)*7
  elif name.startswith('Leg'):a=(z-.535)*8
  elif name.startswith('Knee'):a=(z-.303)*9
  elif name.startswith('Elbow'):a=(z-.766)*8
  elif name.startswith('Hand'):a=(z-.595)*9
  elif name=='Jar':a=(z-.602)*24
  weights.append((name,parent,min(1,max(0,a))))
 polys.extend([tuple(base+k for k in face) for face in f])
 coords.extend(t0)
data=b.data.meshes.new('AlleyCat')
data.from_pydata(verts,[],polys);data.update()
assert not data.validate()
layer=data.uv_layers.new(name='AlleyUV')
for k,v in enumerate(coords):layer.data[k].uv=v
for face in data.polygons:face.use_smooth=True
skin=b.data.objects.new('AlleyCat',data)
scene.collection.objects.link(skin)
skin.parent=rig
skin.select_set(True)
data.materials.append(anatomy)
groups={n:skin.vertex_groups.new(name=n) for n in skinNames}
for k,(n,parent,a) in enumerate(weights):
 if a<1:groups[n].add([k],1-a,'REPLACE')
 if a:groups[parent].add([k],a,'REPLACE')
skin.modifiers.new('Skin','ARMATURE').object=rig
for n in nodes:
 if n in skinNames:continue
 ob=nodes[n]
 ob.select_set(True)
 if n.startswith('Brick'):
  transform=ob.matrix_world.copy()
  ob.parent=rig;ob.parent_type='BONE';ob.parent_bone=objects[n][0]
  ob.matrix_world=transform
b.context.view_layer.update()
b.ops.export_scene.fbx(filepath=str(dst/'ZombieBrick.fbx'),axis_forward='-Z',axis_up='Y',bake_anim=False,path_mode='STRIP',use_selection=True,add_leaf_bones=False)
report.update(bones=len(groups),skins=1,groups=reportGroups)
(dst/'Audit.json').write_text(json.dumps(report,indent=2))
# Drive the single mesh in Blender from the same local keys used by the game.
for n in skinNames:
 ob=nodes[n]
 ob.hide_render=True
 ob.hide_set(True)
 link=rig.pose.bones[n].constraints.new('COPY_TRANSFORMS')
 link.target=ob
b.context.view_layer.update()

