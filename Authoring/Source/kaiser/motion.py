scene=ctx.scene;scene.render.fps=30;scene.frame_start=1;scene.frame_end=121
def key(label,x=0,y=0,z=0):
 q=rig.pose.bones[label]
 basis=q.bone.matrix_local.to_quaternion()
 rot=Quaternion((0,0,1),radians(z)) @ Quaternion((1,0,0),radians(x)) @ Quaternion((0,1,0),radians(y))
 q.rotation_mode='QUATERNION';q.rotation_quaternion=basis.inverted() @ rot @ basis
 q.keyframe_insert(data_path='rotation_quaternion',frame=frame)
for frame in range(1,122,3):
 t=(frame-1)*pi/60
 breath=sin(2*t);look=sin(t)**3
 key('Spine',1.6*breath,.75*sin(t),2.1*sin(t))
 key('Neck',-1.1*breath,0,3*look)
 key('Helm',2.6*cos(t)+1.3*breath,1.6*sin(t),(-13 if mog else 9)*look)
 key('Cape',-3+2.9*sin(t*2-.42),2*sin(t))
 key('Hem',5*sin(t*2-1.1),4*cos(t))
 for i in [-1,1]:
  k=str(i)
  key('Guard'+k,.8*breath,i*1.8*breath)
  key('Arm'+k,-2*breath,-i*(1.3+1.3*breath))
  key('Elbow'+k,(-6 if i<0 else -3)*(1-cos(t))*.5)
  key('Hand'+k,2.1*cos(t),i*2*look)
  if mog:key('Mantle'+k,0,i*4*sin(2*t))
 if mog:key('Eclipse',0,6*sin(t))
rig.animation_data.action.name=name+'_Vigil'
scene.frame_set(1)
def sample(f):
 scene.frame_set(f)
 dg=ctx.evaluated_depsgraph_get()
 ev=obj.evaluated_get(dg)
 a=np.empty(len(mesh.vertices)*3,dtype='f')
 ev.data.vertices.foreach_get('co',a)
 return a.reshape(-1,3)
start=sample(1)
peak=0
for f in range(4,122,3):
 coords=sample(f);assert np.isfinite(coords).all()
 peak=max(peak,float(np.max(np.linalg.norm(coords-start,axis=1))))
assert np.max(np.abs(coords-start))<.0001 and .05<peak<1
assert np.max(np.abs(coords[start[:,2]<.15]-start[start[:,2]<.15]))<.0001
scene.frame_set(1)
b.ops.wm.save_as_mainfile(filepath=str(root/('03-'+name+'.blend')))
def audit(o):
 assert len([x for x in ctx.scene.objects if x.type=='MESH'])==1
 m=o.data;r=o.find_armature()
 assert r and len(r.data.bones)==27 and m.color_attributes and m.uv_layers
 assert all(1<=len(v.groups)<=4 and abs(sum(g.weight for g in v.groups)-1)<.0001 for v in m.vertices)
 assert r.animation_data and r.animation_data.action
 return dict(vertices=len(m.vertices),quads=sum(len(f.vertices)==4 for f in m.polygons),triangles=sum(len(f.vertices)-2 for f in m.polygons),bones=len(r.data.bones),multi=sum(len(v.groups)>1 for v in m.vertices),action=list(r.animation_data.action.frame_range),peak=peak)
before=audit(obj)
fbx=str(root/(name+'.fbx'))
b.ops.export_scene.fbx(filepath=fbx,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,colors_type='LINEAR',path_mode='STRIP')
b.ops.wm.read_factory_settings(use_empty=True)
b.ops.import_scene.fbx(filepath=fbx,colors_type='LINEAR')
o=next(x for x in ctx.scene.objects if x.type=='MESH')
after=audit(o)
print(before,after)
assert before['vertices']==after['vertices'] and before['triangles']==after['triangles'] and after['action'][1]-after['action'][0]==120
(root/(name+'.json')).write_text(json.dumps(dict(source=before,fbx=after),indent=2))
b.ops.wm.open_mainfile(filepath=str(root/('03-'+name+'.blend')))
studio()
b.context.scene.frame_set(29)
render(name,900,900,4.36 if mog else 3.9,(-.11 if mog else -.34,0,1.74 if mog else 1.54),(2.5,-10,.78))
b.context.scene.frame_set(90)
render(name+'Back',540,540,4.4,(0,0,1.6),(-4,10,2))
