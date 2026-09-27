"""Small, original grass meshes for the village ground (metres, Z up).

The caller chooses placement and ground height. These are decorative meshes only:
no colliders, game objects, targeting data, or phase-dependent appearance.
"""

import math


def create_grass_materials(g):
    """Create three restrained opaque greens once for a village generator ``g``."""
    cached = getattr(g, "_village_grass_materials", None)
    if cached is not None:
        return cached
    materials = (
        g.material("Grass_Olive", "738551", .94),
        g.material("Grass_Sage", "899767", .94),
        g.material("Grass_Shade", "627747", .96),
    )
    g._village_grass_materials = materials
    return materials


def add_grass_tuft(g, rng, x, y, z, scale=1.0, materials=None):
    """Add 5–9 bent blades; return their count.

    At scale 1, blades rise about 8–17 cm and the clump spans roughly 12–22 cm.
    Each blade has separate front and back faces with opposite winding, so an
    ordinary opaque, backface-culled Unity material shows it from either side.
    ``rng`` is caller-owned, making placement and shape reproducible by seed.
    """
    if scale <= 0:
        raise ValueError("grass scale must be positive")
    if materials is None:
        materials = create_grass_materials(g)
    if len(materials) != 3:
        raise ValueError("grass requires three materials")

    count = rng.randint(5, 9)
    spin = rng.uniform(0, math.tau)
    # The broad leaves do not occupy a perfect ring: two are near the centre,
    # and the others have irregular roots and independent lean directions.
    for index in range(count):
        angle = spin + math.tau * index / count + rng.uniform(-.32, .32)
        direction = (math.cos(angle), math.sin(angle))
        side = (-direction[1], direction[0])
        root_distance = rng.uniform(.005, .025) * scale
        root_angle = angle + rng.uniform(-.8, .8)
        root_x = x + math.cos(root_angle) * root_distance
        root_y = y + math.sin(root_angle) * root_distance
        height = rng.uniform(.083, .158) * scale
        width = rng.uniform(.032, .050) * scale
        lean = rng.uniform(.075, .125) * scale
        sideways = rng.uniform(-.016, .016) * scale
        mat = materials[(index + rng.randrange(3)) % 3]

        # A pair of points at the root and shoulder, then one tapered tip.
        # The shoulder makes a visible soft bend instead of a straight spike.
        center0 = (root_x, root_y, z + .002 * scale)
        center1 = (root_x + direction[0] * lean * .34 + side[0] * sideways * .25,
                   root_y + direction[1] * lean * .34 + side[1] * sideways * .25,
                   z + height * .58)
        tip = (root_x + direction[0] * lean + side[0] * sideways,
               root_y + direction[1] * lean + side[1] * sideways,
               z + height * .87)
        # A tiny depth split prevents an exporter from coalescing opposite
        # polygons, while keeping the blade visually thin at this scale.
        verts = []
        for depth in (.0007 * scale, -.0007 * scale):
            for center, half_width in ((center0, width * .5),
                                       (center1, width * .34)):
                for sign in (-1, 1):
                    verts.append((center[0] + side[0] * half_width * sign
                                  + direction[0] * depth,
                                  center[1] + side[1] * half_width * sign
                                  + direction[1] * depth,
                                  center[2]))
        verts.append(tip)
        # The two skins have opposite winding and independent vertex positions.
        # Opaque URP backface culling therefore leaves one visible on each side.
        faces = [(0, 1, 3), (0, 3, 2), (2, 3, 8),
                 (7, 5, 4), (6, 7, 4), (8, 7, 6)]
        g.mesh(mat, verts, faces)
    return count
