// Offline preview only. Run from project root on a freshly synced, idle review copy.
const fs=require('fs'), path=require('path')
const dir='Library/AramReview/Assets/ChudSelect/'
if(!fs.existsSync('Library/AramReview/Library/ChudTools/isolated'))throw Error("No isolated copy")
function patch(file,changes){
 const src='Assets/ChudSelect/'+file,dst=dir+file
 if(fs.realpathSync(dst)===fs.realpathSync(src))throw Error('Linked tree')
 let s=fs.readFileSync(src,'utf8').replaceAll('\r\n','\n')
 for(let [a,b] of changes){if(!s.includes(a))throw Error(a);s=s.replace(a,b)}
 fs.writeFileSync(dst,s)
}
patch('Editor/ChudTools/LiveBridge.cs',[
['static string Capture(Request q,Transform root)',"static readonly System.Collections.Generic.Dictionary<string,Texture2D> studyMaps=new System.Collections.Generic.Dictionary<string,Texture2D>();\n        static Texture2D StudyTexture(string name)\n        {\n            if(!studyMaps.TryGetValue(name,out var tex) || !tex)\n            {\n                tex=new Texture2D(2,2,TextureFormat.RGBA32,true,false);\n                if(!tex.LoadImage(File.ReadAllBytes(Path.GetFullPath(\"../../Authoring/Source/Titan/SurfaceStudy/Tiles/\"+name+\".png\")),true) || tex.width!=1024) throw new Exception(\"Map \"+name);\n                tex.wrapMode=TextureWrapMode.Repeat; tex.filterMode=FilterMode.Trilinear;tex.anisoLevel=4;\n                studyMaps[name]=tex;\n            }\n            return tex;\n        }\n        static string Capture(Request q,Transform root)\n        {\n            if(q.property!=\"surface\")return CaptureMain(q,root);\n            string[] roads={\"Slate\",\"Slate\",\"Slate\",\"Wash\",\"Moss\",\"Chalk\",\"Basalt\",\"Brick\",\"Inlay\"};\n            if(q.id<0 || q.id>=roads.Length)throw new ArgumentException(\"study\");\n            Shader.SetGlobalTexture(\"_StudyRoad\",StudyTexture(roads[q.id]));\n            Shader.SetGlobalTexture(\"_StudyBank\",StudyTexture(\"Bank\"));\n            Shader.SetGlobalTexture(\"_StudyWall\",StudyTexture(\"Wall\"));\n            Shader.SetGlobalFloat(\"_Study\",q.id);\n            try{return CaptureMain(q,root);}\n            finally{Shader.SetGlobalFloat(\"_Study\",0);}\n        }\n        static string CaptureMain(Request q,Transform root)"]
])
patch('Champions/rat/Resources/DanielHarbour/Brine.shader',[
['TEXTURE2D(_Pavers);','TEXTURE2D(_Pavers); TEXTURE2D(_StudyRoad); TEXTURE2D(_StudyBank); float _Study;'],
['if(_TitanExcavation>.5)',"if(_Study>.5){\n                            half3 slab=SAMPLE_TEXTURE2D(_StudyRoad,sampler_Patina,p.xz/9.0).rgb;\n                            half3 moss=SAMPLE_TEXTURE2D(_StudyBank,sampler_Patina,p.xz/10.0).rgb;\n                            float pathMask=1-smoothstep(-.5,.53,edge+weather.x*.42);\n                            if(_Study<1.5)baseCol=lerp(baseCol,slab,road);\n                            else{\n                                baseCol=lerp(moss,slab,pathMask);\n                                baseCol*=.96+.10*weather.y;\n                                // Thin inlaid brass only at the boundary of traversal.\n                                float trimEdge=1-smoothstep(.045,.079+filterWidth,abs(edge+.21));\n                                baseCol=lerp(baseCol,half3(.27,.18,.09),trimEdge*detail*.65);\n                                grain.r*=.18;\n                            }\n                        }\n                        if(_TitanExcavation>.5)"],
['(_Hunt>.5?.34:.62)','(_Hunt>.5?(_Study>1.5?.08:.34):.62)'],
['c=lerp(c,baseCol,.55);','c=lerp(c,baseCol,_Study>1.5?.94:.55);'],
['shadow*glint*(.08+.62*wear)','shadow*glint*(_Study>1.5?.12:1)*(.08+.62*wear)']
])
patch('Resources/Titan/Vespers.shader',[
['float4 _HuntCloud;','float4 _HuntCloud; float _Study; TEXTURE2D(_StudyWall);'],
['float relief=dot(rock',"if(_Study>1.5 && _Kind==3){\n            half3 stone=SAMPLE_TEXTURE2D(_StudyWall,sampler_Stone,i.ws.zy*.17).rgb*axis.x\n                       +SAMPLE_TEXTURE2D(_StudyWall,sampler_Stone,i.ws.xz*.17).rgb*axis.y\n                       +SAMPLE_TEXTURE2D(_StudyWall,sampler_Stone,i.ws.xy*.17).rgb*axis.z;\n            rock=lerp(rock,stone,.93);\n        }\n        float relief=dot(rock"],
['gradient*.022','gradient*(_Study>1.5 && _Kind==3?.006:.022)'],
['Light l=HeroMainLight(i.ws);','if(_Study>1.5 && _Kind==3)wear=lerp(wear,half3(.5,.46,.42),.82);\n    Light l=HeroMainLight(i.ws);']
])
patch('Resources/Titan/Maple.shader',[
['half4 Leaf(V i){','float _Study; half4 Leaf(V i){'],
['colour=.78*lerp(colour,luma.xxx,.18);','colour=.78*lerp(colour,luma.xxx,_Study>1.5?.48:.18); if(_Study>1.5)colour*=i.p.y<2?.38:.78;']
])

