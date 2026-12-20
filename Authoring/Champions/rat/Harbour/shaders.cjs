// Standalone D3D11 syntax check against the installed URP packages.
const fs=require('fs'),path=require('path'),cp=require('child_process')
const packages=fs.readdirSync('Library/PackageCache')
const fxc='C:/Program Files (x86)/Windows Kits/10/bin/10.0.22621.0/x64/fxc.exe'
function expand(src,folder,stack=[]){
 return src.replace(/^\s*#include\s+"([^"]+)".*$/gm,(match,name)=>{
    let file=path.join(folder,name)
    if(name.startsWith('Packages/')){
        const [,pkg,...rest]=name.split('/')
        file=path.join('Library/PackageCache',packages.find(p=>p.startsWith(pkg+'@'))||pkg,...rest)
    }
    if(stack.includes(file)) return ''
    if(!fs.existsSync(file))return match
    return expand(fs.readFileSync(file,'utf8'),path.dirname(file),[...stack,file])
 })
}
const dir='Assets/ChudSelect/Champions/rat/Resources/DanielHarbour'
for(const name of fs.readdirSync(dir).filter(n=>n.endsWith('.shader'))){
 const src=fs.readFileSync(path.join(dir,name),'utf8')
 const inc=src.match(/HLSLINCLUDE([\s\S]*?)ENDHLSL/)?.[1]||''
 for(const [,program] of src.matchAll(/HLSLPROGRAM([\s\S]*?)ENDHLSL/g)){
 const file=path.join(__dirname,'test.hlsl'),output=path.join(__dirname,'test.cso')
 try {
 fs.writeFileSync(file,expand(inc+'\n'+program,dir).replace(/^\s*#pragma.*$/gm,''))
 for(const [,stage,entry] of program.matchAll(/#pragma\s+(vertex|fragment)\s+(\w+)/g)){
 const target=stage==='vertex'?'vs_5_0':'ps_5_0'
 const args=['/nologo','/Gec','/T',target,'/E',entry,'/D','SHADER_STAGE_'+stage.toUpperCase(),'/D','SHADER_API_D3D11','/D','UNITY_COMPILER_HLSL','/D','SHADER_TARGET=45','/Fo',output]
 console.log(name,stage,entry)
 cp.execFileSync(fxc,[...args,file],{stdio:'inherit'})
 if(program.includes('_MAIN_LIGHT_SHADOWS'))cp.execFileSync(fxc,[...args,'/D','_MAIN_LIGHT_SHADOWS_CASCADE','/D','_SHADOWS_SOFT',file],{stdio:'inherit'})
 }
 } finally {for(const f of [file,output])if(fs.existsSync(f))fs.unlinkSync(f)}
 }
}
console.log('All passes compiled')
