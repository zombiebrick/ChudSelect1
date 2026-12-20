"""Evaluate both exported skins on the imported armature in memory."""
from math import radians
from mathutils import Matrix
rig=b.data.objects['BenRig']
rig.animation_data_clear()
cases={
 'neutral':{},
 'toss':{'Arm1':-93,'Glove1':-47,'Glove-1':12,'Arm-1':-10},
 'stride':{'Hip1':-36,'Hip-1':36,'Foot1':29,'Foot-1':-29,'Arm1':31,'Glove1':-27},
 'crouch':{'Hip1':-44.72,'Hip-1':-44.72,'Knee1':86,'Knee-1':86,'Foot1':-41.28,'Foot-1':-41.28,'Body':21},
}
reference={}
measures={}
for case,angles in cases.items():
 for q in rig.pose.bones:
  mat=q.bone.matrix_local.to_3x3()
  q.matrix_basis=(mat.inverted()@Matrix.Rotation(radians(angles.get(q.name,0)),3,'X')@mat).to_4x4()
 b.context.view_layer.update()
 graph=b.context.evaluated_depsgraph_get()
 measures[case]={}
 for name in names:
  o=b.data.objects[name].evaluated_get(graph)
  mesh=o.data;v=np.empty(len(mesh.vertices)*3,dtype='f')
  mesh.vertices.foreach_get('co',v);v=v.reshape(-1,3)
  assert np.isfinite(v).all()
  e=np.empty(len(mesh.edges)*2,dtype='i');mesh.edges.foreach_get('vertices',e);e=e.reshape(-1,2)
  length=np.linalg.norm(v[e[:,0]]-v[e[:,1]],axis=1)
  if case=='neutral':reference[name]=(length,v.copy())
  prev,home=reference[name]
  moving=int((np.linalg.norm(v-home,axis=1)>.025).sum())
  if case!='neutral':assert moving>300,(case,name,moving)
  valid=prev>.003
  stretch=length[valid]/prev[valid]
  if case!='neutral':print('Peak',name,case,home[e[valid][stretch.argmax()]].round(4))
  measures[case][name]=dict(moving=moving,p99Stretch=float(np.percentile(stretch,99)),maxStretch=float(stretch.max()))
audit['stress']=measures
print('Deformation',measures)


