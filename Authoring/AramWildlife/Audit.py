from pathlib import Path
import struct
from PIL import Image,ImageDraw
base=Path(__file__).resolve().parents[2]
im=Image.new('RGB',(1024,360),'#707778')
draw=ImageDraw.Draw(im)
for j,name in enumerate(('Marshwing','Jewelwing','Lanternfly')):
    stream=(base/f'Assets/ChudSelect/Frontend/Resources/Aram/{name}.bytes').open('rb')
    n,=struct.unpack('<I',stream.read(4))
    print(name,n)
    for i in range(n):
        idx,*v=struct.unpack('<B9f',stream.read(37))
        assert max(map(abs,v))<.51 and idx<4
        size=[360,345,880][j]
        draw.polygon([(172+340*j+size*x,124-size*z) for x,y,z in zip(v[::3],v[1::3],v[2::3])],fill=['#140f22','#15b9da','#62efce','#fff0bb'][idx])
    assert not stream.read(1)
im.save(base/'Library/Wildlife.png')
