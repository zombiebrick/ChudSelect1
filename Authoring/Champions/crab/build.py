import bpy as b, mathutils as m, struct, pathlib, json, wave, base64, gzip
here=pathlib.Path(__file__).parent
assets=here.parents[2]/'PortReference/Reference/app/assets'
out=here/'stage'
out.mkdir(exist_ok=True)
calls=json.loads((assets/'calls.json').read_text('utf8'))
for key in ('bober','papers','miau','eagle','stand','returnCat'):
    with wave.open(str(out/('voice_'+key+'.wav')),'wb') as w:
        w.setparams((1,2,24000,0,'NONE','NONE'))
        w.writeframes(base64.b64decode(calls[key][0]))
# glTF +Z forward, Blender -Y forward, Unity +Z forward
C=m.Matrix(((1,0,0),(0,0,1),(0,-1,0)))
for name,check in [('crabPhoto','Tome'),('kacper','Hip1'),('bober','Torso')]:
    b.ops.wm.read_factory_settings(use_empty=True)
    src=here/(name+'.blend')
    if src.exists(): b.ops.wm.open_mainfile(filepath=str(src))
    else:
        b.ops.import_scene.gltf(filepath=str(assets/(name+'.glb')))
        b.ops.file.pack_all()
        b.ops.wm.save_as_mainfile(filepath=str(src))
    scene=b.context.scene
    assert check in scene.objects
    print(name,[(o.name,o.parent and o.parent.name,tuple(round(v,2) for v in o.location)) for o in scene.objects],flush=True)
    with gzip.open(out/(name+'.bytes'),'wb') as f:
        def put(fmt,*v): f.write(struct.pack('<'+fmt,*v))
        def string(s):
            raw=s.encode()
            put('B',len(raw))
            f.write(raw)
        put('i',len(scene.objects))
        def write(o):
            string(o.name)
            string(o.parent.name if o.parent else '')
            p,q,s=o.matrix_local.decompose()
            r=(C@q.to_matrix()@C.transposed()).to_quaternion()
            put('10f',*(C@p),r.x,r.y,r.z,r.w,s.x,s.z,s.y)
            if o.type!='MESH': put('i',0);return
            mesh=o.data
            mesh.calc_loop_triangles()
            cols=mesh.color_attributes.active_color
            uv=mesh.uv_layers.active
            tris=[[] for mat in mesh.materials]
            verts={}
            for t in mesh.loop_triangles:
                for i in reversed(t.loops):
                    j=mesh.loops[i].vertex_index
                    color=cols.data[j if cols.domain=='POINT' else i].color if cols else (1,1,1,1)
                    v=(* (C@mesh.vertices[j].co),*(C@mesh.corner_normals[i].vector),*(uv.data[i].uv if uv else (0,0)),*color[:3])
                    tris[t.material_index].append(verts.setdefault(v,len(verts)))
            put('i',len(verts))
            if not verts:return
            for v in verts: put('11f',*v)
            put('i',len(tris))
            for mat,idx in zip(mesh.materials,tris):
                image=next((n.image for n in mat.node_tree.nodes if n.type=='TEX_IMAGE'),None)
                if image:
                    image.save(filepath=str(out/(name+('.jpg' if image.file_format=='JPEG' else '.png'))))
                put('?i',bool(image),len(idx))
                put(str(len(idx))+'i',*idx)
        def walk(o):
            write(o)
            for child in o.children:walk(child)
        for o in scene.objects:
            if not o.parent:walk(o)
    for mat in b.data.materials:
        if not mat.use_nodes:continue
        tree=mat.node_tree
        node=tree.nodes.get('Principled BSDF')
        if node and not node.inputs[0].is_linked:
            tree.links.new(tree.nodes.new('ShaderNodeVertexColor').outputs[0],node.inputs[0])
    scene.world=b.data.worlds.new('Studio')
    scene.world.color=(.55,.6,.7)
    b.ops.object.light_add(type='SUN',rotation=(.6,-.45,0))
    b.context.object.data.energy=2
    pts=[o.matrix_world@m.Vector(v) for o in scene.objects if o.type=='MESH' for v in o.bound_box]
    low,high=(m.Vector([fn(p[i] for p in pts) for i in range(3)]) for fn in (min,max))
    print('bounds',low,high,flush=True)
    center=(low+high)/2
    b.ops.object.camera_add(location=center+m.Vector((3,-8,2)))
    cam=scene.camera=b.context.object
    cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.type='ORTHO'
    cam.data.ortho_scale=max(high-low)*1.35
    scene.render.engine='CYCLES'
    scene.cycles.samples=3
    scene.render.resolution_x=scene.render.resolution_y=400
    scene.render.filepath=str(here/(name+'.png'))
    b.ops.render.render(write_still=True)

