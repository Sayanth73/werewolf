"""Produce the phase-one seated prototype from the supplied, articulated villager.

Run only in a separate Blender process with --disable-autoexec. The source file is
never saved. `--asset circle` builds original, editable bench and hearth meshes.
"""
import argparse
import hashlib
import json
import math
from pathlib import Path
import sys

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / 'art/blender/personnage-rig-v02/personnage-squelette-complet.blend'
SOURCES = ROOT / 'art/blender/phase01'
EVIDENCE = ROOT / 'artifacts/art'


def digest(path):
    h = hashlib.sha256()
    with open(path, 'rb') as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b''):
            h.update(chunk)
    return h.hexdigest()


def args():
    p = argparse.ArgumentParser()
    p.add_argument('--asset', choices=('character', 'circle', 'ground', 'buildings'))
    p.add_argument('--output', type=Path)
    p.add_argument('--verify-report', type=Path)
    p.add_argument('--revision', choices=('before', 'after', 'nominal'), default='nominal')
    return p.parse_args(sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else [])


def save_json(path, data):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(data, indent=2, ensure_ascii=False) + '\n')


def select(*objects):
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objects:
        obj.hide_set(False)
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]


def export_fbx(path, objects, *, animation):
    select(*objects)
    bpy.ops.export_scene.fbx(
        filepath=str(path), use_selection=True, object_types={'MESH', 'ARMATURE'},
        add_leaf_bones=False, use_armature_deform_only=False,
        axis_forward='-Z', axis_up='Y', apply_unit_scale=True,
        bake_anim=animation, bake_anim_use_all_actions=animation,
        bake_anim_use_nla_strips=False, bake_anim_step=1,
        bake_anim_simplify_factor=0, path_mode='STRIP', embed_textures=False,
        use_triangles=True,
    )


def pose(rig, gaze=0.0, breath=0.0):
    """FK pose on the known v02 bone hierarchy. Forward is negative Blender Y."""
    for pb in rig.pose.bones:
        pb.location = (0, 0, 0)
        pb.rotation_mode = 'XYZ'
        pb.rotation_euler = (0, 0, 0)
    rig['bras_ik'] = 0.0
    rig['jambes_ik'] = 0.0
    rig['regard_actif'] = 1.0
    pelvis = rig.pose.bones['CTRL_Bassin']
    pelvis.location = pelvis.bone.matrix_local.to_3x3().inverted() @ Vector((0, 0, -0.41))
    rig.pose.bones['Hips'].rotation_euler.x = math.radians(3)
    rig.pose.bones['Spine'].rotation_euler.x = math.radians(5 + breath)
    rig.pose.bones['SpineUpper'].rotation_euler.x = math.radians(3)
    for side in ('L', 'R'):
        leg = rig.pose.bones['UpperLeg.' + side]
        leg.rotation_euler.x = math.radians(-83)
        leg.rotation_euler.y = math.radians(-5 if side == 'L' else 5)
        rig.pose.bones['LowerLeg.' + side].rotation_euler.x = math.radians(82)
        rig.pose.bones['Foot.' + side].rotation_euler.x = math.radians(-4)
        rig.pose.bones['UpperArm.' + side].rotation_euler.x = math.radians(-30)
        rig.pose.bones['LowerArm.' + side].rotation_euler.x = math.radians(-40)
        rig.pose.bones['Hand.' + side].rotation_euler.x = math.radians(8)
    target = rig.pose.bones['CTRL_Regard']
    target.location = target.bone.matrix_local.to_3x3().inverted() @ Vector((gaze, 0, 0))
    rig.update_tag()
    bpy.context.view_layer.update()


def make_actions(rig):
    # Each clip has two evaluated, nonempty keyed samples and a stable name.
    specs = [('Assise', 0, 0), ('Idle', 0, 1.3),
             ('Regard_Gauche', 0.7, 0), ('Regard_Centre', 0, 0),
             ('Regard_Droite', -0.7, 0)]
    names = []
    rig.animation_data_create()
    for name, gaze, breath in specs:
        action = bpy.data.actions.new(name)
        rig.animation_data.action = action
        pose(rig, gaze, 0)
        for pb in rig.pose.bones:
            pb.keyframe_insert('location', frame=1, group=pb.name)
            pb.keyframe_insert('rotation_euler', frame=1, group=pb.name)
        pose(rig, gaze, breath)
        for pb in rig.pose.bones:
            pb.keyframe_insert('location', frame=24, group=pb.name)
            pb.keyframe_insert('rotation_euler', frame=24, group=pb.name)
        action.use_fake_user = True
        names.append(name)
    rig.animation_data.action = bpy.data.actions['Idle']
    bpy.context.scene.frame_set(1)
    pose(rig)
    return names


def render_still(path, target, at, resolution=(960, 960)):
    from mathutils import Vector
    camera_data = bpy.data.cameras.new('EvidenceCamera')
    camera = bpy.data.objects.new('EvidenceCamera', camera_data)
    bpy.context.scene.collection.objects.link(camera)
    camera.location = at
    direction = Vector(target) - camera.location
    camera.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    camera_data.type = 'ORTHO'
    camera_data.ortho_scale = 2.5
    scene = bpy.context.scene
    scene.camera = camera
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.resolution_x, scene.render.resolution_y = resolution
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    scene.render.filepath = str(path)
    if scene.world is None:
        scene.world = bpy.data.worlds.new('EvidenceWorld')
    scene.world.color = (0.16, 0.17, 0.18)
    if not any(o.type == 'LIGHT' for o in scene.objects):
        light_data = bpy.data.lights.new('EvidenceArea', 'AREA')
        light_data.energy = 900
        light_data.shape = 'DISK'
        light_data.size = 5
        light = bpy.data.objects.new('EvidenceArea', light_data)
        scene.collection.objects.link(light)
        light.location = (1, -3, 4)
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(camera, do_unlink=True)


def add_review_bench_and_ground():
    bench_source = SOURCES / 'campfire-seat.blend'
    if bench_source.is_file():
        with bpy.data.libraries.load(str(bench_source), link=False) as (source, target):
            target.objects = [name for name in source.objects if name.startswith('Bench_')]
        for obj in target.objects:
            if obj is not None:
                bpy.context.scene.collection.objects.link(obj)
    bpy.ops.mesh.primitive_plane_add(size=200, location=(0, 0, -0.035))
    ground = bpy.context.object
    ground.name = 'EvidenceGround'
    ground.data.materials.append(material('Terre de contrôle', (.29, .28, .25)))


def character(output):
    source_before = digest(SOURCE)
    rig = bpy.data.objects['RIG_Villageois']
    proxy = bpy.data.objects['Villageois_Proxy_Animation']
    dense = bpy.data.objects['Villageois_Original_Articule']
    dense.hide_render = True
    dense.hide_set(True)
    proxy.hide_render = False
    proxy.hide_set(False)
    bpy.context.scene.name = 'Villageois assis — prototype phase 01'
    clips = make_actions(rig)
    SOURCES.mkdir(parents=True, exist_ok=True)
    EVIDENCE.mkdir(parents=True, exist_ok=True)
    output.mkdir(parents=True, exist_ok=True)
    # Packed source maps are exported separately; their node connections and UVs
    # remain on the editable .blend. No synthetic colour replaces the supplied face.
    mat = proxy.data.materials[0]
    image_nodes = [n for n in mat.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image]
    maps = []
    for node in image_nodes:
        role = 'basecolor' if node.name == 'Image Texture' else ('metallic-roughness' if node.name == 'Image Texture.001' else 'normal')
        path = output / ('character-' + role + '.png')
        node.image.save(filepath=str(path))
        maps.append({'role': role, 'path': str(path.relative_to(ROOT)), 'sha256': digest(path), 'size': list(node.image.size)})
    import numpy as np
    packed_image = next(n.image for n in image_nodes if n.name == 'Image Texture.001')
    pixels = np.empty(len(packed_image.pixels), dtype=np.float32)
    packed_image.pixels.foreach_get(pixels)
    pixels = pixels.reshape((-1, 4))
    converted = np.zeros_like(pixels)
    converted[:, 0] = pixels[:, 2]  # GLB packed blue = metallic; URP red = metallic.
    converted[:, 3] = 1 - pixels[:, 1]  # GLB green = roughness; URP alpha = smoothness.
    urp = bpy.data.images.new('Character metallic-smoothness URP', width=packed_image.size[0],
                              height=packed_image.size[1], alpha=True)
    urp.pixels.foreach_set(converted.ravel())
    urp_path = output / 'character-metallic-smoothness.png'
    urp.filepath_raw = str(urp_path)
    urp.file_format = 'PNG'
    urp.save()
    maps.append({'role': 'metallic-smoothness-urp', 'path': str(urp_path.relative_to(ROOT)),
                 'sha256': digest(urp_path), 'size': list(urp.size)})
    # Keep the edit source with the heavy original hidden for comparison.
    blend = SOURCES / 'character-seated.blend'
    bpy.ops.wm.save_as_mainfile(filepath=str(blend))
    export = output / 'character-seated.fbx'
    export_fbx(export, (rig, proxy), animation=True)
    proxy.data.calc_loop_triangles()
    unweighted = 0
    max_influences = 0
    max_norm_error = 0.0
    groups = {g.index: g.name for g in proxy.vertex_groups}
    deform = {b.name for b in rig.data.bones if b.use_deform}
    for v in proxy.data.vertices:
        weights = [g.weight for g in v.groups if groups[g.group] in deform and g.weight > 1e-6]
        unweighted += not bool(weights)
        max_influences = max(max_influences, len(weights))
        if weights:
            max_norm_error = max(max_norm_error, abs(sum(weights) - 1))
    report = {
        'asset': 'character', 'source': str(SOURCE.relative_to(ROOT)),
        'sourceSha256': source_before, 'sourceUnchanged': source_before == digest(SOURCE),
        'blend': str(blend.relative_to(ROOT)), 'blendSha256': digest(blend),
        'fbx': str(export.relative_to(ROOT)), 'fbxSha256': digest(export),
        'vertices': len(proxy.data.vertices), 'triangles': len(proxy.data.loop_triangles),
        'uvLayers': [uv.name for uv in proxy.data.uv_layers],
        'rigBonesSource': len(rig.data.bones), 'deformBonesSource': len(deform),
        'boneNames': [b.name for b in rig.data.bones],
        'clips': clips, 'unweightedVertices': unweighted,
        'maxInfluences': max_influences, 'maxNormalizationError': max_norm_error,
        'scaleMeters': 1.8, 'maps': maps, 'blenderVersion': bpy.app.version_string,
        'export': {'axisForward': '-Z', 'axisUp': 'Y', 'leafBones': False, 'bakeAnimation': True},
    }
    save_json(EVIDENCE / 'character-export.json', report)
    # Render with proxy and pose, from directions that expose thigh/vest errors.
    add_review_bench_and_ground()
    render_still(EVIDENCE / 'character-blender-front.png', (0, -0.15, 0.85), (0, -4, 1.0))
    render_still(EVIDENCE / 'character-seated-side.png', (0, -0.15, 0.85), (3.9, -0.15, 1.0))
    render_still(EVIDENCE / 'character-blender-three-quarter.png', (0, -0.15, 0.85), (2.8, -2.8, 1.2))
    return report


def material(name, color, metallic=0.0, roughness=0.75):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get('Principled BSDF')
    bsdf.inputs['Base Color'].default_value = (*color, 1)
    bsdf.inputs['Metallic'].default_value = metallic
    bsdf.inputs['Roughness'].default_value = roughness
    return mat


def cube(name, loc, scale, mat, bevel=0.03):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    o = bpy.context.object
    o.name = name
    o.dimensions = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel:
        mod = o.modifiers.new('Arrêtes adoucies', 'BEVEL')
        mod.width = bevel
        mod.segments = 2
        o.modifiers.new('Normales pondérées', 'WEIGHTED_NORMAL')
    o.data.materials.append(mat)
    return o


def circle(output, revision):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.name = 'Banc individuel et foyer — sources originales'
    scene.unit_settings.system = 'METRIC'
    wood = material('Bois chaleureux', (0.30, 0.16, 0.075))
    wood_edge = material('Bois chant', (0.18, 0.095, 0.048))
    stone = material('Pierre fumée', (0.32, 0.31, 0.28))
    ember = material('Braise orange', (0.9, 0.24, 0.055))
    flame = material('Flamme ambre', (1.0, 0.54, 0.10))
    output.mkdir(parents=True, exist_ok=True)
    grain = bpy.data.images.new('Bois peint original', width=512, height=512, alpha=False)
    pixels = []
    for y in range(512):
        for x in range(512):
            wave = math.sin(y * .12 + .50 * math.sin(x * .019) + .23 * math.sin(x * .061))
            fine = math.sin(y * .53 + x * .013)
            tone = .88 + .09 * wave + .025 * fine
            pixels.extend((.36 * tone, .19 * tone, .085 * tone, 1.0))
    grain.pixels[:] = pixels
    grain_path = output / 'circle-basecolor.png'
    grain.filepath_raw = str(grain_path)
    grain.file_format = 'PNG'
    grain.save()
    image_node = wood.node_tree.nodes.new('ShaderNodeTexImage')
    image_node.image = grain
    wood.node_tree.links.new(image_node.outputs['Color'], wood.node_tree.nodes['Principled BSDF'].inputs['Base Color'])
    for m in (ember, flame):
        m.node_tree.nodes['Principled BSDF'].inputs['Emission Color'].default_value = m.diffuse_color
        m.node_tree.nodes['Principled BSDF'].inputs['Emission Strength'].default_value = 1.5
    # Character faces -Y. Seat top at Z=.48; the pose sets pelvis near Z=.51.
    bench = []
    for index, x in enumerate((-0.40, 0, 0.40)):
        # Last revision visibly raises the leading lip of the right slat.
        rise = 0.065 if revision == 'after' and index == 2 else 0
        slat = cube(f'Bench_SeatSlat_{index+1}', (x, 0.27, .525 + rise), (.38, .50, .065), wood, .012)
        if rise:
            slat.rotation_euler.x = math.radians(-8)
        bench.append(slat)
    for x in (-.53, .53):
        bench.append(cube('Bench_Leg', (x, .29, .265), (.13, .43, .52), wood_edge))
    bench.append(cube('Bench_CrossBrace', (0, .2, .17), (1.15, .09, .12), wood_edge))
    for x in (-.52, .52):
        bench.append(cube('Bench_BackPost', (x, .47, .89), (.12, .12, .8), wood_edge))
    for z in (.84, 1.08):
        bench.append(cube('Bench_BackSlat', (0, .48, z), (1.2, .085, .15), wood))
    fire = []
    for i in range(12):
        angle = 2 * math.pi * i / 12
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=.22,
            location=(.66 * math.cos(angle), .66 * math.sin(angle), .17))
        o = bpy.context.object
        o.name = 'Fire_Stone_%02d' % i
        o.scale = (.95, .7, .55)
        o.data.materials.append(stone)
        fire.append(o)
    for i in range(5):
        angle = math.pi * i / 5
        o = cube('Fire_Log_%02d' % i, (0, 0, .17 + i * .025), (1.1, .13, .13), wood_edge, .025)
        o.rotation_euler.z = angle
        fire.append(o)
    for i in range(5):
        angle = 2 * math.pi * i / 5
        bpy.ops.mesh.primitive_cone_add(vertices=7, radius1=.15, radius2=.0, depth=.53,
            location=(.14 * math.cos(angle), .14 * math.sin(angle), .50))
        o = bpy.context.object
        o.name = 'Fire_Flame_%02d' % i
        o.rotation_euler.x = math.radians(13 * math.sin(angle))
        o.data.materials.append(flame if i % 2 else ember)
        fire.append(o)
    SOURCES.mkdir(parents=True, exist_ok=True)
    blend_name = {'before': 'campfire-seat-before.blend', 'after': 'campfire-seat-after.blend',
                  'nominal': 'campfire-seat.blend'}[revision]
    blend = SOURCES / blend_name
    bpy.ops.wm.save_as_mainfile(filepath=str(blend))
    bench_name = {'before': 'bench-before.fbx', 'after': 'bench-after.fbx', 'nominal': 'bench.fbx'}[revision]
    bench_path = output / bench_name
    export_fbx(bench_path, bench, animation=False)
    fire_name = {'before': 'fire-before.fbx', 'after': 'fire-after.fbx', 'nominal': 'fire.fbx'}[revision]
    fire_path = output / fire_name
    export_fbx(fire_path, fire, animation=False)
    report = {
        'asset': 'circle', 'revision': revision,
        'blend': str(blend.relative_to(ROOT)), 'blendSha256': digest(blend),
        'benchFbx': str(bench_path.relative_to(ROOT)), 'benchSha256': digest(bench_path),
        'fireFbx': str(fire_path.relative_to(ROOT)), 'fireSha256': digest(fire_path),
        'woodTexture': str(grain_path.relative_to(ROOT)), 'woodTextureSha256': digest(grain_path),
        'benchObjects': [o.name for o in bench], 'fireObjects': [o.name for o in fire],
        'seatHeightMeters': .5575, 'originalMaterials': [m.name for m in (wood, wood_edge, stone, ember, flame)],
        'blenderVersion': bpy.app.version_string,
    }
    save_json(EVIDENCE / ('circle-export.json' if revision == 'nominal' else 'circle-export-' + revision + '.json'), report)
    return report


def village(output, asset):
    source = SOURCES / ('village-' + asset + '.blend')
    bpy.ops.wm.open_mainfile(filepath=str(source), load_ui=False)
    meshes = [obj for obj in bpy.context.scene.objects if obj.type == 'MESH']
    if not meshes:
        raise RuntimeError('Village source has no meshes: ' + str(source))
    output.mkdir(parents=True, exist_ok=True)
    target = output / (asset + '.fbx')
    export_fbx(target, meshes, animation=False)
    triangles = 0
    for obj in meshes:
        obj.data.calc_loop_triangles()
        triangles += len(obj.data.loop_triangles)
    report = {'asset': asset, 'blend': str(source.relative_to(ROOT)),
              'blendSha256': digest(source), 'fbx': str(target.relative_to(ROOT)),
              'fbxSha256': digest(target), 'triangles': triangles,
              'origin': 'Original editable village geometry and palette; no external asset pack',
              'generator': 'tools/blender/build_village.py',
              'blenderVersion': bpy.app.version_string}
    save_json(EVIDENCE / (asset + '-export.json'), report)
    return report


def verify(path):
    report = json.loads(path.read_text())
    for key, hash_key in (('blend', 'blendSha256'), ('fbx', 'fbxSha256'),
                          ('benchFbx', 'benchSha256'), ('fireFbx', 'fireSha256'),
                          ('woodTexture', 'woodTextureSha256')):
        if key in report and digest(ROOT / report[key]) != report[hash_key]:
            raise RuntimeError('Missing or changed ' + key)
    if report.get('asset') == 'character':
        if digest(ROOT / report['source']) != report['sourceSha256']:
            raise RuntimeError('Original rig changed')
        if report['unweightedVertices'] or report['maxInfluences'] > 4 or report['maxNormalizationError'] > .001:
            raise RuntimeError('Invalid skin weights')
        if len(report['clips']) < 5 or report['triangles'] <= 0 or not report['uvLayers']:
            raise RuntimeError('Missing geometry, UV or clips')
        for item in report['maps']:
            if digest(ROOT / item['path']) != item['sha256']:
                raise RuntimeError('Missing or changed material map')
    print('VERIFIED ' + str(path))


def update_provenance():
    baseline = json.loads((EVIDENCE / 'initial-source-hashes.json').read_text())
    reports = {}
    for name in ('character-export', 'circle-export', 'circle-export-before', 'circle-export-after'):
        path = EVIDENCE / (name + '.json')
        if path.is_file():
            reports[name] = json.loads(path.read_text())
    data = {
        'status': 'editable prototype, not final art approval',
        'origin': 'Creator-supplied GLB, authorised as an imported visual base; original generator unknown.',
        'originals': baseline['files'],
        'workingRig': str(SOURCE.relative_to(ROOT)),
        'workingRigUnchanged': digest(SOURCE) == next(item['sha256'] for item in baseline['files']
            if item['path'] == str(SOURCE.relative_to(ROOT))),
        'characterSource': reports.get('character-export', {}).get('blend'),
        'characterSourceSha256': reports.get('character-export', {}).get('blendSha256'),
        'circleSource': reports.get('circle-export', {}).get('blend'),
        'circleSourceSha256': reports.get('circle-export', {}).get('blendSha256'),
        'revisions': {key: {'blend': value['blend'], 'blendSha256': value['blendSha256'],
                             'benchFbx': value['benchFbx'], 'benchSha256': value['benchSha256']}
                      for key, value in reports.items() if value.get('asset') == 'circle'},
        'rigRetained': '65 source bones (53 deform, 12 controls); FBX bakes actions from reduced proxy.',
        'denseMesh': '867355 vertices retained hidden in character-seated.blend for comparison, not exported.',
        'textures': 'Character basecolor, normal and packed metallic/roughness come from supplied GLB; URP map is a channel conversion. Circle wood texture is generated by this local script.',
        'exportScript': 'tools/blender/export_phase01.py',
        'blenderVersion': bpy.app.version_string,
    }
    data['village'] = {}
    for asset in ('ground', 'buildings'):
        report_path = EVIDENCE / (asset + '-export.json')
        if report_path.is_file():
            data['village'][asset] = json.loads(report_path.read_text())
    save_json(SOURCES / 'provenance.json', data)


def main():
    a = args()
    if a.verify_report:
        verify(a.verify_report)
        return
    if not a.asset or not a.output:
        raise SystemExit('--asset and --output are required')
    if a.asset in ('ground', 'buildings'):
        report = village(a.output.resolve(), a.asset)
    else:
        report = character(a.output.resolve()) if a.asset == 'character' else circle(a.output.resolve(), a.revision)
    update_provenance()
    print('PHASE01_EXPORT ' + json.dumps(report, ensure_ascii=False), flush=True)


if __name__ == '__main__':
    try:
        main()
    except Exception as exc:
        print('PHASE01_EXPORT_FAILED ' + str(exc), file=sys.stderr, flush=True)
        raise SystemExit(2)
