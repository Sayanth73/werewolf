"""Render a repeatable, silent face review without changing the source .blend.

Usage (from repository root):
  /Applications/Blender.app/Contents/MacOS/Blender --background --disable-autoexec \
    art/blender/face-retopology-v04/character-face-v04.blend \
    --python tools/blender/render_face_review_v03.py -- --stills
  /Applications/Blender.app/Contents/MacOS/Blender --background --disable-autoexec \
    art/blender/face-retopology-v04/character-face-v04.blend \
    --python tools/blender/render_face_review_v03.py -- --movie

Use --source art/blender/standing-life-v02/character-standing-life-v02.blend
to add source-neutral front and quarter images. --blend may supply the v03 file
when Blender itself was launched without a .blend. With neither --stills nor
--movie, both are rendered. Output defaults to artifacts/art/face-retopology-v04.

Plugin reference: docs/reference-plugin/04-visibilite-chats-et-interactions.md
§§1–2,5,8. This is a visual review only. It neither grants avatar visibility
or voice rights nor changes role information, vote selection, or private cues.
"""

import argparse
import json
import subprocess
import sys
from pathlib import Path

import bpy
from mathutils import Vector


ROOT = Path(__file__).resolve().parents[2]
DEFAULT_BLEND = ROOT / "art/blender/face-retopology-v04/character-face-v04.blend"
DEFAULT_OUT = ROOT / "artifacts/art/face-retopology-v04"
PROXY = "Villageois_Proxy_Animation"
RIG = "RIG_Villageois"
POSES = ("Basis", "JawOpen", "Viseme_A", "Viseme_O", "Viseme_M")
TILE = 480


def args():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--blend", type=Path, help="v04 source .blend; otherwise use loaded file")
    parser.add_argument("--source", type=Path, help="original .blend for neutral comparison")
    parser.add_argument("--output", type=Path, default=DEFAULT_OUT)
    parser.add_argument("--stills", action="store_true")
    parser.add_argument("--movie", action="store_true")
    parser.add_argument("--quick", action="store_true", help="two textured front PNGs only: neutral and JawOpen")
    return parser.parse_args(argv)


def load(path):
    path = path.resolve()
    if not path.is_file():
        raise FileNotFoundError(path)
    if Path(bpy.data.filepath).resolve() != path:
        bpy.ops.wm.open_mainfile(filepath=str(path), load_ui=False)


def validate(require_v03=True):
    proxy = bpy.data.objects.get(PROXY)
    rig = bpy.data.objects.get(RIG)
    if proxy is None or proxy.type != "MESH":
        raise RuntimeError(f"Expected mesh {PROXY}")
    if rig is None or rig.type != "ARMATURE":
        raise RuntimeError(f"Expected armature {RIG}")
    keys = proxy.data.shape_keys.key_blocks if proxy.data.shape_keys else {}
    missing = [name for name in POSES if name not in keys] if require_v03 else []
    if missing:
        raise RuntimeError(f"Missing v03 shape keys: {', '.join(missing)}")
    # Freeze the supplied idle for a comparable neutral head across all renders.
    if rig.animation_data:
        rig.animation_data.action = None
    bpy.context.scene.frame_set(1)
    return proxy


def point(obj, at):
    obj.rotation_euler = (Vector(at) - obj.location).to_track_quat("-Z", "Y").to_euler()


def setup_scene():
    scene = bpy.context.scene
    for obj in bpy.data.objects:
        if obj.type == "LIGHT":
            obj.hide_render = True
    # Isolate the character, including any child parts, from source-stage props.
    proxy = bpy.data.objects[PROXY]
    rig = bpy.data.objects[RIG]
    for obj in bpy.data.objects:
        if obj.type == "MESH" and obj != proxy and obj.parent != rig:
            obj.hide_render = True
    scene.render.engine = "BLENDER_EEVEE"
    if hasattr(scene, "eevee") and hasattr(scene.eevee, "taa_render_samples"):
        scene.eevee.taa_render_samples = 48
    scene.render.film_transparent = False
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = False
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"
    scene.view_settings.exposure = -0.4
    scene.view_settings.gamma = 1
    world = bpy.data.worlds.new("FaceReviewWorld")
    world.use_nodes = True
    world.node_tree.nodes.get("Background").inputs["Color"].default_value = (0.18, 0.18, 0.18, 1)
    world.node_tree.nodes.get("Background").inputs["Strength"].default_value = 0.35
    scene.world = world
    camera_data = bpy.data.cameras.new("FaceReviewCamera")
    camera = bpy.data.objects.new("FaceReviewCamera", camera_data)
    scene.collection.objects.link(camera)
    camera_data.type = "PERSP"
    camera_data.lens = 90
    scene.camera = camera
    for name, loc, energy, size in (
        ("Key", (-0.6, -0.8, 2.05), 24, 0.65),
        ("Fill", (0.6, -0.5, 1.55), 11, 0.75),
        ("Rim", (0.4, 0.35, 2.0), 16, 0.55),
    ):
        data = bpy.data.lights.new(f"FaceReview{name}", "AREA")
        data.energy = energy
        data.shape = "DISK"
        data.size = size
        light = bpy.data.objects.new(data.name, data)
        scene.collection.objects.link(light)
        light.location = loc
        point(light, (0, -0.08, 1.62))
    return scene, camera


def set_camera(camera, quarter=False, movie=False):
    target = (0, -0.08, 1.62)
    camera.data.lens = 70 if movie else 90
    if quarter:
        camera.location = (0.43, -1.03, 1.65)
    elif movie:
        camera.location = (0.0, -1.17, 1.64)
    else:
        camera.location = (0.0, -1.12, 1.64)
    point(camera, target)


def gray(name, color):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*color, 1)
    bsdf.inputs["Roughness"].default_value = 0.78
    return mat


def clay(proxy):
    original = [slot.material for slot in proxy.material_slots]
    for i, slot in enumerate(proxy.material_slots):
        lower = slot.material.name.lower() if slot.material else ""
        if "cavity" in lower or "mouth" in lower:
            color = (0.16, 0.16, 0.16)
        elif "teeth" in lower:
            color = (0.67, 0.67, 0.67)
        elif "tongue" in lower:
            color = (0.34, 0.34, 0.34)
        else:
            color = (0.35, 0.35, 0.35)
        slot.material = gray(f"FaceReviewClay_{i}", color)
    return original


def restore(proxy, original):
    for slot, material in zip(proxy.material_slots, original):
        slot.material = material


def pose(proxy, name):
    keys = proxy.data.shape_keys.key_blocks
    for key in keys:
        if key.name != "Basis":
            key.value = 1.0 if key.name == name else 0.0
    bpy.context.view_layer.update()


def render_png(scene, path, width, height):
    scene.render.resolution_x = width
    scene.render.resolution_y = height
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)


def contact_sheet(paths, output):
    """Assemble two rows (front, quarter) using Blender's bundled NumPy."""
    import numpy as np

    width, height = TILE * len(POSES), TILE * 2
    pixels = np.ones((height, width, 4), dtype=np.float32)
    for row, view in enumerate(("front", "quarter")):
        for col, state in enumerate(POSES):
            image = bpy.data.images.load(str(paths[(view, state)]), check_existing=False)
            try:
                tile = np.empty(TILE * TILE * 4, dtype=np.float32)
                image.pixels.foreach_get(tile)
                tile = tile.reshape((TILE, TILE, 4))
                y = (1 - row) * TILE
                pixels[y:y + TILE, col * TILE:(col + 1) * TILE, :] = tile
            finally:
                bpy.data.images.remove(image)
    sheet = bpy.data.images.new("FaceReviewContact", width=width, height=height, alpha=True)
    sheet.pixels.foreach_set(pixels.ravel())
    sheet.filepath_raw = str(output)
    sheet.file_format = "PNG"
    sheet.save()
    bpy.data.images.remove(sheet)


def render_stills(scene, camera, proxy, out):
    original = clay(proxy)
    images = {}
    textured_exposure = scene.view_settings.exposure
    scene.view_settings.exposure = -1.2
    try:
        for view in ("front", "quarter"):
            set_camera(camera, quarter=(view == "quarter"))
            for state in POSES:
                pose(proxy, state)
                path = out / f"clay-{view}-{state.lower()}.png"
                render_png(scene, path, TILE, TILE)
                images[(view, state)] = path
    finally:
        scene.view_settings.exposure = textured_exposure
        restore(proxy, original)
    contact_sheet(images, out / "clay-contact-sheet.png")
    set_camera(camera)
    for state in ("Basis", "JawOpen", "Viseme_A", "Viseme_O", "Viseme_M"):
        pose(proxy, state)
        render_png(scene, out / f"textured-front-{state.lower()}.png", 960, 960)
    pose(proxy, "Basis")


def render_movie(scene, camera, proxy, out):
    set_camera(camera, movie=True)
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    scene.render.resolution_percentage = 100
    scene.render.fps = 24
    scene.frame_start = 1
    scene.frame_end = 288  # 12 seconds
    # The second half moves to a three-quarter view while the mouth is neutral.
    # It settles before JawOpen begins at frame 169.
    for frame, quarter in ((1, False), (144, False), (157, True), (288, True)):
        set_camera(camera, quarter=quarter, movie=True)
        camera.keyframe_insert(data_path="location", frame=frame)
        camera.keyframe_insert(data_path="rotation_euler", frame=frame)
    # Every expression returns to neutral before the next begins. The movie
    # illustrates geometry only; it is intentionally silent and unsynced.
    timeline = ((1, "Basis"), (25, "Viseme_A"), (49, "Basis"),
                (73, "Viseme_O"), (97, "Basis"), (121, "Viseme_M"),
                (145, "Basis"), (169, "JawOpen"), (193, "Basis"),
                (217, "Viseme_A"), (241, "Basis"), (265, "Viseme_O"),
                (288, "Basis"))
    keys = proxy.data.shape_keys.key_blocks
    for frame, state in timeline:
        for name in POSES[1:]:
            key = keys[name]
            key.value = 1.0 if name == state else 0.0
            key.keyframe_insert(data_path="value", frame=frame)
    action = proxy.data.shape_keys.animation_data.action
    # Legacy Action.fcurves remains available in some Blender builds; layered
    # actions already use smooth defaults, so this refinement is optional.
    fcurves = getattr(action, "fcurves", ())
    for fc in fcurves:
        for point in fc.keyframe_points:
            point.interpolation = "BEZIER"
            point.handle_left_type = "AUTO_CLAMPED"
            point.handle_right_type = "AUTO_CLAMPED"
    # This Blender 5.2 build omits its FFmpeg output module; render PNG frames
    # and encode with the local ffmpeg CLI for a portable, silent H.264 file.
    frame_dir = out / "frames"
    frame_dir.mkdir(exist_ok=True)
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGB"
    scene.render.filepath = str(frame_dir / "frame-")
    scene.frame_set(1)
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=str(out / "face-review-animation.blend"), copy=True)
    bpy.ops.render.render(animation=True)
    movie = out / "textured-mouth-poses.mp4"
    subprocess.run([
        "ffmpeg", "-hide_banner", "-loglevel", "error", "-y",
        "-framerate", "24", "-start_number", "1",
        "-i", str(frame_dir / "frame-%04d.png"),
        "-c:v", "libx264", "-preset", "medium", "-crf", "18",
        "-pix_fmt", "yuv420p", "-an", str(movie),
    ], check=True)
    for frame in frame_dir.glob("frame-*.png"):
        frame.unlink()
    frame_dir.rmdir()


def render_source(source, out):
    load(source)
    proxy = validate(require_v03=False)
    scene, camera = setup_scene()
    for view in ("front", "quarter"):
        set_camera(camera, quarter=(view == "quarter"))
        render_png(scene, out / f"source-textured-{view}.png", 960, 960)


def main():
    a = args()
    output = a.output.resolve()
    output.mkdir(parents=True, exist_ok=True)
    asset_blend = (a.blend or (Path(bpy.data.filepath) if bpy.data.filepath else DEFAULT_BLEND)).resolve()
    load(asset_blend)
    proxy = validate()
    scene, camera = setup_scene()
    if a.quick:
        set_camera(camera)
        for state in ("Basis", "JawOpen"):
            pose(proxy, state)
            render_png(scene, output / f"quick-front-{state.lower()}.png", 960, 960)
        return
    do_stills = a.stills or not a.movie
    do_movie = a.movie or not a.stills
    if do_stills:
        render_stills(scene, camera, proxy, output)
    if do_movie:
        render_movie(scene, camera, proxy, output)
    if a.source:
        render_source(a.source, output)
    (output / "review-layout.json").write_text(json.dumps({
        "reference": "docs/reference-plugin/04-visibilite-chats-et-interactions.md §§1–2,5,8",
        "source_blend": str(asset_blend),
        "contact_sheet": {"rows_top_to_bottom": ["front", "quarter"],
                          "columns_left_to_right": list(POSES), "tile_px": TILE},
        "movie": {"duration_seconds": 12, "fps": 24,
                  "poses": [state for _, state in ((1, "Basis"), (25, "Viseme_A"),
                            (73, "Viseme_O"), (121, "Viseme_M"), (169, "JawOpen"))],
                  "audio": False},
        "scope": "Visual Blender review only; no role, vote, visibility, or voice permission changes",
    }, indent=2, ensure_ascii=False) + "\n")
    print(f"Face review written to {output}")


if __name__ == "__main__":
    main()
