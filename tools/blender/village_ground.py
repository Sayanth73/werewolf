"""Original irregular flagstones, built from shared cells rather than paving rows.

Reference: docs/reference-plugin/04-visibilite-chats-et-interactions.md §§1–2,5.
Decorative geometry only: private visibility, avatar targeting and fixed seats stay
unchanged. The seat/foot ring remains at its old level; the empty outer square
can rise and fall. Actual grass blades grow only outside the occupied ring.
"""
import math
import random
from collections import defaultdict, Counter


def clip(poly, nx, ny, limit):
    """Keep the part of a convex polygon satisfying nx*x+ny*y <= limit."""
    result=[]
    for a,b in zip(poly,poly[1:]+poly[:1]):
        da=a[0]*nx+a[1]*ny-limit;db=b[0]*nx+b[1]*ny-limit
        if da<=1e-9:result.append(a)
        if (da<0) != (db<0):
            t=da/(da-db)
            result.append((a[0]+t*(b[0]-a[0]),a[1]+t*(b[1]-a[1])))
    return result


def inset(poly, distance):
    result=poly[:]
    for a,b in zip(poly,poly[1:]+poly[:1]):
        nx,ny=b[1]-a[1],a[0]-b[0]
        length=math.hypot(nx,ny)
        if length<1e-8:continue
        result=clip(result,nx,ny,nx*a[0]+ny*a[1]-distance*length)
        if len(result)<3:return []
    return result


def area(poly):
    return abs(sum(a[0]*b[1]-b[0]*a[1] for a,b in zip(poly,poly[1:]+poly[:1])))/2


def lane_position(x,y,lane):
    ax,ay=lane['start'];bx,by=lane['end'];dx,dy=bx-ax,by-ay
    length=math.hypot(dx,dy);dx/=length;dy/=length
    along=(x-ax)*dx+(y-ay)*dy
    across=-(x-ax)*dy+(y-ay)*dx
    return along,across,length


def generate_ground(g, seed=2709202611):
    rng=random.Random(seed)
    radius=15.5;protected=4.9
    counts=Counter();side_counts=Counter();max_z=-100;min_z=100;centre_max=-100
    grass_candidates=[]
    grout=g.material('Paving_Warm_Joint','70624E')
    dust=g.material('Paving_Compacted_Infill','806044')
    soil=g.material('Paving_Garden_Earth','615239')
    # Quiet warm grey, with district-scale variation rather than a checkerboard.
    colors=['908B7F','948E80','89877D','969080','88877C','989181']
    stones=[g.material('Paving_Greige_%02d'%(i+1),c) for i,c in enumerate(colors)]
    rounded=[g.material('Paving_Rounded_%02d'%(i+1),c,.94) for i,c in enumerate(colors[:3])]
    repairs=[g.material('Paving_Repair_%02d'%(i+1),c,.96) for i,c in enumerate(['969082','908C80','8C897D'])]
    g.material('Paving_Filled_Fissure','736E62')
    moss=g.material('Paving_Old_Moss','62664C')
    # A lower foundation permits real settlement instead of clamping every dip
    # to the old plane at -12 cm. A continuous surface rejoins the surrounding land.
    g.box(g.EARTH,(0,0,-.63),(110,110,.22))

    # Foot traffic and lost stones are authored around uses, not uniformly salted.
    worn=[(2.0,1.1,1.7,1.05),(-2.9,-.7,1.25,1.0),
          (-9.0,-4.0,2.5,1.5),(8.9,-5.8,2.3,1.2),(1.1,12,1.2,2.7)]
    lost=[(-2.45,-.65,.68,.42),(2.25,1.2,.78,.44),
          (-9.2,-4.3,.9,.6),(9.0,-6.2,.7,.5),(1.15,13.4,.55,.8)]

    def ellipse(x,y,p):
        cx,cy,rx,ry=p
        # A boundary distorted at the stone scale avoids perfect oval repair decals.
        return ((x-cx)/rx)**2+((y-cy)/ry)**2+.17*math.sin(x*7+y*3)*math.sin(y*5-x)

    def wear(x,y):return max(0,max(1-ellipse(x,y,p) for p in worn))

    def smoothstep(a,b,v):
        t=max(0,min(1,(v-a)/(b-a)))
        return t*t*(3-2*t)

    # Routes connect the actual inn, forge, bakery and market approaches. Wear is
    # continuous across groups of stones; it does not randomly dirty every tile.
    routes=[([(7,11.8),(4.6,7),(1.0,5.5),(-5,4.5),(-10.8,-3.6)],.95),
            ([(9.2,-5.8),(6.4,-3.6),(5.3,1.8),(7,11.8)],.85),
            ([(-1.8,-11.8),(-3.8,-7.2),(-6.3,-4.5),(-10.8,-3.6)],.80)]
    repair_zones=[(-5.8,-4.5,1.1,.75),(6.3,2.4,1.0,.7),(.8,10.8,.8,1.3)]
    grass_zones=[(-5.0,3.2,1.35,.9),(-3.1,6.7,1.2,.9),
                 (5.6,3.7,1.1,.8),(4.5,-5.7,1.2,.95),(-5.8,-5.5,1.15,.9)]

    def traffic(x,y):
        result=0
        for route,width in routes:
            for (ax,ay),(bx,by) in zip(route,route[1:]):
                dx,dy=bx-ax,by-ay
                t=max(0,min(1,((x-ax)*dx+(y-ay)*dy)/(dx*dx+dy*dy)))
                d=math.hypot(x-ax-t*dx,y-ay-t*dy)
                result=max(result,1-smoothstep(width*.25,width*1.7,d))
        return result

    def repair(x,y):return max(0,max(1-ellipse(x,y,p) for p in repair_zones))

    def edge_growth(x,y):
        r=math.hypot(x,y)
        patch=max(0,max(1-ellipse(x,y,p) for p in grass_zones))
        return patch*(1-smoothstep(.12,.5,traffic(x,y)))*smoothstep(4.4,4.8,r)

    def settlement(x,y):
        # Broad, continuous settlement: a few centimetres across several stones.
        # Full bench/foot ring and fire keep their existing grade for every 6–12 layout.
        r=math.hypot(x,y)
        outer=smoothstep(4.3,5.5,r)*(1-smoothstep(10.0,12.8,r))
        west=math.exp(-(((x+6.4)/2.7)**2+((y+3.4)/2.2)**2))
        east=math.exp(-(((x-6.0)/2.5)**2+((y-1.2)/3.0)**2))
        inner=smoothstep(1.15,1.40,r)*(1-smoothstep(1.55,1.85,r))
        inner*=math.exp(-(((x-1.35)/1.1)**2+((y-.55)/1.0)**2))
        return min(.94,.92*outer*max(west,east)+.24*inner)

    def original_grade(x,y):
        r=math.hypot(x,y)
        ripple=.004*math.sin(x*.85+y*.41)+.003*math.sin(y*1.3-x*.53)
        subsidence=(.010 if r<protected else .035)*wear(x,y)**2
        return -.025+ripple-subsidence

    def grade_change(x,y):
        # Low broad crowns and worn hollows: 20–30 cm spread over metres, not
        # independent tile jitter. Fade before the fixed props/building foundations.
        r=math.hypot(x,y)
        free=smoothstep(4.35,5.25,r)*(1-smoothstep(7.4,8.2,r))
        hill=.34*math.exp(-(((x+5.7)/1.8)**2+((y-2.9)/2.1)**2))
        hill+=.29*math.exp(-(((x-3.1)/2.0)**2+((y-6.0)/1.7)**2))
        dip=.25*math.exp(-(((x-5.9)/2.0)**2+((y+1.0)/2.4)**2))
        dip+=.21*math.exp(-(((x+5.2)/2.0)**2+((y+4.0)/1.8)**2))
        return free*(hill-dip)-.02*settlement(x,y)

    def terrain(x,y):return original_grade(x,y)+grade_change(x,y)

    def in_domain(x,y,margin=0):
        if x*x+y*y<(radius+margin)**2:return True
        for lane in g.LANES:
            along,across,length=lane_position(x,y,lane)
            if -margin<=along<=length+margin and abs(across)<=lane['width']/2+margin:return True
        return False

    for ix in range(-55,55):
        for iy in range(-55,55):
            # This fills land outside the cobbled domain and lies safely below
            # both the continuous bed and the deepest worn hollows.
            poly=[(ix,iy),(ix+1,iy),(ix+1,iy+1),(ix,iy+1)]
            g.mesh(g.EARTH,[(x,y,min(-.12,terrain(x,y)-.09)) for x,y in poly],[(0,1,2,3)])

    # Continuous low bed follows the same broad depressions as the stones.
    # It fills every seam, so weathering does not create deep black trenches.
    # A finer bed follows the curved grade without spanning over recessed stones.
    pitch=.30
    for ix in range(math.floor(-32/pitch),math.ceil(36/pitch)):
        for iy in range(math.floor(-32/pitch),math.ceil(36/pitch)):
            x,y=ix*pitch,iy*pitch
            if not in_domain(x+pitch/2,y+pitch/2,.7):continue
            poly=[(x,y),(x+pitch,y),(x+pitch,y+pitch),(x,y+pitch)]
            mat=soil if edge_growth(x,y)>.1 else (dust if traffic(x,y)>.2 or wear(x,y)>.4 else grout)
            g.mesh(mat,[(xx,yy,terrain(xx,yy)-.021) for xx,yy in poly],[(0,1,2,3)])

    # Variable-distance blue-noise points. No row index, column or shared course.
    points=[];buckets=defaultdict(list);bucket=.55
    def spacing(x,y):
        field=.5+.25*math.sin(x*.47+y*.33)+.25*math.cos(y*.61-x*.13)
        return .180+.220*field  # Strongly mixed sizes; no common slab calibre.
    for attempt in range(135000):
        x=rng.uniform(-31,36);y=rng.uniform(-31,36)
        if not in_domain(x,y,1.05):continue
        r=spacing(x,y)*rng.uniform(.84,1.16)
        key=(math.floor(x/bucket),math.floor(y/bucket))
        okay=True
        for gx in range(key[0]-1,key[0]+2):
            for gy in range(key[1]-1,key[1]+2):
                for j in buckets[gx,gy]:
                    qx,qy,qr=points[j]
                    if (x-qx)**2+(y-qy)**2<((r+qr)/2)**2:
                        okay=False;break
                if not okay:break
            if not okay:break
        if okay:
            buckets[key].append(len(points));points.append((x,y,r))

    def polygon_for(index):
        x,y,_=points[index];k=(math.floor(x/bucket),math.floor(y/bucket))
        neighbors=[]
        for gx in range(k[0]-3,k[0]+4):
            for gy in range(k[1]-3,k[1]+4):
                for j in buckets[gx,gy]:
                    if j!=index:
                        qx,qy,_=points[j];neighbors.append(((qx-x)**2+(qy-y)**2,qx,qy))
        neighbors.sort()
        poly=[(x-1.4,y-1.4),(x+1.4,y-1.4),(x+1.4,y+1.4),(x-1.4,y+1.4)]
        for _,qx,qy in neighbors[:40]:
            poly=clip(poly,qx-x,qy-y,(qx*qx+qy*qy-x*x-y*y)/2)
            if len(poly)<3:return []
        # Restrict alley outskirts to their reserved ribbon.
        if x*x+y*y>radius*radius:
            for lane in g.LANES:
                along,across,length=lane_position(x,y,lane)
                if 0<=along<=length and abs(across)<=lane['width']/2:
                    ax,ay=lane['start'];bx,by=lane['end'];dx=(bx-ax)/length;dy=(by-ay)/length
                    poly=clip(poly,-dy,dx,-dy*ax+dx*ay+lane['width']/2)
                    poly=clip(poly,dy,-dx,dy*ax-dx*ay+lane['width']/2)
                    poly=clip(poly,dx,dy,dx*bx+dy*by)
                    break
        return poly

    def stone(poly,top,mat,family='old',fill_poly=None):
        nonlocal max_z,min_z,centre_max
        if len(poly)<3 or area(poly)<.002:return
        cx=sum(v[0] for v in poly)/len(poly);cy=sum(v[1] for v in poly)/len(poly)
        # Cut back acute tips; hand-set cobbles have battered corners, not razor shards.
        ring=[]
        for i,p in enumerate(poly):
            prev=poly[i-1];nxt=poly[(i+1)%len(poly)]
            d1=math.dist(p,prev);d2=math.dist(p,nxt)
            cut=rng.uniform(.045,.10) if family=='rounded' else rng.uniform(.005,.035)
            t1=min(.29,cut/max(d1,1e-6));t2=min(.29,cut/max(d2,1e-6))
            a=(p[0]+(prev[0]-p[0])*t1,p[1]+(prev[1]-p[1])*t1)
            b=(p[0]+(nxt[0]-p[0])*t2,p[1]+(nxt[1]-p[1])*t2)
            ring.append(a)
            if family=='rounded':ring.append(((a[0]+2*p[0]+b[0])/4,(a[1]+2*p[1]+b[1])/4))
            ring.append(b)
        battered=[]
        for a,b in zip(ring,ring[1:]+ring[:1]):
            battered.append(a)
            if math.dist(a,b)>.09 and rng.random()<(.13 if family=='rounded' else .34):
                t=rng.uniform(.28,.72)
                mx,my=a[0]+t*(b[0]-a[0]),a[1]+t*(b[1]-a[1])
                d=math.hypot(cx-mx,cy-my);dent=rng.uniform(.012,.042)
                battered.append((mx+(cx-mx)*dent/d,my+(cy-my)*dent/d))
        ring=battered
        n=len(ring)
        tilt=.020 if math.hypot(cx,cy)<4.35 else .065
        sx=rng.uniform(-tilt,tilt);sy=rng.uniform(-tilt,tilt)
        top=min(top,-.012)
        def height(xx,yy):return min(-.006,top+(xx-cx)*sx+(yy-cy)*sy)+grade_change(xx,yy)
        upper=[]
        for xx,yy in ring:
            bevel=rng.uniform(.024,.045) if family=='rounded' else rng.uniform(.004,.015)
            length=math.hypot(cx-xx,cy-yy);k=min(.18,bevel/max(length,1e-6))
            ux,uy=xx+(cx-xx)*k,yy+(cy-yy)*k
            upper.append((ux,uy,height(ux,uy)))
        # The crown follows the broad grade; export triangulates its gentle curvature.
        rim=[(xx,yy,height(xx,yy)-rng.uniform(.0015,.0035)) for xx,yy in ring]
        base=[(xx,yy,min(terrain(xx,yy)-.024,rim[i][2]-.005)) for i,(xx,yy) in enumerate(ring)]
        verts=base+rim+upper
        faces=[tuple(range(2*n,3*n))]
        for level in (0,n):
            faces.extend((level+i,level+(i+1)%n,level+n+(i+1)%n,level+n+i) for i in range(n))
        g.mesh(mat,verts,faces)
        # Soil occupies the real joint footprint. Its height rises in footpaths
        # and falls elsewhere; no painted disc or identical outline on each tile.
        if fill_poly:
            f=traffic(cx,cy)
            cover=.010-.006*f+.002*math.sin(cx*2.1+cy*.8)
            g.mesh(dust if f>.28 else grout,
                   [(xx,yy,height(xx,yy)-cover) for xx,yy in fill_poly],
                   [tuple(range(len(fill_poly)))])
            counts['earthIntegrated']+=1
        counts[family]+=1
        for xx,yy,zz in upper:
            max_z=max(max_z,zz);min_z=min(min_z,zz)
            if xx*xx+yy*yy<=4.35*4.35:centre_max=max(centre_max,zz)
        counts['stones']+=1

    for i,(x,y,_) in enumerate(points):
        if not in_domain(x,y):continue
        poly=polygon_for(i)
        if len(poly)<3:continue
        side_counts[len(poly)]+=1
        w=wear(x,y);flow=traffic(x,y);fix=repair(x,y)
        growth=edge_growth(x,y)
        lost_here=any(ellipse(x,y,p)<.63 for p in lost)
        # Repeated use exposes connected strips of earth, with surviving stones
        # embedded at the ragged edges. Quiet pockets have broken paving and grass.
        path_wear=smoothstep(.48,.87,flow)*(.81+.12*math.sin(x*1.8+y*.7))
        loss=max(.70 if lost_here else 0,path_wear,min(.98,growth*1.8))
        if rng.random()<loss:
            earth=soil if growth>.15 else dust
            g.mesh(earth,[(xx,yy,terrain(xx,yy)-.011) for xx,yy in poly],[tuple(range(len(poly)))])
            if growth>.18:
                grass_candidates.append((x,y,terrain(x,y)-.010,growth))
            counts['missing']+=1;continue
        footprint=poly[:]
        joint=rng.uniform(.009,.024)+.032*flow
        poly=inset(poly,joint)
        if len(poly)<3:continue
        broad=math.sin(x*.33+y*.15)+math.cos(y*.37-x*.12)
        palette=(0,1,1,3,5) if broad>.7 else (0,0,1,2,4)
        family='repair' if fix>.12 else ('rounded' if flow>.24 or rng.random()<.20 else 'old')
        mat=rng.choice(repairs) if family=='repair' else (rng.choice(rounded) if family=='rounded' else stones[rng.choice(palette)])
        top=original_grade(x,y)+rng.uniform(-.003,.003)
        if 4.6<math.hypot(x,y)<8.1:
            top+=rng.uniform(-.012,.022)*(1-.65*flow)
        if area(poly)>.045 and rng.random()<(.90 if family=='repair' else (.24 if family=='old' else .055)):
            # A real split follows an arbitrary direction through the stone, not a drawn glyph.
            a=rng.random()*math.tau;nx,ny=math.cos(a),math.sin(a);limit=nx*x+ny*y
            p=clip(poly,nx,ny,limit-.007)
            q=clip(poly,-nx,-ny,-limit-.007)
            if len(p)>=3 and len(q)>=3 and min(area(p),area(q))>.007:
                # Repaired districts contain smaller angular infill, unlike the
                # larger smooth stones of the well-trodden paths.
                fp=clip(footprint,nx,ny,limit)
                fq=clip(footprint,-nx,-ny,-limit)
                stone(p,top,mat,family,fp);stone(q,top-rng.uniform(.001,.004),mat,family,fq)
                counts['split']+=1;continue
        stone(poly,top,mat,family,footprint)
        # A few compact moss islands live at the quiet outer edge, never a grass carpet.
        if edge_growth(x,y)>.3 and math.sin(x*.8+y*.4)>.55 and rng.random()<.14:
            for a,b in zip(poly,poly[1:]+poly[:1]):
                if rng.random()>.2:continue
                mx,my=(a[0]+b[0])/2,(a[1]+b[1])/2
                g.mesh(moss,[(xx,yy,top-.002+grade_change(xx,yy)) for xx,yy in
                             ((mx-.065,my),(mx+.08,my-.040),(mx+.06,my+.050))],[(0,1,2)])
                counts['moss']+=1

    from village_grass import create_grass_materials, add_grass_tuft
    grass_materials=create_grass_materials(g)
    grass_rng=random.Random(seed+1200)
    for x,y,z,growth in grass_candidates:
        if grass_rng.random()>.85:continue
        counts['grassBlades']+=add_grass_tuft(g,grass_rng,x,y,z,
            scale=grass_rng.uniform(1.15,1.65),materials=grass_materials)
        counts['grassTufts']+=1
        if growth>.28:
            xx=x+grass_rng.uniform(-.075,.075);yy=y+grass_rng.uniform(-.075,.075)
            counts['grassBlades']+=add_grass_tuft(g,grass_rng,xx,yy,terrain(xx,yy)-.013,
                scale=grass_rng.uniform(.85,1.25),materials=grass_materials)
            counts['grassTufts']+=1
    assert centre_max<=0,(max_z,centre_max)
    assert counts['stones']>3000,counts
    return dict(generator='tools/blender/village_ground.py',seed=seed,placement='shared irregular cells from variable-distance blue-noise seeds; no courses',
                squareRadiusMetres=radius,protectedRadiusMetres=4.35,counts=dict(counts),
                cellSides=dict(side_counts),surfaceTopMetres=dict(minimum=round(min_z,5),maximum=round(max_z,5),protectedCentreMax=round(centre_max,5)),
                wearZones=len(worn),missingZones=len(lost),jointInsetMetres=[.009,.056],
                designVersion='v13',trafficRoutes=routes,repairZones=repair_zones,grassZones=grass_zones,
                relief=dict(version='v13-visible-grade',broadDepressions=2,broadCrowns=2,
                            stableSupportRingMetres=[0,4.35],fixedOuterPropsFromRadiusMetres=8.2,
                            description='Metre-scale crowns and worn hollows outside the occupied seat ring'),
                reference='docs/reference-plugin/04-visibilite-chats-et-interactions.md §§1–2,5',
                behaviorPreserved='Fixed seats, avatar visibility and direct look/click selection. No interaction colliders or role cues.')
