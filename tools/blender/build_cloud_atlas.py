"""Sculpt four original cloud banks and render their world normal atlas.

Run: /Applications/Blender.app/Contents/MacOS/Blender -b --python tools/blender/build_cloud_atlas.py

Atlas: 2048 square, 2x2 tiles. Camera faces +Y, Z up. RGB = world
normal XYZ * .5 + .5 (Raw/linear); alpha is silhouette coverage.
"""

from pathlib import Path
import bpy
from mathutils import Vector


ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "art/blender/phase01/clouds-v17"
ATLAS = ROOT / "Unity/Assets/Art/Textures/Clouds/cloud-normals.png"
SOURCE.mkdir(parents=True, exist_ok=True)
ATLAS.parent.mkdir(parents=True, exist_ok=True)

bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
scene = bpy.context.scene
scene.render.engine = "CYCLES"
scene.cycles.samples = 8
scene.render.resolution_x = 2048
scene.render.resolution_y = 2048
scene.render.resolution_percentage = 100
scene.render.film_transparent = True
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGBA"
scene.render.image_settings.color_depth = "8"
scene.render.image_settings.compression = 20
scene.render.threads_mode = "FIXED"
scene.render.threads = 4
scene.view_settings.view_transform = "Raw"
scene.view_settings.look = "None"
scene.world.color = (0, 0, 0)


def normal_material():
    mat = bpy.data.materials.new("World normals - linear RGB (not colour)")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    geom = nt.nodes.new("ShaderNodeNewGeometry")
    scale = nt.nodes.new("ShaderNodeVectorMath")
    scale.operation = "SCALE"
    scale.inputs[3].default_value = 0.5
    add = nt.nodes.new("ShaderNodeVectorMath")
    add.operation = "ADD"
    add.inputs[1].default_value = (0.5, 0.5, 0.5)
    emission = nt.nodes.new("ShaderNodeEmission")
    output = nt.nodes.new("ShaderNodeOutputMaterial")
    nt.links.new(geom.outputs[1], scale.inputs[0])  # true world normal
    nt.links.new(scale.outputs[0], add.inputs[0])
    nt.links.new(add.outputs[0], emission.inputs[0])
    nt.links.new(emission.outputs[0], output.inputs[0])
    return mat


normal_mat = normal_material()

# Each row is (x, z, x radius, z radius, depth radius). All lobes in a
# family are fused by the metaball field before remeshing. Deliberately
# irregular bases, shoulders and crowns avoid an icon-like three-circle shape.
SHAPES = [
    ("01 Tall crown", (-5, 5), [
        (-2.55,-1.45,1.30,.68,.60),(-1.35,-1.27,1.52,.76,.78),(.30,-1.31,1.55,.82,.76),
        (1.96,-1.45,1.54,.71,.66),(2.88,-1.48,.85,.42,.49),
        (-1.91,-.42,1.05,1.13,.68),(-.62,.21,1.23,1.38,.84),
        (.66,.51,1.09,1.61,.80),(1.90,-.34,1.14,1.05,.77),
        (-.12,1.47,.78,.94,.62),(.72,2.08,.73,.67,.59),
        (-2.58,-.73,.59,.76,.53),(2.49,-.77,.72,.64,.52)]),
    ("02 Broad horizon", (5, 5), [
        (-3.22,-1.36,.74,.47,.40),(-2.43,-1.20,1.15,.68,.56),(-1.20,-1.18,1.40,.75,.67),
        (.25,-1.28,1.40,.70,.66),(1.66,-1.23,1.24,.65,.60),(2.73,-1.35,1.12,.53,.50),
        (-2.46,-.42,.88,1.05,.57),(-1.38,.13,1.06,1.19,.71),(.08,-.10,1.25,1.05,.77),
        (1.65,.05,1.08,1.24,.71),(2.62,-.54,.80,.91,.58),
        (-.61,.82,.80,.78,.58),(1.42,.91,.76,.71,.53)]),
    ("03 Broken updraft", (-5, -5), [
        (-2.72,-1.16,.79,.42,.48),(-1.85,-1.05,.87,.58,.55),(-.83,-1.14,.95,.51,.58),
        (.47,-1.17,1.07,.57,.62),(1.69,-1.21,.93,.52,.54),(2.68,-1.33,.68,.35,.43),
        (-1.78,-.25,.65,.84,.54),(-.93,.15,.79,1.08,.65),(.45,-.18,.79,.89,.60),
        (1.46,.15,.77,1.06,.61),(2.36,-.34,.57,.72,.49),
        (-.77,1.08,.57,.78,.55),(1.32,1.20,.50,.75,.53)]),
    ("04 Low torn bank", (5, -5), [
        (-3.18,-1.37,.66,.36,.44),(-2.35,-1.30,.86,.50,.50),(-1.39,-1.22,1.02,.58,.61),
        (-.25,-1.25,.84,.48,.56),(.83,-1.28,.98,.56,.62),(2.05,-1.31,1.07,.50,.57),
        (3.12,-1.40,.63,.32,.42),(-2.18,-.64,.64,.72,.50),(-1.13,-.29,.80,.83,.58),
        (.87,-.39,.73,.81,.57),(2.07,-.53,.72,.70,.52),
        (-1.02,.39,.59,.61,.48),(.99,.37,.50,.54,.45)]),
]


def make_cloud(name, center, lobes):
    ball = bpy.data.metaballs.new(name)
    ball.resolution = 0.11
    ball.render_resolution = 0.07
    ball.threshold = 0.63
    ob = bpy.data.objects.new(name, ball)
    bpy.context.collection.objects.link(ob)
    ob.location = (center[0], 0, center[1])
    # Buried core fields bridge the staggered outer lobes. The result is one
    # substantial cloud bank, with local scallops but no arch-shaped voids.
    core = [(-2.0, -.67, 1.22, .80, .92),
            (-.72, -.57, 1.30, .92, .98),
            (.68, -.62, 1.35, .87, .96),
            (2.02, -.72, 1.18, .77, .88)]
    edge_billows = {
        "01 Tall crown": [(-2.56,.22,.52,.56,.48),(-1.83,.83,.55,.62,.52),
                           (-.74,1.39,.54,.61,.51),(.08,2.10,.47,.49,.45),
                           (1.20,1.42,.47,.53,.47),(2.38,.34,.56,.55,.49)],
        "02 Broad horizon": [(-2.75,.18,.49,.57,.45),(-1.99,.80,.55,.53,.51),
                               (-.92,1.21,.56,.53,.50),(.15,.98,.51,.49,.48),
                               (1.20,1.37,.55,.55,.51),(2.21,.68,.49,.51,.46)],
        "03 Broken updraft": [(-2.19,.11,.41,.52,.42),(-1.48,.83,.46,.58,.44),
                                 (-.79,1.76,.41,.48,.40),(.82,.39,.46,.50,.43),
                                 (1.65,1.77,.39,.48,.38),(2.51,.01,.38,.40,.37)],
        "04 Low torn bank": [(-2.36,-.01,.41,.42,.40),(-1.72,.49,.46,.50,.44),
                              (-.70,.14,.48,.39,.43),(.63,.65,.44,.47,.43),
                              (1.72,.31,.43,.47,.42),(2.49,-.23,.40,.39,.40)],
    }[name]
    for index, (x, z, rx, rz, ry) in enumerate(lobes + core + edge_billows):
        el = ball.elements.new()
        el.type = "ELLIPSOID"
        el.co = (x, (index % 5 - 2) * .095, z)
        el.radius = 1.5
        el.size_x, el.size_y, el.size_z = rx, ry, rz
        el.stiffness = 2.0
    # Overlapping billows on the visible face carry readable local curvature.
    # Their centres stay buried in the fused core so they cannot become pellets.
    face_billows = [(-2.20,-.56,.63),(-1.36,-.23,.74),(-.36,-.63,.68),
                    (.58,-.30,.77),(1.58,-.60,.69),(2.40,-.73,.54),
                    (-1.68,.18,.54),(-.70,.34,.67),(.33,.43,.61),(1.42,.21,.60)]
    for index, (x, z, r) in enumerate(face_billows):
        el = ball.elements.new()
        el.type = "ELLIPSOID"
        el.co = (x, -.60 - .045 * (index % 3), z)
        el.radius = 1.55
        el.size_x, el.size_y, el.size_z = r, r * .78, r * .81
        el.stiffness = 2.0
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.convert(target="MESH")
    mesh = bpy.context.object
    mesh.name = name
    for poly in mesh.data.polygons:
        poly.use_smooth = True
    # Small spatial disturbance breaks mathematical ellipses without making
    # the contour noisy or turning the surface into disconnected bubbles.
    tex = bpy.data.textures.new(name + " subtle shaping", type="CLOUDS")
    tex.noise_scale = 0.65
    tex.noise_depth = 2
    displace = mesh.modifiers.new("Quiet shape variation", "DISPLACE")
    displace.texture = tex
    displace.strength = 0.085
    displace.mid_level = 0.5
    smooth = mesh.modifiers.new("Soft field smoothing", "SMOOTH")
    smooth.factor = 1.15
    smooth.iterations = 2
    mesh.data.materials.append(normal_mat)
    return mesh


clouds = [make_cloud(*spec) for spec in SHAPES]
camera_data = bpy.data.cameras.new("Atlas orthographic - look +Y, Z up")
camera = bpy.data.objects.new(camera_data.name, camera_data)
bpy.context.collection.objects.link(camera)
camera.location = (0, -30, 0)
camera.rotation_euler = (Vector((0, 0, 0)) - camera.location).to_track_quat("-Z", "Y").to_euler()
camera_data.type = "ORTHO"
camera_data.ortho_scale = 20.0
scene.camera = camera

# Save the editable model with normal encoding material and camera.
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / "cloud-groups.blend"))
scene.render.filepath = str(ATLAS)
bpy.ops.render.render(write_still=True)

# A separate shaded inspection render; the PNG consumed by Unity remains
# unlit normals. Re-save blend with the authored forms and preview lights.
preview_mat = bpy.data.materials.new("Cloud study - warm ivory")
preview_mat.diffuse_color = (0.83, 0.82, 0.76, 1)
preview_mat.use_nodes = True
bsdf = preview_mat.node_tree.nodes.get("Principled BSDF")
bsdf.inputs["Base Color"].default_value = (0.88, 0.86, 0.79, 1)
bsdf.inputs["Roughness"].default_value = 1.0
for cloud in clouds:
    cloud.data.materials.clear()
    cloud.data.materials.append(preview_mat)
light_data = bpy.data.lights.new("Soft upper-left key", "AREA")
light = bpy.data.objects.new(light_data.name, light_data)
bpy.context.collection.objects.link(light)
light.location = (-6, -10, 14)
light_data.energy = 1400
light_data.shape = "DISK"
light_data.size = 12
scene.view_settings.view_transform = "AgX"
scene.render.filepath = str(SOURCE / "cloud-shape-preview.png")
bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / "cloud-groups.blend"))
print("CLOUD_ATLAS_READY", str(ATLAS), str(SOURCE / "cloud-groups.blend"))
