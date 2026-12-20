const film=document.createElement('div')
film.id='huntFilm'
film.hidden=true
film.innerHTML='<section><small></small><strong></strong></section>'
document.body.append(film)
const names={
 entry:['STORMBREAK COVE   /   I','The Chuddle Leviathan'],
 molt:['THE SECOND TIDE   /   II','Wings of the Abyss'],
 death:['STORMBREAK COVE','Leviathan slain']
}
export function tideOverlay(s,show){
 const q=s?.tide
 film.hidden=!q?.film||!show
 if(film.hidden)return
 if(film.dataset.cut!==q.act){
  film.dataset.cut=q.act
  film.querySelector('small').textContent=names[q.act][0]
  film.querySelector('strong').textContent=names[q.act][1]
 }
 const start=q.act==='death'?.58:.06
 film.firstChild.style.opacity=Math.max(0,Math.min(1,(q.progress-start)*9,(start+.42-q.progress)*10))
}
export function tideCam(cam,s){
 const b=s.units.find(v=>v.titan),{act,progress:p}=s.tide
 const shot=(angle,r,y,aim,fov=51)=>{
  cam.clearViewOffset();cam.fov=fov;cam.updateProjectionMatrix()
  cam.position.set(r*Math.sin(angle+b.yaw),y,-18+r*Math.cos(angle+b.yaw))
  cam.lookAt(0,aim,-18)
 }
 if(act==='entry'){
  if(p<.53)shot(-.75+p,70-p*32,5+p*10,8+21*p)
  else if(p<.82)shot(.31-(p-.53)*1.1,30-16*(p-.53),24,30,47)
  else shot(-.15,58+(p-.82)*42,9,20)
 }else if(act==='molt'){
  if(p<.385)shot(.35-.69*p,32,15+23*p,17+26*p,52)
  else shot(-.45+(p-.385)*1.15,53+45*(p-.385),17+17*(p-.385),22,55)
 }else{
  if(p<.42)shot(.51-p,32+22*p,29-20*p,29-16*p)
  else shot(-.6+.7*p,51+20*p,9+20*p,21-15*p)
 }
}
