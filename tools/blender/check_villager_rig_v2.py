"""Motion and neutral-shape checks for the standing rig and a visible gaze demo."""
import json
import math
import sys
from pathlib import Path
import bpy
from mathutils import Vector

HERE=Path(__file__).resolve().parent
ROOT=HERE.parent.parent
OUT=ROOT/'art/blender/personnage-rig-v02'
sys.path.insert(0,str(HERE))
from build_villager_animation_demo import stage,render

bpy.ops.wm.open_mainfile(filepath=str(OUT/'personnage-squelette-complet.blend'))
rig=bpy.data.objects['RIG_Villageois']
mesh=bpy.data.objects['Villageois_Original_Articule']
target=rig.pose.bones['CTRL_Regard']
scene=bpy.context.scene

def target_at(dx,dy=0,dz=0):
    target.location=target.bone.matrix_local.to_3x3().inverted() @ Vector((dx,dy,dz))
    bpy.context.view_layer.update()
    scene.frame_set(scene.frame_current)

def head_forward():
    pb=rig.pose.bones['Head']
    rotation=pb.matrix.to_3x3() @ pb.bone.matrix_local.to_3x3().inverted()
    return rotation @ Vector((0,-1,0))

tests={}
for name,dx,dy,dz in [('center',0,0,0),('left',1.25,0,0),('right',-1.25,0,0),('up',0,0,.6),('down',0,0,-.6)]:
    target_at(dx,dy,dz)
    direction=head_forward()
    yaw=math.degrees(math.atan2(direction.x,-direction.y))
    pitch=math.degrees(math.asin(max(-1,min(1,direction.z))))
    tests[name]={'yaw_degrees':yaw,'pitch_degrees':pitch}
assert abs(tests['center']['yaw_degrees'])<.1
assert tests['left']['yaw_degrees']>35 and tests['right']['yaw_degrees']<-35,tests
assert tests['up']['pitch_degrees']>15 and tests['down']['pitch_degrees']<-15,tests
target_at(0)

# Turning IK on in the standing pose must not introduce a visible pose jump.
indices=list(range(0,len(mesh.data.vertices),100))
evaluated=mesh.evaluated_get(bpy.context.evaluated_depsgraph_get())
before=[evaluated.data.vertices[i].co.copy() for i in indices]
rig['bras_ik']=1.0;rig['jambes_ik']=1.0
rig.update_tag();bpy.context.view_layer.update()
evaluated=mesh.evaluated_get(bpy.context.evaluated_depsgraph_get())
neutral_drift=max((evaluated.data.vertices[i].co-p).length for i,p in zip(indices,before))
assert neutral_drift<.001,neutral_drift
rig['bras_ik']=0.0;rig['jambes_ik']=0.0
rig.update_tag();bpy.context.view_layer.update()

# Test each IK chain reaches a reachable moved handle without rubber stretching.
iktests={}
for setting,stem,endpoint,delta in [
 ('bras_ik','CTRL_Main_IK','LowerArm',Vector((0,-.13,.10))),
 ('jambes_ik','CTRL_Pied_IK','LowerLeg',Vector((0,-.13,.09))),
]:
    rig[setting]=1.0
    rig.update_tag()
    for side in ('L','R'):
        pb=rig.pose.bones[stem+'.'+side]
        pb.location=pb.bone.matrix_local.to_3x3().inverted() @ delta
        bpy.context.view_layer.update();scene.frame_set(1)
        distance=(rig.pose.bones[endpoint+'.'+side].tail-pb.head).length
        iktests[endpoint+'.'+side]={'target_error_m':distance}
        assert distance<.012,(endpoint,side,distance)
        pb.location=(0,0,0)
    rig[setting]=0.0
    rig.update_tag()
bpy.context.view_layer.update();scene.frame_set(1)
(OUT/'movement-checks.json').write_text(json.dumps({'gaze':tests,'ik':iktests,'ik_activation_max_sampled_drift_m':neutral_drift},indent=2)+'\n')
print('MOVEMENT_CHECKS '+json.dumps({'gaze':tests,'ik':iktests}),flush=True)

# Render clear left/center/right views of the original dense mesh, not an AI image.
stage(scene)
scene.render.resolution_x=880;scene.render.resolution_y=880
scene.cycles.samples=24
for name,dx in [('regard-centre',0),('regard-gauche',1.25),('regard-droite',-1.25)]:
    target_at(dx)
    render(scene,OUT,name+'.png',(0,-4,1.55),(0,0,1.52),.68)
target_at(0)
print('GAZE_REVIEW_READY',flush=True)
