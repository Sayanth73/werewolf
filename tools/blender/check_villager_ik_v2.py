"""Independent numerical and visual review of the villager's four IK chains.

Run with Blender in background mode. This file never saves the source .blend.
"""
import json
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector


ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(Path(__file__).resolve().parent))
SOURCE = ROOT / 'art/blender/personnage-rig-v02/personnage-squelette-complet.blend'
OUTPUT = ROOT / 'art/blender/personnage-rig-v02/ik-review'
OUTPUT.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(SOURCE))
scene = bpy.context.scene
rig = bpy.data.objects['RIG_Villageois']
mesh = bpy.data.objects['Villageois_Original_Articule']


def update():
    rig.update_tag()
    bpy.context.view_layer.update()
    scene.frame_set(scene.frame_current)
    return bpy.context.evaluated_depsgraph_get().objects.get(rig.name)


def move_control(name, target_world):
    pb = rig.pose.bones[name]
    rest_head = rig.matrix_world @ pb.bone.head_local
    delta = Vector(target_world) - rest_head
    pb.location = pb.bone.matrix_local.to_3x3().inverted() @ (rig.matrix_world.to_3x3().inverted() @ delta)


def positions(evaluated, chain):
    upper, lower, handle, pole = chain
    bones = evaluated.pose.bones
    return [evaluated.matrix_world @ bones[upper].head,
            evaluated.matrix_world @ bones[lower].head,
            evaluated.matrix_world @ bones[lower].tail,
            evaluated.matrix_world @ bones[handle].head,
            evaluated.matrix_world @ bones[pole].head]


def measure(evaluated, chain):
    root, joint, end, handle, pole = positions(evaluated, chain)
    axis = (handle-root).normalized()
    joint_offset = joint-root-axis*((joint-root).dot(axis))
    pole_offset = pole-root-axis*((pole-root).dot(axis))
    bend = joint_offset.normalized() if joint_offset.length > 1e-7 else Vector((0, 0, 0))
    towards_pole = bend.dot(pole_offset.normalized()) if pole_offset.length > 1e-7 else 0
    upper = root-joint
    lower = end-joint
    flex = math.degrees(upper.angle(lower))
    return {'target_error_m': round((end-handle).length, 5),
            'joint_flex_degrees': round(180-flex, 2),
            'joint_pole_alignment': round(towards_pole, 3),
            'joint_offset_m': round(joint_offset.length, 4),
            'joint_position_m': [round(v, 4) for v in joint],
            'end_position_m': [round(v, 4) for v in end]}


chains = {}
for limb, upper, lower, handle, pole in [
    ('arm', 'UpperArm', 'LowerArm', 'CTRL_Main_IK', 'CTRL_Coude'),
    ('leg', 'UpperLeg', 'LowerLeg', 'CTRL_Pied_IK', 'CTRL_Genou'),
]:
    for side in ('L', 'R'):
        name = limb + '_' + side
        bones = [part + '.' + side for part in (upper, lower, handle, pole)]
        constraint = next(c for c in rig.pose.bones[bones[1]].constraints if c.type == 'IK')
        chains[name] = {'bones': bones, 'constraint': constraint,
                        'original_pole_angle_degrees': round(math.degrees(constraint.pole_angle), 2)}

suggested = {'arm_L': -45, 'arm_R': -135, 'leg_L': -65, 'leg_R': -115}
report = {'source': str(SOURCE), 'chains': {}, 'suggested_pole_angles_degrees': suggested}
for name, item in chains.items():
    limb, side = name.split('_')
    setting = 'bras_ik' if limb == 'arm' else 'jambes_ik'
    control = item['bones'][2]
    rest = rig.matrix_world @ rig.pose.bones[control].bone.head_local
    sign = 1 if side == 'L' else -1
    pose = Vector((sign*.25, -.24, 1.14)) if limb == 'arm' else Vector((sign*.14, -.36, .46))
    rig[setting] = 0.0
    neutral = measure(update(), item['bones'])
    rig[setting] = 1.0
    active_rest = measure(update(), item['bones'])
    move_control(control, pose)
    trials = {}
    for angle in (-180, -135, -90, -45, 0, 45, 90, 135, 180):
        item['constraint'].pole_angle = math.radians(angle)
        trials[str(angle)] = measure(update(), item['bones'])
    item['constraint'].pole_angle = math.radians(item['original_pole_angle_degrees'])
    current = measure(update(), item['bones'])
    item['constraint'].pole_angle = math.radians(suggested[name])
    proposed = measure(update(), item['bones'])
    rig.pose.bones[control].location = (0, 0, 0)
    suggested_neutral = measure(update(), item['bones'])
    report['chains'][name] = {
        'setting': setting, 'control': control,
        'rest_target_m': [round(v, 3) for v in rest],
        'test_target_m': [round(v, 3) for v in pose],
        'original_pole_angle_degrees': item['original_pole_angle_degrees'],
        'fk_neutral': neutral, 'ik_neutral': active_rest,
        'posed_original': current, 'posed_suggested': proposed,
        'ik_neutral_suggested': suggested_neutral, 'angle_trials': trials,
    }
    item['constraint'].pole_angle = math.radians(item['original_pole_angle_degrees'])
    rig[setting] = 0.0
    update()

# The rest-bend pole and analytical angle preserve FK exactly, but may give a
# poor gesture; retain both measurements so the trade-off is explicit.
for name, item in chains.items():
    limb, side = name.split('_')
    upper_name, lower_name, control_name, pole_name = item['bones']
    upper = rig.pose.bones[upper_name]
    lower = rig.pose.bones[lower_name]
    fk_root, fk_joint, fk_end = upper.head.copy(), lower.head.copy(), lower.tail.copy()
    axis = (fk_end - fk_root).normalized()
    bend = fk_joint - fk_root - axis * ((fk_joint - fk_root).dot(axis))
    pole_point = fk_joint + bend.normalized() * .5
    base_axis = (upper.bone.tail_local - upper.bone.head_local).normalized()
    normal = (fk_end - fk_root).cross(pole_point - fk_root).normalized()
    projected = normal.cross(base_axis).normalized()
    x_axis = upper.bone.matrix_local.to_3x3() @ Vector((1, 0, 0))
    signed = math.atan2(base_axis.dot(x_axis.cross(projected)), x_axis.dot(projected))
    angle = -signed
    setting = 'bras_ik' if limb == 'arm' else 'jambes_ik'
    move_control(pole_name, pole_point)
    item['constraint'].pole_angle = angle
    rig[setting] = 1.0
    exact_neutral = measure(update(), item['bones'])
    sign = 1 if side == 'L' else -1
    pose = (sign*.25, -.24, 1.14) if limb == 'arm' else (sign*.14, -.36, .46)
    move_control(control_name, pose)
    exact_posed = measure(update(), item['bones'])
    report['chains'][name]['analytical_rest_preserving'] = {
        'pole_head_m': [round(v, 5) for v in pole_point],
        'pole_angle_degrees': round(math.degrees(angle), 3),
        'neutral': exact_neutral, 'posed': exact_posed,
    }
    rig.pose.bones[control_name].location = (0, 0, 0)
    rig.pose.bones[pole_name].location = (0, 0, 0)
    item['constraint'].pole_angle = math.radians(item['original_pole_angle_degrees'])
    rig[setting] = 0.0
    update()

(OUTPUT / 'ik-metrics.json').write_text(json.dumps(report, indent=2, ensure_ascii=False) + '\n')
print('IK_METRICS_WRITTEN ' + str(OUTPUT / 'ik-metrics.json'), flush=True)

# Set up compact workbench evidence for the actual rig.
from build_villager_animation_demo import stage, render
stage(scene)
scene.render.engine = 'BLENDER_WORKBENCH'
scene.render.resolution_x = 800
scene.render.resolution_y = 1000
scene.display.shading.light = 'STUDIO'
scene.display.shading.color_type = 'MATERIAL'
scene.display.shading.show_shadows = True
scene.display.shading.show_cavity = True
mesh.hide_render = False
for item in chains.values():
    rig.pose.bones[item['bones'][2]].location = (0, 0, 0)
    item['constraint'].pole_angle = math.radians(item['original_pole_angle_degrees'])
rig['bras_ik'] = 0.0
rig['jambes_ik'] = 0.0
update()

# Evaluate the full mesh in its intended standing rest pose before and after IK.
depsgraph = bpy.context.evaluated_depsgraph_get()
evaluated_mesh = mesh.evaluated_get(depsgraph)
sample_ids = list(range(0, len(evaluated_mesh.data.vertices), 100))
before = [evaluated_mesh.matrix_world @ evaluated_mesh.data.vertices[i].co for i in sample_ids]
rig['bras_ik'] = 1.0
rig['jambes_ik'] = 1.0
update()
evaluated_mesh = mesh.evaluated_get(bpy.context.evaluated_depsgraph_get())
source_drifts = [(evaluated_mesh.matrix_world @ evaluated_mesh.data.vertices[i].co - point).length
                 for i, point in zip(sample_ids, before)]
report['source_rest_activation'] = {
    'sampled_mesh_vertices': len(sample_ids),
    'mean_vertex_drift_m': round(sum(source_drifts) / len(source_drifts), 5),
    'max_vertex_drift_m': round(max(source_drifts), 5),
}
render(scene, OUTPUT, 'standing-rest.png', (0, -4.5, 1.5), (0, 0, .92), 2.05)
rig['bras_ik'] = 0.0
rig['jambes_ik'] = 0.0
update()
for key, item in chains.items():
    item['constraint'].pole_angle = math.radians(suggested[key])
rig['bras_ik'] = 1.0
rig['jambes_ik'] = 1.0
update()
evaluated_mesh = mesh.evaluated_get(bpy.context.evaluated_depsgraph_get())
drifts = [(evaluated_mesh.matrix_world @ evaluated_mesh.data.vertices[i].co - point).length
          for i, point in zip(sample_ids, before)]
report['suggested_rest_activation'] = {
    'sampled_mesh_vertices': len(sample_ids),
    'mean_vertex_drift_m': round(sum(drifts) / len(drifts), 5),
    'max_vertex_drift_m': round(max(drifts), 5),
    'worst_samples': [
        {'vertex_index': sample_ids[i], 'drift_m': round(drifts[i], 5),
         'neutral_position_m': [round(v, 3) for v in before[i]]}
        for i in sorted(range(len(drifts)), key=lambda n: drifts[n], reverse=True)[:8]
    ],
}
(OUTPUT / 'ik-metrics.json').write_text(json.dumps(report, indent=2, ensure_ascii=False) + '\n')
print('STANDING_REST ' + json.dumps(report['suggested_rest_activation']), flush=True)

# The shipped rest-plane poles preserve the standing pose. For an expressive
# gesture, animate the pole handles along with the wrist and foot handles.
for item in chains.values():
    rig.pose.bones[item['bones'][2]].location = (0, 0, 0)
    rig.pose.bones[item['bones'][3]].location = (0, 0, 0)
    item['constraint'].pole_angle = math.radians(item['original_pole_angle_degrees'])
rig['bras_ik'] = 1.0
rig['jambes_ik'] = 1.0
for side, sign in [('L', 1), ('R', -1)]:
    move_control('CTRL_Main_IK.' + side, (sign*.25, -.24, 1.14))
    move_control('CTRL_Coude.' + side, (sign*.38, -.03, 1.12))
move_control('CTRL_Pied_IK.L', (.14, -.36, .46))
move_control('CTRL_Genou.L', (.14, -.45, .86))
update()
report['animated_poles_pose'] = {
    name: measure(update(), item['bones']) for name, item in chains.items()
}
render(scene, OUTPUT, 'posed-controls-front.png', (0, -4.5, 1.5), (0, -.08, .92), 2.05)
(OUTPUT / 'ik-metrics.json').write_text(json.dumps(report, indent=2, ensure_ascii=False) + '\n')
