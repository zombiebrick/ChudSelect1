"""Render 16 original Q/E/C/R silhouettes with Pillow. Coordinates use a 100-unit artboard."""
from pathlib import Path
from math import cos,sin,radians
from PIL import Image,ImageDraw
root=Path(__file__).resolve().parents[2]
out=root/'Assets/ChudSelect/Frontend/Resources/Aram/Hud'
proof=Image.new('RGB',(736,864),'#10242a')
s=8
def path(*p,c=255,mirror=False):
    xy=[(int(x*s),int(y*s)) for x,y in zip(p[::2],p[1::2])]
    d.polygon(xy,fill=c)
    if mirror:d.polygon([(100*s-x,y) for x,y in xy],fill=c)
def oval(x,y,rx,ry,c=255):
    d.ellipse([(x-rx)*s,(y-ry)*s,(x+rx)*s,(y+ry)*s],c)
def spark(x,y,r,c=255):
    path(x,y-r,x+.24*r,y-.23*r,x+r,y,x+.24*r,y+.23*r,x,y+r,x-.24*r,y+.23*r,x-r,y,x-.24*r,y-.23*r,c=c)
def turn(points,a):
    v=radians(a)
    coords=[]
    for x,y in zip(points[::2],points[1::2]):
        coords.extend((50+(x-50)*cos(v)-(y-50)*sin(v),50+(x-50)*sin(v)+(y-50)*cos(v)))
    return coords
def finish(hero):
    atlas=Image.new('RGBA',(1024,256),'white')
    for j in range(4):
        mask=board.crop((j*800,0,j*800+800,800)).resize((256,256),Image.Resampling.LANCZOS)
        assert 0.1<mask.histogram()[255]/65536<.7
        glyph=Image.new('RGBA',mask.size,'white')
        glyph.putalpha(mask)
        atlas.paste(glyph,(j*256,0))
        k=['rat','burger','crab','kaiser'].index(hero)
        for size,dy in ((164,0),(42,169)):
            proof.paste('#ffebbe',(10+184*j,216*k+dy,10+184*j+size,216*k+dy+size),mask.resize((size,size),Image.Resampling.LANCZOS))
    atlas.save(out/('Glyphs'+hero+'.png'))
def start():
    global board
    board=Image.new('L',(3200,800))
def slot(i):
    global d

    # Pillow's offset isn't a drawing operation, so use a separate tile.
    global tile,index
    if i:board.paste(tile,(index*800,0))
    index=i
    tile=Image.new('L',(800,800))
    d=ImageDraw.Draw(tile)
def seal(hero):
    board.paste(tile,(index*800,0))
    finish(hero)

start()
# Chomp. Upper incisors deliberately longer than lower teeth.
slot(0)
path(8,39,18,22,35,13,50,10,50,24,42,40,34,27,26,31,23,55,16,42,mirror=True)
path(12,58,28,73,34,56,41,76,50,65,50,91,31,86,20,77,mirror=True)
spark(50,51,9)
# Sewer dive. Wake around a pointed downward dive.
slot(1)
oval(50,70,45,18)
oval(50,68,38,11,0)
path(29,52,41,49,40,29,32,10,51,19,60,33,62,48,71,46,52,74)
path(6,23,21,32,25,45,16,39,mirror=True)
# Cigarette with flare and smoke.
slot(2)
path(8,75,62,50,69,65,15,90)
path(22,67,29,85,34,82,27,64,c=0)
path(67,48,75,44,82,59,74,63)
path(75,40,64,31,63,22,72,12,73,5,80,15,73,25)
spark(86,34,10)
# Rush. Pulse with hooked lightning.
slot(3)
path(60,5,80,5,56,39,77,38,27,96,42,57,22,57)
path(3,47,22,38,32,38,26,47)
path(12,28,34,19,45,19,39,28)
path(53,75,65,61,95,52,82,65)
path(38,89,54,80,69,78)
seal('rat')

start()
# Burger in flight.
slot(0)
oval(59,43,33,24)
path(18,43,97,43,97,80,18,80,c=0)
for x,y in [(41,32),(56,26),(72,33)]: oval(x,y,3,2,0)
path(23,48,94,48,94,57,65,57,56,65,48,57,23,57)
path(26,63,42,63,56,72,69,63,91,63,84,77,34,77)
path(4,39,24,33,20,39)
path(1,55,18,49,18,55)
path(8,70,20,63,24,70)
# Stomp, tread and impact.
slot(1)
path(24,12,51,12,51,39,61,44,71,43,84,51,84,57,23,57,23,41,29,35)
path(39,23,55,23,55,28,39,28,c=0)
path(22,62,85,62,80,70,55,70,48,66,42,70,22,70)
path(5,50,17,64,16,71,5,67,mirror=True)
path(51,96,39,82,13,87,28,75,70,75,90,88,61,82)
# Gem facets.
slot(2)
path(24,19,38,19,30,40,7,40,mirror=True)
path(45,19,55,19,63,40,37,40)
path(7,46,30,46,45,85,mirror=True)
path(37,46,63,46,50,79)
spark(80,13,11)
# Spaceglider, delta wing and contrails.
slot(3)
path(93,7,82,68,61,57,49,85,39,62,16,53,43,40,31,25)
path(81,19,62,46,47,49,c=0)
path(11,92,25,63,36,68)
path(5,71,9,58,19,61)
spark(15,24,12)
seal('burger')

start()
# Bober's rounded ears and square teeth with a return arc.
slot(0)
oval(50,54,30,24)
for x in (26,74):oval(x,37,10,10)
oval(50,61,9,6,0)
path(30,44,44,48,41,53,34,51,mirror=True,c=0)
path(39,73,48,73,48,91,39,89,mirror=True)
path(12,59,7,42,16,25,35,13,56,11,71,16,76,10,89,32,65,28,71,23,54,18,34,21,17,34)
# Literature. Page crease and floating rune.
slot(1)
path(47,42,33,31,12,29,12,71,34,74,47,81,mirror=True)
path(4,39,7,39,7,76,35,80,50,87,50,92,30,86,4,82,mirror=True)
path(19,40,36,43,42,47,42,51,19,46,mirror=True,c=0)
path(19,54,36,57,42,61,42,65,19,60,mirror=True,c=0)
spark(50,20,17)
# Heart and heal.
slot(2)
for x in (30,70):oval(x,40,22,22)
path(11,51,50,90,89,51,50,32)
path(44,31,56,31,56,43,68,43,68,55,56,55,56,67,44,67,44,55,32,55,32,43,44,43,c=0)
# Eagle dive.
slot(3)
path(50,81,40,67,17,53,33,54,12,39,28,42,6,15,32,29,43,47,50,46,mirror=True)
path(46,50,38,30,50,34,62,30,54,50)
path(44,64,54,66,59,73,50,89,45,75)
path(39,55,49,58,44,62,mirror=True,c=0)
seal('crab')

start()
# Flanged mace + fault.
slot(0)
path(14,70,44,40,52,48,21,79)
path(8,64,31,87,25,93,2,70)
path(38,26,51,28,50,15,62,18,69,7,85,23,73,29,76,41,63,40,65,54)
path(39,90,58,70,68,71,95,49,81,72,90,79,63,79)
# Hellgate.
slot(1)
path(50,93,27,73,16,52,12,14,33,24,50,8,50,21,33,36,22,30,27,53,38,69,50,79,mirror=True)
path(50,71,36,56,36,43,50,30,64,43,64,56)
path(46,44,54,44,54,56,50,63,46,56,c=0)
# Vortex.
slot(2)
for angle in (0,120,240):
    path(*turn((20,29,34,13,47,9,64,10,72,17,81,16,78,29,59,37,66,24,48,20,32,23),angle))
spark(50,50,15)
# Thorn crown.
slot(3)
path(9,23,30,42,24,19,41,34,50,6,50,58,22,58,mirror=True)
path(23,64,77,64,69,72,31,72)
path(30,79,43,79,50,86,57,79,70,79,50,94)
path(50,31,56,43,50,54,44,43,c=0)
seal('kaiser')
(root/'Library/AramPhotos').mkdir(exist_ok=True,parents=True)
proof.save(root/'Library/AramPhotos/glyphs.png')




