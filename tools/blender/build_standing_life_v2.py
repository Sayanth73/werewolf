"""Build a relaxed standing idle and four authored in-place turns from the v02 rig.

Run with Blender --background --disable-autoexec on the original v02 .blend.
Plugin reference: docs/reference-plugin/04-visibilite-chats-et-interactions.md
sections 1, 2 and 5. Visual motion does not move the logical station or reveal a role.
The supplied mesh, UVs, skinning and textures are retained unchanged.
"""
import json
import math
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

ROOT_DIR = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(Path(__file__).parent))
from build_standing_life import aim, limb
from export_phase01 import render_still

OUT = ROOT_DIR / 'art/blender/standing-life-v02'
EXPORT = ROOT_DIR / 'Unity/Assets/Art/Exports/StandingCharacter'
FPS = 24
IDLE_DURATION = 22.0
KEYED = ('Root', 'CTRL_Bassin', 'Hips', 'Spine', 'SpineUpper', 'Chest',
         'UpperLeg.L', 'LowerLeg.L', 'Foot.L',
         'UpperLeg.R', 'LowerLeg.R', 'Foot.R',
         'UpperArm.L', 'LowerArm.L', 'Hand.L',
         'UpperArm.R', 'LowerArm.R', 'Hand.R')


def smooth(x):
    x = min(1.0, max(0.0, x))
    return x * x * (3.0 - 2.0 * x)


def window(u, start, end):
    return smooth((u - start) / (end - start))


def standing_pose(rig, t=0.0, arm_lag=None, support_shift=0.0, support_drop=0.0):
    """Relaxed arms settle near thighs. Idle endpoints are mathematically equal."""
    for bone in rig.pose.bones:
        bone.location = (0, 0, 0)
        bone.rotation_mode = 'XYZ'
        bone.rotation_euler = (0, 0, 0)
        bone.scale = (1, 1, 1)
    phase = 2.0 * math.pi * t / IDLE_DURATION
    breath = math.sin(5.0 * phase + .11 * math.sin(phase))
    sway = math.sin(phase) + .24 * math.sin(2.0 * phase)
    basin = rig.pose.bones['CTRL_Bassin']
    basin.location = basin.bone.matrix_local.to_3x3().inverted() @ Vector((
        .012 * sway + support_shift, 0, -.018 + .003 * breath - support_drop))
    rig.pose.bones['Spine'].rotation_euler.x = math.radians(.18 * breath)
    rig.pose.bones['SpineUpper'].rotation_euler.x = math.radians(.36 * breath)
    rig.pose.bones['Chest'].rotation_euler.x = math.radians(.43 * breath)
    rig.pose.bones['Hips'].rotation_euler.z = math.radians(.27 * sway)
    bpy.context.view_layer.update()
    for side, sign in (('L', 1), ('R', -1)):
        ankle = Vector((sign * .14, 0, .115))
        limb(rig, 'UpperLeg.' + side, 'LowerLeg.' + side,
             ankle, (sign * .16, -.20, .53))
        aim(rig, 'Foot.' + side, ankle + Vector((0, -.105, -.05)))
        # Lower, softly bent arms. The small unequal heights remove mirror symmetry.
        slow_release = .0075 * (math.sin(phase + (0.0 if side == 'L' else 1.3))
                                  - math.sin(0.0 if side == 'L' else 1.3))
        wrist = Vector((sign * (.288 if side == 'L' else .302),
                        (-.045 if side == 'L' else -.024) + slow_release,
                        (.792 if side == 'L' else .775) + .0025 * breath))
        reaction = arm_lag[side] if arm_lag else 0.0
        wrist.x += sign * .002 * sway - sign * reaction * .042
        wrist.y += abs(reaction) * .028
        limb(rig, 'UpperArm.' + side, 'LowerArm.' + side,
             wrist, (sign * .31, .075, 1.06))
        aim(rig, 'Hand.' + side, wrist + Vector((sign * .012, -.046, -.074)))
    bpy.context.view_layer.update()


def turn_pose(rig, unity_angle, duration, t, first):
    """Keep each stance foot fixed in world space until its own swing."""
    # FBX axis conversion reverses the sign of the baked Blender Z rotation.
    angle = -unity_angle
    u = t / duration
    if t <= 0.000001:
        standing_pose(rig)
        return 0.0
    if t >= duration - 0.000001:
        standing_pose(rig)
        rig.pose.bones['Root'].matrix = Matrix.Rotation(math.radians(angle), 4, 'Z') @ rig.pose.bones['Root'].matrix
        bpy.context.view_layer.update()
        # Geometry uses Blender's sign; metadata must consistently use Unity's sign,
        # including this final sample (otherwise the last interval reverses the gaze).
        return unity_angle

    turn = window(u, .145, .865)
    yaw = angle * turn
    shift = (.027 if first == 'R' else -.027) * (
        window(u, .045, .16) - window(u, .50, .68))
    shift += (-.022 if first == 'R' else .022) * (
        window(u, .48, .64) - window(u, .85, .99))
    direction = 1 if angle > 0 else -1
    arm_lag = {'L': direction * math.sin(math.pi * turn) * .92,
               'R': direction * math.sin(math.pi * window(u, .19, .93)) * 1.06}
    drop = .020 * (window(u, .07, .19) - window(u, .84, .99))
    standing_pose(rig, arm_lag=arm_lag, support_shift=shift, support_drop=drop)
    root = rig.pose.bones['Root']
    root.matrix = Matrix.Rotation(math.radians(yaw), 4, 'Z') @ root.matrix
    bpy.context.view_layer.update()

    for side, sign in (('L', 1), ('R', -1)):
        a, b = ((.22, .52) if side == first else (.56, .86))
        amount = window(u, a, b)
        initial = Vector((sign * .14, 0, .115))
        final = Matrix.Rotation(math.radians(angle), 4, 'Z') @ initial
        ankle = initial.lerp(final, amount)
        if a < u < b:
            ankle.z += .048 * math.sin(math.pi * (u-a)/(b-a))
        # The pole travels with the pelvis; only the ankle stays planted.
        pole = Matrix.Rotation(math.radians(yaw), 4, 'Z') @ Vector((sign * .17, -.20, .53))
        limb(rig, 'UpperLeg.' + side, 'LowerLeg.' + side, ankle, pole)
        planted_yaw = angle * amount
        forward = Matrix.Rotation(math.radians(planted_yaw), 4, 'Z') @ Vector((0, -.105, -.05))
        aim(rig, 'Foot.' + side, ankle + forward)
    bpy.context.view_layer.update()
    return unity_angle * turn


def key_pose(rig, frame):
    for name in KEYED:
        bone = rig.pose.bones[name]
        bone.keyframe_insert('location', frame=frame, group=name)
        bone.keyframe_insert('rotation_euler', frame=frame, group=name)


def export_clip(path, rig, proxy, action, end_frame):
    scene = bpy.context.scene
    rig.animation_data.action = action
    scene.frame_start, scene.frame_end = 1, end_frame
    scene.frame_set(1)
    bpy.ops.object.select_all(action='DESELECT')
    for obj in (rig, proxy):
        obj.hide_set(False)
        obj.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(
        filepath=str(path), use_selection=True, object_types={'MESH', 'ARMATURE'},
        add_leaf_bones=False, use_armature_deform_only=False,
        axis_forward='-Z', axis_up='Y', apply_unit_scale=True,
        bake_anim=True, bake_anim_use_all_actions=False,
        bake_anim_use_nla_strips=False, bake_anim_step=1,
        bake_anim_simplify_factor=0, path_mode='STRIP', embed_textures=False,
        use_triangles=True)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    EXPORT.mkdir(parents=True, exist_ok=True)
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
    scene = bpy.context.scene
    scene.render.fps = FPS
    actions = []
    metadata = {
        'fps': FPS,
        'idle': {'state': 'IdleStanding', 'fbx': 'character-standing.fbx',
                 'duration': IDLE_DURATION},
        'coordinateConvention': 'Blender -Y forward, +Z up; FBX -Z forward, +Y up. Unity import reverses the baked Blender Z yaw sign; metadata angles and yawKeys are Unity degrees.',
        'logicalOrigin': [0, 0, 0],
        'turns': []
    }

    action = bpy.data.actions.new('IdleStanding')
    action.use_fake_user = True
    rig.animation_data.action = action
    idle_end = int(IDLE_DURATION * FPS) + 1
    for frame in range(1, idle_end + 1, 4):
        scene.frame_set(frame)
        standing_pose(rig, (frame-1)/FPS)
        key_pose(rig, frame)
    actions.append((action, EXPORT / 'character-standing.fbx', idle_end))

    specs = [
        ('TurnLeft45', -45, 1.40, 'R'),
        ('TurnRight45', 45, 1.40, 'L'),
        ('TurnLeft90', -90, 1.68, 'R'),
        ('TurnRight90', 90, 1.68, 'L'),
    ]
    for state, angle, duration, first in specs:
        action = bpy.data.actions.new(state)
        action.use_fake_user = True
        rig.animation_data.action = action
        frames = round(duration * FPS)
        actual_duration = frames / FPS
        yaw_keys = []
        samples = []
        for index in range(frames + 1):
            frame = index + 1
            t = index / FPS
            scene.frame_set(frame)
            yaw = turn_pose(rig, angle, actual_duration, t, first)
            key_pose(rig, frame)
            yaw_keys.append({'time': round(t, 6), 'value': round(yaw, 6)})
            if index in (0, round(frames * .3), round(frames * .65), frames):
                samples.append({'time': round(t, 4), 'yaw': round(yaw, 4),
                                'leftFoot': [round(v, 5) for v in rig.pose.bones['Foot.L'].head],
                                'rightFoot': [round(v, 5) for v in rig.pose.bones['Foot.R'].head]})
        filename = 'character-' + state.lower().replace('turn', 'turn-').replace('left', 'left-').replace('right', 'right-')
        filename = filename.replace('--', '-').rstrip('-') + '.fbx'
        actions.append((action, EXPORT / filename, frames + 1))
        metadata['turns'].append({
            'state': state, 'fbx': filename, 'angle': angle,
            'duration': actual_duration,
            'swings': [
                {'foot': 0 if side == 'L' else 1,
                 'start': round(actual_duration * a, 6),
                 'end': round(actual_duration * b, 6)}
                for side, a, b in ((first, .22, .52), ('L' if first == 'R' else 'R', .56, .86))
            ],
            'yawKeys': yaw_keys,
            'poseSamples': samples,
        })

    rig.animation_data.action = actions[0][0]
    scene.frame_start, scene.frame_end = 1, idle_end
    scene.frame_set(1)
    standing_pose(rig)
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT / 'character-standing-life-v02.blend'))
    for action, path, end in actions:
        export_clip(path, rig, proxy, action, end)
        print('EXPORTED', path, flush=True)

    rig.animation_data.action = actions[0][0]
    scene.frame_set(1)
    standing_pose(rig)
    bpy.ops.mesh.primitive_plane_add(size=8, location=(0, 0, -.005))
    bpy.context.object.name = 'ReviewGround'
    for name, at in (('idle-front', (0, -4, 1.0)),
                     ('idle-quarter', (2.7, -2.7, 1.15))):
        render_still(OUT / (name + '.png'), (0, 0, .93), at, (800, 800))
    rig.animation_data.action = actions[3][0]
    scene.frame_set(round(actions[3][2] * .35))
    render_still(OUT / 'turn-left90-first-step.png', (0, 0, .93),
                 (2.7, -2.7, 1.15), (800, 800))
    scene.frame_set(round(actions[3][2] * .7))
    render_still(OUT / 'turn-left90-second-step.png', (0, 0, .93),
                 (2.7, -2.7, 1.15), (800, 800))

    (OUT / 'animation-contract.json').write_text(json.dumps(metadata, indent=2) + '\n')
    print('STANDING_LIFE_V2_READY', flush=True)


if __name__ == '__main__':
    main()
