"""Apply to Ben_14_Stride or Ben_12_Handling. Append -- --review for a contact sheet."""
import bpy as b
from math import sin, cos, pi, radians, sqrt
from mathutils import Matrix, Vector as V, Euler
from pathlib import Path
import sys

root=Path(__file__).resolve().parents[3]
stage=b.context.scene
rig=b.data.objects['BenRig']
bones=rig.pose.bones
idle=b.data.actions['BEN_Idle']
rig.animation_data.action=idle
stage.frame_set(1)
rest={q.name:q.rotation_quaternion.copy() for q in bones}
takes={'Forward':(0,-1),'Back':(0,1),'Right':(-1,0),'Left':(1,0)}
frames=16

def rotation(k,m):
    axis=bones[k].bone.matrix_local.to_3x3()
    bones[k].rotation_quaternion=(axis.transposed()@m@axis).to_quaternion()

def turn(k,x=0,y=0,z=0):
    rotation(k,Euler(tuple(map(radians,(x,y,z)))).to_matrix())

def ramp(a,z,u):
    t=min(1,max(0,(u-a)/(z-a)))
    return t*t*(3-2*t)

def plant(side,x,y,drop,pitch,yaw):
    # Account for the toe pivot as the leading sole rolls onto its heel.
    a,d,h=[bones[key+str(side)].bone.head_local for key in ('Hip','Knee','Foot')]
    ankle=h+V((x,y,drop+.09*abs(sin(radians(pitch)))))
    f=ankle-a
    reach=f.length
    upper=(d-a).length
    lower=(h-d).length
    assert abs(upper-lower)<reach<upper+lower,reach
    f.normalize()
    pole=V((side*.21,-1,0))
    t=(upper*upper-lower*lower+reach*reach)/(2*reach)
    knee=a+f*t+(pole-f*pole.dot(f)).normalized()*sqrt(upper*upper-t*t)
    hip=(d-a).rotation_difference(knee-a).to_matrix()
    shin=(h-d).rotation_difference(ankle-knee).to_matrix()
    shoe=Euler((radians(pitch),0,radians(yaw))).to_matrix()
    rotation('Hip'+str(side),hip)
    rotation('Knee'+str(side),hip.transposed()@shin)
    rotation('Foot'+str(side),shin.transposed()@shoe)
    return ankle

def animate(label,x,y):
    name='BEN_Brake'+label
    if name in b.data.actions:b.data.actions.remove(b.data.actions[name])
    action=b.data.actions.new(name)
    rig.animation_data.action=action
    action.use_fake_user=True
    prev={}
    max_error=0
    for i in range(frames+1):
        u=i/frames
        # Contact, compression, arm overshoot, then the loaded leg pushes upright.
        slide=ramp(-.09,.21,u)*(1-ramp(.46,.92,u))
        sink=ramp(-.1,.34,u)*(1-ramp(.49,.88,u))
        drag=ramp(0,.31,u)*(1-ramp(.44,.84,u))
        catch=ramp(.43,.68,u)*(1-ramp(.68,1,u))
        shock=sin(2*pi*ramp(.1,.58,u))*slide
        side=x if x else 1
        drop=.042+.238*slide+.079*sink
        for q in bones:q.matrix_basis=Matrix.Identity(4)
        targets={}
        for s in (-1,1):
            lead=s==side
            length=.689*slide if lead else -.117*sink
            # Gather the extended shoe under the hip after the planted skid.
            lift=.084*sin(pi*ramp(.52,.94,u))**2 if lead else 0
            targets[s]=plant(s,x*length+s*.053*slide,y*length+(.088*sink if x and not lead else -.076*slide if x else 0),
                drop+lift,(4 if y>0 else -13)*drag if lead else 0,s*(7+12*slide))
        turn('Body',4+21*y*slide+8*catch,-23*x*slide,side*(15*sink-7*catch))
        turn('Spine',7*catch+4*shock,-7*x*drag,-side*9*drag)
        turn('Chest',-3*drag,4*x*catch,-side*16*drag)
        turn('Neck',-6*y*slide,6*x*slide,side*8*slide)
        turn('Head',-4-10*y*slide-9*catch+4*shock,14*x*drag,-side*8*shock)
        turn('Clavicle1',-7*drag,-11*drag,-9*y*drag)
        turn('Arm1',29*y*drag-16*catch,-58*drag,6*shock)
        turn('Glove1',-16-18*sink-10*catch,6*shock)
        turn('Fist1',6*shock,9*drag)
        turn('Clavicle-1',-5*drag,6*drag)
        turn('Arm-1',-10-25*slide+10*catch,21*drag,-14*drag+4*shock)
        turn('Glove-1',9-9*drag+7*shock)
        turn('Fist-1',10*catch-7*shock,0,-24*drag)
        b.context.view_layer.update()
        for s,target in targets.items():
            max_error=max(max_error,(bones['Foot'+str(s)].head-target).length)
        for q in bones:
            if q.name in ('Vintage','Root','Meal'):continue
            pose=q.rotation_quaternion.slerp(rest[q.name],ramp(.76,1,u))
            if i:pose.make_compatible(prev[q.name])
            q.rotation_quaternion=prev[q.name]=pose
            q.keyframe_insert('rotation_quaternion',frame=1+i)
    print(name,'ankle error',max_error)
    assert max_error<.0001

for name,direction in takes.items():animate(name,*direction)
rig.animation_data.action=idle
stage.frame_set(1)
b.ops.wm.save_as_mainfile(filepath=str(root/'Authoring/Source/burger/Ben_15_Brake.blend'),copy=True)

if '--review' in sys.argv:
    stage.render.engine='CYCLES'
    stage.cycles.samples=4
    stage.cycles.use_denoising=True
    stage.cycles.max_bounces=3
    stage.world=b.data.worlds.new('Studio')
    stage.world.color=(.15,.17,.22)
    obj=b.data.objects['BenEveryday']
    obj.hide_set(False)
    for o in stage.objects:o.hide_render=True
    for i,(name,angle) in enumerate(zip(takes,[43,-36,-5,2])):
        rig.animation_data.action=b.data.actions['BEN_Brake'+name]
        for row,n in enumerate((6,12)):
            stage.frame_set(n)
            snap=b.data.meshes.new_from_object(obj.evaluated_get(b.context.evaluated_depsgraph_get()))
            copy=b.data.objects.new(name,snap)
            stage.collection.objects.link(copy)
            copy.rotation_euler.z=radians(angle)
            copy.location=((i-1.5)*2.56,0,(1-row)*2.85-min(v.co.z for v in snap.vertices))
    for pos,power in [((-4,-6,8),1600),((4,-3,5),600),((1,3,7),1300)]:
        b.ops.object.light_add(type='AREA',location=pos)
        o=b.context.object
        o.rotation_euler=(V((0,0,2.65))-o.location).to_track_quat('-Z','Y').to_euler()
        o.data.energy=power
        o.data.size=6
    b.ops.object.camera_add(location=(0,-15,4.2))
    cam=stage.camera=b.context.object
    cam.rotation_euler=(V((0,0,2.65))-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.type='ORTHO'
    cam.data.ortho_scale=10.6
    stage.render.resolution_x=1040
    stage.render.resolution_y=550
    stage.render.resolution_percentage=100
    stage.render.filepath=str(root/'Docs/Champions/burger/Previews/Brake.png')
    b.ops.render.render(write_still=True)
