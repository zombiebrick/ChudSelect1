import {build} from 'esbuild'
import fs from 'node:fs'
import {deflateSync} from 'node:zlib'
import {fileURLToPath} from 'node:url'
process.chdir(fileURLToPath(new URL('.',import.meta.url)))
let dev=process.argv.includes('--dev')
const js=(await build({entryPoints:['src/main.js'],bundle:true,format:'iife',target:'es2021',minify:!dev,write:false,legalComments:'inline',define:{'process.env.NODE_ENV':'"production"',__DEV__:dev?'true':'false'},plugins:[{name:'models',setup(b){ b.onLoad({filter:/\.glb$/},({path})=>({contents:deflateSync(fs.readFileSync(path),{level:dev?1:9}),loader:'binary'})) }}]})).outputFiles[0].text
let font=(name,weight,style,id)=>`@font-face{font-family:${id};src:url(data:font/woff2;base64,${fs.readFileSync('node_modules/@fontsource/'+name+'/files/'+name+'-latin-'+weight+'-'+style+'.woff2').toString('base64')}) format('woff2');font-weight:${weight};font-style:${style}}`
let fonts=font('kanit',900,'italic','Punch')+font('barlow-condensed',800,'italic','Cond')+font('nunito-sans',800,'normal','UI')+font('nunito-sans',900,'normal','UI')
const read=file=>fs.readFileSync('src/'+file,'utf8')
let html=read('index.html').replace('/*style*/',()=>fonts+'\n'+read('style.css')+'\n'+read('hub.css')).replace('/*game*/',()=>js.replace(/<\/script/ig,'<\\/script'))
const credits='pixiv three-vrm '+read('spring/LICENSE')+'\n'+['three','fflate','peerjs','@fontsource/kanit','@fontsource/barlow-condensed','@fontsource/nunito-sans'].map(name=>name+'\n'+fs.readFileSync('node_modules/'+name+'/LICENSE','utf8')).join('\n');html=html.replace('</body>',()=>'<script type="text/plain" id="licenses">'+credits+'</script></body>')
fs.writeFileSync(dev?'dev.html':'../game.html',html)
console.log('Built',Math.round(html.length/1024),'KB')
