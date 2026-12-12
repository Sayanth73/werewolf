"""Retopologize the supplied standing villager's mouth and bake its jaw into MouthOpen.

Blender --background --disable-autoexec art/blender/standing-life-v02/character-standing-life-v02.blend \
  --python tools/blender/build_articulated_mouth.py

Plugin reference: docs/reference-plugin/04-visibilite-chats-et-interactions.md
§§1–2,5,8. Facial motion is a Unity voice adaptation, not a plugin rule. This
mesh carries no role or vote cue; visibility and voice permissions stay in Unity.
"""
from pathlib import Path
import json
import math

import bmesh
import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "art/blender/articulated-mouth-v02"
SOURCE = ROOT / "art/blender/standing-life-v02/character-standing-life-v02.blend"
PROXY = "Villageois_Proxy_Animation"
CENTER_Z = 1.552
RADIUS_X = 0.035
RADIUS_Z = 0.004


def clamp(x, a=0.0, b=1.0):
    return max(a, min(b, x))


def smooth(t):
    t = clamp(t)
    return t * t * (3 - 2 * t)


def corner_taper(x):
    return max(0.0, 1.0 - (abs(x) / RADIUS_X) ** 2)


def uv_on_patch(x, z, triangles):
    best = None
    for coords, uvs in triangles:
        a, b, c = coords
        den = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
        if abs(den) < 1e-12:
            continue
        w0 = ((b[1] - c[1]) * (x - c[0]) + (c[0] - b[0]) * (z - c[1])) / den
        w1 = ((c[1] - a[1]) * (x - c[0]) + (a[0] - c[0]) * (z - c[1])) / den
        w2 = 1 - w0 - w1
        penalty = sum(max(0, -w) for w in (w0, w1, w2))
        if best is None or penalty < best[0]:
            uv_value = sum((w * Vector(t) for w, t in zip((w0, w1, w2), uvs)), Vector((0, 0)))
            best = (penalty, uv_value)
    return best[1]


def material(name, color, roughness=0.75):
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*color, 1.0)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Roughness"].default_value = roughness
    return m


def add_ellipsoid(bm, center, radii, mat_idx, tag_layer, tag, deform_layer, head_group, segments=12, rings=6):
    result = bmesh.ops.create_uvsphere(bm, u_segments=segments, v_segments=rings, radius=1)
    for v in result["verts"]:
        v.co = Vector((center[0] + radii[0] * v.co.x,
                       center[1] + radii[1] * v.co.y,
                       center[2] + radii[2] * v.co.z))
        v[tag_layer] = tag
        v[deform_layer][head_group] = 1.0
    for f in {f for v in result["verts"] for f in v.link_faces}:
        f.material_index = mat_idx
        f.smooth = True


def add_crown(bm, center_x, center_z, width, height, front_y, mat_idx,
              tag_layer, tag, deform_layer, head_group):
    """A shallow, near-rectangular crown; adjacent crowns make one dental arc."""
    r = min(width, height) * 0.12
    contour = [(-width/2+r, height/2), (width/2-r, height/2),
               (width/2, height/2-r), (width/2, -height/2+r),
               (width/2-r, -height/2), (-width/2+r, -height/2),
               (-width/2, -height/2+r), (-width/2, height/2-r)]
    front, back = [], []
    for dx, dz in contour:
        # End teeth sit slightly farther back, following the dental arcade.
        arch = 0.22 * abs(center_x)
        for target, y in ((front, front_y + arch), (back, front_y + arch + 0.0035)):
            v = bm.verts.new((center_x + dx, y, center_z + dz))
            v[tag_layer] = tag
            v[deform_layer][head_group] = 1.0
            target.append(v)
    faces = [bm.faces.new(tuple(reversed(front))), bm.faces.new(tuple(back))]
    for i in range(8):
        j = (i + 1) % 8
        faces.append(bm.faces.new((front[i], front[j], back[j], back[i])))
    for f in faces:
        f.material_index = mat_idx


def make_mesh(proxy):
    mesh = proxy.data
    assert len(mesh.vertices) == 39980
    assert mesh.shape_keys is None
    mesh.materials[0].name = "Skin"
    colors = {
        "OralCavity": (0.080, 0.019, 0.029),
        "Teeth": (0.78, 0.69, 0.56),
        "Tongue": (0.48, 0.13, 0.17),
    }
    for name, color in colors.items():
        mesh.materials.append(material(name, color, 0.54 if name == "Teeth" else 0.86))
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bm.verts.ensure_lookup_table()
    bm.faces.ensure_lookup_table()
    tag = bm.verts.layers.int.new("OralPart")
    deform = bm.verts.layers.deform.verify()
    uv = bm.loops.layers.uv.active
    head = proxy.vertex_groups["Head"].index

    selected = [f for f in bm.faces if
                (f.calc_center_median().x / RADIUS_X) ** 2 +
                ((f.calc_center_median().z - CENTER_Z) / RADIUS_Z) ** 2 < 1.0
                and f.calc_center_median().y < -0.105]
    selected_set = set(selected)
    # The original lips cross atlas seams. Every face of the tiny replacement
    # skin bridge samples one intact chin texel; interpolating UVs across the
    # seam produced black zigzags in Unity even when Blender looked tolerable.
    chin_triangles = [([Vector((l.vert.co.x, l.vert.co.z)) for l in f.loops],
                       [l[uv].uv.copy() for l in f.loops]) for f in bm.faces
                      if abs(f.calc_center_median().x) < 0.025
                      and 1.516 < f.calc_center_median().z < 1.535
                      and f.calc_center_median().y < -0.115]
    chin_uv = uv_on_patch(0.0, 1.526, chin_triangles)
    border_edges = {e for f in selected for e in f.edges
                    if any(link.face not in selected_set for link in e.link_loops)}
    assert 28 <= len(border_edges) <= 50, len(border_edges)
    adjacent = {}
    for e in border_edges:
        a, b = e.verts
        adjacent.setdefault(a, []).append(b)
        adjacent.setdefault(b, []).append(a)
    assert all(len(v) == 2 for v in adjacent.values())
    first = next(iter(adjacent))
    border = [first]
    previous = None
    current = first
    while True:
        options = adjacent[current]
        nxt = options[0] if options[0] != previous else options[1]
        if nxt == first:
            break
        assert nxt not in border, "Border is not a single simple cycle"
        border.append(nxt)
        previous, current = current, nxt
    assert len(border) == len(adjacent), (len(border), len(adjacent))
    # Match the orientation of the surviving face: the newly bridged face
    # must traverse its shared border edge in the opposite direction.
    source_loop = next(l for l in border[0].link_loops
                       if l.face not in selected_set and l.link_loop_next.vert == border[1]) if any(
        l.face not in selected_set and l.link_loop_next.vert == border[1]
        for l in border[0].link_loops) else None
    if source_loop is not None:
        border.reverse()
    n = len(border)
    # Relax the decimated boundary locally while retaining each source
    # vertex's place in the topological loop. A synthetic ellipse mapped by
    # arc length crosses the sculpt's folds and is therefore unsuitable.
    for _ in range(3):
        old = [v.co.copy() for v in border]
        for i, v in enumerate(border):
            neighbour = 0.5 * (old[(i - 1) % n] + old[(i + 1) % n])
            v.co = 0.55 * old[i] + 0.45 * neighbour
    for v in border:
        v[tag] = 8 if v.co.z >= CENTER_Z else 9
    border_uv = {v: chin_uv for v in border}
    bmesh.ops.delete(bm, geom=selected, context="FACES")

    # The surviving sculpt boundary becomes the outer lip. A second, narrow
    # perimeter gives the closed pose a genuine slit, not a painted oval.
    inner = []
    for v in border:
        x = v.co.x * 0.90
        z = CENTER_Z + (v.co.z - CENTER_Z) * 0.025
        y = min(v.co.y - 0.002, -0.144 + 0.25 * abs(x))
        nv = bm.verts.new((x, y, z))
        nv[tag] = 1 if v[tag] == 8 else 6
        nv[deform][head] = 1.0
        inner.append(nv)
    middle = []
    for outer, lip in zip(border, inner):
        nv = bm.verts.new(outer.co.lerp(lip.co, 0.55))
        nv[tag] = lip[tag]
        nv[deform][head] = 1.0
        middle.append(nv)
    inner_uv = {v: chin_uv for v in inner}
    middle_uv = {v: chin_uv for v in middle}
    for outer, inside, outer_uv, inside_uv in ((border, middle, border_uv, middle_uv),
                                               (middle, inner, middle_uv, inner_uv)):
        for i in range(n):
            j = (i + 1) % n
            f = bm.faces.new((outer[i], outer[j], inside[j], inside[i]))
            f.material_index = 0
            f.smooth = True
            if uv is not None:
                for loop, uv_value in zip(f.loops, (outer_uv[outer[i]], outer_uv[outer[j]],
                                                    inside_uv[inside[j]], inside_uv[inside[i]])):
                    loop[uv].uv = uv_value

    # Receding, closed oral bowl. It is contiguous with the lip rim and has
    # independent material faces while remaining in the same skinned object.
    previous_ring = inner
    for depth in (0.010, 0.031):
        ring = []
        for v in inner:
            upper = v[tag] == 1
            extent = (0.006 if upper else -0.006) if depth == 0.010 else (0.010 if upper else -0.012)
            nv = bm.verts.new((v.co.x * (0.94 if depth == 0.010 else 0.70),
                               v.co.y + depth,
                               CENTER_Z + extent))
            nv[tag] = 2 if v[tag] in (1, 2) else 7
            nv[deform][head] = 1.0
            ring.append(nv)
        for i in range(n):
            j = (i + 1) % n
            f = bm.faces.new((previous_ring[i], previous_ring[j], ring[j], ring[i]))
            f.material_index = 1
            f.smooth = True
        previous_ring = ring
    back = bm.faces.new(tuple(reversed(previous_ring)))
    back.material_index = 1
    back.smooth = True

    # Separate crowns give changing highlights. Upper teeth are anchored to
    # the maxilla; lower teeth and the tongue follow the mandibular opening.
    for i in range(8):
        x = (i - 3.5) * 0.0063
        taper = 1.0 - 0.28 * abs(i - 3.5) / 3.5
        add_crown(bm, x, CENTER_Z - 0.0010, 0.00615 * taper,
                  0.0035 * taper, -0.121, 2, tag, 3, deform, head)
        add_crown(bm, x, CENTER_Z - 0.002, 0.0060 * taper,
                  0.0038 * taper, -0.119, 2, tag, 4, deform, head)
    add_ellipsoid(bm, (0, -0.1230, CENTER_Z - 0.002), (0.017, 0.007, 0.0040),
                  3, tag, 5, deform, head, 20, 8)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.normal_update()
    bm.verts.index_update()
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    return len(selected), n, colors


def make_shape(proxy):
    mesh = proxy.data
    basis = proxy.shape_key_add(name="Basis", from_mix=False)
    key = proxy.shape_key_add(name="MouthOpen", from_mix=False)
    tags = mesh.attributes["OralPart"].data
    max_lower = 0.0
    for i, base in enumerate(basis.data):
        p = base.co.copy()
        kind = tags[i].value
        if kind == 3:
            continue
        # Rotate the lower mandible around a rear hinge near the ear. The
        # falloff isolates the skull, neck and body. The rotation is baked in
        # the blendshape, so Unity needs no separate bone animation.
        lateral = 1.0 - smooth((abs(p.x) - 0.032) / 0.095)
        front = 1.0 - smooth((p.y + 0.018) / 0.075)
        vertical = smooth((p.z - 1.420) / 0.040) * (1.0 - smooth((p.z - (CENTER_Z - 0.007)) / 0.008))
        jaw_w = lateral * front * vertical
        if p.z > 1.525:
            jaw_w *= corner_taper(p.x)
        if kind in (4, 5):
            jaw_w = 1.0
        elif kind in (1, 2, 8):
            jaw_w = 0.0
        elif kind in (6, 7, 9):
            jaw_w = corner_taper(p.x)
        angle = 0.055 * jaw_w
        dy = p.y - 0.045
        dz = p.z - 1.565
        y = 0.045 + dy * math.cos(angle) - dz * math.sin(angle)
        z = 1.565 + dy * math.sin(angle) + dz * math.cos(angle)
        # Stretch of the inner lip follows the rotation and yields a clear
        # opening while the upper lip remains attached to the upper face.
        if kind in (1, 6):
            corner = math.sqrt(max(0, 1 - (p.x / 0.039) ** 2))
            if kind == 6:
                z -= 0.0007 * corner
            else:
                z += 0.0008 * corner
        elif kind == 2:
            z += 0.0008
        key.data[i].co = (p.x, y, z)
        if p.z < CENTER_Z:
            max_lower = max(max_lower, p.z - z)
    key.value = 0
    basis_floor = min(basis.data[i].co.z for i, part in enumerate(tags) if part.value == 7)
    basis_roof = max(basis.data[i].co.z for i, part in enumerate(tags) if part.value == 2)
    tongue_low = min(basis.data[i].co.z for i, part in enumerate(tags) if part.value == 5)
    tongue_high = max(basis.data[i].co.z for i, part in enumerate(tags) if part.value == 5)
    open_floor = min(key.data[i].co.z for i, part in enumerate(tags) if part.value == 7)
    open_roof = max(key.data[i].co.z for i, part in enumerate(tags) if part.value == 2)
    open_tongue_low = min(key.data[i].co.z for i, part in enumerate(tags) if part.value == 5)
    open_tongue_high = max(key.data[i].co.z for i, part in enumerate(tags) if part.value == 5)
    assert basis_floor < tongue_low < tongue_high < basis_roof
    assert open_floor < open_tongue_low < open_tongue_high < open_roof
    print("ORAL_VOLUME basis", round(basis_floor, 5), round(tongue_low, 5),
          round(tongue_high, 5), round(basis_roof, 5), "open",
          round(open_floor, 5), round(open_tongue_low, 5),
          round(open_tongue_high, 5), round(open_roof, 5), flush=True)
    return max_lower


def render(proxy, name, value, threequarter=False):
    scene = bpy.context.scene
    scene.frame_set(1)
    proxy.data.shape_keys.key_blocks["MouthOpen"].value = value
    camera_data = bpy.data.cameras.new("MouthReviewCamera")
    camera = bpy.data.objects.new("MouthReviewCamera", camera_data)
    scene.collection.objects.link(camera)
    camera.location = (0.35 if threequarter else 0, -0.90, 1.58)
    target = Vector((0, 0, 1.565))
    camera.rotation_euler = (target - camera.location).to_track_quat("-Z", "Y").to_euler()
    camera_data.type = "ORTHO"
    camera_data.ortho_scale = 0.45
    light_data = bpy.data.lights.new("MouthReviewSoftbox", "AREA")
    light_data.energy = 600
    light_data.size = 1.5
    light = bpy.data.objects.new("MouthReviewSoftbox", light_data)
    scene.collection.objects.link(light)
    light.location = (0.6, -1.1, 2.2)
    scene.camera = camera
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = scene.render.resolution_y = 1000
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.filepath = str(OUT / name)
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(light, do_unlink=True)
    bpy.data.objects.remove(camera, do_unlink=True)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    proxy = bpy.data.objects[PROXY]
    rig = bpy.data.objects["RIG_Villageois"]
    assert rig.animation_data.action.name == "IdleStanding"
    for obj in bpy.context.scene.objects:
        if obj.type == "MESH" and obj != proxy:
            obj.hide_render = True
    proxy.hide_render = False
    proxy.hide_set(False)
    removed, rim, colors = make_mesh(proxy)
    opening = make_shape(proxy)
    print("MOUTH_TOPOLOGY", removed, "removed faces;", rim, "lip rim vertices;", len(proxy.data.vertices), "final vertices; max jaw opening", opening, flush=True)
    for value, suffix in ((0.0, "closed"), (0.5, "half"), (1.0, "open")):
        render(proxy, f"mouth-front-{suffix}.png", value)
    for value, suffix in ((0.0, "closed"), (0.5, "half"), (1.0, "open")):
        render(proxy, f"mouth-quarter-{suffix}.png", value, True)
    proxy.data.shape_keys.key_blocks["MouthOpen"].value = 0
    scene = bpy.context.scene
    scene.frame_start = 1
    scene.frame_end = 529
    scene.frame_set(1)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT / "character-articulated-mouth-v02.blend"))
    contract = {
        "source": str(SOURCE.relative_to(ROOT)),
        "mesh": PROXY,
        "shapeKey": "MouthOpen",
        "materialSlots": [{"name": "Skin"},
                          *[{"name": n, "color": [*c, 1.0],
                             "smoothness": {"OralCavity": 0.05, "Teeth": 0.25,
                                            "Tongue": 0.15}[n]} for n, c in colors.items()]],
        "reviewMouthCenter": [0.0, -0.139, CENTER_Z],
        "reviewForward": [0.0, -1.0, 0.0],
        "maxOpeningMetres": round(opening, 5),
        "removedFaceCount": removed,
        "lipRimVertexCount": rim,
        "animation": "IdleStanding + TurnLeft45/Right45/Left90/Right90 unchanged",
        "pluginReference": "docs/reference-plugin/04-visibilite-chats-et-interactions.md §§1–2,5,8"
    }
    (OUT / "mouth-contract.json").write_text(json.dumps(contract, indent=2) + "\n")


if __name__ == "__main__":
    main()
