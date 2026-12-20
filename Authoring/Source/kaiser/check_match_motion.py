"""Check the exported world-space bone rotations on the shipping armature.
blender -b -noaudio 13-Warden.blend --python-exit-code 1 -P check_match_motion.py
"""
from pathlib import Path
from struct import unpack
from mathutils import Vector, Quaternion
import bpy

base = Path(__file__).resolve().parents[3] / 'Assets/ChudSelect/Champions/kaiser/Resources/Kaiser'
assert Path(bpy.data.filepath).name == '13-Warden.blend'
rig = bpy.data.objects['Regalia'].data.bones
segments = [('Hip','Knee'),('Knee','Foot'),('Arm','Elbow'),('Elbow','Hand')]
clips = {}
skeleton = None
for bank in ('RoyalMotion','RoyalStride','RoyalSpells','RoyalFall','RoyalSip','RoyalDivine','RoyalVariation'):
    with (base / (bank + '.bytes')).open('rb') as data:
        def name():
            return data.read(data.read(1)[0]).decode()
        count, length = unpack('<ii', data.read(8))
        names = [name() for _ in range(count)]
        if skeleton is None:
            skeleton = names
        assert names == skeleton
        for _ in range(length):
            key = name()
            frames, = unpack('<i',data.read(4))
            poses = data.read(28 * frames * count)
            assert len(poses) == frames * count * 28
            if bank != 'RoyalMotion' or key in ('SweepL','SweepR','Fault','Guard','Ascend'):
                assert key not in clips
                clips[key] = (frames,poses)
        assert not data.read(1)
assert len(clips) == 31
samples = 0
worst = 0
for key, (frames, poses) in clips.items():
    maximum = 0
    for i in range(frames):
        joints = {}
        for j, bone in enumerate(skeleton):
            values = unpack('<7f',poses[(i*count+j)*28:(i*count+j+1)*28])
            joints[bone] = Vector(values[:3]), Quaternion((values[6],*values[3:6]))
        for suffix in ('1','-1'):
            for first,second in segments:
                a,b = first+suffix,second+suffix
                point, rotation = joints[a]
                endpoint = point + rotation @ (rig[a].tail_local - rig[a].head_local)
                gap = (endpoint-joints[b][0]).length
                assert gap < .0001,(key,i,a,b,gap)
                maximum = max(gap,maximum)
                samples += 1
    print(f'{key:16} {frames:3d} frames   worst gap {maximum*1000:.6f} mm')
    worst = max(worst,maximum)
print('PASS',len(clips),'actions',samples,'segment checks, maximum gap',worst,'m')
