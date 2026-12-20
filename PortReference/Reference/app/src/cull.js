import * as T from 'three'

// Only closed, outward-wound parts and verified front projections.
// Some GLBs share one material across closed solids and thin cards.
const solid={
 burgerPhoto:/^(ArmCloth|CoatArm|CoatSleeve|Fist|Sleeve|Glove|Arm|Meal|Beard|Hair|Treat|BenFace)(-?1)?$/,
 pickle:/^(Bicep|Talons|Fist|Wrist|Chest|Sole|Foot|Shin|Quad)-?1$/,
 crabPhoto:/^(Whiskers[LR]|Folio[LR]|Marker[LR]|Spine|Tome)$/,
 crab:/^(Fist|Arm|Eye|Boot|Leg|Ribbon|Folio|Marker)[LR]$|^(EarR|Tail[0-6]|Head|Spine|Tome)$/,
}
solid.kacper=solid.burgerPhoto
solid.burger=solid.burgerPhoto
const singles=new WeakMap()
export function cullBacks(id,node){
 const m=node.material
 if(m.side!==T.DoubleSide||m.transparent)return
 const front=solid[id]?.test(node.name)||id==='leviathan'&&!m.map||
   (id==='ratPhoto'||id==='crabPhoto')&&m.name==='Facial projection'
 if(!front)return
 let one=singles.get(m)
 if(!one){
  one=m.clone();one.side=T.FrontSide
  one.shadowSide=T.DoubleSide
  singles.set(m,one)
 }
 node.material=one
}

export class ActorVisibility{
 constructor(){
  this.volume=new T.Frustum();this.matrix=new T.Matrix4();this.bounds=new T.Sphere()
 }
 begin(camera){
  camera.updateMatrixWorld()
  this.volume.setFromProjectionMatrix(this.matrix.multiplyMatrices(camera.projectionMatrix,camera.matrixWorldInverse))
 }
 seen(o,u){
  const b=this.bounds
  b.center.copy(o.root.position);b.center.y+=o.base.position.y+o.base.scale.x
  // Include the tail, carried props and the entire attack arc. Oversized
  // channel props must stay visible even if their owner is off screen.
  b.radius=(u.hero==='pickle'||u.hero==='kaiser'?6:4)*Math.max(1,o.base.scale.x)
  return !!u.channel||this.volume.intersectsSphere(b)
 }
}
