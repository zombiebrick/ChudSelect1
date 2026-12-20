import indices from '../assets/lod.json'
import * as T from 'three'
import {unzlibSync} from 'fflate'
const levels=new WeakMap()
export function prepareLOD(id,gltf,node){
 const assoc=gltf.parser.associations.get(node)
 if(!assoc)return
 const geo=node.geometry,data=indices[[id,assoc.meshes,assoc.primitives].join('/')]
 if(!data||levels.has(geo))return
 const raw=atob(data),bytes=new Uint8Array(raw.length)
 for(let i=0;i<raw.length;i++)bytes[i]=raw.charCodeAt(i)
 const reduced=unzlibSync(bytes),low=new T.BufferGeometry()
 low.attributes=geo.attributes;low.morphAttributes=geo.morphAttributes;low.morphTargetsRelative=geo.morphTargetsRelative
 if(!geo.boundingSphere)geo.computeBoundingSphere()
 low.boundingSphere=geo.boundingSphere
 low.setIndex(new T.BufferAttribute(new Uint32Array(reduced.buffer,reduced.byteOffset,reduced.byteLength/4),1))
 levels.set(geo,low)
}
export function detail(o,cam,lite,local){
 if(!o.detail){
  o.detail=[]
  o.body.traverse(m=>{
   if(m.isMesh)o.detail.push([m,m.geometry,levels.get(m.geometry),m.castShadow])
  })
 }
 const d=o.root.position.distanceToSquared(cam.position)
 const threshold=(lite?8:14)+(o.low?-1:1)
 const low=!local&&d>threshold*threshold*o.base.scale.x**2
 const shadow=d<225||local
 if(low===o.low&&shadow===o.shadow)return
 o.low=low;o.shadow=shadow
 for(const [mesh,full,small,casts] of o.detail){
  if(small)mesh.geometry=low?small:full
  mesh.castShadow=casts&&shadow
 }
}
// The claws and feet still animate independently. Submit matching rigid parts together.
export class WaveBatch{
 constructor(scene){this.scene=scene;this.groups=new Map();this.bounds=new T.Sphere();this.frustum=new T.Frustum();this.vp=new T.Matrix4()}
 clear(){
  for(const m of this.groups.values()){m.removeFromParent();m.dispose()}
  this.groups.clear()
 }
 update(objects,cam){
  for(const m of this.groups.values()){m.count=0;m.visible=false}
  cam.updateMatrixWorld()
  this.frustum.setFromProjectionMatrix(this.vp.multiplyMatrices(cam.projectionMatrix,cam.matrixWorldInverse))
  for(const o of objects.values()){
   if(o.a.kind!=='minion'||o.hero||!o.root.visible||!o.detail)continue
   o.body.visible=false
   this.bounds.center.copy(o.root.position);this.bounds.center.y+=o.base.position.y
   this.bounds.radius=3*o.base.scale.x
   if(!this.frustum.intersectsSphere(this.bounds))continue
   o.root.updateMatrixWorld(true)
   for(const [part] of o.detail){
    if(!part.visible)continue
    const key=part.geometry.id+'-'+part.material.id+'-'+part.castShadow
    let m=this.groups.get(key)
    if(!m){
     m=new T.InstancedMesh(part.geometry,part.material,128)
     m.count=0;m.castShadow=part.castShadow;m.receiveShadow=part.receiveShadow;m.frustumCulled=false
     m.instanceMatrix.setUsage(T.DynamicDrawUsage)
     this.scene.add(m);this.groups.set(key,m)
    }
    if(m.count===128){o.body.visible=true;break}
    m.setMatrixAt(m.count++,part.matrixWorld)
   }
  }
  for(const m of this.groups.values())if(m.count){
   m.visible=true;m.instanceMatrix.clearUpdateRanges();m.instanceMatrix.addUpdateRange(0,m.count*16);m.instanceMatrix.needsUpdate=true
  }
 }
}
