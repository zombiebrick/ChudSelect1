param([Parameter(Mandatory)][string]$Sound,[Parameter(Mandatory)][string]$Paw)
$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot/../.."
try{
 $ff=py -c "import imageio_ffmpeg;print(imageio_ffmpeg.get_ffmpeg_exe())"
 $r='Assets/ChudSelect/Champions/zombiebrick/Resources/ZombieBrick'
 & $ff -y -loglevel error -i $Sound -vn -af "atrim=start=2.675:end=6.055,asetpts=PTS-STARTPTS" -c:a pcm_s16le "$r/Totem.wav"
 if($LASTEXITCODE){throw 'Totem extraction'}
 # 55 source frames, preserving original aspect ratio and framerate.
 & $ff -y -loglevel error -i $Paw -an -vf "scale=162:288:flags=lanczos,tile=8x7:padding=0:margin=0,pad=2048:2048:0:0" -frames:v 1 "$r/Paws.png"
 if($LASTEXITCODE){throw 'Paw clip packing'}
 # Pack the nine painted stickers into padded cells.
 $columns=@(@(0,395,829,1254),@(0,426,820,1254),@(0,370,791,1254))
 $y=0,431,806,1254
 $filters=foreach($i in 0..8){
   $u=$i%3;$v=[math]::Floor($i/3);$x=$columns[$v]
   "[0:v]format=rgba,crop=$($x[$u+1]-$x[$u]):$($y[$v+1]-$y[$v]):$($x[$u]):$($y[$v]),scale=332:332:force_original_aspect_ratio=decrease,pad=340:340:(ow-iw)/2:(oh-ih)/2:color=black@0[s$i]"
 }
 $pack=($filters -join ';')+';[s0][s1][s2][s3][s4][s5][s6][s7][s8]xstack=inputs=9:grid=3x3,pad=1024:1024:2:2:color=black@0'
 & $ff -y -loglevel error -i Authoring/Source/ZombieBrick/Candy.png -filter_complex $pack -frames:v 1 "$r/Candy.png"
 if($LASTEXITCODE){throw 'Sticker packing'}
 foreach($name in 'Paws.png','Totem.wav','Candy.png'){
   if(Test-Path "$r/$name.meta"){continue}
   $template=if($name -like '*.wav'){'Slide0.wav'}else{'TabFlipbook.png'}
   $meta=(Get-Content "$r/$template.meta" -Raw) -replace 'guid: [a-f0-9]+',("guid: "+[guid]::NewGuid().ToString('N'))
   $meta.Replace('compressionFormat: 1','compressionFormat: 0').Replace('normalize: 1','normalize: 0').Replace('preloadAudioData: 0','preloadAudioData: 1')|Set-Content "$r/$name.meta"
 }
}finally{Pop-Location}
