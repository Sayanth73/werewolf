"""Experimental seated humanoid rig for the imported stylized villager.

Input mesh: applied transforms, centered on X, sole at Z=0, front toward -Y,
height 1.8 m. This is a reversible preview rig, not a production skin.
"""

import math

import bpy
from mathutils import Vector, Quaternion


def _smooth(a, b, x):
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3.0 - 2.0 * t)


def _segment_distance(p, a, b):
    ab = b - a
    t = max(0.0, min(1.0, (p - a).dot(ab) / max(ab.length_squared, 1e-10)))
    return (p - (a + t * ab)).length


def _set_active(obj):
    if bpy.context.object and bpy.context.object.mode != 'OBJECT':
        bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def _fallback_weights(mesh, rig):
    """Anatomical envelope skin, independently normalized at each vertex."""
    bones = {b.name: (b.head_local.copy(), b.tail_local.copy())
             for b in rig.data.bones if b.use_deform}
    groups = {name: mesh.vertex_groups.get(name) or mesh.vertex_groups.new(name=name)
              for name in bones}

    def envelope(names, p, radius):
        vals = {}
        for n in names:
            a, b = bones[n]
            d = _segment_distance(p, a, b)
            vals[n] = math.exp(-0.5 * (d / radius) ** 2) + 1e-8
        total = sum(vals.values())
        return {n: v / total for n, v in vals.items()}

    body = ['Hips', 'Spine', 'Chest', 'Neck', 'Head']
    all_zero = 0
    for v in mesh.data.vertices:
        p = v.co
        x, y, z = p
        ax = abs(x)
        side = 'L' if x < 0 else 'R'
        weights = {}

        # The vest and shirt panels are broad at the waist. Arms occupy a
        # separate outer band from the vest, particularly at the rolled cuffs.
        arm_band = _smooth(0.205, 0.275, ax) * _smooth(0.67, 0.76, z)
        arm_band *= 1.0 - _smooth(1.44, 1.55, z)
        leg_band = (1.0 - arm_band) * (1.0 - _smooth(0.91, 1.07, z))
        if z < 0.22:
            leg_band = 1.0
        trunk_band = max(0.0, 1.0 - max(arm_band, leg_band))

        if trunk_band > 0:
            for n, w in envelope(body, p, 0.115).items():
                weights[n] = weights.get(n, 0.0) + trunk_band * w
        if arm_band > 0:
            names = [f'Shoulder.{side}', f'UpperArm.{side}',
                     f'LowerArm.{side}', f'Hand.{side}']
            for n, w in envelope(names, p, 0.085).items():
                weights[n] = weights.get(n, 0.0) + arm_band * w
        if leg_band > 0:
            names = [f'UpperLeg.{side}', f'LowerLeg.{side}',
                     f'Foot.{side}', f'Toes.{side}']
            for n, w in envelope(names, p, 0.105).items():
                weights[n] = weights.get(n, 0.0) + leg_band * w
            if z > 0.85:
                weights['Hips'] = weights.get('Hips', 0.0) + leg_band * _smooth(0.85, 1.04, z) * 0.35

        # Keep exactly the strongest four influences and renormalize.
        strongest = sorted(weights.items(), key=lambda item: item[1], reverse=True)[:4]
        total = sum(w for _, w in strongest)
        if total <= 1e-10:
            all_zero += 1
            strongest, total = [('Hips', 1.0)], 1.0
        for n, w in strongest:
            if w / total > 1e-5:
                groups[n].add([v.index], w / total, 'REPLACE')
    return {'zero_weight_vertices_repaired': all_zero,
            'weighted_vertices': len(mesh.data.vertices), 'max_influences': 4}


def _weight_health(mesh, rig):
    deform = {b.name for b in rig.data.bones if b.use_deform}
    count = 0
    bad = 0
    maximum = 0
    for v in mesh.data.vertices:
        good = [g for g in v.groups
                if mesh.vertex_groups[g.group].name in deform and g.weight > 1e-5]
        if good:
            count += 1
            maximum = max(maximum, len(good))
            if abs(sum(g.weight for g in good) - 1) > 0.02:
                bad += 1
    return count, bad, maximum


def _limit_heat_weights(mesh, rig):
    """Retain heat's strongest four deform weights and normalize each vertex."""
    deform = {b.name for b in rig.data.bones if b.use_deform}
    pruned = 0
    missing = 0
    for vertex in mesh.data.vertices:
        ranked = []
        for assignment in vertex.groups:
            name = mesh.vertex_groups[assignment.group].name
            if name in deform and math.isfinite(assignment.weight) and assignment.weight > 0:
                ranked.append((name, assignment.weight))
        ranked.sort(key=lambda item: item[1], reverse=True)
        if not ranked:
            missing += 1
            continue
        keep = ranked[:4]
        total = sum(weight for _, weight in keep)
        if not math.isfinite(total) or total <= 1e-10:
            missing += 1
            continue
        for name, _ in ranked[4:]:
            mesh.vertex_groups[name].remove([vertex.index])
            pruned += 1
        for name, weight in keep:
            mesh.vertex_groups[name].add([vertex.index], weight / total, 'REPLACE')
    return {'pruned_assignments': pruned, 'missing_vertices': missing}


def build_rig(mesh, height=1.8):
    """Create armature, skin the mesh and return (armature, diagnostics).

    `height` scales the measured 1.8 m landmarks for a differently sized copy.
    The mesh must already have dimensions matching that height.
    """
    if mesh.type != 'MESH':
        raise TypeError('build_rig expects a mesh object')
    if abs(mesh.dimensions.z - height) > height * 0.08:
        raise ValueError(f'mesh height {mesh.dimensions.z:.3f} differs from {height:.3f}')
    if mesh.vertex_groups:
        raise ValueError('mesh already has vertex groups; pass an unrigged copy')
    s = height / 1.8
    arm = bpy.data.armatures.new(mesh.name + '_ArmatureData')
    rig = bpy.data.objects.new(mesh.name + '_Rig', arm)
    mesh.users_collection[0].objects.link(rig)
    rig.show_in_front = True
    _set_active(rig)
    bpy.ops.object.mode_set(mode='EDIT')

    def bone(name, head, tail, parent=None, deform=True):
        b = arm.edit_bones.new(name)
        b.head = Vector(head) * s
        b.tail = Vector(tail) * s
        b.use_deform = deform
        if parent:
            b.parent = arm.edit_bones[parent]
            b.use_connect = False
        return b

    bone('Root', (0, 0, 0), (0, 0, .15), deform=False)
    bone('Hips', (0, 0, .99), (0, 0, 1.09), 'Root')
    bone('Spine', (0, 0, 1.09), (0, 0, 1.25), 'Hips')
    bone('Chest', (0, 0, 1.25), (0, 0, 1.41), 'Spine')
    bone('Neck', (0, 0, 1.41), (0, 0, 1.52), 'Chest')
    bone('Head', (0, 0, 1.52), (0, 0, 1.75), 'Neck')
    for side, sign in [('L', -1), ('R', 1)]:
        bone(f'Shoulder.{side}', (sign*.11, 0, 1.39), (sign*.23, 0, 1.39), 'Chest')
        bone(f'UpperArm.{side}', (sign*.23, 0, 1.39), (sign*.285, 0, 1.08), f'Shoulder.{side}')
        bone(f'LowerArm.{side}', (sign*.285, 0, 1.08), (sign*.335, 0, .85), f'UpperArm.{side}')
        bone(f'Hand.{side}', (sign*.335, 0, .85), (sign*.355, -.01, .73), f'LowerArm.{side}')
        bone(f'UpperLeg.{side}', (sign*.115, 0, .98), (sign*.14, 0, .52), 'Hips')
        bone(f'LowerLeg.{side}', (sign*.14, 0, .52), (sign*.14, 0, .115), f'UpperLeg.{side}')
        bone(f'Foot.{side}', (sign*.14, 0, .115), (sign*.14, -.105, .065), f'LowerLeg.{side}')
        bone(f'Toes.{side}', (sign*.14, -.105, .065), (sign*.14, -.18, .055), f'Foot.{side}')
    bpy.ops.object.mode_set(mode='OBJECT')

    diagnostic = {'seat_height_m': .49*s, 'posed_hip_height_m': .62*s,
                  'landmarks_m': {'hips': .99*s, 'knee': .52*s,
                                  'ankle': .115*s, 'shoulder': 1.39*s,
                                  'neck': 1.52*s}, 'bone_count': len(arm.bones)}
    try:
        _set_active(rig)
        mesh.select_set(True)
        bpy.ops.object.parent_set(type='ARMATURE_AUTO', keep_transform=True)
        trimming = _limit_heat_weights(mesh, rig)
        healthy, bad, max_count = _weight_health(mesh, rig)
        if healthy < len(mesh.data.vertices) or bad or max_count > 4:
            raise RuntimeError(f'automatic weights after pruning: '
                               f'{healthy}/{len(mesh.data.vertices)} weighted, '
                               f'{bad} unnormalized, max {max_count} influences')
        diagnostic['weight_method'] = 'automatic_heat_top4'
        diagnostic['weight_health'] = {'weighted_vertices': healthy,
                                       'unnormalized_vertices': bad,
                                       'max_influences': max_count,
                                       **trimming}
    except Exception as exc:
        diagnostic['automatic_heat_error'] = str(exc)
        # A failed heat operation may leave partial groups and/or a modifier.
        for group in list(mesh.vertex_groups):
            mesh.vertex_groups.remove(group)
        for mod in list(mesh.modifiers):
            if mod.type == 'ARMATURE' and mod.object == rig:
                mesh.modifiers.remove(mod)
        mesh.parent = rig
        mesh.matrix_parent_inverse = rig.matrix_world.inverted()
        mod = mesh.modifiers.new('Villager Armature', 'ARMATURE')
        mod.object = rig
        diagnostic['weight_method'] = 'anatomical_fallback'
        diagnostic['weight_health'] = _fallback_weights(mesh, rig)
    count, bad, max_count = _weight_health(mesh, rig)
    if count != len(mesh.data.vertices) or bad or max_count > 4:
        raise RuntimeError(f'unsafe rig weights: {count}/{len(mesh.data.vertices)} '
                           f'weighted, {bad} unnormalized, max {max_count} influences')
    return rig, diagnostic


def _rotation(bone, x=0, y=0, z=0):
    bone.rotation_mode = 'XYZ'
    bone.rotation_euler = (x, y, z)


def pose_seated(rig, frame=1):
    """Set the demo seated pose; bench top is approximately 0.49 m high."""
    if rig.type != 'ARMATURE':
        raise TypeError('pose_seated expects an armature')
    bpy.context.scene.frame_set(frame)
    for pb in rig.pose.bones:
        pb.location = (0, 0, 0)
        _rotation(pb)
    # Root's local Y points along world Z because the root rest bone is vertical.
    rig.pose.bones['Root'].location.y = -0.37
    _rotation(rig.pose.bones['Hips'], x=math.radians(-7))
    _rotation(rig.pose.bones['Spine'], x=math.radians(4))
    _rotation(rig.pose.bones['Chest'], x=math.radians(2))
    for side, sign in [('L', -1), ('R', 1)]:
        _rotation(rig.pose.bones[f'UpperLeg.{side}'], x=math.radians(-72),
                  y=math.radians(sign*2))
        _rotation(rig.pose.bones[f'LowerLeg.{side}'], x=math.radians(80))
        _rotation(rig.pose.bones[f'Foot.{side}'], x=math.radians(1))
        _rotation(rig.pose.bones[f'Shoulder.{side}'], z=math.radians(sign*7))
        _rotation(rig.pose.bones[f'UpperArm.{side}'], x=math.radians(-17),
                  y=math.radians(sign*7))
        _rotation(rig.pose.bones[f'LowerArm.{side}'], x=math.radians(-40))
        _rotation(rig.pose.bones[f'Hand.{side}'], x=math.radians(9))
    bpy.context.view_layer.update()


def animate_seated_idle(rig, start=1, end=72, fps=24):
    """Create one 3 s looping idle action with breath and small head glances."""
    if end <= start:
        raise ValueError('end must follow start')
    scene = bpy.context.scene
    scene.render.fps = fps
    scene.frame_start, scene.frame_end = start, end
    if hasattr(rig, 'animation_data_clear'):
        rig.animation_data_clear()
    phase_samples = [(0, 0, 0), (.25, 1, 1), (.5, 0, 0),
                     (.75, -1, -1), (1, 0, 0)]
    for phase, breath, glance in phase_samples:
        f = start + round((end-start)*phase)
        pose_seated(rig, f)
        chest = rig.pose.bones['Chest']
        chest.rotation_euler.x += math.radians(1.3*breath)
        chest.rotation_euler.y += math.radians(.55*breath)
        head = rig.pose.bones['Head']
        head.rotation_euler.y = math.radians(6*glance)
        head.rotation_euler.x = math.radians(.8*breath)
        for n in ('Root', 'Hips', 'Spine', 'Chest', 'Neck', 'Head'):
            pb = rig.pose.bones[n]
            pb.keyframe_insert(data_path='rotation_euler', frame=f)
            if n == 'Root':
                pb.keyframe_insert(data_path='location', frame=f)
        for side in ('L', 'R'):
            for stem in ('UpperLeg', 'LowerLeg', 'Foot', 'Shoulder',
                         'UpperArm', 'LowerArm', 'Hand'):
                rig.pose.bones[f'{stem}.{side}'].keyframe_insert(
                    data_path='rotation_euler', frame=f)
    if rig.animation_data and rig.animation_data.action:
        rig.animation_data.action.name = 'Seated_Idle_3s'
        action = rig.animation_data.action
        # Blender 5.x layered actions expose F-curves on slots/channel bags;
        # constant endpoint values already make the finite clip seamless.
        if hasattr(action, 'fcurves'):
            for fc in action.fcurves:
                for key in fc.keyframe_points:
                    key.interpolation = 'BEZIER'
    scene.frame_set(start)
    return rig.animation_data.action if rig.animation_data else None
