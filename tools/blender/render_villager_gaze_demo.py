"""Actual Blender renders of the original rigged character looking around."""
import math
import sys
from pathlib import Path
import bpy
from mathutils import Vector

HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE))
from build_villager_animation_demo import stage,render,aim

OUT=HERE.parent.parent/'art/blender/personnage-rig-v02'
bpy.ops.wm.open_mainfile(filepath=str(OUT/'personnage-squelette-complet.blend'))
scene=bpy.context.scene
rig=bpy.data.objects['RIG_Villageois']
target=rig.pose.bones['CTRL_Regard']
stage(scene)
scene.render.resolution_x=640;scene.render.resolution_y=640
scene.cycles.samples=8
scene.render.fps=16
scene.camera.location=(0,-4,1.57)
scene.camera.data.ortho_scale=.80
aim(scene.camera,(0,0,1.47))
folder=OUT/'regard-frames';folder.mkdir(exist_ok=True)
for index in range(64):
    phase=2*math.pi*index/63
    delta=Vector((1.25*math.sin(phase),0,.06*math.sin(phase*2)))
    target.location=target.bone.matrix_local.to_3x3().inverted() @ delta
    bpy.context.view_layer.update();scene.frame_set(index+1)
    scene.render.filepath=str(folder/f'{index+1:04d}.png')
    bpy.ops.render.render(write_still=True)
    if index%8==0:print(f'GAZE_FRAME {index+1}/64',flush=True)
print('GAZE_FRAMES_COMPLETE',flush=True)
