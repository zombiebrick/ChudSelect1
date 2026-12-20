$ErrorActionPreference="Stop"
$src="Library/BriarReview/Library"
$out="Docs/Champions/pickle/Previews"
if(!(Select-String -Quiet -Path "$src/Grove.result" -Pattern "errors 0 PASS")){throw 'Run GroveReview first'}
$frames=foreach($frame in 538,106,650) {
    foreach($look in 0..5) {
        $file=(Resolve-Path "$src/Grove$($frame*100+$look).png").Path
        'data:image/png;base64,'+[Convert]::ToBase64String([IO.File]::ReadAllBytes($file))
    }
}
$page=@"
<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Sloan • Training court</title>
<style>
*{box-sizing:border-box}body{background:#0c1112;color:#f2eee2;margin:3vw;font:15px system-ui}main{max-width:1580px;margin:auto}
header,nav{display:flex;align-items:center;gap:10px;flex-wrap:wrap}h1{font:normal clamp(26px,3vw,42px) Georgia;margin:0 20px 0 0}
p{color:#b9c7c0;line-height:1.6}button,select{background:#1b2526;color:inherit;border:1px solid #434c47;padding:10px 16px;border-radius:4px;font:inherit;cursor:pointer}
button[aria-pressed=true],button:hover{background:#dac494;color:#141b19}
#grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(420px,100%),1fr));gap:18px}
figure{margin:0;cursor:zoom-in}img{display:block;width:100%}figcaption{padding:8px 0;color:#ead5ab}
dialog{width:min(96vw,1040px);padding:10px;border:1px solid #67604c;background:#131919;color:white}dialog::backdrop{background:#000c}nav{margin:10px 0}
</style><main><header><h1>Sloan / Training court</h1><nav id="tabs"></nav></header>
<p>Unity 2022.3 · URP · Select a frame to enlarge. Use the arrow keys to compare looks. F7 cycles these six grades in Sloan’s arena.</p>
<section id="grid"></section><dialog><img id="full" alt=""><nav><button id="prev">←</button><span id="label"></span><button id="next">→</button><button id="close">Close</button></nav></dialog></main>
<script>
const frames=FRAMEDATA, names=['Hearth','Sunbreak','Moonstone','Wildwood','Silver print','Ashfall'], scenes=['Warden','Stillgrove','Earthfall'];
const el=q=>document.querySelector(q),d=el('dialog');let scene=0,look=0;
function openLook(i){look=(i+6)%6;el('#full').src=frames[scene*6+look];el('#label').textContent=scenes[scene]+' / '+names[look];if(!d.open)d.showModal()}
function show(s){
scene=s;el('#grid').replaceChildren();[...el('#tabs').children].forEach((b,i)=>b.setAttribute('aria-pressed',i===s));
names.forEach((n,i)=>{let f=document.createElement('figure');f.tabIndex=0;f.innerHTML='<img alt="'+n+'"><figcaption>0'+(i+1)+' &nbsp; '+n+'</figcaption>';f.firstChild.src=frames[s*6+i];f.onclick=()=>openLook(i);f.onkeydown=e=>{if(e.key==='Enter')openLook(i)};el('#grid').append(f)})}
scenes.forEach((n,i)=>{let b=document.createElement('button');b.textContent=n;b.onclick=()=>show(i);el('#tabs').append(b)});
el('#close').onclick=()=>d.close();el('#prev').onclick=()=>openLook(look-1);el('#next').onclick=()=>openLook(look+1);
document.onkeydown=e=>{if(e.key==='ArrowRight')openLook(look+1);if(e.key==='ArrowLeft')openLook(look-1)};show(0);openLook(2);
</script></html>
"@
[IO.File]::WriteAllText((Join-Path (Get-Location) "$out/SloanLooks.html"),$page.Replace("FRAMEDATA",($frames|ConvertTo-Json -Compress)))
