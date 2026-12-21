$ErrorActionPreference="Stop"
$dst="Assets/ChudSelect/Champions/zombiebrick/Resources/ZombieBrick/FX"
$ff=py -c "import imageio_ffmpeg;print(imageio_ffmpeg.get_ffmpeg_exe())"
$ref=Get-Item "$HOME/Downloads/VID_20261221_045957_726.mp4","$HOME/Downloads/VID_20261221_055650_937.mp4"
$music="$HOME/Downloads/Y2Mate.is - Official Music Video Perfume.mp3"
& $ff -y -v error -ss 74 -i $music -t 10 -af "afade=t=in:d=0.035,afade=t=out:st=9.6:d=0.4" -ar 44100 -ac 2 "$dst/Electro.wav"
& $ff -y -v error -i $ref[0].FullName -i $ref[1].FullName -filter_complex "[0:v]fps=16,scale=174:310,setsar=1[a];[1:v]fps=16,scale=174:310,setsar=1[b];[a][b]concat=n=2:v=1:a=0,pad=176:312:1:1,tile=8x6" -frames:v 1 "$dst/Idol.png"
py "$PSScriptRoot/Tsumugi.py"
if($LASTEXITCODE){throw "VOICEVOX generation failed"}
