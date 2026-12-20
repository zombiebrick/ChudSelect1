"""Run with Blender factory startup. Stage source review and native data first."""
import bpy, json, struct, sys, base64, shutil
import numpy as np
import re
from pathlib import Path
from mathutils import Vector, Quaternion
here=Path(__file__).resolve().parent
root=here.parents[2]
assets=root/'PortReference/Reference/app/assets'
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
from mathutils import Matrix,kdtree
import bmesh,math
out=root/'Authoring/Source/pickle'
preview=root/'Docs/Champions/pickle/Previews'
B=np.array([[1,0,0],[0,0,-1],[0,1,0]])
U=np.diag([-1,1,1])
def xyz(v):return np.asarray(v)@B.T
def activate(o):
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active=o
    o.select_set(True)
def obj(name,d):
    o=bpy.data.objects.new(name,d)
    scene.collection.objects.link(o)
    return o
def geom(name,p,t):
    m=bpy.data.meshes.new(name)
    m.from_pydata(xyz(p).tolist(),[],t.tolist())
    m.update()
    return obj(name,m)
def val(i,prop,default):
    return tracks[i,prop][frame] if (i,prop) in tracks else nodes[i].get(prop,default)
def matrix(i):
    if i not in parents:return np.eye(4)
    x,y,z,w=val(i,'rotation',[0,0,0,1])
    m=np.eye(4)
    m[:3,:3]=np.array(Quaternion((w,x,y,z)).to_matrix())@np.diag(val(i,'scale',[1]*3))
    m[:3,3]=val(i,'translation',[0]*3)
    return matrix(parents[i])@m
def rigid(name):
    i=names.index(name)
    pr=g['meshes'][nodes[i]['mesh']]['primitives'][0]
    a=pr['attributes']
    p=data(a['POSITION'])@M[i,:3,:3].T+M[i,:3,3]
    color=data(a['COLOR_0']) if 'COLOR_0' in a else np.ones_like(p)
    uv=data(a['TEXCOORD_0'])*[1,-1]+[0,1] if 'TEXCOORD_0' in a else np.zeros((len(p),2))
    return p,data(pr['indices']).reshape(-1,3).astype(int),color,np.tile(np.eye(len(names))[i],(len(p),1)),uv
def combine(parts):
    p,t,c,w,uv=zip(*parts)
    return np.vstack(p),np.vstack([a+b for a,b in zip(t,np.cumsum([0]+list(map(len,p))))]),np.vstack(c),np.vstack(w),np.vstack(uv)
for frame in [341,301,317,358,399,447,510]:
 M=np.array([matrix(i) for i in range(len(names))])
 i=names.index('FloretCaster');p=rigid('FloretCaster')[0];o=M[i,:3,3];v=p[np.argmax(np.linalg.norm(p-o,axis=1))]-o
 print(frame,o.round(2),v.round(2),np.linalg.solve(M[i,:3,:3],v).round(2))
 if frame==341:print(M[i],M[names.index('Glove-1')])
