"""Finger landmarks and localized skinning for the normalized imported villager.

Coordinates are mesh local, at 1.8 m height with soles at Z=0 and forward=-Y.
The character's anatomical left is +X.  The 80k prototype has distinct finger
silhouettes, though the fingers join at the web and share one connected mesh.
"""

_FINGERS = {
    'Thumb': ((.371, -.070, .827), (.343, -.070, .814),
              (.321, -.070, .792), (.310, -.070, .775)),
    'Index': ((.408, -.068, .800), (.397, -.068, .766),
              (.374, -.068, .735), (.356, -.068, .710)),
    'Middle': ((.414, -.039, .800), (.406, -.039, .762),
               (.382, -.039, .728), (.364, -.039, .703)),
    'Ring': ((.413, -.011, .800), (.405, -.011, .765),
             (.385, -.011, .737), (.371, -.011, .718)),
    'Pinky': ((.403, .014, .798), (.397, .014, .775),
              (.386, .014, .756), (.379, .014, .739)),
}


def _smooth(a, b, x):
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3.0 - 2.0 * t)


def finger_definitions(mesh, height=1.8):
    """Return 30 connected-by-parent finger bone definitions, without editing rig.

    Caller creates bones in list order.  ``mesh`` is accepted to match rig helper
    convention and checked for mesh type; measurements scale with ``height``.
    """
    if mesh.type != 'MESH':
        raise TypeError('finger_definitions expects a mesh object')
    scale = height / 1.8
    result = []
    for side, sign in (('L', 1), ('R', -1)):
        for finger, points in _FINGERS.items():
            for part in range(3):
                name = f'{finger}.{part + 1:02d}.{side}'
                parent = f'Hand.{side}' if part == 0 else f'{finger}.{part:02d}.{side}'
                result.append({
                    'name': name,
                    'head': [sign * points[part][0] * scale,
                             points[part][1] * scale, points[part][2] * scale],
                    'tail': [sign * points[part + 1][0] * scale,
                             points[part + 1][1] * scale, points[part + 1][2] * scale],
                    'parent': parent,
                })
    return result


def hand_landmarks(height=1.8):
    """Measured wrist and palm centers for both hands."""
    s = height / 1.8
    return {side: {'wrist': [sign * .345 * s, -.025 * s, .850 * s],
                   'palm': [sign * .390 * s, -.025 * s, .775 * s]}
            for side, sign in (('L', 1), ('R', -1))}


def _part_weights(finger, z):
    """Blend neighboring phalanges over 8 mm around each joint."""
    points = _FINGERS[finger]
    joint1, joint2 = points[1][2], points[2][2]
    # _smooth has increasing bounds; use the descending coordinate as input.
    second_or_later = _smooth(-joint1 - .004, -joint1 + .004, -z)
    third = _smooth(-joint2 - .004, -joint2 + .004, -z)
    return (1.0 - second_or_later,
            second_or_later * (1.0 - third), third)


def refine_finger_weights(mesh, rig, height=1.8):
    """Replace heat weights only on the palm/fingers with individual finger skin.

    The original weights outside the hand volume are left untouched.  Within
    this volume only Hand and finger deform groups remain, totaling at most
    three nonzero influences per edited vertex.  No rest positions change.
    Run after automatic heat weighting and before a global top-four cleanup.
    """
    if mesh.type != 'MESH' or rig.type != 'ARMATURE':
        raise TypeError('expected mesh and armature objects')
    expected = {d['name'] for d in finger_definitions(mesh, height)}
    expected.update(('Hand.L', 'Hand.R'))
    absent = sorted(expected - {bone.name for bone in rig.data.bones})
    if absent:
        raise ValueError(f'rig missing finger bones: {absent}')
    groups = {name: mesh.vertex_groups.get(name) or mesh.vertex_groups.new(name=name)
              for name in expected}
    deform_names = {bone.name for bone in rig.data.bones if bone.use_deform}
    scale = height / 1.8
    touched = 0
    finger_counts = {f'{finger}.{side}': 0
                     for side in ('L', 'R') for finger in _FINGERS}
    for vert in mesh.data.vertices:
        x, y, z = (coord / scale for coord in vert.co)
        ax = abs(x)
        if not (.300 < ax < .455 and -.102 < y < .040 and .690 < z < .840):
            continue
        side = 'L' if x > 0 else 'R'
        thumb = ax < .356 and y < -.047 and .748 < z < .835
        if thumb:
            finger = 'Thumb'
            # Thumb runs sideways from the palm, with its own base blend.
            amount = _smooth(-.366, -.330, -ax)
            amount *= _smooth(-.840, -.794, -z)
            amount = min(1.0, amount)
            # Classify joints by X rather than Z along the angled thumb.
            p = _FINGERS['Thumb']
            later = _smooth(-p[1][0] - .004, -p[1][0] + .004, -ax)
            distal = _smooth(-p[2][0] - .004, -p[2][0] + .004, -ax)
            parts = (1 - later, later * (1 - distal), distal)
        else:
            if ax < .342 or z > .815:
                continue
            finger = min(('Index', 'Middle', 'Ring', 'Pinky'),
                         key=lambda key: abs(y - _FINGERS[key][0][1]))
            amount = _smooth(-.818, -.760, -z) * _smooth(.337, .360, ax)
            # Individual fingers have different tip heights.  This avoids
            # pulling palm vertices past the short pinky's endpoint.
            parts = _part_weights(finger, z)
        if amount < .005:
            continue
        keep = {f'Hand.{side}': 1.0 - amount}
        for part, part_weight in enumerate(parts, 1):
            weight = amount * part_weight
            if weight > 1e-5:
                keep[f'{finger}.{part:02d}.{side}'] = weight
        idx = vert.index
        for group_index in [assignment.group for assignment in vert.groups]:
            group = mesh.vertex_groups[group_index]
            if group.name in deform_names:
                group.remove([idx])
        total = sum(keep.values())
        for name, weight in keep.items():
            if weight > 1e-5:
                groups[name].add([idx], weight / total, 'REPLACE')
        touched += 1
        finger_counts[f'{finger}.{side}'] += 1
    return {'edited_vertices': touched, 'finger_vertices': finger_counts,
            'max_influences_in_edited_area': 3}
