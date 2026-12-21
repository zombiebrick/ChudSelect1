"""Repack full-resolution commissioned layout: source pixels only, no drawn motifs."""
from pathlib import Path
from PIL import Image, ImageChops, ImageFilter
root=Path(__file__).resolve().parents[1]/'Source'/'ZombieBrick'
art=Image.open(root/'StreetArt.png').convert('RGB')
assert art.size==(1254,1254)
def scale(img,size):
    return img.resize(size,Image.Resampling.LANCZOS)
atlas=scale(art.crop((528,475,966,1218)),(2048,2048))
def place(crop,uv):
    x,y,r,b=uv
    atlas.paste(scale(art.crop(crop),(r-x,b-y)),(x,y))
place((0,0,627,423),(0,0,1024,631))
place((627,0,1254,469),(1024,0,2048,631))
place((0,421,424,739),(0,641,700,1142))
place((0,743,514,1002),(0,1145,741,1645))
place((982,677,1207,928),(1536,1024,2048,1536))
sprays=Image.open(root/'Sprays.png').convert('RGB')
for j,(x,y) in enumerate([(0,0),(1,0),(0,1)]):
    tile=sprays.crop((x*627+5,y*627+5,x*627+622,y*627+622))
    atlas.paste(scale(tile,(1024,1024)),(x*1024,y*1024))
def relief(img,mask):
    height=scale(img.convert('L'),(1024,1024))
    def slope(x,y):
        return ImageChops.subtract(ImageChops.offset(height,x,y),ImageChops.offset(height,-x,-y),1.6,128)
    return Image.merge('RGB',(slope(1,0),slope(0,-1),scale(mask,height.size)))
# Separate saturated pink/turquoise/cream enamel from iron-rich unpainted clay.
r,g,b=atlas.split()
paint=ImageChops.lighter(ImageChops.subtract(b,g).point(lambda v:min(255,v*4)),
                         g.point(lambda v:max(0,min(255,(v-115)*4))))
relief(atlas,paint).save(root/'Surface.png')
atlas.save(root/'Atlas.png')
skin=Image.open(root/'Anatomy.png').convert('RGB')
skin=scale(skin,(1024,1024))
skin.paste(scale(sprays.crop((641,641,1239,1239)),(256,256)),(512,512))
full=Image.new('RGB',(2048,2048),(68,30,45))
full.paste(skin)
# One uninterrupted cloth island. The illustrated ink varies with the same
# fibre grain as the surrounding purple and bakes into the existing maps.
fleece=scale(sprays.crop((641,641,1239,1239)),(1024,1024))
ink=scale(Image.open(root/'HoodPrint.png').convert('RGBA'),(428,392))
patch=(298,291,726,683)
grain=fleece.crop(patch).convert('L').point(lambda v: min(255,140+v))
tint=ImageChops.multiply(ink.convert('RGB'),grain.convert('RGB'))
fleece.paste(tint,patch[:2],ink.getchannel('A').point(lambda a: round(.83*a)))
full.paste(fleece,(1024,0))
full.paste(Image.open(root/'AlleyCat.png').convert('RGB'),(0,1024))
skin=full
relief(skin,skin.convert('L').filter(ImageFilter.GaussianBlur(2))).save(root/'AnatomyDetail.png')
skin.save(root/'AnatomyGame.png')
