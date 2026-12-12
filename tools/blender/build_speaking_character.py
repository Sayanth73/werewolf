"""Add a restrained MouthOpen shape to the supplied standing character.

Run on art/blender/standing-life-v02/character-standing-life-v02.blend with
Blender --background --disable-autoexec --python this_file. Only IdleStanding
is exported. Reference: docs/reference-plugin/04-visibilite-chats-et-interactions.md
§§1–2,5: visible animation may not reveal hidden players or private actions.
Microphone-driven facial animation is a requested Unity adaptation, absent
from the original plugin.
"""
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'art/blender/speaking-character-v01'
FBX = ROOT / 'Unity/Assets/Art/Exports/StandingCharacter/character-standing.fbx'
PROXY_NAME = 'Villageois_Proxy_Animation'


def smooth01(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3.0 - 2.0 * t)


def add_mouth_shape(proxy):
    basis = proxy.shape_key_add(name='Basis', from_mix=False)
    key = proxy.shape_key_add(name='MouthOpen', from_mix=False)
    changed = 0
    max_displacement = 0.0
    for i in range(len(proxy.data.vertices)):
        p = basis.data[i].co
        # Continuous falloffs are essential on the supplied decimated mesh:
        # hard region boundaries expose individual triangles on the lips.
        lateral = 1.0 - smooth01((abs(p.x) - 0.022) / 0.095)
        front = 1.0 - smooth01((p.y + 0.060) / 0.145)
        below = smooth01((p.z - 1.464) / 0.072)
        above = 1.0 - smooth01((p.z - 1.538) / 0.032)
        weight = lateral * front * below * above
        dz = -0.008 * weight
        if abs(dz) < 1e-7:
            continue
        key.data[i].co = (p.x, p.y, p.z + dz)
        changed += 1
        max_displacement = max(max_displacement, abs(dz))
    print('MOUTH SHAPE:', changed, 'source-face vertices; max displacement',
          round(max_displacement, 6), 'm', flush=True)
    key.value = 0.0


def render_face(path, proxy, weight):
    key = proxy.data.shape_keys.key_blocks['MouthOpen']
    key.value = weight
    scene = bpy.context.scene
    scene.frame_set(1)
    cam_data = bpy.data.cameras.new('Mouth review camera')
    cam = bpy.data.objects.new('Mouth review camera', cam_data)
    scene.collection.objects.link(cam)
    cam.location = (0, -1.0, 1.60)
    cam.rotation_euler = (Vector((0, 0, 1.60)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    cam_data.type = 'ORTHO'
    cam_data.ortho_scale = 0.45
    light_data = bpy.data.lights.new('Mouth review softbox', 'AREA')
    light_data.energy = 900
    light_data.shape = 'DISK'
    light_data.size = 2
    light = bpy.data.objects.new('Mouth review softbox', light_data)
    scene.collection.objects.link(light)
    light.location = (1, -2, 3)
    scene.camera = cam
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.resolution_x = scene.render.resolution_y = 1000
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(light, do_unlink=True)
    bpy.data.objects.remove(cam, do_unlink=True)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    rig = bpy.data.objects['RIG_Villageois']
    proxy = bpy.data.objects[PROXY_NAME]
    original_vertex_count = len(proxy.data.vertices)
    assert original_vertex_count == 39980, original_vertex_count
    assert proxy.data.shape_keys is None
    assert rig.animation_data.action.name == 'IdleStanding'
    assert bpy.context.scene.render.fps == 24
    for ob in bpy.context.scene.objects:
        if ob.type == 'MESH' and ob != proxy:
            ob.hide_render = True
    proxy.hide_render = False
    proxy.hide_set(False)
    # The source face is a closed sculpt. A separate oral bowl showed through
    # as a floating oval at game scale; retain the supplied face and animate
    # its lips/jaw subtly until a proper mouth topology is sculpted.
    add_mouth_shape(proxy)
    render_face(OUT / 'mouth-closed.png', proxy, 0.0)
    render_face(OUT / 'mouth-open.png', proxy, 1.0)
    proxy.data.shape_keys.key_blocks['MouthOpen'].value = 0.0
    bpy.context.scene.frame_start = 1
    bpy.context.scene.frame_end = 529
    bpy.context.scene.frame_set(1)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT / 'character-speaking-v01.blend'))
    bpy.ops.object.select_all(action='DESELECT')
    rig.select_set(True)
    proxy.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(
        filepath=str(FBX), use_selection=True, object_types={'MESH', 'ARMATURE'},
        add_leaf_bones=False, use_armature_deform_only=False,
        axis_forward='-Z', axis_up='Y', apply_unit_scale=True,
        bake_anim=True, bake_anim_use_all_actions=False,
        bake_anim_use_nla_strips=False, bake_anim_step=1,
        bake_anim_simplify_factor=0, path_mode='STRIP', embed_textures=False,
        use_triangles=True)
    print('EXPORTED', FBX, flush=True)


if __name__ == '__main__':
    main()
