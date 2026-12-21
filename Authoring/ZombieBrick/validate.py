"""Run from the project root. Only preview writes the staging receipt."""
import hashlib, io, json, math, struct, sys, zlib
from pathlib import Path
from PIL import Image

mode=sys.argv[1]
src=Path('Authoring/Source/ZombieBrick')
build=Path('Authoring/Build/ZombieBrick')
assets=Path('Assets/ChudSelect/Champions/zombiebrick/Resources/ZombieBrick')
live=mode=='published'
def check(ok, what):
    if not ok: raise ValueError(what)
def digest(path): return hashlib.sha256(path.read_bytes()).hexdigest()

audit=json.loads((build/'Audit.json').read_text())
groups=audit['groups']
check(len(audit['bricks'])==len(groups)==20 and groups[-1]=='face','Last brick must be the smile')
check(groups.count('face')==8 and groups.count('heart')==6 and groups.count('paw')==6,'Mask, belly and paw layout')
check(audit['skins']==1 and audit['bones']==28,'Single Alley Cat skin including charm')
check(0<audit['triangles']<=55000,'Triangle budget')
files=[build/'ZombieBrick.fbx',build/'Tab/TabFlipbook.png']
for name in ['Atlas','Surface','AnatomyGame','AnatomyDetail']:
    files.append(src/(name+'.png'))
for path in files:
    if live: check(digest(path)==digest(assets/path.name),str(path)+' differs from published asset')
    if path.suffix=='.png':
        size=2048 if path.stem in ('Atlas','AnatomyGame') else 1024
        with Image.open(path) as im:
            check(im.size==(size,size),str(path))
            if path.stem=='TabFlipbook':
                for i in range(16):
                    x,y=i%4*256,i//4*256
                    check(im.getchannel('A').crop((x,y,x+256,y+256)).getbbox(),f'Empty HUD frame {i}')
model=files[0].read_bytes()
# Read only the imported vertex and cluster streams. Checking the exported
# binary catches unweighted vertices without enabling CPU reads in the game.
def check_skin(fbx):
    check(fbx.startswith(b'Kaydara FBX Binary'),'Expected Blender binary FBX')
    header=struct.Struct('<QQQB' if struct.unpack_from('<I',fbx,23)[0]>=7500 else '<IIIB')
    def children(pos,end):
        while pos+header.size<=end:
            stop,_,size,n=header.unpack_from(fbx,pos)
            if not stop: break
            check(pos<stop<=end,'Bad FBX record')
            start=pos+header.size+n
            yield fbx[start-n:start],fbx[start:start+size],start+size,stop
            pos=stop
    def values(record,kind):
        count,packing,length=struct.unpack_from('<III',record,1)
        check(record[:1]==kind.encode() and packing in (0,1),'Unexpected FBX array')
        raw=record[13:13+length]
        return struct.unpack('<'+str(count)+kind,zlib.decompress(raw) if packing else raw)
    vertices=0
    clusters=[]
    for name,_,start,stop in children(27,len(fbx)):
        if name!=b'Objects': continue
        for kind,props,lo,hi in children(start,stop):
            if kind==b'Geometry' and b'AlleyCat\0\1Geometry' in props:
                verts=next(a for key,a,*_ in children(lo,hi) if key==b'Vertices')
                vertices=len(values(verts,'d'))//3
            if kind==b'Deformer' and props.endswith(b'Cluster'):
                arrays={key:a for key,a,*_ in children(lo,hi)}
                clusters.append((values(arrays[b'Indexes'],'i'),values(arrays[b'Weights'],'d')))
    check(vertices>0 and len(clusters)==28,'Expected one body with 28 weighted bones')
    totals=[0.0]*vertices
    for indices,weights in clusters:
        check(len(weights)==len(indices)>0,'Empty or mismatched weight cluster')
        for i,w in zip(indices,weights):
            check(0<=i<vertices and 0<=w<=1,'Invalid vertex or skin weight')
            totals[i]+=w
    check(all(abs(t-1)<1e-4 for t in totals),'Unbound or unnormalized skin vertex')
check_skin(model)
payload=(assets if live else build)/'Performance.bytes'
data=io.BytesIO(payload.read_bytes())
def unpack(fmt):
    return struct.unpack('<'+fmt,data.read(struct.calcsize('<'+fmt)))
def label(): return data.read(unpack('B')[0]).decode('ascii')
clips='Waiting Bashful Bound Sidestep Throw Scratch Nya Tab Recall Catastrophe Vault Land Brace Flinch Pulse Adjust Inspect Hide Preen Collapse Pop'.split()
check(unpack('iii')==(0x5A424D31,27,len(clips)),'Pose library header')
rig='Hip Chest Head ArmL ElbowL HandL ArmR ElbowR HandR LegL KneeL FootL LegR KneeR FootR Jaw EyeL EyeR LidL LidR EarL EarR Bangs Scarf Cape Heart Guts'.split()
check([label() for _ in rig]==rig,'Unexpected bone order')
for name in rig+['AlleyCat','Jar','Tab','Paw']+[f'Brick{i:02}' for i in range(20)]:
    check(model.count(name.encode()+b'\x00\x01Model')==1,name+' FBX node missing or ambiguous')
stats=json.loads((build/'Performance.json').read_text())
for name in clips:
    duration,movers=stats[name]
    check(label()==name and unpack('i')[0]==duration and duration>0,name+' timeline')
    moved=set()
    peak=0
    for i in range(duration+1):
        pos=unpack('4f')
        check(all(map(math.isfinite,pos)) and 0<pos[-1]<2,name+' invalid motion')
        peak=max(peak,pos[-1])
        pose=[unpack('4h') for _ in rig]
        if not i: bind=pose
        for j,q in enumerate(pose):
            check(abs(sum(v*v for v in q)**.5-32767)<2,name+' rotation '+rig[j])
            if q!=bind[j]: moved.add(j)
    check(len(moved)==movers and movers>=3,name+' stale pose counts')
    if name in ('Waiting','Bashful','Bound','Sidestep','Pulse','Adjust','Inspect','Hide'): check(pose==bind,name+' loop seam')
    if name=='Pulse': check(peak>1.1 and {15,25,26}<=moved,'Missing exposed heartbeat')
check(not data.read(1),'Trailing animation data')
if live:
    hud=Path('Assets/ChudSelect/Frontend/Resources/Aram/Hud/Glyphszombiebrick.png')
    with Image.open(hud) as im:
        check(im.size==(512,128) and all(im.getchannel('A').crop((x,0,x+128,128)).getbbox() for x in range(0,512,128)),'Ability art')
    for i in range(3): check((assets/f'Slide{i}.wav').read_bytes()[:4]==b'RIFF','Slide sound')
    for art in ['PawDrop.anim','StreetShow.prefab','StreetMagic.png','Arcana.png']: check((assets/'FX'/art).stat().st_size>0,art)
else:
    receipt=build/'Bundle.json'
    sources=[src/n for n in ['HoodPrint.png','Anatomy.png','StreetArt.png','AlleyCat.png','Sprays.png','Glyphs.png','ZombieBrick.blend','Performance.blend','Tab.blend']]
    scripts=Path('Authoring/ZombieBrick')
    inputs=files+sources+[payload,build/'Performance.json',build/'Audit.json']+list(scripts.glob('*.py'))+list(scripts.glob('*.ps1'))
    hashes={str(p):digest(p) for p in inputs}
    if mode=='preview': receipt.write_text(json.dumps(hashes,indent=2))
    else: check(hashes==json.loads(receipt.read_text()),'Stale build. Rebuild and inspect before publishing.')
print(mode,'PASS',audit['triangles'],'triangles, 20 bricks, 1 skin, 28 bones, 27 animated joints,',len(clips),'tracks, 16 HUD frames')
