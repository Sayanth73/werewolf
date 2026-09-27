"""Editable, texture-free paving for the village square and three approaches.

The plugin's selection happens by looking at avatars while players remain seated
(reference-plugin/04-visibilite-chats-et-interactions.md, §§1–2 and 5).  This
scenery therefore stays flush in the protected centre and carries no gameplay
geometry or role cues.
"""

import math
import random


def generate_ground(g):
    """Append original ground geometry through build_village's mesh/box API.

    Returns JSON-compatible construction statistics for the caller's build report.
    All top surfaces inside radius 4.9 m are at or below z=0.
    """
    rng = random.Random(2709202608)
    tau = math.tau
    radius = 15.5
    protected = 4.9
    count = {"square": 0, "approaches": 0, "broken": 0,
             "missing": 0, "repairs": 0, "flat_infill": 0, "cracked": 0}
    bounds = [float("inf"), float("-inf")]
    centre_max = [float("-inf")]

    grout = g.material("Paving_Warm_Joint", "786F60")
    infill = g.material("Paving_Compacted_Infill", "827968")
    fissure = g.material("Paving_Filled_Fissure", "716C60")
    stones = [
        g.material("Paving_Greige_01", "938B7C"),
        g.material("Paving_Greige_02", "999082"),
        g.material("Paving_Greige_03", "8D887C"),
        g.material("Paving_Greige_04", "A09683"),
        g.material("Paving_Greige_05", "898679"),
        g.material("Paving_Greige_06", "A19A8B"),
    ]
    # Restrained palette: adjacent pavers mostly share the same greige hue.
    normal_palette = (0, 0, 1, 1, 1, 2, 2, 3, 4, 5)
    repair_palette = (2, 2, 4, 4, 5)

    # The existing earth base is deliberately low. A broad warm joint bed keeps
    # close-set seams and the few missing stones from reading as black holes.
    g.box(g.EARTH, (0, 0, -.23), (110, 110, .22))
    n = 112
    rim = [(16.08 * math.cos(tau * i / n),
            16.08 * math.sin(tau * i / n), -.088) for i in range(n)]
    g.mesh(grout, [(0, 0, -.088)] + rim,
           [(0, 1 + i, 1 + (i + 1) % n) for i in range(n)])

    for lane in g.LANES:
        ax, ay = lane["start"]
        bx, by = lane["end"]
        length = math.hypot(bx - ax, by - ay)
        dx, dy = (bx - ax) / length, (by - ay) / length
        # Orthogonal top face only: base earth already provides the underside.
        w = lane["width"] / 2 + .14
        g.mesh(grout,
               [(ax - dy*w, ay + dx*w, -.088),
                (ax + dy*w, ay - dx*w, -.088),
                (bx + dy*w, by - dx*w, -.088),
                (bx - dy*w, by + dx*w, -.088)], [(0, 1, 2, 3)])

    wear_patches = [
        # Footfall by stalls and thresholds, small and intentionally clustered.
        (9.3, 2.2, 2.2, 1.45, .045),
        (6.4, -8.2, 1.55, 2.2, .051),
        (-10.5, 4.7, 2.0, 1.3, .035),
        (-6.0, -11.0, 1.3, 2.1, .047),
        (1.7, 11.4, 1.4, 2.4, .034),
    ]
    repair_patches = [(2.25, 1.35, 1.12, .70, math.radians(27)),
                      (9.0, -5.8, 1.5, 1.0, math.radians(-23)),
                      (-10.9, 6.0, 1.25, .92, math.radians(42)),
                      (2.1, 12.8, .96, 1.6, math.radians(-12))]
    missing_patches = [(7.8, -3.7, .72, .55),
                       (-12.1, 8.4, .55, .66),
                       (11.7, 5.7, .64, .48)]
    crack_patches = [(1.1,-2.3,1.65,1.0),(-2.5,2.0,1.25,1.5),
                     (7.0,5.5,1.6,1.0),(-9.8,-6.0,1.4,1.3)]

    def envelope(x, y, cx, cy, rx, ry):
        return ((x-cx)/rx)**2 + ((y-cy)/ry)**2

    def wear(x, y):
        r = math.hypot(x, y)
        if r < protected + .35:
            return 0.0
        depth = 0.0
        for cx, cy, rx, ry, amount in wear_patches:
            q = envelope(x, y, cx, cy, rx, ry)
            if q < 1:
                depth = max(depth, amount * (1-q)**2)
        # Wagon traces on the approaches are longitudinal, broad and shallow.
        return depth

    def repair_index(x, y):
        for i, (cx,cy,rx,ry,angle) in enumerate(repair_patches):
            dx,dy=x-cx,y-cy
            ca,sa=math.cos(angle),math.sin(angle)
            if envelope(dx*ca+dy*sa,-dx*sa+dy*ca,0,0,rx,ry) < 1:
                return i
        return -1

    def top_at(x, y, repair=False):
        # The cap is -8 mm even on raised facets beneath feet and benches.
        wave = .0045*math.sin(x*2.3+y*.8)+.0025*math.cos(y*3.1-x*.7)
        return min(-.0085, -.019+wave-wear(x,y)+(.002 if repair else 0))

    def material_for(x, y, repair=False):
        palette = repair_palette if repair else normal_palette
        # Coherent block-sized patina, with only narrow stone-to-stone variation.
        district = .65 * math.sin(x*.19 + .5) + .45 * math.cos(y*.23)
        if repair:
            return stones[palette[rng.randrange(len(palette))]]
        if district > .55:
            return stones[rng.choice((0, 1, 1, 3))]
        if district < -.55:
            return stones[rng.choice((1, 2, 2, 4))]
        return stones[palette[rng.randrange(len(palette))]]

    def crack_line(a, b, width, z):
        dx,dy=b[0]-a[0],b[1]-a[1]
        length=math.hypot(dx,dy)
        if length<.008:return
        nx,ny=-dy/length*width/2,dx/length*width/2
        g.mesh(fissure,[(a[0]+nx,a[1]+ny,z),(b[0]+nx,b[1]+ny,z),
                        (b[0]-nx,b[1]-ny,z),(a[0]-nx,a[1]-ny,z)],
               [(0,3,2,1)])

    def build_paver(ring, top, mat, cracked=False):
        """Hand-cut octagon with a real chamfer and a faceted crown."""
        cx=sum(p[0] for p in ring)/8
        cy=sum(p[1] for p in ring)/8
        bevel=rng.uniform(.020,.035)
        rim_z=top-rng.uniform(.011,.019)
        base=min(rim_z-.025,-.083)
        verts=[(x,y,base) for x,y in ring]
        verts += [(x,y,rim_z) for x,y in ring]
        for x,y in ring:
            vx,vy=cx-x,cy-y
            d=math.hypot(vx,vy)
            verts.append((x+bevel*vx/d,y+bevel*vy/d,
                          top-rng.uniform(0,.003)))
        verts.append((cx,cy,top-rng.uniform(.001,.006)))
        faces=[]
        for level in (0,8):
            faces.extend((level+i,level+(i+1)%8,
                          level+8+(i+1)%8,level+8+i) for i in range(8))
        faces.extend((16+i,16+(i+1)%8,24) for i in range(8))
        g.mesh(mat,verts,faces)
        bounds[0]=min(bounds[0],top)
        bounds[1]=max(bounds[1],top)
        if cx*cx+cy*cy<(protected+.35)**2:
            centre_max[0]=max(centre_max[0],top)
        if cracked:
            span_x=max(x for x,y in ring)-min(x for x,y in ring)
            span_y=max(y for x,y in ring)-min(y for x,y in ring)
            a=(cx-span_x*.28,cy-span_y*.10)
            b=(cx-span_x*.04,cy+span_y*.04)
            c=(cx+span_x*.28,cy+span_y*.15)
            d=(cx+span_x*.04,cy-span_y*.21)
            for start,end in ((a,b),(b,c),(b,d)):
                crack_line(start,end,rng.uniform(.004,.008),top+.0004)
            count["cracked"]+=1

    def add_paver(points, top, mat, chipped=False, cracked=False):
        (x0,y0),(x1,y1)=points
        cuts=[rng.uniform(.011,.024) for _ in range(4)]
        if chipped:cuts[rng.randrange(4)]=rng.uniform(.034,.055)
        j=rng.uniform(-.003,.003)
        ring=[(x0+cuts[0],y0),(x1-cuts[1],y0+j),
              (x1,y0+cuts[1]),(x1,y1-cuts[2]),
              (x1-cuts[2],y1),(x0+cuts[3],y1-j),
              (x0,y1-cuts[3]),(x0,y0+cuts[0])]
        build_paver(ring,top,mat,cracked)

    def add_oriented_paver(cx, cy, tangent, normal, along, across,
                           top, mat, chipped=False, cracked=False):
        tx,ty=tangent
        nx,ny=normal
        a,b=along/2,across/2
        cuts=[rng.uniform(.011,.024) for _ in range(4)]
        if chipped:cuts[rng.randrange(4)]=rng.uniform(.034,.052)
        polygon=[(-a+cuts[0],-b),(a-cuts[1],-b),(a,-b+cuts[1]),
                 (a,b-cuts[2]),(a-cuts[2],b),(-a+cuts[3],b),
                 (-a,b-cuts[3]),(-a,-b+cuts[0])]
        ring=[(cx+tx*u+nx*v,cy+ty*u+ny*v) for u,v in polygon]
        if tx*ny-ty*nx<0:
            ring.reverse()  # Keep visible top facing up in reflected lane bases.
        build_paver(ring,top,mat,cracked)

    # Fine courses drift slightly; patches of repaired masonry run at their own
    # angles, so no uninterrupted parallel grid crosses the whole square.
    row=0
    y0=-radius
    while y0<radius:
        pitch=rng.choice((.238,.252,.266,.279,.292))
        gap=.012
        x0=-radius-.40+(row%2)*.16
        while x0<radius+.4:
            length=rng.choice((.286,.312,.337,.359,.383))
            cx=x0+(length-gap)/2
            warp=.020*math.sin(cx*.42+row*.025)
            cy=y0+(pitch-gap)/2+warp
            if cx*cx+cy*cy<=radius*radius and repair_index(cx,cy)<0:
                top=top_at(cx,cy)
                missing=(math.hypot(cx,cy)>protected+.3 and
                         any(envelope(cx,cy,*p)<.40 for p in missing_patches))
                crack_zone=any(envelope(cx,cy,*p)<1 for p in crack_patches)
                worn_zone=any(envelope(cx,cy,*p[:4])<.85 for p in wear_patches)
                chipped=(crack_zone or worn_zone) and rng.random()<.31
                cracked=(crack_zone and rng.random()<.34) or (worn_zone and rng.random()<.14)
                yy0=y0+warp;yy1=y0+pitch-gap+warp
                if missing:
                    # Level compacted masonry fill; nearby stones carry the damage.
                    g.mesh(infill,[(x0,yy0,top-.009),(x0+length-gap,yy0,top-.009),
                                   (x0+length-gap,yy1,top-.009),(x0,yy1,top-.009)],
                           [(0,1,2,3)])
                    count["missing"]+=1
                    count["flat_infill"]+=1
                else:
                    add_paver(((x0,yy0),(x0+length-gap,yy1)),top,
                              material_for(cx,cy),chipped,cracked)
                    if chipped:count["broken"]+=1
                count["square"]+=1
            x0+=length
        y0+=pitch
        row+=1

    for cx,cy,rx,ry,angle in repair_patches:
        ca,sa=math.cos(angle),math.sin(angle)
        # Underlay at the patch edge prevents dark gaps between differently
        # oriented courses. It is only an old mortar/packed-stone surface.
        corners=[(-rx,-ry),(rx,-ry),(rx,ry),(-rx,ry)]
        bed=[(cx+ca*u-sa*v,cy+sa*u+ca*v,top_at(cx,cy,True)-.018)
             for u,v in corners]
        g.mesh(infill,bed,[(0,1,2,3)])
        v=-ry;row=0
        while v<ry:
            pitch=rng.choice((.227,.244,.258))
            u=-rx+(row%2)*.12
            while u<rx:
                length=rng.choice((.265,.292,.316,.343))
                uc=u+(length-.012)/2;vc=v+(pitch-.012)/2
                if (uc/rx)**2+(vc/ry)**2<.91:
                    x,y=cx+ca*uc-sa*vc,cy+sa*uc+ca*vc
                    # Local u is the course direction; local v is its normal.
                    add_oriented_paver(x,y,(ca,sa),(-sa,ca),
                                       length-.012,pitch-.012,top_at(x,y,True),
                                       material_for(x,y,True),rng.random()<.20,
                                       rng.random()<.10)
                    count["repairs"]+=1
                u+=length
            v+=pitch;row+=1

    # Three approach strips are laid in cross courses, with traffic wear only
    # in their long axis and near the junction with the square.
    for lane in g.LANES:
        ax,ay = lane["start"]
        bx,by = lane["end"]
        total = math.hypot(bx-ax,by-ay)
        dx,dy = (bx-ax)/total,(by-ay)/total
        tx,ty = -dy,dx
        station = 0.0
        row = 0
        while station < total:
            run = rng.choice((.232,.248,.265,.281))
            t = station + run/2
            lx,ly = ax+dx*t,ay+dy*t
            cross = -lane["width"]/2
            first = True
            while cross < lane["width"]/2:
                wide = rng.choice((.280,.308,.334,.363))
                if first and row % 2:
                    wide *= .55
                wide = min(wide, lane["width"]/2-cross)
                if wide < .10:
                    break
                centre_cross = cross + wide/2
                x,y = lx+tx*centre_cross, ly+ty*centre_cross
                if math.hypot(x,y) > radius-.10 and t < total+.1:
                    q = math.sin(t*.24 + .5)
                    depth = .017 + .029*max(0,q)**2
                    if row % 17 in (4,5,6):
                        depth += .010
                    top = -.019-depth+rng.uniform(-.002,.002)
                    material = material_for(x,y)
                    add_oriented_paver(x,y,(tx,ty),(dx,dy),
                                       wide-.012,run-.012,top,material,
                                       rng.random()<.11,rng.random()<.035)
                    count["approaches"] += 1
                cross += wide
                first = False
            station += run
            row += 1

    return {
        "generator": "tools/blender/village_ground.py",
        "squareRadiusMetres": radius,
        "protectedRadiusMetres": protected,
        "stones": count,
        "approaches": [lane["name"] for lane in g.LANES],
        "surfaceTopMetres": {"minimum": round(bounds[0],4),
                             "maximum": round(bounds[1],4),
                             "protectedCentreMax": round(centre_max[0],4)},
        "jointWidthMetres": .012,
        "wearZones": len(wear_patches),
        "repairZones": len(repair_patches),
        "missingZones": len(missing_patches),
        "crackZones": len(crack_patches),
        "reference": "docs/reference-plugin/04-visibilite-chats-et-interactions.md §§1–2,5",
        "behaviorPreserved": "Seated avatar visibility and direct look/click vote selection; ground does not change interaction geometry.",
    }
