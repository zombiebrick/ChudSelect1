# Pack the original painted stickers in Q E C R order without touching Unity metadata.
$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot/../.."
try {
@"
from PIL import Image, ImageDraw
src=Image.open("Authoring/Source/ZombieBrick/Glyphs.png").convert("RGBA")
if src.size!=(1254,1254): raise ValueError("Review sticker gutters before changing source")
# The impact extends left of centre below the return arrow.
seam=[(590,620),(590,743),(613,831),(602,958),(587,1018),(567,1070),(515,1165),(515,1254)]
regions=[
 [(0,0),(636,0),(636,629),(0,629)],
 [(636,0),(1254,0),(1254,609),(636,619)],
 [(0,636),*seam,(0,1254)],
 [*seam,(1254,1254),(1254,611)]]
sheet=Image.new("RGBA",(512,128))
for i,region in enumerate(regions):
    cut=Image.new("L",src.size)
    ImageDraw.Draw(cut).polygon(region,fill=255)
    sprite=Image.composite(src,Image.new("RGBA",src.size),cut)
    bounds=sprite.getchannel("A").point(lambda a: 255 if a>=128 else 0).getbbox()
    sprite=sprite.crop(bounds)
    sprite.thumbnail((116,116),Image.Resampling.LANCZOS)
    sheet.paste(sprite,(i*128+(128-sprite.width)//2,(128-sprite.height)//2))
    print("QECR"[i],bounds,sprite.size)
sheet.save("Assets/ChudSelect/Frontend/Resources/Aram/Hud/Glyphszombiebrick.png")
"@ | py -
if ($LASTEXITCODE) { throw 'Zombie Brick icon packing failed' }
} finally { Pop-Location }
