"""Run with Blender factory startup. Stage source review and native data first."""
import bpy, json, struct, sys, base64, shutil
import numpy as np
import re
from pathlib import Path
from mathutils import Vector, Quaternion
here=Path(__file__).resolve().parent
root=here.parents[2]
assets=root/'PortReference/Reference/app/assets'
out=here/'Source'
out.mkdir(exist_ok=True)
raw=(assets/'broc.glb').read_bytes()
end=20+struct.unpack_from('<I',raw,12)[0]
g=json.loads(raw[20:end])
skin=json.loads((assets/'colossus.json').read_text())
nodes=g['nodes']
names=[n['name'] for n in nodes]
assert len(set(names))==len(names)==41 and names[-1]=='Growth'
def view(i):
    v=g['bufferViews'][i]
    a=end+8+v.get('byteOffset',0)
    assert not v.get('byteStride')
    return raw[a:a+v['byteLength']]
def data(i):
    a=g['accessors'][i]
    width=dict(SCALAR=1,VEC2=2,VEC3=3,VEC4=4)[a['type']]
    if 'sparse' in a:
        s=a['sparse']
        arr=np.zeros((a['count'],width),'f')
        ids=np.frombuffer(view(s['indices']['bufferView']),{5123:'H',5121:'B'}[s['indices']['componentType']])
        arr[ids]=np.frombuffer(view(s['values']['bufferView']),'f').reshape(-1,width)
        return arr
    return np.frombuffer(view(a['bufferView']),{5123:'H',5126:'f'}[a['componentType']],offset=a.get('byteOffset',0)).reshape(-1,width)
parents={i:p for p,n in enumerate(nodes) for i in n.get('children',[])}
tracks={}
for anim in g['animations']:
    for c in anim['channels']:
        s=anim['samplers'][c['sampler']]
        assert np.allclose(data(s['input']).flatten(),np.arange(547)/60)
        t=c['target']
        tracks[t['node'],t['path']]=data(s['output'])
def put(*x): f.write(struct.pack('<'+'i'*len(x),*x))
def floats(x): f.write(np.asarray(x,dtype='<f4').tobytes())
def geometry(pos,colors,tri):
    assert min(tri)>=0 and max(tri)<len(pos)<65536 and len(tri)%3==0
    put(len(pos),len(tri))
    floats(pos); floats(colors)
    f.write(np.asarray(tri,dtype='<u2').tobytes())
with (out/'Briar.bytes').open('wb') as f:
    put(len(nodes))
    for i,n in enumerate(nodes):
        b=n['name'].encode()
        f.write(bytes([len(b)])+b)
        put(parents.get(i,-1))
        for prop,default in [('translation',[0]*3),('rotation',[0,0,0,1]),('scale',[1]*3),('weights',[0])]:
            a=tracks.get((i,prop),[n.get(prop,default)])
            assert len(a) in (1,547)
            put(len(a)); floats(a)
        if 'mesh' not in n: put(0,0); continue
        m=g['meshes'][n['mesh']]['primitives'][0]
        att=m['attributes']
        face=n['name']=='Portrait'
        geometry(data(att['POSITION']),data(att['TEXCOORD_0' if face else 'COLOR_0']),data(m['indices']).flatten())
        floats(data(att['NORMAL']))
        put(len(m.get('targets',[])))
        for target in m.get('targets',[]):
            floats(data(target['POSITION'])); floats(data(target['NORMAL']))
    geometry(np.reshape(skin['pos'],(-1,3)),skin['rgb'],skin['tri'])
    put(len(skin['names']),*[names.index(name) for name in skin['names']])
    floats(skin['rest'])
    assert np.allclose(np.reshape(skin['weights'],(-1,4)).sum(1),1,atol=.001)
    f.write(bytes(skin['ids'])); floats(skin['weights'])
    image=view(g['images'][0]['bufferView'])
    put(len(image)); f.write(image)
    f.write(base64.b64decode(json.loads((assets/'calls.json').read_text())['pickle'][0]))
print('Packed',len(tracks),'tracks and',len(skin['tri'])//3,'skin triangles')
if '--publish' in sys.argv:
    assert (out/'Review.png').exists()
    shutil.copyfile(out/'Briar.bytes',root/'Assets/ChudSelect/Champions/pickle/Resources/Briar.bytes')
    sys.exit(0)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.render.fps=60
bpy.ops.import_scene.gltf(filepath=str(assets/'broc.glb'),import_pack_images=True)
objects=bpy.data.objects
assert all(name in objects for name in names)
# Keep imported actions and bake a synchronized rigid-link timeline.
for o in list(objects):
    for target in [o,getattr(o.data,'shape_keys',None)]:
        if target and target.animation_data:
            for track in target.animation_data.nla_tracks:
                track.mute=True
            if target.animation_data.action: target.animation_data.action.use_fake_user=True
            target.animation_data.action=None
for (i,prop),arr in tracks.items():
    ob=objects[names[i]]
    ob.rotation_mode='QUATERNION'
    for frame,v in enumerate(arr):
        if prop=='weights':
            key=ob.data.shape_keys.key_blocks[1]
            key.value=v[0]; key.keyframe_insert('value',frame=frame)
            continue
        if prop=='translation': ob.location=(v[0],-v[2],v[1])
        if prop=='rotation': ob.rotation_quaternion=Quaternion((v[3],v[0],-v[2],v[1]))
        if prop=='scale': ob.scale=(v[0],v[2],v[1])
        ob.keyframe_insert(dict(translation='location',rotation='rotation_quaternion',scale='scale')[prop],frame=frame)
scene.frame_end=546
scene.frame_set(317)
for name in ['ReloadBud','Crest']+['Pod'+str(i) for i in range(6)]:
    objects[name].hide_render=True
scene.world=bpy.data.worlds.new('Slate')
scene.world.color=(.17,.21,.26)
def point(o,p):
    o.rotation_euler=(Vector(p)-o.location).to_track_quat('-Z','Y').to_euler()
for loc,power in [((3,-4,6),580),((-3,2,4),480),((-3,-3,2),185)]:
    bpy.ops.object.light_add(type='AREA',location=loc)
    light=bpy.context.object; light.data.energy=power; light.data.size=4
    point(light,(0,0,1))
bpy.ops.object.camera_add(location=(4,-8,3))
cam=scene.camera=bpy.context.object
cam.data.type='ORTHO'; cam.data.ortho_scale=5.8
point(cam,(0,0,1.4))
scene.render.engine='CYCLES'; scene.cycles.samples=5
scene.render.resolution_x=720; scene.render.resolution_y=540
scene.render.filepath=str(out/'Review.png')
scene.render.image_settings.file_format='PNG'
scene.view_settings.view_transform='Standard'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Briar.blend'))
bpy.ops.render.render(write_still=True)

# Verify the same weighted rest offsets as the native renderer at full growth.
scene.frame_set(93)
for name in names:
    if re.fullmatch(r'(Body|Arm|Bicep|Glove|Fist|Wrist|Hip|Quad|Knee|Foot|Sole|Shin|Chest)(-?1)?',name):
        objects[name].hide_render=True
for i in range(6): objects['Pod'+str(i)].hide_render=False
objects['Crest'].hide_render=False
objects['Crest'].scale=(.74,)*3
objects['Body'].rotation_quaternion @= Quaternion((1,0,0),.33)
objects['Body'].location+=Vector((0,-.23,-.085))
bpy.context.view_layer.update()
def xyz(arr):
    return np.reshape(arr,(-1,3))[:,[0,2,1]]*[1,-1,1]
pos=xyz(skin['pos'])
deformed=np.zeros_like(pos)
weights=np.reshape(skin['weights'],(-1,4))
ids=np.reshape(skin['ids'],(-1,4))
for i,(name,rest) in enumerate(zip(skin['names'],xyz(skin['rest']))):
    matrix=np.array(objects[name].matrix_world)
    w=np.sum(weights*(ids==i),axis=1)
    deformed+=w[:,None]*((pos-rest)@matrix[:3,:3].T+matrix[:3,3])
print('Skin bounds',deformed.min(0),deformed.max(0))
assert np.isfinite(deformed).all() and np.max(np.abs(deformed))<12
mesh=bpy.data.meshes.new('Colossus')
mesh.from_pydata(deformed.tolist(),[],np.reshape(skin['tri'],(-1,3)).tolist())
attr=mesh.color_attributes.new(name='Leaves',type='FLOAT_COLOR',domain='POINT')
rgba=np.column_stack((np.reshape(skin['rgb'],(-1,3)),np.ones(len(pos))))
attr.data.foreach_set('color',rgba.astype('f').ravel())
mesh.polygons.foreach_set('use_smooth',np.ones(len(mesh.polygons),dtype=bool))
mat=bpy.data.materials.new('Leaves')
mat.use_nodes=True
color=mat.node_tree.nodes.new('ShaderNodeVertexColor')
color.layer_name='Leaves'
mat.node_tree.links.new(color.outputs[0],mat.node_tree.nodes.get('Principled BSDF').inputs[0])
mesh.materials.append(mat)
scene.collection.objects.link(bpy.data.objects.new('Colossus',mesh))
for light in [o for o in scene.objects if o.type=='LIGHT']:
    light.location*=3
    light.data.energy*=9
cam.location=(10,-24,11)
point(cam,(0,0,4))
cam.data.ortho_scale=13
scene.render.filepath=str(out/'Giant.png')
bpy.ops.render.render(write_still=True)
