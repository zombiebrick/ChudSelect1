mesh=b.data.meshes.new('Cathedral iron');mesh.from_pydata(verts,[],faces);mesh.update()
obj=b.data.objects.new('Crick',mesh);s.collection.objects.link(obj)
mesh.polygons.foreach_set('use_smooth',np.array(smooth,dtype=bool))
attr=mesh.color_attributes.new(name='Color',domain='CORNER',type='FLOAT_COLOR')
counts=np.array([len(f) for f in faces])
arr=np.ones((len(mesh.loops),4),dtype='f');arr[:,:3]=np.repeat(colors,counts,axis=0)
arr[:,3]=np.repeat(mask,counts)
attr.data.foreach_set('color',arr.ravel())
uv=mesh.uv_layers.new(name='Plate');v=np.array(verts)
norm=np.array([tuple(f.normal) for f in mesh.polygons])
idx=np.repeat(np.abs(norm).argmax(1),counts)
vs=v[np.array([j for f in faces for j in f])]
uv.data.foreach_set('uv',np.column_stack([vs[np.arange(len(vs)),(idx+i)%3] for i in [1,2]]).astype('f').ravel()*2.3)
mat=b.data.materials.new('Votive steel');mat.use_nodes=True;tree=mat.node_tree;nodes=tree.nodes
col=nodes.new('ShaderNodeVertexColor');col.layer_name='Color'
tex=nodes.new('ShaderNodeTexImage');
mix=nodes.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=1
tree.links.new(col.outputs[0],mix.inputs[1]);tree.links.new(tex.outputs[0],mix.inputs[2])
p=nodes.get('Principled BSDF');tree.links.new(mix.outputs[0],p.inputs['Base Color']);p.inputs['Metallic'].default_value=.53;p.inputs['Roughness'].default_value=.336
include('royal_surface')
mesh.materials.append(mat)
data=b.data.armatures.new('Crick');rig=b.data.objects.new('Regalia',data);s.collection.objects.link(rig)
b.context.view_layer.objects.active=rig;rig.select_set(True)
b.ops.object.mode_set(mode='EDIT')
for k,(h,t,parent) in bones.items():
 j=data.edit_bones.new(k);j.head=h;j.tail=t
 if parent:j.parent=data.edit_bones[parent]
b.ops.object.mode_set(mode='OBJECT')
for k in bones:obj.vertex_groups.new(name=k)
for (k,w),indices in groups.items():obj.vertex_groups[k].add(indices,w,'REPLACE')
obj.parent=rig;obj.modifiers.new('Armour','ARMATURE').object=rig
assert all(abs(sum(g.weight for g in v.groups)-1)<.0001 for v in mesh.vertices)
print(len(verts),len(faces),len(bones),flush=True)
b.ops.object.select_all(action='DESELECT')
obj.select_set(True);b.context.view_layer.objects.active=obj
b.ops.object.mode_set(mode='EDIT');b.ops.mesh.select_all(action='DESELECT');b.ops.object.mode_set(mode='OBJECT')
for vtx in mesh.vertices:vtx.select=vtx.index>=startMaul
b.ops.object.mode_set(mode='EDIT')
b.ops.mesh.separate(type='SELECTED')
b.ops.object.mode_set(mode='OBJECT')
weapon,=[item for item in s.objects if item.type=='MESH' and item!=obj]
weapon.name='Kingsbane'
assert len(weapon.data.vertices)==len(verts)-startMaul
b.context.view_layer.objects.active=rig
include('royal_refine' if 'refine' in sys.argv else 'royal_motion')





