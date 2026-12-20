export function meter(view,opts){
 const box=document.createElement('div')
 box.id='frameStats'
 box.style.cssText='position:fixed;left:12px;top:23%;padding:9px 13px;z-index:99999;pointer-events:none;background:#091322e8;color:#cbffdb;border-left:3px solid #67fcb5;font:600 12px/1.55 monospace;white-space:pre-wrap;max-width:36vw'
 document.body.append(box)
 const gl=view.renderer.getContext(),ext=gl.getExtension('WEBGL_debug_renderer_info')
 const gpu=ext?gl.getParameter(ext.UNMASKED_RENDERER_WEBGL):gl.getParameter(gl.RENDERER)
 const soft=/swiftshader|llvmpipe|software|basic render|warp\b/i.test(gpu)
 let samples=[],elapsed=0,prev=0,next=0,peak=0,since=0
 return now=>{
  box.hidden=!opts.stats
  if(!opts.stats||document.hidden){prev=0;return}
  if(!prev){prev=now;elapsed=peak=0;samples.length=0;since=now;return}
  const ms=now-prev;prev=now
  if(ms<=0)return
  samples.push(ms);elapsed+=ms
  if(now-since>5000){peak=0;since=now}
  peak=Math.max(peak,ms)
  if(now<next)return
  next=now+500
  const fps=Math.round(1000*samples.length/elapsed)
  samples.sort((a,b)=>a-b)
  box.textContent=(soft?'SOFTWARE RENDERING DETECTED\n':'')+gpu+'\n'+gl.drawingBufferWidth+' × '+gl.drawingBufferHeight+'   '+(opts.lite?'PERFORMANCE':'BALANCED')+'   F3\n'+fps+' FPS   P95 '+samples[Math.ceil(.95*samples.length)-1].toFixed(1)+' ms   Peak '+Math.round(peak)+' ms'
  samples.length=0;elapsed=0
 }
}
