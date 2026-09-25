"""Editable first-pass seated villager for the approved Werewolf art direction.

All coordinates are in metres.  The character faces negative Y.  This module
adds only its own collection and deliberately leaves the surrounding scene alone.
"""

import math

import bmesh
import bpy
from mathutils import Vector


def build_villager(materials):
    """Build a stylised seated adult and return its Blender objects.

    ``materials`` supplies skin, skin_shadow, shirt, vest, trousers, boots,
    hair, eye_white, iris, pupil, and metal.  The result is sculptural blockout
    geometry: it is intentionally neither rigged nor game topology.
    """
    required = (
        "skin", "skin_shadow", "shirt", "vest", "trousers", "boots",
        "hair", "eye_white", "iris", "pupil", "metal",
    )
    missing = [key for key in required if key not in materials]
    if missing:
        raise KeyError(f"Missing villager materials: {', '.join(missing)}")

    collection = bpy.data.collections.get("Character_Villager")
    if collection is None:
        collection = bpy.data.collections.new("Character_Villager")
        bpy.context.scene.collection.children.link(collection)
    elif collection.objects:
        raise ValueError("Character_Villager already contains objects; refusing to overwrite it")

    made = []

    def mesh_object(name, verts, faces, material, smooth=True):
        mesh = bpy.data.meshes.new(name + "_mesh")
        mesh.from_pydata(verts, [], faces)
        mesh.update()
        obj = bpy.data.objects.new(name, mesh)
        collection.objects.link(obj)
        obj.data.materials.append(material)
        if smooth:
            for polygon in mesh.polygons:
                polygon.use_smooth = True
        made.append(obj)
        return obj

    def orb(name, point, size, material, segments=20, rings=12):
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=segments, v_segments=rings, radius=1)
        mesh = bpy.data.meshes.new(name + "_mesh")
        bm.to_mesh(mesh)
        bm.free()
        obj = bpy.data.objects.new(name, mesh)
        collection.objects.link(obj)
        obj.location = point
        obj.scale = size
        mesh.materials.append(material)
        for polygon in mesh.polygons:
            polygon.use_smooth = True
        made.append(obj)
        return obj

    def tube(name, points, radii, material, sides=12):
        """Continuous curved loft with oval rings and rounded end profiles."""
        verts = []
        faces = []
        path = [Vector(p) for p in points]
        for index, centre in enumerate(path):
            tangent = (path[min(index + 1, len(path) - 1)] -
                       path[max(index - 1, 0)]).normalized()
            reference = Vector((0, 1, 0))
            if abs(tangent.dot(reference)) > .9:
                reference = Vector((1, 0, 0))
            normal = tangent.cross(reference).normalized()
            binormal = tangent.cross(normal).normalized()
            radius_a, radius_b = radii[index]
            for side in range(sides):
                theta = side * math.tau / sides
                p = centre + normal * (radius_a * math.cos(theta)) + binormal * (radius_b * math.sin(theta))
                verts.append(tuple(p))
            if index:
                previous = (index - 1) * sides
                current = index * sides
                for side in range(sides):
                    next_side = (side + 1) % sides
                    faces.append((previous + side, previous + next_side,
                                  current + next_side, current + side))
        faces.append(tuple(reversed(range(sides))))
        faces.append(tuple((len(path) - 1) * sides + s for s in range(sides)))
        obj = mesh_object(name, verts, faces, material)
        if "trouser leg" in name or "linen sleeve" in name:
            subdivision = obj.modifiers.new("Relax clothing silhouette", "SUBSURF")
            subdivision.levels = 2
            subdivision.render_levels = 2
        return obj

    def curve(name, points, radius, material, resolution=3):
        data = bpy.data.curves.new(name + "_curve", "CURVE")
        data.dimensions = "3D"
        data.resolution_u = 16
        data.bevel_depth = radius
        data.bevel_resolution = resolution
        spline = data.splines.new("BEZIER")
        spline.bezier_points.add(len(points) - 1)
        for bezier, point in zip(spline.bezier_points, points):
            bezier.co = point
            bezier.handle_left_type = "AUTO"
            bezier.handle_right_type = "AUTO"
        obj = bpy.data.objects.new(name, data)
        collection.objects.link(obj)
        data.materials.append(material)
        made.append(obj)
        return obj

    def skin_head():
        """One editable source mesh, smoothly blended by a live voxel modifier."""
        bm = bmesh.new()

        def add_lobe(centre, scale, segments=20, rings=12):
            result = bmesh.ops.create_uvsphere(
                bm, u_segments=segments, v_segments=rings, radius=1)
            for vertex in result["verts"]:
                vertex.co = Vector(centre) + Vector((
                    vertex.co.x * scale[0], vertex.co.y * scale[1],
                    vertex.co.z * scale[2]))

        add_lobe((0, .99, 1.665), (.187, .162, .225), 32, 20)
        add_lobe((0, .975, 1.558), (.137, .126, .088))
        add_lobe((0, .928, 1.525), (.074, .046, .029))
        for sign in (-1, 1):
            # Subtle cheek volume blends into the face without round patches.
            add_lobe((sign * .099, .896, 1.62), (.057, .046, .052))
            add_lobe((sign * .177, .982, 1.655), (.031, .030, .058))
            add_lobe((sign * .029, .808, 1.628), (.020, .020, .015))
        add_lobe((0, .837, 1.702), (.029, .035, .070))
        add_lobe((0, .803, 1.64), (.041, .039, .027))

        mesh = bpy.data.meshes.new("Head blended source mesh")
        bm.to_mesh(mesh)
        bm.free()
        obj = bpy.data.objects.new("Head - blended face, nose and ears", mesh)
        collection.objects.link(obj)
        mesh.materials.append(materials["skin"])
        remesh = obj.modifiers.new("Blend facial volumes", "REMESH")
        remesh.mode = "VOXEL"
        remesh.voxel_size = .009
        remesh.use_smooth_shade = True
        smooth = obj.modifiers.new("Smooth facial transitions", "SMOOTH")
        smooth.factor = 1.25
        smooth.iterations = 3
        for polygon in mesh.polygons:
            polygon.use_smooth = True
        made.append(obj)
        return obj

    def cloth_panel(name, rows, material, thickness=.012):
        verts = [point for row in rows for point in row]
        faces = [(i * 2, i * 2 + 1, (i + 1) * 2 + 1, (i + 1) * 2)
                 for i in range(len(rows) - 1)]
        obj = mesh_object(name, verts, faces, material)
        solidify = obj.modifiers.new("Fabric thickness", "SOLIDIFY")
        solidify.thickness = thickness
        bevel = obj.modifiers.new("Soft stitched edge", "BEVEL")
        bevel.width = .006
        bevel.segments = 2
        obj.modifiers.new("Weighted normals", "WEIGHTED_NORMAL")
        return obj

    # Legs are one flowing shape from each hip around the splayed knee to the boot.
    orb("Hips - trouser seat", (0, 1.32, .78), (.25, .19, .16), materials["trousers"])
    for label, sign in (("Left", -1), ("Right", 1)):
        hip = (sign * .15, 1.35, .76)
        knee = (sign * .33, .75, .56)
        ankle = (sign * .32, .63, .18)
        tube(label + " trouser leg", [
            hip, (sign * .23, 1.09, .70), knee,
            (sign * .33, .68, .39), ankle,
        ], [( .14, .15), (.15, .15), (.155, .15), (.125, .125), (.10, .10)],
            materials["trousers"], 16)
        # The cuff is a separate, editable ring of gathered cloth.
        orb(label + " gathered cuff", (sign * .32, .63, .23),
            (.115, .115, .07), materials["trousers"])
        tube(label + " boot shaft", [
            (sign * .32, .63, .265), (sign * .32, .63, .15),
            (sign * .32, .60, .085),
        ], [(.105, .105), (.10, .105), (.11, .105)], materials["boots"], 16)
        orb(label + " boot toe", (sign * .32, .48, .085),
            (.145, .245, .085), materials["boots"])
        orb(label + " boot heel", (sign * .32, .69, .075),
            (.12, .10, .07), materials["boots"])

    # A rounded shirt form is exposed through the open vest.
    tube("Linen shirt torso", [
        (0, 1.30, .79), (0, 1.18, .99), (0, 1.10, 1.19), (0, 1.075, 1.34),
    ], [(.22, .17), (.245, .18), (.275, .17), (.225, .14)], materials["shirt"], 24)
    orb("Soft shirt hem", (0, 1.27, .82), (.24, .17, .035), materials["shirt"])

    # Vest panels follow the front of the torso; a V opening reveals the shirt.
    for label, sign in (("Left", -1), ("Right", 1)):
        cloth_panel(label + " moss vest front", [
            [(sign * .055, .92, .84), (sign * .245, 1.08, .84)],
            [(sign * .075, .912, 1.01), (sign * .265, 1.03, 1.01)],
            [(sign * .092, .90, 1.18), (sign * .26, .98, 1.18)],
            [(sign * .13, .95, 1.31), (sign * .235, 1.00, 1.32)],
        ], materials["vest"])
        cloth_panel(label + " vest side", [
            [(sign * .245, 1.08, .84), (sign * .24, 1.37, .84)],
            [(sign * .265, 1.03, 1.01), (sign * .27, 1.34, 1.01)],
            [(sign * .26, .98, 1.18), (sign * .27, 1.26, 1.18)],
            [(sign * .235, 1.00, 1.32), (sign * .18, 1.16, 1.32)],
        ], materials["vest"])
        curve(label + " vest lapel", [
            (sign * .05, .89, .85), (sign * .09, .883, 1.10),
            (sign * .135, .93, 1.31),
        ], .009, materials["vest"])

    # Slim belt and buckle stay visible under the open lower hem.
    curve("Leather belt", [
        (-.22, 1.15, .855), (-.13, 1.105, .85), (0, 1.095, .85),
        (.13, 1.105, .85), (.22, 1.15, .855),
    ], .017, materials["boots"])
    orb("Belt buckle", (0, 1.07, .85), (.037, .008, .027), materials["metal"])
    for side in (-1, 1):
        for z in (.93, 1.02, 1.11):
            orb("Vest button", (side * .089, .882, z),
                (.011, .006, .011), materials["boots"], 10, 8)

    # Elbows rest near the knees; forearms come together over the lap.
    for label, sign in (("Left", -1), ("Right", 1)):
        shoulder = (sign * .265, 1.105, 1.29)
        elbow = (sign * .385, .84, .96)
        wrist = (sign * .105, .63, .835)
        tube(label + " linen sleeve", [
            shoulder, (sign * .33, .96, 1.15),
            (sign * .38, .85, 1.02), elbow,
        ], [(.125, .125), (.12, .115), (.105, .105), (.105, .105)],
            materials["shirt"], 16)
        orb(label + " rolled sleeve", elbow,
            (.11, .10, .065), materials["shirt"])
        tube(label + " bare forearm", [
            elbow, (sign * .33, .76, .90),
            (sign * .20, .68, .85), wrist,
        ], [(.083, .075), (.075, .07), (.064, .06), (.052, .05)],
            materials["skin"], 14)
        orb(label + " hand", (sign * .068, .59, .82),
            (.09, .064, .035), materials["skin"], 16, 10)
        for finger in range(4):
            x = sign * (.025 + finger * .024)
            curve(label + f" finger {finger + 1}", [
                (x, .55, .81), (x - sign * .006, .515, .795),
                (x - sign * .010, .505, .77),
            ], .009, materials["skin"], 2)
        curve(label + " thumb", [
            (sign * .12, .59, .82), (sign * .095, .54, .80),
            (sign * .055, .535, .805),
        ], .018, materials["skin"], 2)

    # Neck and ears remain partly visible under the open collar.
    tube("Neck", [(0, 1.07, 1.35), (0, 1.035, 1.48)],
         [(.075, .07), (.073, .07)], materials["skin"], 16)
    for label, sign in (("Left", -1), ("Right", 1)):
        cloth_panel(label + " relaxed shirt collar", [
            [(sign * .035, .965, 1.36), (sign * .145, 1.045, 1.34)],
            [(sign * .085, .940, 1.39), (sign * .165, 1.055, 1.37)],
        ], materials["shirt"])

    # Slight facial asymmetry gives the sitter a watchful, friendly expression.
    skin_head()
    for label, sign in (("Left", -1), ("Right", 1)):
        orb(label + " inner ear", (sign * .207, .953, 1.663),
            (.008, .004, .023), materials["skin_shadow"], 12, 8)
    curve("Small restrained smile", [
        (-.063, .832, 1.579), (-.027, .816, 1.568),
        (.025, .818, 1.566), (.065, .836, 1.585),
    ], .0037, materials["skin_shadow"], 2)
    orb("Lower lip", (0, .838, 1.552), (.041, .008, .006), materials["skin"])

    for label, sign in (("Left", -1), ("Right", 1)):
        x = sign * .083
        z = 1.713 + (0.009 if sign > 0 else 0)
        # Flattened eyes sit within the face; small front iris disks read at distance.
        orb(label + " eye white", (x, .841, z),
            (.044, .006, .020), materials["eye_white"], 20, 12)
        orb(label + " iris", (x + .008, .834, z),
            (.015, .003, .016), materials["iris"], 16, 10)
        orb(label + " pupil", (x + .008, .830, z),
            (.007, .002, .009), materials["pupil"], 14, 8)
        curve(label + " upper eyelid", [
            (x - .045, .836, z + .004), (x, .831, z + .020),
            (x + .044, .842, z + .004),
        ], .005, materials["skin"], 2)
        curve(label + " lower eyelid", [
            (x - .043, .842, z - .009), (x, .838, z - .019),
            (x + .042, .847, z - .009),
        ], .0035, materials["skin"], 2)
        brow_z = z + .060 + (.012 if sign > 0 else 0)
        curve(label + " expressive eyebrow", [
            (x - .047, .830, brow_z), (x, .813, brow_z + .017),
            (x + .054, .843, brow_z + .002),
        ], .013, materials["hair"], 3)

    # Hair mass and overlapping swept locks suggest thick, combed, wavy hair.
    orb("Layered brown hair cap", (0, 1.005, 1.847),
        (.192, .165, .108), materials["hair"], 28, 16)
    for label, sign in (("Left", -1), ("Right", 1)):
        orb(label + " sideburn", (sign * .172, .925, 1.735),
            (.019, .028, .049), materials["hair"], 14, 10)
        for strand in range(2):
            x = sign * (.125 + strand * .035)
            lock = curve(label + f" temple wave {strand + 1}", [
                (x * .72, .93, 1.91), (x, .875, 1.873),
                (x + sign * .009, .856, 1.817 - strand * .012),
            ], .022, materials["hair"])
            for index, point in enumerate(lock.data.splines[0].bezier_points):
                point.radius = (1.15, .95, .12)[index]
    for strand, x in enumerate((-.105, -.045, .025, .10)):
        lock = curve(f"Soft swept forehead lock {strand + 1}", [
            (x + .045, .932, 1.915), (x + .015, .865, 1.887),
            (x - .025, .846, 1.836 + .009 * (strand % 2)),
        ], .026, materials["hair"])
        for index, point in enumerate(lock.data.splines[0].bezier_points):
            point.radius = (1.25, 1.0, .10)[index]

    return made
