"""Build an original, editable Blender art study; never imports external assets.

Run with Blender, for example:
  Blender --background --factory-startup --python tools/blender/build_campfire_study.py -- --draft
"""

import argparse
import hashlib
import json
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent.parent
sys.path.insert(0, str(HERE))


def linear_rgb(value):
    value = value.lstrip('#')
    values = [int(value[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4 for c in values)


def material(name, color, roughness=.65, variation=None, grain=None, emission=0):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*linear_rgb(color), 1)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    shader = nodes.get('Principled BSDF')
    shader.inputs['Base Color'].default_value = mat.diffuse_color
    shader.inputs['Roughness'].default_value = roughness
    if emission:
        shader.inputs['Emission Color'].default_value = mat.diffuse_color
        shader.inputs['Emission Strength'].default_value = emission
    if variation:
        coords = nodes.new('ShaderNodeTexCoord')
        noise = nodes.new('ShaderNodeTexNoise')
        noise.inputs['Scale'].default_value = 4.0
        noise.inputs['Detail'].default_value = 2.0
        if grain:
            stretch = nodes.new('ShaderNodeVectorMath')
            stretch.operation = 'MULTIPLY'
            stretch.inputs[1].default_value = grain
            links.new(coords.outputs['Generated'], stretch.inputs[0])
            links.new(stretch.outputs[0], noise.inputs['Vector'])
        else:
            links.new(coords.outputs['Generated'], noise.inputs['Vector'])
        ramp = nodes.new('ShaderNodeValToRGB')
        ramp.color_ramp.elements[0].position = .2
        ramp.color_ramp.elements[0].color = (*linear_rgb(color), 1)
        ramp.color_ramp.elements[1].position = .8
        ramp.color_ramp.elements[1].color = (*linear_rgb(variation), 1)
        links.new(noise.outputs['Fac'], ramp.inputs['Fac'])
        links.new(ramp.outputs['Color'], shader.inputs['Base Color'])
        bump = nodes.new('ShaderNodeBump')
        bump.inputs['Strength'].default_value = .1
        bump.inputs['Distance'].default_value = .035 if grain else .015
        links.new(noise.outputs['Fac'], bump.inputs['Height'])
        links.new(bump.outputs['Normal'], shader.inputs['Normal'])
    return mat


def make_materials():
    specs = {
        'skin': ('C99773', .53),
        'skin_shadow': ('9D5F43', .6),
        'shirt': ('D8C9AA', .9, 'E3D8C1'),
        'vest': ('596342', .85, '727650'),
        'trousers': ('554436', .9, '655342'),
        'boots': ('423022', .65, '60432D'),
        'hair': ('382218', .48, '593724'),
        'eye_white': ('EBDECB', .38),
        'iris': ('536641', .35),
        'pupil': ('100E0D', .25),
        'metal': ('9A794A', .4),
        'wood': ('4B3020', .78, '8B5C36', (1.0, 8.0, 10.0)),
        'wood_end': ('6E442B', .8, 'AD7648'),
        'stone': ('686D72', .9, '898B89'),
        'stone_dark': ('41454A', .95, '676B6A'),
        'ground': ('373B38', .98, '505047'),
        'plaster': ('C2AA7C', .9, 'D6C39A'),
        'roof': ('34444C', .8, '52616A'),
        'iron': ('272E30', .45),
        'ember': ('EC4C12', .7, None, None, 3),
        'flame_outer': ('FFAB32', .5, None, None, 1.8),
        'flame_core': ('FFE4A0', .5, None, None, 3.5),
        'window': ('FFC777', .65, None, None, 2.5),
        'moss': ('43543B', .95, '65734A'),
    }
    mats = {key: material('WW_' + key, *values) for key, values in specs.items()}
    for key in ('skin',):
        node = mats[key].node_tree.nodes.get('Principled BSDF')
        node.inputs['Subsurface Weight'].default_value = .06
    return mats


def aim(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat('-Z', 'Y').to_euler()


def light(name, kind, location, color, power, target=None, size=3):
    data = bpy.data.lights.new(name, kind)
    data.energy = power
    data.color = linear_rgb(color)
    if kind == 'AREA':
        data.shape = 'DISK'
        data.size = size
    elif kind == 'POINT':
        data.shadow_soft_size = size
    obj = bpy.data.objects.new(name, data)
    bpy.context.scene.collection.objects.link(obj)
    obj.location = location
    if target:
        aim(obj, target)
    return obj


def setup_scene(draft):
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 24 if draft else 64
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 6
    scene.render.resolution_x = 1100 if draft else 1600
    scene.render.resolution_y = 900 if draft else 1300
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    scene.render.film_transparent = False
    scene.view_settings.view_transform = 'AgX'
    scene.view_settings.exposure = .1
    world = bpy.data.worlds.new('Twilight_World')
    scene.world = world
    world.use_nodes = True
    world.node_tree.nodes['Background'].inputs['Color'].default_value = (*linear_rgb('7386AB'), 1)
    world.node_tree.nodes['Background'].inputs['Strength'].default_value = .075
    light('Moon_soft_rim', 'AREA', (2, 3, 5.5), 'ADC9FF', 320, (0, 1, .7), 5)
    light('Warm_face_fill', 'AREA', (-2, -3, 3.5), 'FFD1A2', 160, (0, 1.1, 1.2), 4)
    light('Fire_warm_light', 'POINT', (0, -.65, .58), 'FFA850', 130, size=.5)
    light('Cool_front_fill', 'AREA', (4, -2, 2.8), 'B6CCEA', 65, (0, 1, 1), 4)
    camera_data = bpy.data.cameras.new('Camera_Campfire')
    camera = bpy.data.objects.new('Camera_Campfire', camera_data)
    scene.collection.objects.link(camera)
    camera.location = (2.1, -5.0, 2.10)
    aim(camera, (0, .8, 1.0))
    camera_data.lens = 50
    scene.camera = camera
    return scene, camera


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--draft', action='store_true')
    parser.add_argument('--output-dir', type=Path, default=ROOT / 'art/blender/campfire-study-v01')
    parser.add_argument('--skip-render', action='store_true')
    args = parser.parse_args(sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else [])
    args.output_dir.mkdir(parents=True, exist_ok=True)
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete(use_global=False)
    from environment import build_environment
    from villager import build_villager
    mats = make_materials()
    environment = build_environment(mats)
    character = build_villager(mats)
    scene, camera = setup_scene(args.draft)
    scene['study_status'] = 'First editable art study; not a final rigged game asset.'
    scene['asset_origin'] = 'Original procedural geometry and materials from tools/blender; no imported meshes or textures.'
    scene['concept_reference'] = 'docs/art/concepts/01-personnage-et-feu-v1.png (generated visual reference only)'
    info = bpy.data.texts.new('README_Study')
    info.write('PREMIER ESSAI ARTISTIQUE MODIFIABLE\n\n')
    info.write('Personnage, décor et matériaux sont créés par les scripts Python du projet.\n')
    info.write('Le personnage est posé et composé de pièces éditables ; rigging, retopologie, UV et animations de production restent à réaliser.\n')
    info.write('La planche imagegen est une référence visuelle, pas un mesh ni une texture de ce fichier.\n')
    info.write('Reconstruction : tools/blender/build_campfire_study.py\n')
    source_hashes = {}
    for name in ('build_campfire_study.py', 'environment.py', 'villager.py'):
        path = HERE / name
        source = bpy.data.texts.new('Source_' + name)
        source.write(path.read_text())
        source_hashes['tools/blender/' + name] = hashlib.sha256(path.read_bytes()).hexdigest()
    for obj in bpy.context.selected_objects:
        obj.select_set(False)
    if bpy.context.screen:
        for area in bpy.context.screen.areas:
            if area.type == 'VIEW_3D':
                area.spaces.active.region_3d.view_perspective = 'CAMERA'
                area.spaces.active.shading.color_type = 'MATERIAL'
    blend = args.output_dir / 'campfire-study-v01.blend'
    scene.render.filepath = str(args.output_dir / ('campfire-draft.png' if args.draft else 'campfire-study-v01.png'))
    bpy.ops.wm.save_as_mainfile(filepath=str(blend))
    manifest = {
        'blender': bpy.app.version_string,
        'blend_file': blend.name,
        'status': 'editable art study; not final game-ready asset',
        'environment_objects': len(environment),
        'character_objects': len(character),
        'mesh_objects': sum(o.type == 'MESH' for o in bpy.data.objects),
        'materials': len(bpy.data.materials),
        'base_vertices': sum(len(o.data.vertices) for o in bpy.data.objects if o.type == 'MESH'),
        'external_image_textures': [im.filepath for im in bpy.data.images if im.source == 'FILE' and im.filepath],
        'source_scripts': ['tools/blender/build_campfire_study.py', 'tools/blender/environment.py', 'tools/blender/villager.py'],
        'source_sha256': source_hashes,
    }
    (args.output_dir / 'manifest.json').write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + '\n')
    if not args.skip_render:
        bpy.ops.render.render(write_still=True)
    print('STUDY_SAVED', blend)
    print('STUDY_RENDER', scene.render.filepath)


if __name__ == '__main__':
    main()
