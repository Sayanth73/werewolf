"""Import a supplied GLB unchanged and save a textured Blender review scene."""
import argparse
import hashlib
import json
from pathlib import Path
import sys

import bpy
from mathutils import Vector


def aim(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat('-Z', 'Y').to_euler()


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('source', type=Path)
    parser.add_argument('output', type=Path)
    args = parser.parse_args(sys.argv[sys.argv.index('--') + 1:])
    source = args.source.resolve()
    output = args.output.resolve()
    output.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(source))
    scene = bpy.context.scene
    meshes = [o for o in scene.objects if o.type == 'MESH']
    if not meshes:
        raise RuntimeError('The source contains no imported mesh.')
    bounds = [o.matrix_world @ Vector(v) for o in meshes for v in o.bound_box]
    low = Vector(tuple(min(v[i] for v in bounds) for i in range(3)))
    high = Vector(tuple(max(v[i] for v in bounds) for i in range(3)))
    center = (low + high) * 0.5
    height = high.z - low.z
    if height <= 0:
        raise RuntimeError('The imported model has no vertical extent.')
    mesh_details = []
    for obj in meshes:
        mesh = obj.data
        mesh.calc_loop_triangles()
        mesh_details.append({
            'name': obj.name, 'vertices': len(mesh.vertices),
            'polygons': len(mesh.polygons), 'triangles': len(mesh.loop_triangles),
            'uv_layers': [layer.name for layer in mesh.uv_layers],
            'materials': [mat.name if mat else None for mat in mesh.materials],
            'shape_keys': len(mesh.shape_keys.key_blocks) if mesh.shape_keys else 0,
            'dimensions': list(obj.dimensions),
        })
    imported_images = [{
        'name': image.name, 'size': list(image.size),
        'packed': bool(image.packed_file), 'colorspace': image.colorspace_settings.name,
    } for image in bpy.data.images]
    report = {
        'source': str(source), 'source_sha256': hashlib.sha256(source.read_bytes()).hexdigest(),
        'source_bytes': source.stat().st_size, 'blender_version': bpy.app.version_string,
        'geometry_modified': False, 'materials_modified': False,
        'world_bounds': [list(low), list(high)],
        'meshes': mesh_details, 'images': imported_images,
        'armature_objects': sum(o.type == 'ARMATURE' for o in scene.objects),
        'actions': len(bpy.data.actions),
    }
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 24
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 5
    scene.render.resolution_x = 800
    scene.render.resolution_y = 1040
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    scene.view_settings.view_transform = 'AgX'
    scene.view_settings.exposure = 0
    world = bpy.data.worlds.new('Neutral review environment')
    scene.world = world
    world.use_nodes = True
    world.node_tree.nodes['Background'].inputs['Color'].default_value = (0.38, 0.38, 0.38, 1)
    world.node_tree.nodes['Background'].inputs['Strength'].default_value = 0.65
    for index, xyz in enumerate([(-2, -2, 3), (2, 2, 3), (2, -1, 1.8), (-2, 1, 1.8)]):
        data = bpy.data.lights.new(f'Review softbox {index + 1}', 'AREA')
        data.energy = (100 if index < 2 else 45) * height * height
        data.shape = 'DISK'
        data.size = height * 2
        obj = bpy.data.objects.new(data.name, data)
        scene.collection.objects.link(obj)
        obj.location = center + Vector(xyz) * height
        aim(obj, center)
    views = [
        ('view-01-y-negative', (0, -4, 0.06)),
        ('view-02-y-positive', (0, 4, 0.06)),
        ('view-03-three-quarter', (2, -4, 0.16)),
        ('view-04-side', (4, 0, 0.06)),
    ]
    cameras = []
    for name, position in views:
        data = bpy.data.cameras.new(name)
        data.type = 'ORTHO'
        data.ortho_scale = height * 1.14
        data.clip_start = height * 0.01
        data.clip_end = height * 100
        camera = bpy.data.objects.new(name, data)
        scene.collection.objects.link(camera)
        camera.location = center + Vector(position) * height
        aim(camera, center)
        cameras.append(camera)
    scene.camera = cameras[0]
    for obj in scene.objects:
        obj.select_set(False)
    meshes[0].select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    scene['review_status'] = 'User-supplied generated GLB, imported without geometry or material edits; no artistic approval inferred.'
    scene['source_glb'] = str(source)
    scene['source_sha256'] = report['source_sha256']
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == 'VIEW_3D':
                area.spaces.active.region_3d.view_perspective = 'CAMERA'
                area.spaces.active.shading.type = 'MATERIAL'
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=str(output / 'personnage-importe.blend'))
    (output / 'inspection.json').write_text(json.dumps(report, indent=2) + '\n')
    print('IMPORT_INSPECTION ' + json.dumps(report), flush=True)
    for camera in cameras:
        scene.camera = camera
        scene.render.filepath = str(output / (camera.name + '.png'))
        bpy.ops.render.render(write_still=True)
        print('RENDERED ' + scene.render.filepath, flush=True)


if __name__ == '__main__':
    main()
