import * as T from 'three'
import skin from '../assets/colossus.json'
let geo
const mat=new T.MeshStandardMaterial({vertexColors:true,roughness:.72})
function build(n){
 if(!geo){
  geo=new T.BufferGeometry()
  geo.setAttribute('position',new T.Float32BufferAttribute(skin.pos,3))
  geo.setAttribute('color',new T.Float32BufferAttribute(skin.rgb,3))
  geo.setAttribute('skinIndex',new T.Uint16BufferAttribute(skin.ids,4))
  geo.setAttribute('skinWeight',new T.Float32BufferAttribute(skin.weights,4))
  geo.setIndex(skin.tri)
  geo.computeVertexNormals()
 }
 const mesh=new T.SkinnedMesh(geo,mat)
 mesh.name='Colossus';mesh.frustumCulled=false
 mesh.castShadow=mesh.receiveShadow=true
 const joints=skin.names.map(name=>n[name])
 const inv=skin.rest.map(([x,y,z])=>new T.Matrix4().makeTranslation(-x,-y,-z))
 mesh.bind(new T.Skeleton(joints,inv),new T.Matrix4())
 const replace=Object.values(n).filter(o=>/^(Body|Arm|Bicep|Glove|Fist|Wrist|Hip|Quad|Knee|Foot|Sole|Shin|Chest)(-?1)?$/.test(o.name))
 n.Growth.add(mesh)
 return {mesh,replace}
}
export function colossus(r,on){
 if(!on&&!r.skin)return
 const {mesh,replace}=r.skin??=build(r.n)
 if(r.active===on)return
 mesh.visible=r.active=on
 for(const o of replace)o.layers.mask=on?0:1
}
