"""Rig and present the supplied villager as an experimental seated character."""
import argparse
import json
from pathlib import Path
import sys

import bpy
from mathutils import Vector

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))


def aim(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat('-Z', 'Y').to_euler()


def material(name, color, roughness):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    mat.use_nodes = True
    shader = mat.node_tree.nodes.get('Principled BSDF')
    shader.inputs['Base Color'].default_value = (*color, 1)
    shader.inputs['Roughness'].default_value = roughness
    return mat


def block(name, center, size, mat, bevel=.015):
    bpy.ops.mesh.primitive_cube_add(size=1, location=center)
    obj = bpy.context.object
    obj.name = name
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.data.materials.append(mat)
    modifier = obj.modifiers.new('Soft crafted edges', 'BEVEL')
    modifier.width = bevel
    modifier.segments = 3
    return obj


def stage(scene):
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 32
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 5
    scene.render.resolution_x = 960
    scene.render.resolution_y = 1080
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    scene.render.fps = 24
    scene.frame_start = 1
    scene.frame_end = 72
    scene.view_settings.view_transform = 'AgX'
    world = bpy.data.worlds.new('Warm neutral studio')
    scene.world = world
    world.use_nodes = True
    world.node_tree.nodes['Background'].inputs['Color'].default_value = (.30, .33, .38, 1)
    world.node_tree.nodes['Background'].inputs['Strength'].default_value = .45
    for name, location, power, color, size in [
        ('Key softbox', (-3, -4, 4), 500, (1, .88, .74), 3),
        ('Fill softbox', (3, -2, 3), 220, (.76, .85, 1), 3),
        ('Rear softbox', (1, 3, 4), 450, (1, .89, .76), 2),
    ]:
        data = bpy.data.lights.new(name, 'AREA')
        data.energy = power
        data.color = color
        data.shape = 'DISK'
        data.size = size
        light = bpy.data.objects.new(name, data)
        scene.collection.objects.link(light)
        light.location = location
        aim(light, (0, 0, .9))
    floor = material('Studio stone gray', (.16, .15, .14), .9)
    block('Studio floor', (0, 0, -.035), (200, 200, .06), floor, 0)
    camera_data = bpy.data.cameras.new('Review camera')
    camera_data.type = 'ORTHO'
    camera = bpy.data.objects.new('Review camera', camera_data)
    scene.collection.objects.link(camera)
    scene.camera = camera
    return camera


def render(scene, output, name, position, target, scale):
    scene.camera.location = position
    scene.camera.data.ortho_scale = scale
    aim(scene.camera, target)
    scene.render.filepath = str(output / name)
    bpy.ops.render.render(write_still=True)
    print('RENDERED ' + scene.render.filepath, flush=True)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('directory', type=Path)
    parser.add_argument('--animate-render', action='store_true')
    args = parser.parse_args(sys.argv[sys.argv.index('--') + 1:])
    output = args.directory.resolve()
    if args.animate_render:
        bpy.ops.wm.open_mainfile(filepath=str(output / 'personnage-assis-anime.blend'))
        scene = bpy.context.scene
        scene.render.resolution_x = 720
        scene.render.resolution_y = 810
        scene.cycles.samples = 16
        frames = output / 'frames'
        frames.mkdir(exist_ok=True)
        for index, frame in enumerate(range(1, 73, 2), start=1):
            scene.frame_set(frame)
            scene.render.filepath = str(frames / f'{index:04d}.png')
            bpy.ops.render.render(write_still=True)
            print(f'ANIMATION_FRAME {index}/36', flush=True)
        return
    bpy.ops.wm.open_mainfile(filepath=str(output / 'personnage-allege-base.blend'))
    from rig_imported_villager import build_rig, pose_seated, animate_seated_idle
    scene = bpy.context.scene
    mesh = next(obj for obj in scene.objects if obj.type == 'MESH')
    rig, report = build_rig(mesh, height=1.8)
    print('RIG_CREATED ' + json.dumps(report, default=str), flush=True)
    stage(scene)
    render(scene, output, '01-personnage-allege-debout.png', (2.5, -5, 2.0), (0, 0, .90), 2.03)
    pose_info = pose_seated(rig, frame=1)
    print('SEATED_POSE ' + repr(pose_info), flush=True)
    animate_seated_idle(rig, start=1, end=72, fps=24)
    scene.frame_set(1)
    bpy.context.view_layer.update()
    # Bench placement follows the computed rig's pelvis and thigh height.
    seat_height = report.get('seat_height_m', .49)
    if isinstance(pose_info, dict):
        seat_height = pose_info.get('seat_height', seat_height)
    wood = material('Original warm oak bench', (.16, .075, .03), .73)
    for y in (-.035, .155):
        block('Bench plank', (0, y, seat_height - .035), (1.35, .18, .07), wood)
    for x in (-.50, .50):
        for y in (-.06, .19):
            block('Bench leg', (x, y, (seat_height-.07)*.5), (.075, .075, seat_height-.07), wood)
    block('Bench stretcher', (0, .11, .21), (1.06, .065, .085), wood)
    # All weights are checked on the produced mesh, not inferred from operator success.
    deform_names = {bone.name for bone in rig.data.bones if bone.use_deform}
    deform_indices = {group.index for group in mesh.vertex_groups if group.name in deform_names}
    totals = [sum(item.weight for item in v.groups if item.group in deform_indices) for v in mesh.data.vertices]
    influences = [sum(item.weight > 1e-5 for item in v.groups if item.group in deform_indices) for v in mesh.data.vertices]
    report['actual_weight_check'] = {
        'unweighted_vertices': sum(total < .999 for total in totals),
        'maximum_normalization_error': max(abs(total - 1) for total in totals),
        'maximum_influences': max(influences),
    }
    if any(total < .99 for total in totals):
        raise RuntimeError('Unweighted vertices remain in the rig.')
    render(scene, output, '02-personnage-assis.png', (2.7, -4.8, 2.15), (0, -.12, .68), 1.62)
    render(scene, output, '03-controle-profil-assis.png', (4.5, -.03, 1.15), (0, -.14, .67), 1.55)
    render(scene, output, '04-controle-face-assis.png', (0, -5, 1.35), (0, -.1, .68), 1.62)
    scene.camera.location = (2.7, -4.8, 2.15)
    scene.camera.data.ortho_scale = 1.62
    aim(scene.camera, (0, -.12, .68))
    for obj in scene.objects:
        obj.select_set(False)
    mesh.select_set(True)
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    rig.show_in_front = True
    scene['status'] = 'Experimental seated rig; review deformation before production use.'
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == 'VIEW_3D':
                area.spaces.active.region_3d.view_perspective = 'CAMERA'
                area.spaces.active.shading.type = 'MATERIAL'
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=str(output / 'personnage-assis-anime.blend'))
    bpy.ops.export_scene.gltf(
        filepath=str(output / 'personnage-assis-anime.glb'), export_format='GLB',
        use_selection=True, export_animations=True, export_frame_range=True,
        export_frame_step=1,
    )
    (output / 'rig-report.json').write_text(json.dumps(report, indent=2, default=str) + '\n')
    print('DEMO_READY', flush=True)


if __name__ == '__main__':
    main()
