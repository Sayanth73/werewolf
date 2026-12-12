"""Create an editable standing villager and one looping idle from the v02 rig.

Run in a separate Blender process with --disable-autoexec. Never save the source.
The supplied skinned proxy, UVs, weights, and textures are left intact.
Plugin reference: docs/reference-plugin/04-visibilite-chats-et-interactions.md
sections 1, 2, 5. The animation reveals no role and contains no locomotion.
"""
import json
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(Path(__file__).parent))
from export_phase01 import export_fbx, render_still

OUT = ROOT / 'art/blender/standing-life-v01'
FBX = ROOT / 'Unity/Assets/Art/Exports/StandingCharacter/character-standing.fbx'
FPS = 24
DURATION = 22


def aim(rig, name, endpoint):
    bone = rig.pose.bones[name]
    matrix = bone.matrix.copy()
    rotation = (bone.tail - bone.head).rotation_difference(Vector(endpoint) - bone.head)
    matrix = rotation.to_matrix().to_4x4() @ matrix
    matrix.translation = bone.head.copy()
    bone.matrix = matrix
    bpy.context.view_layer.update()


def limb(rig, upper, lower, target, pole):
    a = rig.pose.bones[upper]
    b = rig.pose.bones[lower]
    origin = a.head.copy()
    target = Vector(target)
    direction = target - origin
    distance = min(direction.length, a.length + b.length - .0001)
    axis = direction.normalized()
    along = (a.length*a.length - b.length*b.length + distance*distance) / (2*distance)
    height = math.sqrt(max(0., a.length*a.length - along*along))
    bend = Vector(pole) - origin
    bend = (bend - axis*bend.dot(axis)).normalized()
    joint = origin + axis*along + bend*height
    aim(rig, upper, joint)
    aim(rig, lower, target)


def pose(rig, t):
    for bone in rig.pose.bones:
        bone.location = (0, 0, 0)
        bone.rotation_mode = 'XYZ'
        bone.rotation_euler = (0, 0, 0)
        bone.scale = (1, 1, 1)
    phase = 2 * math.pi * t / DURATION
    # Five complete breaths; all curves have precisely matching endpoints.
    breath = math.sin(5 * phase + .11 * math.sin(phase))
    sway = math.sin(phase) + .24 * math.sin(2 * phase)
    basin = rig.pose.bones['CTRL_Bassin']
    basin.location = basin.bone.matrix_local.to_3x3().inverted() @ Vector((.005 * sway, 0, -.018 + .003 * breath))
    rig.pose.bones['Spine'].rotation_euler.x = math.radians(.16 * breath)
    rig.pose.bones['SpineUpper'].rotation_euler.x = math.radians(.4 * breath)
    rig.pose.bones['Chest'].rotation_euler.x = math.radians(.4 * breath)
    rig.pose.bones['Hips'].rotation_euler.z = math.radians(.3 * sway)
    bpy.context.view_layer.update()
    for side, sign in (('L', 1), ('R', -1)):
        ankle = (sign * .14, 0, .115)
        limb(rig, 'UpperLeg.' + side, 'LowerLeg.' + side,
             ankle, (sign * .16, -.20, .53))
        aim(rig, 'Foot.' + side, Vector(ankle) + Vector((0, -.105, -.05)))
        # Relaxed arms close to the torso, elbows soft and hands slightly forward.
        wrist = (sign * (.335 + .003 * breath), -.085, .85 + .004 * breath)
        limb(rig, 'UpperArm.' + side, 'LowerArm.' + side,
             wrist, (sign * .43, .13, 1.09))
        aim(rig, 'Hand.' + side, Vector(wrist) + Vector((sign * .035, -.035, -.072)))
    rig.update_tag()
    bpy.context.view_layer.update()


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    FBX.parent.mkdir(parents=True, exist_ok=True)
    rig = bpy.data.objects['RIG_Villageois']
    proxy = bpy.data.objects['Villageois_Proxy_Animation']
    rig.animation_data_clear()
    for bone in rig.pose.bones:
        for constraint in bone.constraints:
            constraint.mute = True
    for obj in bpy.context.scene.objects:
        if obj.type == 'MESH' and obj != proxy:
            obj.hide_render = True
    proxy.hide_render = False
    proxy.hide_set(False)
    for action in list(bpy.data.actions):
        bpy.data.actions.remove(action)
    rig.animation_data_create()
    action = bpy.data.actions.new('IdleStanding')
    action.use_fake_user = True
    rig.animation_data.action = action
    scene = bpy.context.scene
    scene.render.fps = FPS
    scene.frame_start = 1
    scene.frame_end = DURATION * FPS + 1
    keyed = ('CTRL_Bassin', 'Hips', 'Spine', 'SpineUpper', 'Chest',
             'UpperLeg.L', 'LowerLeg.L', 'Foot.L',
             'UpperLeg.R', 'LowerLeg.R', 'Foot.R',
             'UpperArm.L', 'LowerArm.L', 'Hand.L',
             'UpperArm.R', 'LowerArm.R', 'Hand.R')
    samples = []
    for frame in range(1, scene.frame_end + 1, 4):
        scene.frame_set(frame)
        pose(rig, (frame - 1) / FPS)
        for name in keyed:
            bone = rig.pose.bones[name]
            bone.keyframe_insert('location', frame=frame, group=name)
            bone.keyframe_insert('rotation_euler', frame=frame, group=name)
        if frame in (1, 133, 265, 397, 529):
            samples.append({'frame': frame,
                            'hips': list(rig.pose.bones['Hips'].head),
                            'feet': {s: list(rig.pose.bones['Foot.' + s].head) for s in ('L', 'R')}})
    scene.frame_set(1)
    pose(rig, 0)
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT / 'character-standing-life.blend'))
    export_fbx(FBX, (rig, proxy), animation=True)
    (OUT / 'pose-samples.json').write_text(json.dumps(samples, indent=2) + '\n')
    bpy.ops.mesh.primitive_plane_add(size=8, location=(0, 0, -.005))
    bpy.context.object.name = 'ReviewGround'
    for name, at in (('front', (0, -4, 1.0)), ('side', (4, 0, 1.0)),
                     ('quarter', (2.7, -2.7, 1.15))):
        render_still(OUT / (name + '.png'), (0, 0, .93), at, (800, 800))
    print('STANDING_LIFE_READY', FBX, flush=True)


if __name__ == '__main__':
    main()
