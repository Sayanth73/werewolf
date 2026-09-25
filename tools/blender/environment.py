"""Original, editable stylised medieval campfire environment (metres, Z up)."""

import math
import random

import bpy
from mathutils import Vector


def build_environment(materials):
    """Build the bench, fire, paving, and a small background cottage.

    The caller owns lighting and camera. Existing scene objects are never removed.
    Returns all objects created by this call.
    """
    rng = random.Random(117)
    collection = bpy.data.collections.new("Environment_Campfire")
    bpy.context.scene.collection.children.link(collection)
    objects = []

    def mat(name):
        return materials[name]

    def new_mat(name, color, roughness=0.9):
        material = bpy.data.materials.new(name)
        material.diffuse_color = (*color, 1)
        material.use_nodes = True
        bsdf = material.node_tree.nodes.get("Principled BSDF")
        bsdf.inputs["Base Color"].default_value = (*color, 1)
        bsdf.inputs["Roughness"].default_value = roughness
        return material

    grass = new_mat("Environment / muted wild grass", (0.19, 0.25, 0.11))
    shingle = new_mat("Environment / weathered slate", (0.18, 0.21, 0.24))
    shingle_edge = new_mat("Environment / blue slate", (0.24, 0.27, 0.29))
    door_mat = new_mat("Environment / aged oak door", (0.23, 0.11, 0.055))
    charred = new_mat("Environment / soot darkened firewood", (0.08, 0.045, 0.032))

    def mesh_obj(name, vertices, faces, material, material_by_face=None):
        mesh = bpy.data.meshes.new(name + " Mesh")
        mesh.from_pydata(vertices, [], faces)
        mesh.materials.append(material)
        if material_by_face:
            for extra in material_by_face[0]:
                mesh.materials.append(extra)
        mesh.update()
        obj = bpy.data.objects.new(name, mesh)
        collection.objects.link(obj)
        if material_by_face:
            for poly_index, slot in material_by_face[1].items():
                mesh.polygons[poly_index].material_index = slot
        objects.append(obj)
        return obj

    def box(name, location, dimensions, material, bevel=0.0, rotation=0.0):
        x, y, z = (v * 0.5 for v in dimensions)
        verts = [(-x,-y,-z),(x,-y,-z),(x,y,-z),(-x,y,-z),
                 (-x,-y,z),(x,-y,z),(x,y,z),(-x,y,z)]
        faces = [(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),
                 (2,3,7,6),(3,0,4,7)]
        obj = mesh_obj(name, verts, faces, material)
        obj.location = location
        obj.rotation_euler[1] = rotation
        if bevel:
            mod = obj.modifiers.new("Soft worn edges", "BEVEL")
            mod.width = bevel
            mod.segments = 2
            obj.modifiers.new("Weighted face normals", "WEIGHTED_NORMAL")
        return obj

    def log(name, start, end, radius, side_material, cap_material, sides=9):
        axis = Vector(end) - Vector(start)
        length = axis.length
        verts = []
        for h in (0.0, length):
            for i in range(sides):
                theta = 2 * math.pi * i / sides
                wobble = 1 + 0.045 * math.sin(i * 3.7 + length)
                verts.append((radius * wobble * math.cos(theta),
                              radius * wobble * math.sin(theta), h))
        faces = [tuple(reversed(range(sides))), tuple(range(sides, 2*sides))]
        for i in range(sides):
            j = (i + 1) % sides
            faces.append((i,j,j+sides,i+sides))
        obj = mesh_obj(name, verts, faces, side_material,
                       ([cap_material], {0: 1, 1: 1}))
        obj.location = start
        obj.rotation_euler = Vector((0,0,1)).rotation_difference(axis).to_euler()
        return obj

    def rock(name, center, rx, ry, height, material, seed, sides=7):
        local = random.Random(seed)
        angles = [2*math.pi*i/sides for i in range(sides)]
        jitter = [local.uniform(0.83, 1.16) for _ in angles]
        verts = []
        for layer, shrink, level in ((0,0.75,0), (1,1,0.57), (2,0.67,1)):
            for i, angle in enumerate(angles):
                verts.append((rx*shrink*jitter[i]*math.cos(angle),
                              ry*shrink*jitter[i]*math.sin(angle),
                              height*level + local.uniform(-0.013,0.013)))
        faces = [tuple(reversed(range(sides))), tuple(range(2*sides,3*sides))]
        for layer in range(2):
            for i in range(sides):
                j = (i+1) % sides
                a = layer*sides
                faces.append((a+i,a+j,a+j+sides,a+i+sides))
        obj = mesh_obj(name, verts, faces, material)
        obj.location = center
        return obj

    def flame(name, x, y, base_z, height, width, lean, material):
        """A curved volume with a rounded belly, drawn-in waist and hooked tip."""
        verts = []
        sides = 10
        profile = ((0,.45,0),(.13,.88,.025),(.28,1,.09),
                   (.45,.78,.17),(.61,.64,.30),(.78,.40,.52),
                   (.90,.22,.80),(1,.018,1.04))
        for level, scale, drift in profile:
            cx = x + lean*height*drift
            cy = y + math.sin(level*math.pi)*width*.23
            for i in range(sides):
                angle = 2*math.pi*i/sides
                verts.append((cx+width*scale*math.cos(angle),
                              cy+width*.60*scale*math.sin(angle),
                              base_z+height*level))
        faces = [tuple(reversed(range(sides)))]
        for level in range(len(profile)-1):
            for i in range(sides):
                j=(i+1)%sides
                faces.append((level*sides+i,level*sides+j,
                              (level+1)*sides+j,(level+1)*sides+i))
        obj = mesh_obj(name, verts, faces, material)
        for polygon in obj.data.polygons:
            polygon.use_smooth = True
        return obj

    # A thin earthen base lets the paving taper naturally into the surroundings.
    box("Courtyard / earth", (0,0.75,-0.095), (6.4,6.3,0.19), mat("ground"), .045)
    for row in range(12):
        y = -1.85 + row*.40
        for col in range(12):
            x = -2.53 + col*.46 + (row%2)*.22
            if (x/2.65)**2 + ((y-.35)/2.55)**2 > 1.05:
                continue
            x += rng.uniform(-.045,.045)
            cy = y+rng.uniform(-.035,.035)
            if x*x+(cy+.70)**2 < .25:
                continue
            key = row*12+col
            rock("Courtyard / cobble %03d" % key,(x,cy,0),
                 rng.uniform(.175,.225),rng.uniform(.145,.185),
                 rng.uniform(.035,.067),
                 mat("stone_dark") if key%7==0 else mat("stone"),
                 310+key,6)

    # Three thick seat planks keep the sitting height exactly 0.62 m.
    for i, cy in enumerate((1.18,1.35,1.52)):
        box("Bench / worn seat plank %d" % (i+1),
            (0,cy,.575), (2.08,.145,.09), mat("wood"), .026)
        for x in (-.91,.91):
            box("Bench / iron peg %d %s" % (i+1, str(x)),
                (x,cy,.624), (.032,.032,.012), mat("iron"), .005)
    for side, x in (("left",-.77),("right",.77)):
        for y in (1.19,1.51):
            box("Bench / %s splayed leg %.2f" % (side,y),
                (x,y,.30), (.14,.14,.60), mat("wood"), .018,
                .055 if x<0 else -.055)
        box("Bench / %s lower stretcher" % side,
            (x,1.35,.23),(.13,.49,.09),mat("wood"),.017)
        box("Bench / %s seat cleat" % side,
            (x,1.35,.50),(.17,.55,.09),mat("wood_end"),.014)
    box("Bench / long front rail",(0,1.17,.38),(1.69,.085,.12),mat("wood"),.018)
    box("Bench / long back rail",(0,1.53,.38),(1.69,.085,.12),mat("wood"),.018)

    # The ring is irregular by silhouette, but its outside radius remains ~0.54 m.
    for i in range(10):
        a = 2*math.pi*i/10 + rng.uniform(-.08,.08)
        r = .425 + rng.uniform(-.014,.014)
        x,y = r*math.cos(a), -.70+r*math.sin(a)
        rock("Fire / ring stone %02d" % (i+1), (x,y,.015),
             rng.uniform(.095,.13), rng.uniform(.105,.135),
             rng.uniform(.15,.21),
             mat("stone_dark") if i%3==0 else mat("stone"), 600+i, 7)
    rock("Fire / charcoal bed", (0,-.70,.022), .29,.30,.075,
         mat("ember"), 690, 9)
    for i, angle in enumerate((-.30,.92,2.02,3.12,4.31)):
        direction = Vector((math.cos(angle),math.sin(angle),0))
        center = Vector((0,-.70,.14+.015*(i%2)))
        start = center - direction*.08
        end = center + direction*.36
        log("Fire / blackened radial log %d" % (i+1),start,end,
            .055,charred,mat("wood_end"),10)
        # A narrow fissure along the upper surface exposes hot embers.
        glow_start = center + direction*.045 + Vector((0,0,.057))
        glow_end = center + direction*.28 + Vector((0,0,.057))
        log("Fire / glowing log fissure %d" % (i+1),
            glow_start,glow_end,.009,mat("ember"),mat("ember"),6)
    flame_specs = [(-.14,-.72,.38,.090,-.55),(-.03,-.67,.52,.107,.58),
                   (.10,-.74,.42,.10,-.46),(.18,-.62,.28,.071,.70),
                   (-.10,-.53,.27,.067,.42),(.035,-.81,.32,.077,-.58)]
    for i,(x,y,h,w,lean) in enumerate(flame_specs):
        flame("Fire / amber flame %d" % i,x,y,.13,h,w,lean,
              mat("flame_outer"))
    for i,(x,y,h,w,lean) in enumerate(((-.07,-.69,.35,.075,.35),
                                      (.06,-.71,.40,.085,-.26),
                                      (.15,-.63,.23,.055,.5))):
        flame("Fire / bright core %d" % i,x,y,.15,h,w,lean,
              mat("flame_core"))
    for i in range(9):
        a = rng.uniform(0,2*math.pi)
        r = rng.uniform(.02,.21)
        box("Fire / floating ember %d" % i,
            (r*math.cos(a),-.70+r*math.sin(a),rng.uniform(.25,.62)),
            (.016,.016,.016),mat("ember"),.005)

    # A single small cottage occupies the right rear of the composition.
    hx, front, back = 2.45, 3.65, 5.55
    box("Cottage / front lime wall",(hx,front,1.08),(2.38,.15,2.16),mat("plaster"),.018)
    box("Cottage / right side wall",(3.62,4.6,1.08),(.14,2.06,2.16),mat("plaster"),.01)
    box("Cottage / left side wall",(1.28,4.6,1.08),(.14,2.06,2.16),mat("plaster"),.01)
    for x in (1.26,3.64):
        box("Cottage / front corner post %.2f" % x,(x,3.55,1.12),
            (.17,.22,2.23),mat("wood"),.022)
    for z in (.15,1.19,2.15):
        box("Cottage / facade beam %.2f" % z,(hx,3.54,z),
            (2.47,.17,.125),mat("wood"),.017)
    box("Cottage / center stud",(2.41,3.54,1.67),
        (.115,.16,.91),mat("wood"),.012)
    for x, tilt in ((1.69,-.34),(3.15,.34)):
        box("Cottage / diagonal timber %.2f" % x,
            (x,3.53,1.66),(.10,.12,.93),mat("wood"),.011,tilt)
    # Faceted gable triangle is structural plaster, framed by timber rafters.
    mesh_obj("Cottage / plaster gable",
             [(1.35,3.64,2.19),(3.55,3.64,2.19),(hx,3.64,3.08),
              (1.35,3.80,2.19),(3.55,3.80,2.19),(hx,3.80,3.08)],
             [(0,1,2),(3,5,4),(0,3,4,1),(1,4,5,2),(2,5,3,0)],mat("plaster"))

    # A closed plank door remains clear of the seated character.
    door_x = 2.52
    for j in range(4):
        box("Cottage / door oak plank %d" % j,
            (door_x-.39+j*.25,3.435,.91),(.248,.07,1.75),door_mat,.015)
    for x in (door_x-.51,door_x+.48):
        box("Cottage / door jamb %.2f" % x,(x,3.40,.99),
            (.105,.11,1.98),mat("wood"),.012)
    box("Cottage / door lintel",(door_x,3.39,1.98),
        (1.14,.13,.13),mat("wood"),.016)
    box("Cottage / iron door handle",(door_x+.30,3.382,1.02),
        (.055,.033,.095),mat("iron"),.009)
    for z in (.43,1.45):
        box("Cottage / door strap %.2f" % z,(door_x,3.382,z),
            (.87,.018,.045),mat("iron"),.008)

    # Small golden window to one side and a smaller attic light.
    for i,(wx,wz,ww,wh) in enumerate(((1.60,1.43,.43,.55),(2.46,2.53,.32,.30))):
        box("Cottage / glowing window %d" % i,(wx,3.435,wz),
            (ww,.035,wh),mat("window"),.004)
        for dx in (-ww/2,ww/2):
            box("Cottage / window jamb %d %.2f" % (i,dx),
                (wx+dx,3.405,wz),(.065,.08,wh+.11),mat("wood"),.008)
        for dz in (-wh/2,wh/2):
            box("Cottage / window sill %d %.2f" % (i,dz),
                (wx,3.405,wz+dz),(ww+.11,.09,.065),mat("wood"),.009)
        box("Cottage / window mullion %d" % i,(wx,3.395,wz),
            (.035,.045,wh),mat("wood"),.002)
        box("Cottage / window crossbar %d" % i,(wx,3.395,wz),
            (ww,.045,.035),mat("wood"),.002)

    # Roof slopes are simple reusable boards with overlapping slate shingles.
    roof_pitch = math.atan2(.97,1.24)
    for side in (-1,1):
        theta = roof_pitch*side
        cx = hx + side*.64
        box("Cottage / roof underlay %s" % side,(cx,4.55,2.66),
            (1.68,2.37,.085),mat("wood"),.018,theta)
        for row in range(5):
            for col in range(4):
                along = .21 + col*.35
                xpos = hx + side*along
                zpos = 3.13 - along*math.tan(roof_pitch) + .045
                ypos = 3.48 + row*.46 + (col%2)*.025
                roof_mat = shingle if (row+col+side)%3 else shingle_edge
                box("Cottage / slate %s %d %d" % (side,row,col),
                    (xpos,ypos,zpos),(.41,.49,.045),roof_mat,.013,theta)
    box("Cottage / ridge cap",(hx,4.55,3.13),
        (.17,2.45,.13),shingle_edge,.025)

    # Pull the house behind the seat, keeping its facade clear of the face.
    for obj in objects:
        if obj.name.startswith("Cottage / "):
            obj.location.x -= 1.05
            obj.location.y -= .35

    # A low broken stone boundary closes the left side without a second house.
    wall_y = 2.55
    for course in range(3):
        count = 5 if course != 1 else 6
        block_w = .44 if count == 5 else .37
        for block in range(count):
            x = -3.05 + block*(block_w+.018) + (0 if count == 5 else -.12)
            if course == 2 and block == 0:
                continue
            box("Courtyard / low wall stone %d-%d" % (course,block),
                (x,wall_y, .115+course*.22),
                (block_w+rng.uniform(-.035,.015),.32+rng.uniform(-.02,.02),
                 .205+rng.uniform(-.02,.015)),
                mat("stone_dark") if (course+block)%4==0 else mat("stone"),
                .035)
    for i in range(3):
        rock("Courtyard / wall moss %d" % i,
             (-2.88+i*.68,wall_y-.12,.64),.11,.055,.033,
             mat("moss"),910+i,6)

    # Moss and sparse grass break the regular paving without hiding geometry.
    for i in range(22):
        x = rng.uniform(-2.9,3.0)
        y = rng.uniform(-1.9,3.10)
        if x*x+(y+.7)**2 < .5 or abs(x)<1.15 and .9<y<1.8:
            continue
        for blade in range(3):
            ox = x + rng.uniform(-.055,.055)
            oy = y + rng.uniform(-.055,.055)
            h = rng.uniform(.055,.13)
            mesh_obj("Courtyard / grass %02d-%d" % (i,blade),
                     [(ox-.018,oy,.03),(ox+.018,oy,.03),
                      (ox+rng.uniform(-.045,.045),oy+.018,.03+h)],
                     [(0,1,2)],grass)
    for i,(x,y) in enumerate(((-2.4,.6),(-1.8,2.65),(1.12,2.8),(3.0,2.8))):
        rock("Courtyard / mossy edge %d" % i,(x,y,.01),
             .14,.11,.04,mat("moss"),800+i,6)

    return objects
