"""Create a reversible reduced mesh prototype from the supplied character GLB."""
import argparse
import hashlib
import json
from pathlib import Path
import random
import sys
import time

import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('source', type=Path)
    parser.add_argument('output', type=Path)
    parser.add_argument('--triangles', type=int, default=80000)
    args = parser.parse_args(sys.argv[sys.argv.index('--') + 1:])
    args.output.mkdir(parents=True, exist_ok=True)
    started = time.monotonic()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(args.source.resolve()))
    mesh = next(obj for obj in bpy.context.scene.objects if obj.type == 'MESH')
    bpy.context.view_layer.objects.active = mesh
    for obj in bpy.context.selected_objects:
        obj.select_set(False)
    mesh.select_set(True)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    coords = [v.co for v in mesh.data.vertices]
    low = Vector(tuple(min(v[i] for v in coords) for i in range(3)))
    high = Vector(tuple(max(v[i] for v in coords) for i in range(3)))
    scale = 1.8 / (high.z - low.z)
    offset = Vector(((low.x + high.x) * .5, 0, low.z))
    for vertex in mesh.data.vertices:
        vertex.co = (vertex.co - offset) * scale
    mesh.data.update()
    mesh.name = 'Villager_Prototype_80k'
    before = len(mesh.data.polygons)
    # Keep original vertex samples to measure geometric drift after simplification.
    rng = random.Random(421)
    samples = [mesh.data.vertices[i].co.copy() for i in rng.sample(range(len(mesh.data.vertices)), 5000)]
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.remove_doubles(threshold=0.000002)
    bpy.ops.object.mode_set(mode='OBJECT')
    print('NORMALIZED_AND_WELDED', len(mesh.data.vertices), flush=True)
    decimate = mesh.modifiers.new('Prototype geometry reduction', 'DECIMATE')
    decimate.decimate_type = 'COLLAPSE'
    decimate.ratio = args.triangles / before
    decimate.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier=decimate.name)
    mesh.data.calc_loop_triangles()
    triangles = len(mesh.data.loop_triangles)
    depsgraph = bpy.context.evaluated_depsgraph_get()
    bvh = BVHTree.FromObject(mesh, depsgraph)
    distances = sorted(bvh.find_nearest(p)[3] for p in samples)
    report = {
        'source': str(args.source.resolve()),
        'source_sha256': hashlib.sha256(args.source.read_bytes()).hexdigest(),
        'source_triangles': before, 'prototype_triangles': triangles,
        'prototype_vertices': len(mesh.data.vertices),
        'reduction_percent': 100 * (1 - triangles / before),
        'height_m': 1.8, 'uv_layers': [uv.name for uv in mesh.data.uv_layers],
        'textures': [{'name': im.name, 'size': list(im.size)} for im in bpy.data.images],
        'surface_error_5000_source_samples_m': {
            'median': distances[len(distances) // 2], 'p95': distances[int(len(distances) * .95)],
            'maximum_sampled': distances[-1],
        },
        'method': 'Weld coincident vertices, then triangle collapse with existing UVs; not production quad retopology.',
        'seconds': time.monotonic() - started,
    }
    bpy.context.scene.unit_settings.system = 'METRIC'
    bpy.context.scene['prototype_status'] = 'Experimental mesh reduction for rig and seated-pose evaluation.'
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=str((args.output / 'personnage-allege-base.blend').resolve()))
    (args.output / 'mesh-report.json').write_text(json.dumps(report, indent=2) + '\n')
    print('MESH_REPORT ' + json.dumps(report), flush=True)


if __name__ == '__main__':
    main()
