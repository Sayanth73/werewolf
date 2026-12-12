"""Author supported sitting and a 36-second idle in a separate Blender process.

Open phase01/character-seated.blend with --disable-autoexec. Never save over it.
The supplied mesh, weights and material maps are retained. Motion is authored on
the existing FK skeleton, with analytical two-bone placement for hands and feet.
"""
import json
import math
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(Path(__file__).parent))
from export_phase01 import export_fbx, add_review_bench_and_ground, render_still

OUT = ROOT / 'art/blender/seated-life-v02'
EVIDENCE = ROOT / 'artifacts/art/seated-life-v02'


def smooth(t):
    t = max(0., min(1., t))
    return t*t*(3-2*t)


def gesture(t, start, settle, hold, end):
    return smooth((t-start)/(settle-start)) * (1-smooth((t-hold)/(end-hold)))


def aim(rig, name, endpoint):
    bone = rig.pose.bones[name]
    matrix = bone.matrix.copy()
    rotation = (bone.tail-bone.head).rotation_difference(Vector(endpoint)-bone.head)
    matrix = rotation.to_matrix().to_4x4() @ matrix
    matrix.translation = bone.head.copy()
    bone.matrix = matrix
    bpy.context.view_layer.update()


def limb(rig, upper, lower, target, pole):
    a = rig.pose.bones[upper]
    b = rig.pose.bones[lower]
    origin = a.head.copy()
    target = Vector(target)
    direction = target-origin
    distance = min(direction.length, a.length+b.length-.0001)
    axis = direction.normalized()
    along = (a.length*a.length - b.length*b.length + distance*distance)/(2*distance)
    height = math.sqrt(max(0., a.length*a.length-along*along))
    bend = Vector(pole)-origin
    bend = (bend-axis*bend.dot(axis)).normalized()
    joint = origin+axis*along+bend*height
    aim(rig, upper, joint)
    aim(rig, lower, target)


def pose(rig, t):
    for bone in rig.pose.bones:
        bone.location = (0, 0, 0)
        bone.rotation_mode = 'XYZ'
        bone.rotation_euler = (0, 0, 0)
        bone.scale = (1, 1, 1)
    # Six irregular breathing cycles; closed periodic curve at the clip seam.
    phase = 2*math.pi*t/36
    breath = math.sin(6*phase+.16*math.sin(phase))
    lean = gesture(t, 11, 14, 19, 22)
    settle = gesture(t, 25, 27.5, 30, 33)
    hand = gesture(t, 4, 6, 8, 10)
    pelvis = rig.pose.bones['CTRL_Bassin']
    pelvis.location = pelvis.bone.matrix_local.to_3x3().inverted() @ Vector((0, .28, -.40))
    for name, degrees in [('Hips', 1), ('Spine', -4+3*lean+.35*breath),
                          ('SpineUpper', 1+2*lean+.4*breath-settle),
                          ('Chest', .6+.25*breath)]:
        rig.pose.bones[name].rotation_euler.x = math.radians(degrees)
    rig.pose.bones['Spine'].rotation_euler.z = math.radians(.7*settle)
    # Mild neck counterbalance; runtime gaze remains authoritative.
    rig.pose.bones['Neck'].rotation_euler.x = math.radians(-1-1.4*lean)
    bpy.context.view_layer.update()
    for side, sign in [('L', 1), ('R', -1)]:
        ankle = Vector((sign*.19, -.245 if side == 'L' else -.205, .115))
        limb(rig, 'UpperLeg.'+side, 'LowerLeg.'+side, ankle, (sign*.22, -1., .57))
        foot = rig.pose.bones['Foot.'+side]
        aim(rig, foot.name, foot.head+Vector((sign*.013, -.105, -.05)))
        # Wrist follows the upper surface of the thigh, fingers pointing to knee.
        thigh = rig.pose.bones['UpperLeg.'+side]
        along = (.68 if side == 'L' else .64) + (.075*hand if side == 'L' else 0)
        wrist = thigh.head.lerp(thigh.tail, along)+Vector((sign*.015, .012, .072))
        if side == 'L': wrist.z += .018*math.sin(math.pi*hand)
        limb(rig, 'UpperArm.'+side, 'LowerArm.'+side, wrist, (sign*.40, .12, .78))
        palm = rig.pose.bones['Hand.'+side]
        aim(rig, palm.name, palm.head+Vector((sign*.012, -.086, -.014)))
        palm.matrix = palm.matrix @ Matrix.Rotation(sign*math.pi/2, 4, 'Y')
        bpy.context.view_layer.update()
    rig.update_tag()
    bpy.context.view_layer.update()


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    EVIDENCE.mkdir(parents=True, exist_ok=True)
    rig = bpy.data.objects['RIG_Villageois']
    proxy = bpy.data.objects['Villageois_Proxy_Animation']
    rig.animation_data_clear()
    for bone in rig.pose.bones:
        for constraint in bone.constraints: constraint.mute = True
    for obj in bpy.context.scene.objects:
        if obj.type == 'MESH' and obj != proxy: obj.hide_render = True
    proxy.hide_render = False
    proxy.hide_set(False)
    for action in list(bpy.data.actions): bpy.data.actions.remove(action)
    rig.animation_data_create()
    action = bpy.data.actions.new('Idle')
    action.use_fake_user = True
    rig.animation_data.action = action
    scene = bpy.context.scene
    scene.render.fps = 24
    scene.frame_start = 1
    scene.frame_end = 865
    samples = []
    for frame in range(1, 866, 4):
        scene.frame_set(frame)
        pose(rig, (frame-1)/24)
        for bone in rig.pose.bones:
            bone.keyframe_insert('location', frame=frame, group=bone.name)
            bone.keyframe_insert('rotation_euler', frame=frame, group=bone.name)
        samples.append({"frame": frame, "leftAnkle": list(rig.pose.bones['Foot.L'].head),
                        "rightAnkle": list(rig.pose.bones['Foot.R'].head),
                        "pelvis": list(rig.pose.bones['Hips'].head)})
    # Keep the historical named clips available, with the corrected supported pose.
    for name in ('Assise', 'Regard_Gauche', 'Regard_Centre', 'Regard_Droite'):
        copy = action.copy()
        copy.name = name
        copy.use_fake_user = True
    rig.animation_data.action = action
    scene.frame_set(1)
    bpy.context.view_layer.update()
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'character-seated-life.blend'))
    export_fbx(ROOT/'Unity/Assets/Art/Exports/Character/character-seated.fbx', (rig, proxy), animation=True)
    (EVIDENCE/'contacts.json').write_text(json.dumps(samples, indent=2)+'\n')
    add_review_bench_and_ground()
    # Fit the existing individual wooden seat to this character's proportions.
    # The previous 1.2m-wide, 55.8cm-high bench read like an oversized throne.
    bench = [o for o in bpy.context.scene.objects if o.name.startswith('Bench_')]
    for obj in bench:
        obj.location.x *= .68
        obj.scale.x *= .68
        obj.location.z *= .89
        obj.scale.z *= .89
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'character-and-seat-review.blend'))
    export_fbx(ROOT/'Unity/Assets/Art/Exports/Circle/bench.fbx', bench, animation=False)
    floor = bpy.data.objects.get('EvidenceGround')
    if floor: floor.location.z = -.004
    for name, camera in [('front', (0,-4,1.05)), ('side', (4,0,1.0)), ('quarter',(2.8,-2.8,1.3))]:
        render_still(EVIDENCE/(name+'.png'), (0,0,.85), camera, (800,800))
    print('SEATED_LIFE_READY', flush=True)


if __name__ == '__main__': main()
