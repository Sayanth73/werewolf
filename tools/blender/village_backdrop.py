"""Original continuous countryside behind the village, in metres, Blender Z up.

Plugin reference04 §§1–2,5: public decorative scenery only, no role hints,
colliders or modification of seats/targeting. All distant shapes are editable.
"""
import math
import random


def add_backdrop(g):
    rng=random.Random(2709202614)
    layers=[g.material('Backdrop_Field','65725B'),
            g.material('Backdrop_Ridge','7D9085'),
            g.material('Backdrop_Far','94A6A3')]
    leaves=[g.material('Backdrop_Woodland_%d'%i,c) for i,c in enumerate(
        ['4C6350','60765B','72846A'])]

    def smooth_mesh(mat,verts,faces):
        first=len(g.BATCH.get(mat,([],[]))[1])
        g.mesh(mat,verts,faces)
        g.SMOOTH_FACES.setdefault(mat,[]).extend(range(first,first+len(faces)))

    # Broad overlapping terrain, not a necklace of independent sphere hills.
    ridge_specs=[(53,81,104,13,0.2),(86,113,141,22,1.4),(122,149,174,31,2.7)]
    for layer,(inner,crest,outer,height,phase) in enumerate(ridge_specs):
        verts=[];faces=[];segments=160;rings=9
        for j in range(rings):
            t=j/(rings-1)
            r=inner+(outer-inner)*t
            profile=math.sin(math.pi*t)**1.35
            for i in range(segments):
                a=i*math.tau/segments
                rolling=.70+.18*math.sin(3*a+phase)+.10*math.sin(5*a-phase)+.06*math.cos(9*a+phase)
                rr=r+profile*3*math.sin(4*a+phase)
                z=-.14+height*profile*rolling
                verts.append((math.cos(a)*rr,math.sin(a)*rr,z))
        for j in range(rings-1):
            for i in range(segments):
                n=(i+1)%segments
                faces.append((j*segments+i,(j+1)*segments+i,(j+1)*segments+n,j*segments+n))
        smooth_mesh(layers[layer],verts,faces)

    def canopy(x,y,z,rx,ry,h,mat):
        # Rounded joined silhouettes with just enough facets for the village DA.
        verts=[];faces=[];n=10
        for level,scale in [(0,.50),(.25,.94),(.60,1),(.86,.65)]:
            for i in range(n):
                a=i*math.tau/n
                verts.append((x+math.cos(a)*rx*scale,y+math.sin(a)*ry*scale,z+level*h))
        verts.append((x+.12*rx,y,h+z))
        for j in range(3):
            for i in range(n):faces.append((j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i))
        for i in range(n):faces.append((3*n+i,3*n+(i+1)%n,4*n))
        smooth_mesh(mat,verts,faces)

    # Irregular wooded clumps on the first ridge. No detached lollipop trunks
    # behind alley exits: tree masses overlap and their bases meet the slope.
    trees=0
    for i in range(112):
        a=i*math.tau/112+rng.uniform(-.025,.025)
        if math.sin(a*5+1.2)<-.65:continue
        r=rng.uniform(64,76)
        t=(r-53)/(104-53)
        rolling=.70+.18*math.sin(3*a+.2)+.10*math.sin(5*a-.2)+.06*math.cos(9*a+.2)
        z=-.14+13*math.sin(math.pi*t)**1.35*rolling-.8
        canopy(math.cos(a)*r,math.sin(a)*r,z, rng.uniform(2,3.6),rng.uniform(2,3.5),rng.uniform(4,7),rng.choice(leaves))
        trees+=1
    return dict(version='v14',terrainLayers=3,woodlandCrowns=trees,
                maximumRadiusMetres=174,originalGeometry=True)
