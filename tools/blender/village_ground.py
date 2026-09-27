"""Original irregular flagstones, built from shared cells rather than paving rows.

Reference: docs/reference-plugin/04-visibilite-chats-et-interactions.md §§1–2,5.
Decorative geometry only: private visibility, avatar targeting and fixed seats stay
unchanged. Every surface, including the worn central stones, remains below z=0.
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
    grout=g.material('Paving_Warm_Joint','817969')
    dust=g.material('Paving_Compacted_Infill','867C68')
    # Quiet warm grey, with district-scale variation rather than a checkerboard.
    colors=['918B7E','999181','8B897C','9D9583','858578','A39A87']
    stones=[g.material('Paving_Greige_%02d'%(i+1),c) for i,c in enumerate(colors)]
    patina={m:g.material('Paving_Patina_%02d'%(i+1),
                        ''.join('%02X'%min(255,int(c[j:j+2],16)+8) for j in (0,2,4)))
            for i,(m,c) in enumerate(zip(stones,colors))}
    g.material('Paving_Filled_Fissure','736E62')
    moss=g.material('Paving_Old_Moss','62664C')
    g.box(g.EARTH,(0,0,-.23),(110,110,.22))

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
        baseline=original_grade(x,y)
        # Lowest stone centre stays above -.088: the bed/base remain above earth (-.12).
        return -(baseline+.088)*settlement(x,y)

    def terrain(x,y):return original_grade(x,y)+grade_change(x,y)

    def in_domain(x,y,margin=0):
        if x*x+y*y<(radius+margin)**2:return True
        for lane in g.LANES:
            along,across,length=lane_position(x,y,lane)
            if -margin<=along<=length+margin and abs(across)<=lane['width']/2+margin:return True
        return False

    # Continuous low bed follows the same broad depressions as the stones.
    # It fills every seam, so weathering does not create deep black trenches.
    # A finer bed follows the curved grade without spanning over recessed stones.
    pitch=.30
    for ix in range(math.floor(-32/pitch),math.ceil(36/pitch)):
        for iy in range(math.floor(-32/pitch),math.ceil(36/pitch)):
            x,y=ix*pitch,iy*pitch
            if not in_domain(x+pitch/2,y+pitch/2,.7):continue
            poly=[(x,y),(x+pitch,y),(x+pitch,y+pitch),(x,y+pitch)]
            mat=dust if wear(x,y)>.4 else grout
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

    def stone(poly,top,mat):
        nonlocal max_z,min_z,centre_max
        if len(poly)<3 or area(poly)<.002:return
        cx=sum(v[0] for v in poly)/len(poly);cy=sum(v[1] for v in poly)/len(poly)
        # Cut back acute tips; hand-set cobbles have battered corners, not razor shards.
        ring=[]
        for i,p in enumerate(poly):
            prev=poly[i-1];nxt=poly[(i+1)%len(poly)]
            d1=math.dist(p,prev);d2=math.dist(p,nxt)
            cut=rng.uniform(.005,.064)
            t1=min(.29,cut/max(d1,1e-6));t2=min(.29,cut/max(d2,1e-6))
            ring.extend([(p[0]+(prev[0]-p[0])*t1,p[1]+(prev[1]-p[1])*t1),
                         (p[0]+(nxt[0]-p[0])*t2,p[1]+(nxt[1]-p[1])*t2)])
        battered=[]
        for a,b in zip(ring,ring[1:]+ring[:1]):
            battered.append(a)
            if math.dist(a,b)>.09 and rng.random()<.5:
                t=rng.uniform(.28,.72)
                mx,my=a[0]+t*(b[0]-a[0]),a[1]+t*(b[1]-a[1])
                d=math.hypot(cx-mx,cy-my);dent=rng.uniform(.007,.025)
                battered.append((mx+(cx-mx)*dent/d,my+(cy-my)*dent/d))
        ring=battered
        n=len(ring)
        sx=rng.uniform(-.014,.014);sy=rng.uniform(-.014,.014)
        top=min(top,-.012)
        upper=[]
        for xx,yy in ring:
            bevel=rng.uniform(.004,.023)
            length=math.hypot(cx-xx,cy-yy);k=min(.18,bevel/max(length,1e-6))
            ux,uy=xx+(cx-xx)*k,yy+(cy-yy)*k
            upper.append((ux,uy,min(-.006,top+(ux-cx)*sx+(uy-cy)*sy)+grade_change(ux,uy)))
        # The crown follows the broad grade; export triangulates its gentle curvature.
        rim=[(xx,yy,upper[i][2]-rng.uniform(.004,.008)) for i,(xx,yy) in enumerate(ring)]
        base=[(xx,yy,min(terrain(xx,yy)-.024,rim[i][2]-.005)) for i,(xx,yy) in enumerate(ring)]
        verts=base+rim+upper
        faces=[tuple(range(2*n,3*n))]
        for level in (0,n):
            faces.extend((level+i,level+(i+1)%n,level+n+(i+1)%n,level+n+i) for i in range(n))
        g.mesh(mat,verts,faces)
        # Subtle broad abrasion, only in the footfall districts. The irregular
        # inset uses each stone's own contour instead of a repeated crack glyph.
        if wear(cx,cy)>.2 and rng.random()<.48:
            scale=rng.uniform(.34,.62)
            patch=[]
            for xx,yy,_ in upper:
                k=scale*rng.uniform(.70,1.05)
                px,py=cx+(xx-cx)*k,cy+(yy-cy)*k
                patch.append((px,py,min(-.005,top+(px-cx)*sx+(py-cy)*sy+.00015)+grade_change(px,py)))
            g.mesh(patina[mat],patch,[tuple(range(len(patch)))])
            counts['abraded']+=1
        for xx,yy,zz in upper:
            max_z=max(max_z,zz);min_z=min(min_z,zz)
            if xx*xx+yy*yy<=protected*protected:centre_max=max(centre_max,zz)
        counts['stones']+=1

    for i,(x,y,_) in enumerate(points):
        if not in_domain(x,y):continue
        poly=polygon_for(i)
        if len(poly)<3:continue
        side_counts[len(poly)]+=1
        w=wear(x,y)
        lost_here=any(ellipse(x,y,p)<.63 for p in lost)
        if lost_here and rng.random()<.7:
            # Exposed compacted ground joins the existing grout at the same level.
            g.mesh(dust,[(xx,yy,terrain(xx,yy)-.011) for xx,yy in poly],[tuple(range(len(poly)))])
            counts['missing']+=1;continue
        joint=rng.uniform(.007,.021)+(.014*w if rng.random()<.55 else 0)
        poly=inset(poly,joint)
        if len(poly)<3:continue
        broad=math.sin(x*.33+y*.15)+math.cos(y*.37-x*.12)
        palette=(0,1,1,3,5) if broad>.7 else (0,0,1,2,4)
        mat=stones[rng.choice(palette)]
        if w>.6 and rng.random()<.34:mat=stones[rng.choice((1,2,3))]
        top=original_grade(x,y)+rng.uniform(-.003,.003)
        if area(poly)>.045 and rng.random()<(.54 if w>.23 else .17):
            # A real split follows an arbitrary direction through the stone, not a drawn glyph.
            a=rng.random()*math.tau;nx,ny=math.cos(a),math.sin(a);limit=nx*x+ny*y
            p=clip(poly,nx,ny,limit-.007)
            q=clip(poly,-nx,-ny,-limit-.007)
            if len(p)>=3 and len(q)>=3 and min(area(p),area(q))>.007:
                stone(p,top,mat);stone(q,top-rng.uniform(.002,.008),rng.choice(stones) if rng.random()<.35 else mat)
                counts['split']+=1;continue
        stone(poly,top,mat)
        # A few compact moss islands live at the quiet outer edge, never a grass carpet.
        if math.hypot(x,y)>10 and w<.1 and math.sin(x*.8+y*.4)>.8 and rng.random()<.04:
            for a,b in zip(poly,poly[1:]+poly[:1]):
                if rng.random()>.2:continue
                mx,my=(a[0]+b[0])/2,(a[1]+b[1])/2
                g.mesh(moss,[(xx,yy,top-.012+grade_change(xx,yy)) for xx,yy in
                             ((mx-.025,my),(mx+.03,my-.025),(mx+.035,my+.025))],[(0,1,2)])
                counts['moss']+=1

    assert max_z<=0 and centre_max<=0,(max_z,centre_max)
    assert counts['stones']>3000,counts
    return dict(generator='tools/blender/village_ground.py',seed=seed,placement='shared irregular cells from variable-distance blue-noise seeds; no courses',
                squareRadiusMetres=radius,protectedRadiusMetres=protected,counts=dict(counts),
                cellSides=dict(side_counts),surfaceTopMetres=dict(minimum=round(min_z,5),maximum=round(max_z,5),protectedCentreMax=round(centre_max,5)),
                wearZones=len(worn),missingZones=len(lost),jointInsetMetres=[.007,.035],
                relief=dict(version='v10',broadDepressions=2,innerDepressions=1,
                            stableSupportRingMetres=[1.85,4.3],fireSupportRadiusMetres=1.15,
                            description='Continuous shallow settlement with stone crowns following the local slope'),
                reference='docs/reference-plugin/04-visibilite-chats-et-interactions.md §§1–2,5',
                behaviorPreserved='Fixed seats, avatar visibility and direct look/click selection. No interaction colliders or role cues.')
