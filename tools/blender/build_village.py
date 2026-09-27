"""Original, editable medieval exterior. Run in isolated Blender --background --disable-autoexec."""
import bpy
import math
import random
import json
import hashlib
import sys
import argparse
from types import SimpleNamespace
from pathlib import Path
from mathutils import Vector, Matrix

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Unity/Assets/Art/Exports/Village'
SOURCES = ROOT / 'art/blender/phase01'
REPORT = ROOT / 'artifacts/art'
RNG = random.Random(27092026)
PALETTE = {}
BATCH = {}
SMOOTH_FACES = {}


def material(name, color, roughness=.88, emission=0):
    rgb = tuple(int(color[i:i+2], 16) / 255 for i in (0, 2, 4))
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*rgb, 1)
    m.use_nodes = True
    p = m.node_tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value = (*rgb, 1)
    p.inputs['Roughness'].default_value = roughness
    p.inputs['Emission Color'].default_value = (*rgb, 1)
    p.inputs['Emission Strength'].default_value = emission
    PALETTE[name] = dict(name=name, baseColor='#'+color, roughness=roughness,
                         metallic=0, emissionColor='#'+color, emissionStrength=emission)
    return name


STONE = [material('Stone_%02d' % i, c) for i, c in enumerate(['73736C','827C70','686F70','8C8475','626663','93897C'])]
PLASTER = [material('Plaster_%02d' % i,c) for i,c in enumerate(['D5C5A3','CBBDA0','B8B5A2','CEB195','BEC5B3'])]
SLATE = [material('Slate_%02d' % i,c) for i,c in enumerate(['394752','43525C','53616A','35414C','5F6B70'])]
RUST = [material('Clay_%02d' % i,c) for i,c in enumerate(['854E3B','925842','A5684C'])]
WOOD = material('Timber_Walnut','4D3424')
EDGE = material('Timber_Worn','705035')
BOARD = material('Oak_Boards','83613F')
DARK = material('Recess_Shadow','171D22')
GLASS = material('Window_Amber','E2AB56',.55,.32)
IRON = material('Forged_Iron','303536',.48)
EARTH = material('Earth','45483C')
MOSS = material('Moss','525C37')
LEAF = [material('Leaves_%02d'%i,c) for i,c in enumerate(['3D5030','55623A','687044'])]
CLOTH = material('Awning_Olive','687351')
CREAM = material('Awning_Linen','D6C5A0')
RED = material('Awning_Madder','934D3D')
BLUE = material('Paint_Woad','506C79')
BREAD = material('Bread_Crust','BE884B')
APPLE = material('Apples','A6533C')
GREEN = material('Cabbages','7A8452')
HILLS = [material('Hill_%s'%i,c) for i,c in enumerate(['526253','65716A','7B8580'])]
OCCUPIED = []
TREE_AUDIT = []
WALLS = []
JOINTS = []
OBSTACLES = []
PARCELS = {}
GROUND_REPORT = {}
LANES = [dict(name='Ruelle du nord',start=(.45,12),end=(.45,35),width=2.4),
         dict(name='Ruelle du marché',start=(11,.75),end=(35,.75),width=2.4),
         dict(name='Passage des artisans',start=(-10.5,-11.4),end=(-29,-29.9),width=2.0)]


def mesh(mat, verts, faces):
    v, f = BATCH.setdefault(mat, ([], []))
    offset = len(v)
    v.extend(tuple(x) for x in verts)
    f.extend(tuple(offset+i for i in face) for face in faces)


def box(mat, center, size, rotation=None):
    c = Vector(center)
    verts = [Vector((x*size[0]/2,y*size[1]/2,z*size[2]/2)) for x,y,z in
             [(-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),(-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1)]]
    if rotation is not None: verts = [rotation @ v for v in verts]
    mesh(mat, [v+c for v in verts], [(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)])


def beam(mat, start, end, thickness=.14, depth=None):
    a,b = Vector(start),Vector(end)
    box(mat,(a+b)/2,(thickness,depth or thickness,(b-a).length),
        (b-a).to_track_quat('Z','Y').to_matrix())


def stone(x,y,z,sx,sy,mat):
    angle = RNG.uniform(-.13,.13)
    corners = [(-.48,-.37),(-.32,-.5),(.37,-.48),(.5,-.28),(.48,.38),(.29,.5),(-.38,.47),(-.5,.28)]
    verts=[]
    for scale,height in [(1,z-.11),(1,z-.025),(.94,z)]:
        for px,py in corners:
            xx,yy=px*sx*scale,py*sy*scale
            verts.append((x+xx*math.cos(angle)-yy*math.sin(angle),y+xx*math.sin(angle)+yy*math.cos(angle),height))
    faces=[tuple(range(16,24)),tuple(reversed(range(8)))]
    for level in (0,8):
        faces.extend((level+i,level+(i+1)%8,level+8+(i+1)%8,level+8+i) for i in range(8))
    mesh(mat,verts,faces)


def barrel(x,y,z,scale=1):
    OBSTACLES.append(dict(name='Tonneau',x=x,y=y,w=.80*scale,d=.80*scale,angle=0))
    n=12; verts=[]
    for h,r in [(0,.29),(.1,.34),(.43,.39),(.8,.34),(.88,.29)]:
        verts.extend((x+math.cos(i*2*math.pi/n)*r*scale,y+math.sin(i*2*math.pi/n)*r*scale,z+h*scale) for i in range(n))
    faces=[tuple(reversed(range(n))),tuple(range(4*n,5*n))]
    faces.extend((j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i) for j in range(4) for i in range(n))
    mesh(BOARD,verts,faces)
    for h,r in [(.13,.35),(.7,.355)]:
        for i in range(n):
            a=i*2*math.pi/n;b=(i+1)*2*math.pi/n
            beam(IRON,(x+math.cos(a)*r*scale,y+math.sin(a)*r*scale,z+h*scale),
                 (x+math.cos(b)*r*scale,y+math.sin(b)*r*scale,z+h*scale),.045*scale)


def foliage(x,y,z,radius):
    # Faceted organic clusters from editable icospheres, never an image billboard.
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=radius,location=(x,y,z))
    obj=bpy.context.object
    for vertex in obj.data.vertices: vertex.co *= RNG.uniform(.89,1.10)
    mat=RNG.choice(LEAF)
    mesh(mat,[obj.matrix_world@v.co for v in obj.data.vertices],[tuple(p.vertices) for p in obj.data.polygons])
    bpy.data.objects.remove(obj,do_unlink=True)


def house(cx,cy,w,d,h,rotation,style=0,inn=False):
    rot=Matrix.Rotation(rotation,3,'Z')
    def p(x,y,z): return rot@Vector((x,y,z))+Vector((cx,cy,0))
    def b(mat,c,s): box(mat,p(*c),s,rot)
    def line(a,z,t=.15,mat=WOOD): beam(mat,p(*a),p(*z),t)
    plaster=PLASTER[style%len(PLASTER)]
    b(plaster,(0,0,h/2),(w,d,h))
    # Recessed irregular stone plinth with four courses and corner blocks.
    for side in (-1,1):
        for row in range(3):
            for j in range(int(w/.6)+1):
                x=-w/2+(j+.5)*w/(int(w/.6)+1)
                b(RNG.choice(STONE),(x,side*(d/2+.025),.14+row*.25),(w/(int(w/.6)+1)-.025,.16,.23))
    ridge=h+w*.64
    verts=[p(-w/2,-d/2,h),p(w/2,-d/2,h),p(0,-d/2,ridge),p(-w/2,d/2,h),p(w/2,d/2,h),p(0,d/2,ridge)]
    mesh(plaster,verts,[(0,1,2),(5,4,3),(0,3,4,1),(1,4,5,2),(2,5,3,0)])
    # Timber skeleton and expressive diagonals; all four sides have depth.
    for side in (-1,1):
        y=side*(d/2+.1)
        for z in (.78,h*.53,h): line((-w/2-.1,y,z),(w/2+.1,y,z),.20)
        for x in (-w/2,0,w/2): line((x,y,.7),(x,y,h),.19)
        line((-w/2,y,h),(0,y,ridge+.06),.19)
        line((w/2,y,h),(0,y,ridge+.06),.19)
        line((0,y,h),(0,y,ridge),.15)
        for x in (-w*.36,w*.36): line((x,y,h+.1),(0,y,ridge-.12),.13)
        for side_x in (-1,1):
            line((side_x*w*.48,y,h*.55),(side_x*w*.30,y,h*.90),.13)
        for floor in (1.55,h*.74):
            for x in (-w*.27,w*.27):
                b(DARK,(x,y*1.015,floor),(.88,.12,1.12))
                b(GLASS,(x,y*1.025,floor),(.67,.14,.94))
                line((x-.46,y*1.055,floor-.6),(x+.46,y*1.055,floor-.6),.13,mat=EDGE)
                for dx in (-.39,0,.39): line((x+dx,y*1.055,floor-.49),(x+dx,y*1.055,floor+.49),.065,mat=EDGE)
                line((x-.42,y*1.055,floor),(x+.42,y*1.055,floor),.06,mat=EDGE)
                for dx in (-.67,.67):
                    b(EDGE,(x+dx,y*1.07,floor),(.32,.11,1.08))
                    for zz in (-.32,.32): b(IRON,(x+dx,y*1.09,floor+zz),(.31,.06,.045))
    for side in (-1,1):
        x=side*(w/2+.1)
        for y in (-d/2,0,d/2): line((x,y,.72),(x,y,h),.19)
        for z in (.76,h*.53,h): line((x,-d/2,z),(x,d/2,z),.20)
        line((x,-d*.46,h*.55),(x,-d*.05,h*.93),.14)
        line((x,d*.46,h*.55),(x,d*.05,h*.93),.14)
    # Roof boards + staggered individual tiles, thick eaves and projecting rafters.
    rise=w*.64+.16; run=w/2+.42; length=math.hypot(rise,run)
    slope=math.atan2(rise,run)
    tiles=RUST if style%4==1 else SLATE
    for side in (-1,1):
        r=rot@Matrix.Rotation(side*slope,3,'Y')
        box(RNG.choice(tiles),p(side*run/2,0,h+rise/2), (length,d+.9,.14),r)
        rows=max(6,int(length/.38)); cols=max(7,int((d+.9)/.47))
        for row in range(rows):
            t=(row+.5)/rows
            x=side*(run*(1-t)); z=h+rise*t+.11
            for col in range(cols):
                y=-(d+.85)/2+(col+.5)*(d+.85)/cols + (.08 if row%2 else 0)
                box(RNG.choice(tiles),p(x,y,z), (length/rows*1.14,(d+.85)/cols-.025,.075),r)
        for y in (-d/2-.44,d/2+.44): line((side*run,y,h-.08),(0,y,h+rise+.03),.20,mat=EDGE)
        for j in range(8):
            y=-d/2+j*d/7
            line((side*w*.40,y,h-.18),(side*(run+.06),y,h-.18),.15)
    line((0,-d/2-.5,h+rise+.10),(0,d/2+.5,h+rise+.10),.22,mat=EDGE)
    # Door, lintel, oak boards, handle and two worn steps.
    front=-d/2-.19
    b(DARK,(0,front,1.03),(1.20,.18,2.08))
    for j in range(6): b(BOARD,(-.48+j*.192,front-.07,1.04),(.18,.16,1.94))
    for z in (.43,1.63): b(IRON,(0,front-.17,z),(.94,.055,.075))
    b(IRON,(.34,front-.21,1.05),(.08,.12,.12))
    for x in (-.64,.64): line((x,front-.1,0),(x,front-.1,2.22),.20)
    line((-.75,front-.1,2.22),(.75,front-.1,2.22),.23)
    b(RNG.choice(STONE),(0,front-.35,.07),(1.8,.8,.14))
    b(RNG.choice(STONE),(0,front-.10,.16),(1.55,.45,.18))
    chimney_x=-w*.22
    b(STONE[1],(chimney_x,d*.23,ridge-.30),(.66,.66,2))
    b(STONE[3],(chimney_x,d*.23,ridge+.74),(.84,.84,.17))
    if inn:
        # Larger inn: striped canvas, porch posts, balcony, hanging pictorial tankard sign.
        for x in (-w*.42,w*.42): line((x,front-1.5,.12),(x,front-1.5,2.9),.18)
        for i in range(12):
            b(CLOTH if i%2 else CREAM,(-w*.44+(i+.5)*w*.88/12,front-.72,2.8),(w*.88/12,1.65,.09))
        line((-w*.47,front-1.56,2.72),(w*.47,front-1.56,2.72),.17,mat=EDGE)
        b(BOARD,(0,front-.35,h*.52),(w*.88,.9,.18))
        for j in range(13): line((-w*.42+j*w*.84/12,front-.82,h*.52),(-w*.42+j*w*.84/12,front-.82,h*.52+.75),.08)
        line((-w*.46,front-.82,h*.52+.78),(w*.46,front-.82,h*.52+.78),.13)
        line((w*.42,front,3.65),(w*.42,front-1.6,3.65),.1,mat=IRON)
        b(EDGE,(w*.42,front-1.50,3.1),(.12,.85,.90))
        b(CREAM,(w*.42+.075,front-1.5,3.10),(.035,.45,.52))
        b(IRON,(w*.42+.10,front-1.2,3.10),(.055,.15,.36))
    for side in (-1,1):
        pos=p(side*w*.42,front-.75,0)
        barrel(pos.x,pos.y,pos.z,.85 if not inn else 1.05)
        q=p(side*w*.48,front-.04,2.45)
        box(IRON,q,(.27,.27,.45),rot)
        box(GLASS,q,(.21,.29,.31),rot)


class Site:
    """Local building coordinates, with conservative roof/porch footprints for planting."""
    def __init__(self, name, x, y, degrees=0, party=False):
        self.name, self.x, self.y = name, x, y
        self.rot = Matrix.Rotation(math.radians(degrees), 3, 'Z')
        self.party=party
    def p(self, x, y, z=0):
        parcel=PARCELS.get(self.name)
        if parcel:
            # Each property's facade remains planar, but consecutive frontages bend.
            # Neighbours share the same side-wall mapping instead of rotating apart.
            u=x/parcel['width']+.5
            front=parcel['front'][0]*(1-u)+parcel['front'][1]*u
            depth=parcel['depth'][0]*(1-u)+parcel['depth'][1]*u
            x,y=x+parcel['shear']*y, y+front+(y/5.5+.5)*depth
        return self.rot @ Vector((x,y,z)) + Vector((self.x,self.y,0))
    def box(self, mat, c, size):
        verts=[self.p(c[0]+x*size[0]/2,c[1]+y*size[1]/2,c[2]+z*size[2]/2)
               for x,y,z in [(-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),
                             (-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1)]]
        mesh(mat,verts,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)])
    def line(self, a, b, t=.14, mat=WOOD): beam(mat,self.p(*a),self.p(*b),t)
    def volume(self, x,y,w,d,margin=.6):
        c=self.p(x,y)
        OCCUPIED.append(dict(name=self.name, x=c.x,y=c.y,w=w+margin*2,d=d+margin*2,
                             corners=self.corners(x,y,w+margin*2,d+margin*2),
                             angle=math.atan2(self.rot[1][0],self.rot[0][0])))
    def corners(self,x,y,w,d):
        return [list(self.p(x+xx*w/2,y+yy*d/2))[:2] for xx,yy in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    def obstacle(self,x,y,w,d,label):
        c=self.p(x,y)
        OBSTACLES.append(dict(name=self.name+' '+label,x=c.x,y=c.y,w=w,d=d,
                              corners=self.corners(x,y,w,d),
                              angle=math.atan2(self.rot[1][0],self.rot[0][0])))
    def rounded(self,mat,c,size,subdivisions=2):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=subdivisions,radius=1)
        obj=bpy.context.object
        start=len(BATCH.get(mat,([],[]))[1])
        mesh(mat,[self.p(*(v.co[i]*size[i]+c[i] for i in range(3))) for v in obj.data.vertices],
             [tuple(p.vertices) for p in obj.data.polygons])
        SMOOTH_FACES.setdefault(mat,[]).extend(range(start,start+len(obj.data.polygons)))
        bpy.data.objects.remove(obj,do_unlink=True)
    def barrel(self,x,y,z=0,s=1):
        p=self.p(x,y,z);barrel(*p,s)


def tiled_roof(s,x,y,w,d,z,rise,hip=False,clay=False):
    """Long transverse ridges and hipped roofs break the repeated front gable."""
    tiles=RUST if clay else SLATE
    run=d/2+.42; half=w/2+(.015 if s.party else .45)
    for side in (-1,1):
        ridge=half-run if hip else half
        backing=[s.p(x-half,y+side*run,z-.035),s.p(x+half,y+side*run,z-.035),
                 s.p(x+ridge,y,z+rise-.035),s.p(x-ridge,y,z+rise-.035)]
        if side>0:backing.reverse()
        mesh(tiles[0],backing,[(0,1,2,3)])
        rows=max(4,int(math.hypot(run,rise)/.40))
        for row in range(rows):
            lo=row/rows; hi=(row+1.10)/rows
            loz=z+rise*lo; hiz=z+rise*hi
            left=-half+(run*lo if hip else 0)
            right=half-(run*lo if hip else 0)
            cols=max(1,round((right-left)/.45))
            for col in range(cols):
                a=left+(right-left)*col/cols+.008
                b=left+(right-left)*(col+1)/cols-.008
                shrink=run*(hi-lo) if hip else 0
                aa=a+shrink*(1-2*col/cols);bb=b+shrink*(1-2*(col+1)/cols)
                v=[s.p(x+a,y+side*run*(1-lo),loz),s.p(x+b,y+side*run*(1-lo),loz),
                   s.p(x+bb,y+side*run*(1-hi),hiz),s.p(x+aa,y+side*run*(1-hi),hiz)]
                # Thin slabs give visible shingle edges, with consistent outward winding.
                if side>0:v.reverse()
                verts=v+[v0-Vector((0,0,.065)) for v0 in v]
                mesh(RNG.choice(tiles),verts,[(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)])
        s.line((x-half,y+side*run,z-.08),(x+half,y+side*run,z-.08),.20,EDGE)
    ridgehalf=half-run if hip else half
    s.line((x-ridgehalf,y,z+rise+.04),(x+ridgehalf,y,z+rise+.04),.19,EDGE)
    for side in (-1,1):
        if hip:
            mesh(RNG.choice(tiles),[s.p(x+side*half,y-run,z),s.p(x+side*half,y+run,z),s.p(x+side*ridgehalf,y,z+rise)],[(0,1,2) if side>0 else (2,1,0)])
        else:
            mesh(PLASTER[1],[s.p(x+side*w/2,y-d/2,z),s.p(x+side*w/2,y+d/2,z),s.p(x+side*w/2,y,z+rise)],[(0,1,2) if side>0 else (2,1,0)])
        for sign in (-1,1):s.line((x+side*half,y+sign*run,z),(x+side*ridgehalf,y,z+rise),.16,EDGE)


def window(s,x,y,z,w=.9,h=1.15,shutters=True,closed=False):
    s.box(DARK,(x,y,z),(w+.20,.13,h+.19))
    s.box(GLASS if not closed else BLUE,(x,y-.085,z),(w,.12,h))
    for dx in (-w/2,0,w/2):s.line((x+dx,y-.16,z-h/2),(x+dx,y-.16,z+h/2),.065,EDGE)
    s.line((x-w/2-.1,y-.18,z-h/2-.08),(x+w/2+.1,y-.18,z-h/2-.08),.13,EDGE)
    s.line((x-w/2,y-.16,z),(x+w/2,y-.16,z),.055,EDGE)
    if shutters:
        for sign in (-1,1):
            dx=sign*(w*.76+.08)
            for j in range(3):s.box(BLUE if closed else EDGE,(x+dx+(j-1)*w*.14,y-.13,z),(w*.135,.1,h))
            for zz in (-h*.32,h*.32):s.box(IRON,(x+dx,y-.20,z+zz),(w*.43,.03,.05))


def door(s,x,y,w=1.15,h=2.05,open_door=False):
    s.box(DARK,(x,y,h/2),(w+.22,.10,h+.15))
    for j in range(6):
        s.box(BOARD,(x-w/2+(j+.5)*w/6,y-.10,h/2),(w/6-.013,.13,h))
    for z in (.4,h-.4):s.box(IRON,(x,y-.19,z),(w,.04,.07))
    for xx in (-w/2-.09,w/2+.09):s.line((x+xx,y-.1,.03),(x+xx,y-.1,h+.2),.17)
    s.line((x-w/2-.18,y-.1,h+.2),(x+w/2+.18,y-.1,h+.2),.20)
    s.box(IRON,(x+w*.3,y-.23,1),(.06,.09,.1))
    s.box(STONE[1],(x,y-.4,.09),(w+.45,.7,.18))


def shell(s,w,d,h,plaster=0,stonework=False,hip=False,clay=False,rise=2):
    s.volume(0,0,w,d)
    WALLS.append(dict(name=s.name,x=s.x,y=s.y,w=w,d=d,height=h,
                      corners=s.corners(0,0,w,d),
                      angle=math.atan2(s.rot[1][0],s.rot[0][0])))
    s.box(STONE[0] if stonework else PLASTER[plaster],(0,0,h/2),(w,d,h))
    # Stone base, timber corners and a quiet long facade, not a repeated grid.
    for side in (-1,1):
        for row in range(5 if stonework else 2):
            for j in range(round(w/.72)):
                s.box(RNG.choice(STONE),(-w/2+(j+.5)*w/round(w/.72),side*(d/2+.02),.14+row*.26),
                      (w/round(w/.72)-.03,.14,.24))
        if not stonework:
            for x in (-w/2,w/2):s.line((x,side*(d/2+.07),.5),(x,side*(d/2+.07),h),.19)
            s.line((-w/2,side*(d/2+.07),h),(w/2,side*(d/2+.07),h),.20)
    tiled_roof(s,0,0,w,d,h,rise,hip,clay)


def crate(s,x,y,z=0,w=.8,d=.6,h=.65):
    s.obstacle(x,y,w+.08,d+.08,'caisse')
    for yy in (-d/2,d/2):
        for row in range(3):s.box(BOARD,(x,y+yy,z+(row+.5)*h/3),(w,.055,h/3-.035))
    for xx in (-w/2,w/2):
        for row in range(3):s.box(EDGE,(x+xx,y,z+(row+.5)*h/3),(.06,d,h/3-.035))
        for yy in (-d/2,d/2):s.box(EDGE,(x+xx,y+yy,z+h/2),(.07,.07,h))
    s.box(BOARD,(x,y,z+.04),(w,d,.08))


def table(s,x,y,w=1.9,d=.85,z=.8):
    s.obstacle(x,y,w,d,'table')
    for j in range(5):s.box(BOARD,(x,y+(j-2)*d/5,z),(w,d/5-.014,.10))
    for xx in (-w*.39,w*.39):
        for yy in (-d*.32,d*.32):s.line((x+xx,y+yy,.02),(x+xx,y+yy,z),.09)
    s.line((x-w*.4,y,.33),(x+w*.4,y,.33),.11)


def chair(s,x,y,turned=False):
    s.obstacle(x,y,.48,.48,'chaise')
    s.box(BOARD,(x,y,.48),(.46,.46,.08))
    for xx in (-.18,.18):
        for yy in (-.18,.18):s.line((x+xx,y+yy,.03),(x+xx,y+yy,.48 if yy<0 else 1.03),.065)
    for z in (.75,.96):s.box(EDGE,(x,y+.18,z),(.48,.06,.10))


def canopy(s,x,y,w=3.6,d=2.4,z=2.6,mat=CLOTH):
    s.volume(x,y,w,d,.12)
    # Sagging woven strips: supported back edge, soft belly, scalloped front valance.
    for xx in (-w/2,w/2):
        for yy in (-d/2,d/2):
            s.line((x+xx,y+yy,0),(x+xx,y+yy,z+(.32 if yy>0 else 0)),.10,EDGE)
            s.obstacle(x+xx,y+yy,.1,.1,'poteau')
    for i in range(12):
        a=x-w/2+i*w/12;b=a+w/12
        points=[]
        for j in range(9):
            t=j/8;zz=z+.32*t-.17*math.sin(math.pi*t)
            points.extend([s.p(a,y-d/2+d*t,zz),s.p(b,y-d/2+d*t,zz)])
        faces=[(2*j,2*j+1,2*j+3,2*j+2) for j in range(8)]
        mesh(mat if i%2 else CREAM,points,faces+[tuple(reversed(f)) for f in faces])
        mesh(mat if i%2 else CREAM,[s.p(a,y-d/2,z),s.p(b,y-d/2,z),s.p(b,y-d/2,z-.18),s.p((a+b)/2,y-d/2,z-.24),s.p(a,y-d/2,z-.18)],[(0,4,3,2,1)])
    s.line((x-w/2,y-d/2,z),(x+w/2,y-d/2,z),.09,EDGE)


def stall(s,x,y,kind,mat=CLOTH):
    canopy(s,x,y,3.2,2.2,2.45,mat)
    table(s,x,y-.15,2.9,.9,.91)
    for dx in (-.95,0,.95):
        crate(s,x+dx,y-.15,.96,.85,.65,.20)
        for j in range(9):
            xx=x+dx+(j%3-1)*.23;yy=y-.15+(j//3-1)*.18
            if kind=='bread':s.rounded(BREAD,(xx,yy,1.23),(.105,.23,.09))
            else:s.rounded(APPLE if kind=='fruit' else GREEN,(xx,yy,1.23),(.115,.10,.10),1)
    crate(s,x+1.85,y+.2);crate(s,x+1.8,y+.15,.68)
    s.barrel(x-1.75,y+.1,0,.7)
    # A bag and a small spill signal a hurried departure, without characters.
    s.rounded(CREAM,(x+1.25,y-1.30,.25),(.28,.24,.36))
    for j in range(5):s.rounded(APPLE if kind=='fruit' else BREAD,(x+.9+j*.16,y-1.5+(j%2)*.13,.09),(.09,.08,.08),1)


def wagon(s,x,y):
    # Handcart left with shafts resting on the paving.
    s.obstacle(x,y-.9,1.7,3.65,'charrette et brancards')
    for i in range(6):s.box(BOARD,(x+(i-2.5)*.20,y,.63),(.19,1.75,.10))
    for sign in (-1,1):
        for row in range(3):s.box(BOARD,(x+sign*.63,y,.78+row*.17),(.07,1.85,.14))
        s.line((x+sign*.44,y-.5,.6),(x+sign*.44,y-2.7,.13),.075,EDGE)
        xx=x+sign*.78
        for j in range(16):
            a=j*math.tau/16;b=(j+1)*math.tau/16
            s.line((xx,y+math.cos(a)*.58,.62+math.sin(a)*.58),(xx,y+math.cos(b)*.58,.62+math.sin(b)*.58),.07,IRON)
        for j in range(8):
            a=j*math.tau/8;s.line((xx,y,.62),(xx,y+math.cos(a)*.56,.62+math.sin(a)*.56),.055,EDGE)
    s.barrel(x,y+.3,.68,.65);crate(s,x,y-.5,.69,.75,.6,.48)


def inn():
    s=Site('Auberge des Veilleurs',7,15.5,0,True)
    # Long main body plus tall cross wing, lower kitchen and a projecting gallery.
    shell(s,9,5.4,5.2,1,False,True,False,2.6)
    for side in (-1,1):
        s.line((-4.5,side*2.8,2.65),(4.5,side*2.8,2.65),.24)
        for x in (-4.4,-1.7,1.6,4.4):s.line((x,side*2.8,.55),(x,side*2.8,5.2),.20)
    for x in (-3,0,3):window(s,x,-2.84,3.94,1.05,1.30)
    door(s,-1.0,-2.88,1.5)
    window(s,2.5,-2.84,1.5,1.2,1.1,False)
    # Cross wing uses a forward gable, confined to this landmark rather than every house.
    q=s.p(-3.6,1.25);house(q.x,q.y,3.0,5.8,6.1,0,2)
    s.volume(-3.6,1.25,3,5.8)
    WALLS.append(dict(name='Aile de l’auberge',x=q.x,y=q.y,w=3,d=5.8,height=6.1,angle=0))
    s.box(BOARD,(1.65,-3.25,2.76),(5.1,1.2,.18))
    for x in (-.85,4.15):s.line((x,-3.7,.08),(x,-3.7,2.8),.2)
    for i in range(17):s.line((-.8+i*.3,-3.78,2.8),(-.8+i*.3,-3.78,3.55),.065)
    s.line((-.95,-3.78,3.58),(4.22,-3.78,3.58),.13,EDGE)
    canopy(s,-1.4,-4.05,3.2,2.25,2.4,RED)
    for x,y in [(2.3,-4.55),(4,-6.05)]:
        table(s,x,y,1.6,.85);chair(s,x-.9,y);chair(s,x+.75,y+.5)
        for dx,dy in [(-.3,0),(.4,.15)]:
            s.rounded(CREAM,(x+dx,y+dy,.90),(.13,.13,.04),1)
            s.box(EDGE,(x+dx,y+dy+.2,1.02),(.12,.12,.22))
    s.line((4.5,-2.85,4.6),(4.5,-4.35,4.6),.09,IRON)
    for yy in (-3.5,-4.05):s.line((4.5,yy,4.6),(4.5,yy,4.23),.035,IRON)
    s.box(EDGE,(4.5,-3.8,3.84),(.10,1.1,.85))
    s.box(CREAM,(4.57,-3.84,3.84),(.05,.40,.49))
    s.box(IRON,(4.61,-3.49,3.84),(.07,.18,.32))
    s.barrel(4.8,-3.1);s.barrel(5.55,-2.9,0,.75)


def forge():
    s=Site('Forge ouverte',-14,-3.6,90,True)
    shell(s,7,5,3.0,3,True,False,True,1.65)
    # Broad dark opening and a lower working shelter, not a domestic door/window grid.
    s.box(DARK,(-.5,-2.59,1.36),(3.8,.12,2.55))
    for x in (-2.55,1.55):s.line((x,-2.75,.02),(x,-2.75,2.85),.25)
    s.line((-2.7,-2.75,2.85),(1.75,-2.75,2.85),.28)
    door(s,2.55,-2.67,.95,1.9)
    canopy(s,-.9,-4.1,4.8,2.8,2.55,CLOTH)
    s.box(STONE[2],(-2,-1.8,1.3),(1.55,1.4,2.6))
    s.box(DARK,(-2,-2.53,1.10),(1.0,.13,1.1))
    s.box(STONE[0],(-2,-1.6,4.0),(.9,.95,5.8))
    for z in (3.2,4.5,5.8,6.85):s.box(STONE[3],(-2,-1.6,z),(1.08,1.1,.17))
    s.rounded(WOOD,(-.8,-4.25,.32),(.45,.40,.45))
    s.box(IRON,(-.8,-4.25,.85),(1.12,.43,.24))
    s.box(IRON,(-.85,-4.25,.61),(.45,.3,.40))
    mesh(IRON,[s.p(-.24,-4.47,.75),s.p(-.24,-4.03,.75),s.p(.22,-4.25,.93),s.p(-.24,-4.47,.98),s.p(-.24,-4.03,.98)],[(0,1,2),(3,2,4),(0,2,3),(1,4,2),(0,3,4,1)])
    table(s,1.1,-3.25,1.7,.7,.85)
    s.line((.7,-3.3,.95),(1.4,-3.08,.95),.05,EDGE);s.box(IRON,(1.42,-3.07,.99),(.19,.12,.12))
    for j in range(7):s.line((-2.8+j*.09,-3.7,.1),(-2.9+j*.09,-3.1,1.8),.045,IRON)
    s.barrel(2.75,-3.1,0,.8)
    for j in range(6):s.rounded(STONE[2],(-2.1+j*.15,-4.45,.10),(.12,.10,.1),1)


def bakery():
    s=Site('Boulangerie et four',-1.8,-15.5,180,True)
    shell(s,7.2,5.5,2.8,3,False,True,True,1.9)
    door(s,1.4,-2.9)
    window(s,-1.25,-2.87,1.65,1.45,.85,False)
    # A low attached bake oven and squat flue provide a completely different outline.
    s.rounded(STONE[3],(-2.45,-2.2,1.25),(1.1,1.25,1.6))
    s.volume(-2.45,-2.2,2.2,2.5,.2)
    s.box(DARK,(-2.45,-3.33,.72),(.75,.12,.92))
    s.box(STONE[1],(-2.45,-1.8,2.8),(.5,.6,2.1))
    canopy(s,.65,-3.85,3.0,1.85,2.38,CREAM)
    table(s,.65,-4.0,2.8,.7,.80)
    for i in range(12):s.rounded(BREAD,(-.5+(i%6)*.43,-4.12+(i//6)*.27,.94),(.18,.12,.10))
    s.line((2.85,-3.1,.12),(2.35,-2.91,2.2),.065,EDGE)
    s.box(BOARD,(2.86,-3.13,.24),(.40,.06,.44))
    for row in range(3):
        for j in range(5-row):s.rounded(EDGE,(-3.4+j*.24,-3.6,.15+row*.20),(.10,.35,.10),1)


def merchant():
    s=Site('Maison du drapier',-7.4,-15.5,180,True)
    # Narrow, tall, jettied upper storey, offset windows, a hoist and fabric display.
    shell(s,4.0,5.2,6.3,4,False,False,False,2.5)
    s.box(PLASTER[4],(.22,-.18,4.75),(4.45,5.65,3.1))
    for z in (.65,3.12,6.3):s.line((-2.0,-3.06,z),(2.45,-3.06,z),.22)
    for x in (-2.0,.1,2.45):s.line((x,-3.06,3.12),(x,-3.06,6.3),.18)
    for x in (-1.70,1.9):s.line((x,-2.65,2.5),(x,-3.09,3.12),.17)
    window(s,-.94,-3.12,4.7,.9,1.55,True,True)
    window(s,1.22,-3.12,4.7,.75,1.4)
    door(s,.65,-2.72,1.1,2.35)
    s.box(DARK,(-1,-2.74,1.45),(1.25,.12,1.55))
    for i,m in enumerate((RED,BLUE,CREAM)):s.box(m,(-1.4+i*.4,-3.02,1.18),(.36,.15,1.65))
    s.line((-2.25,-3.07,5.8),(-2.25,-4.4,5.8),.14)
    s.line((-2.25,-4.35,5.8),(-2.25,-4.35,1.1),.022,CREAM)
    crate(s,-2.25,-4.35,.2,.7,.7,.8)


def granary():
    s=Site('Grange et charrette',15,-4.6,-90,True)
    shell(s,7.8,6,3.9,2,False,False,False,2.0)
    # Timber-clad gable facade with double loading doors and high loft hatch.
    for j in range(32):s.box(BOARD,(-3.84+j*.245,-3.09,2),(.23,.12,3.75))
    door(s,-.8,-3.20,2.65,2.9)
    s.line((-2.02,-3.4,.3),(.42,-3.4,2.75),.13,EDGE)
    s.box(DARK,(2.2,-3.2,2.8),(1,.12,1.15))
    s.line((1.65,-3.3,2.25),(2.75,-3.3,3.35),.1,EDGE)
    wagon(s,.5,-5.55)
    for x,y in [(-3,-3.8),(-2.6,-4.2),(-3.2,-4.6)]:
        s.rounded(CREAM,(x,y,.48),(.36,.31,.49));s.line((x-.1,y,.88),(x+.1,y,.88),.045,EDGE)


def cottage(name,x,y,angle,w=5.2,style=0):
    s=Site(name,x,y,angle);shell(s,w,4.5,3.25,style,False,False,style==3,1.8)
    door(s,-w*.22,-2.37,1.0)
    window(s,w*.21,-2.37,1.7,1.0,1.05,True,style==4)
    s.box(STONE[2],(w*.31,1.4,4.8),(.62,.62,2.2))
    # Side lean-to workshop with an independent lower roof.
    s.volume(-w/2-1,0,2,3)
    s.box(PLASTER[style],(-w/2-.85,0,1.05),(1.7,3,2.1))
    tiled_roof(s,-w/2-.85,0,1.9,3,2.1,.85,False,style==3)
    for i in range(7):s.line((w/2+.6+i*.04,-1.2,.05),(w/2+.6+i*.04,1.25,1.3),.05,EDGE)
    s.barrel(w*.44,-2.95,0,.7)


def terrace(name,x,y,angle,w,d,h,style=0):
    """Party-wall frontage: its wall reaches its neighbour and roof ends stop at the joint."""
    s=Site(name,x,y,angle,True)
    shell(s,w,d,h,style%5,style%6==5,False,style%3==0,1.45+w*.12)
    front=-d/2-.14
    floors=1 if h<4.2 else 2 if h<6.8 else 3
    # Window rhythm follows each house's width, trade and floor height.
    doorx=-w*.23 if style%2 else w*.20
    door(s,doorx,front,.95 if w<4 else 1.12,2.08)
    window(s,-doorx,front,1.65,.72 if w<4 else 1.02,1.0,True,style%5==4)
    for level in range(1,floors):
        z=2.55*level+1.25
        if z+.65>h:z=h-.9
        if w<4.4:window(s,.1,front,z,1.12,1.28,True,style%4==0)
        else:
            for xx in (-w*.25,w*.25):window(s,xx,front,z,.82,1.18,True,style%6==0)
        if style%3!=1:
            s.line((-w/2,front+.03,level*2.55),(w/2,front+.03,level*2.55),.16)
            s.line((0,front+.03,level*2.55),(0,front+.03,h),.14)
    if style%3==1:
        # Stone quoins and painted shutters replace timber grids on selected neighbours.
        for xx in (-w/2+.11,w/2-.11):
            for row in range(int(h/.37)):
                s.box(STONE[(row+style)%6],(xx,front+.02,.2+row*.37),(.24,.14,.32))
    if style%4==2 and floors>1:
        # A shallow domestic balcony, kept wholly inside the property's width.
        s.box(BOARD,(.1,front-.42,2.7),(1.65,.82,.13))
        for xx in (-.64,.84):s.line((xx,front-.77,2.75),(xx,front-.77,3.36),.075)
        s.line((-.70,front-.77,3.36),(.9,front-.77,3.36),.09,EDGE)
        for j in range(7):s.line((-.62+j*.24,front-.77,2.75),(-.62+j*.24,front-.77,3.33),.045)
        for xx in (-.60,.80):s.line((xx,front+.08,2.12),(xx,front-.65,2.67),.09)
    if style%4==1:
        crate(s,-doorx,front-.18,.78,1.10,.35,.28)
        for j in range(5):s.rounded(GREEN,(-doorx-.44+j*.22,front-.20,1.12),(.14,.16,.22),1)
    # Chimneys and differently pitched ridges make a staggered silhouette.
    chimneyx=w*(.26 if style%2 else -.26)
    s.box(STONE[style%6],(chimneyx,d*.22,h+1.05),(.52,.56,2.3))
    s.box(STONE[(style+2)%6],(chimneyx,d*.22,h+2.23),(.68,.71,.14))
    # A rear opening gives alley glimpses depth rather than a blank card backdrop.
    back=Site(name+' arrière',x,y,angle+180)
    back.p=lambda xx,yy,zz=0:s.p(-xx,-yy,zz)
    window(back,0,-d/2-.14,min(h-.9,3.8),.75,1.0,False)
    return s


def joined_row(prefix,x,y,angle,widths,depth,heights,style=0):
    """Centres are accumulated from exact wall widths, without decorative footprint padding."""
    axis=Vector((math.cos(math.radians(angle)),math.sin(math.radians(angle))))
    cursor=Vector((x,y));previous=None
    for i,(w,h) in enumerate(zip(widths,heights)):
        centre=cursor+axis*w/2
        name=prefix+' '+str(i+1)
        terrace(name,centre.x,centre.y,angle,w,depth,h,style+i)
        if previous:JOINTS.append((previous,name))
        previous=name;cursor+=axis*w
    return previous


def parcel_row(names,widths,front,depth,shear=0):
    """Authored shared boundaries: different frontage angles without cracks at joints."""
    assert len(front)==len(depth)==len(widths)+1
    for i,(name,width) in enumerate(zip(names,widths)):
        PARCELS[name]=dict(width=width,front=front[i:i+2],depth=depth[i:i+2],shear=shear)


def author_parcels():
    parcel_row(['Boutique au sud de la forge','Forge ouverte','Herboriste','Maison aux volets','Angle nord-ouest'],
               [3.4,7,5,4.4,3.2],[0,.38,-.45,.3,-.45,0],[0,.3,-.15,.35,-.2,0],.035)
    parcel_row(['Front sud 1','Front sud 2','Boulangerie et four','Maison du drapier'],
               [6.1,4.4,7.2,4],[0,.7,-.45,.45,0],[0,.5,-.1,.35,0],-.025)
    parcel_row(['Grange et charrette','Angle sud-est'],[7.8,4.25],[0,-.7,0],[0,.45,0],0)
    rows=[
        ('Front nord',[5,5.5,5],[0,.65,-.6,0],[0,.2,-.15,0],0),
        ('Front est haut',[7,3.6],[0,-.65,0],[0,.5,0],0),
        ('Rang nord-ouest',[5.25,4.5,5.5,4.25,4.25],[0,.9,.25,-.95,-.45,0],[0,.7,-.4,.9,.25,0],.055),
        ('Rang nord-est',[4.8,5.3,4,5.2,4.8],[0,-.85,.3,1.05,.4,0],[0,.6,1.1,-.4,.8,0],0),
        ('Rang ouest',[5,4.7,5.2,4.1,5.6,4.6,5.5],[0,-.7,.5,1.1,.3,-.8,-.35,0],[0,.6,.1,-.5,.9,.4,-.2,0],.04),
        ('Rang sud',[5.1,4.7,5.5,4.2,5.3,4.8,4.3,3.2],[0,.8,1.25,.35,-.6,-1,.1,.7,0],[0,.6,-.3,.7,1,.2,-.5,.6,0],-.035),
        ('Rang est haut',[5.2,4.7,4.4,4.5,4.9],[0,-.8,-.15,.95,.45,0],[0,.5,-.4,.7,.2,0],0),
        ('Rang est bas',[4.7,5.3,4.2,5,5],[0,.65,-.4,-1,.35,0],[0,.3,.85,-.4,.6,0],0),
    ]
    for prefix,widths,front,depth,shear in rows:
        parcel_row([prefix+' '+str(i+1) for i in range(len(widths))],widths,front,depth,shear)


def segment_distance(x,y,lane):
    ax,ay=lane['start'];bx,by=lane['end'];dx=bx-ax;dy=by-ay
    t=max(0,min(1,((x-ax)*dx+(y-ay)*dy)/(dx*dx+dy*dy)))
    return math.hypot(x-ax-t*dx,y-ay-t*dy)


def footprint_corners(site):
    if 'corners' in site:return site['corners']
    ca=math.cos(site['angle']);sa=math.sin(site['angle'])
    return [(site['x']+xx*site['w']/2*ca-yy*site['d']/2*sa,
             site['y']+xx*site['w']/2*sa+yy*site['d']/2*ca)
            for xx,yy in [(-1,-1),(1,-1),(1,1),(-1,1)]]


def cross(a,b):return a[0]*b[1]-a[1]*b[0]


def ray_wall_distance(angle,wall):
    direction=(math.cos(angle),math.sin(angle));best=1000
    corners=footprint_corners(wall)
    for a,b in zip(corners,corners[1:]+corners[:1]):
        edge=(b[0]-a[0],b[1]-a[1]);denom=cross(direction,edge)
        if abs(denom)<1e-9:continue
        t=cross(a,edge)/denom;u=cross(a,direction)/denom
        if t>=0 and 0<=u<=1:best=min(best,t)
    return best


def audit_dense_layout():
    by_name={w['name']:w for w in WALLS};joint_results=[]
    for first,second in JOINTS:
        a,b=by_name[first],by_name[second]
        dx=b['x']-a['x'];dy=b['y']-a['y'];ca=math.cos(a['angle']);sa=math.sin(a['angle'])
        positive=dx*ca+dy*sa>0
        ac,bc=footprint_corners(a),footprint_corners(b)
        ae=[ac[i] for i in ([1,2] if positive else [0,3])]
        be=[bc[i] for i in ([0,3] if positive else [1,2])]
        axis=Vector(ae[1])-Vector(ae[0]);length=axis.length;axis.normalize()
        positions=[(Vector(v)-Vector(ae[0])).dot(axis) for v in be]
        gap=max(abs(cross(axis,Vector(v)-Vector(ae[0]))) for v in be)
        shared=min(length,max(positions))-max(0,min(positions))
        assert gap<.011 and shared>2, (first,second,gap,shared)
        joint_results.append(dict(first=first,second=second,wallGap=round(gap,4),sharedDepth=round(shared,3)))
    lanes=[]
    for lane in LANES:
        distances=[]
        prop_distances=[]
        ax,ay=lane['start'];bx,by=lane['end']
        for i in range(121):
            t=i/120;x=ax+(bx-ax)*t;y=ay+(by-ay)*t
            distances.append(min(distance_to_footprint(x,y,w) for w in WALLS))
            prop_distances.append(min(distance_to_footprint(x,y,o) for o in OBSTACLES))
        minimum=min(distances)
        assert minimum>=lane['width']/2, (lane['name'],minimum)
        prop_minimum=min(prop_distances)
        assert prop_minimum>=lane['width']/2, (lane['name'],'props',prop_minimum)
        lanes.append(dict(**lane,minimumWallClearance=round(minimum,3),minimumPropClearance=round(prop_minimum,3)))
    covered=sum(min(ray_wall_distance(i*math.tau/720,w) for w in WALLS)<21 for i in range(720))/720
    assert covered>.85, ('Frontages too sparse',covered)
    return dict(wallJunctions=joint_results,lanes=lanes,frontageCoverageAt21m=round(covered,4),wallCount=len(WALLS))


def distance_to_footprint(x,y,site):
    corners=footprint_corners(site);sides=[];distances=[]
    for a,b in zip(corners,corners[1:]+corners[:1]):
        edge=(b[0]-a[0],b[1]-a[1]);point=(x-a[0],y-a[1])
        sides.append(cross(edge,point))
        t=max(0,min(1,(point[0]*edge[0]+point[1]*edge[1])/(edge[0]**2+edge[1]**2)))
        distances.append(math.hypot(point[0]-t*edge[0],point[1]-t*edge[1]))
    return 0 if min(sides)>=0 or max(sides)<=0 else min(distances)


def tree(x,y,scale=1):
    # Envelope encloses *every* jittered leaf cluster, not just the trunk.
    radius=3.25*scale
    clearance=min(distance_to_footprint(x,y,o)-radius for o in OCCUPIED)
    central=math.hypot(x,y)-radius-6
    lane_clearance=min(segment_distance(x,y,lane)-radius-lane['width']/2 for lane in LANES)
    if min(clearance,central,lane_clearance)<.45:return False
    s=Site('Tree',x,y)
    s.line((0,0,0),(.18,.1,5.8*scale),.38*scale)
    for angle in (.2,2.3,4.5):
        dx=math.cos(angle)*1.65*scale;dy=math.sin(angle)*1.65*scale
        s.line((.1,0,3.3*scale),(dx,dy,5.1*scale),.17*scale)
        foliage(x+dx,y+dy,5.8*scale,1.4*scale)
    foliage(x,y,7.1*scale,1.65*scale)
    foliage(x+.3*scale,y-.2*scale,5.7*scale,1.9*scale)
    TREE_AUDIT.append(dict(x=x,y=y,canopyEnvelope=radius,buildingClearance=round(clearance,3),circleClearance=round(central,3),laneClearance=round(lane_clearance,3)))
    return True


def compose_village():
    author_parcels()
    inn();forge();bakery();merchant();granary()
    # Three connected blocks enclose an irregular small square; their only exits are
    # a northern lane, the market lane east, and the diagonal artisan passage SW.
    terrace('Boutique au sud de la forge',-14,-8.8,90,3.4,5,5.7,1)
    terrace('Herboriste',-14,2.4,90,5,5,4.5,4)
    terrace('Maison aux volets',-14,7.1,90,4.4,5,6.3,2)
    terrace('Angle nord-ouest',-14,10.9,90,3.2,5,4.7,0)
    JOINTS.extend([('Boutique au sud de la forge','Forge ouverte'),('Forge ouverte','Herboriste'),
                   ('Herboriste','Maison aux volets'),('Maison aux volets','Angle nord-ouest')])
    joined_row('Front nord',-16.5,15,0,[5,5.5,5],5,[5.6,3.6,6.5],1)
    terrace('Voisine de l’auberge',13.4,15.5,0,3.8,5.4,4.4,3)
    JOINTS.append(('Auberge des Veilleurs','Voisine de l’auberge'))
    joined_row('Front est haut',15,12.8,-90,[7,3.6],5.4,[5.9,4.7],2)
    terrace('Angle sud-est',15,-10.625,-90,4.25,6,6.4,1)
    JOINTS.append(('Grange et charrette','Angle sud-est'))
    joined_row('Front sud',12.3,-15.5,180,[6.1,4.4],5.5,[5.6,4.1],3)
    JOINTS.extend([('Front sud 2','Boulangerie et four'),('Boulangerie et four','Maison du drapier')])
    # A second depth layer rises behind the first. Heights vary within each attached row.
    joined_row('Rang nord-ouest',-24.75,24.5,0,[5.25,4.5,5.5,4.25,4.25],5.5,[6.8,8.1,5.9,7.5,6.3],2)
    joined_row('Rang nord-est',1.9,24.5,0,[4.8,5.3,4.0,5.2,4.8],5.5,[8.6,5.8,7.9,6.4,7.1],1)
    joined_row('Rang ouest',-22,-18.5,90,[5,4.7,5.2,4.1,5.6,4.6,5.5],5.5,[7.3,5.4,8.1,6.6,7.9,5.8,7],0)
    joined_row('Rang sud',19.85,-23,180,[5.1,4.7,5.5,4.2,5.3,4.8,4.3,3.2],5.5,[7.8,6.4,8.3,6.8,7.7,5.6,8.1,6.7],3)
    joined_row('Rang est haut',23.4,26,-90,[5.2,4.7,4.4,4.5,4.9],5.5,[6.4,7.9,6.8,8.4,5.9],4)
    joined_row('Rang est bas',23.4,-.8,-90,[4.7,5.3,4.2,5.0,5],5.5,[7.2,6.3,8.5,6.9,7.7],1)
    market=Site('Marché abandonné',7.8,-7.7,38)
    stall(market,0,0,'fruit',RED)
    other=Site('Étal de légumes',10.4,4.5,-90);stall(other,0,0,'vegetable',CLOTH)
    # Well: offset, open centre, original stone rings and timber winding frame.
    s=Site('Puits et seau',-8.5,5.8,0);s.volume(0,0,2.2,2.2,.1)
    for row in range(4):
        for i in range(14):
            a=(i+.5*(row%2))*math.tau/14
            box(RNG.choice(STONE),s.p(math.cos(a)*.95,math.sin(a)*.95,.14+row*.24),(.43,.25,.22),Matrix.Rotation(a+math.pi/2,3,'Z'))
    for x in (-1.25,1.25):s.line((x,0,0),(x,0,2.85),.18)
    tiled_roof(s,0,0,3,1.6,2.8,.7)
    s.line((-1.35,0,2),(1.35,0,2),.14,EDGE)
    s.line((0,0,2),(0,0,.35),.026,CREAM)
    s.barrel(1.4,-.65,0,.4)
    # Hand tools and laundry belong to particular places, never random central clutter.
    work=Site('Cour du tonnelier',-8.75,11.4,0)
    work.barrel(-1,0);work.barrel(0,0,0,.75);table(work,.8,-.5,1.8,.7)
    work.line((.4,-.5,.91),(1.3,-.5,.91),.045,IRON)
    garden=Site('Jardin clos',-19,12,0)
    for x in (-2,2):
        for i in range(9):garden.line((x,-2+i*.5,0),(x,-2+i*.5,1.0),.09,EDGE)
        for z in (.3,.8):garden.line((x,-2,z),(x,2,z),.07,WOOD)
    # Low garden walls make the settlement read as connected streets and courtyards.
    # They stay outside the playing circle and never become interaction colliders.
    for x,y,angle,length in [(-17,-9,68,7),(9,-20,0,7),(-12,19,0,6),
                            (20,12,90,6),(18,-16,70,5)]:
        s=Site('Muret de cour',x,y,angle);s.volume(0,0,length,.45,.15)
        for row in range(4):
            for j in range(int(length/.6)):
                s.box(RNG.choice(STONE),(-length/2+(j+.5)*.6,0,.12+row*.23),(.57,.46,.21))
        for j in range(int(length/.45)):
            s.box(STONE[1],(-length/2+(j+.5)*.45,0,.97),(.43,.58,.12))
    # A second bend/courtyard at each exit gives the alleys a believable end.
    # New fronts lie beyond the reserved three walk-through ribbons.
    terrace('Fond de rue nord',.8,42,0,6.8,5.5,5.8,2)
    terrace('Retour de rue nord',6,35,0,6,5.5,6.6,0)
    terrace('Fond de rue du marché',42,1.2,-90,6.6,5.5,5.1,3)
    terrace('Retour des artisans',-34.5,-35,135,7,5.5,5.9,1)
    from village_backdrop import add_backdrop
    backdrop=add_backdrop(SimpleNamespace(**globals()))
    # Explicit candidate layout + clearance rejection: no leaf volume intersects any roof.
    candidates=[(-9,9),(-8,-8),(8,8),(-20,-8),(-22,19),(20,19),(20,-19),(-20,-23),
                (-8,24),(16,27),(31,17),(-31,5),(3,-28),(-30,-15),(32,-17)]
    for x,y in candidates:tree(x,y,.95 if abs(x)<12 and abs(y)<12 else 1.1)
    assert TREE_AUDIT and all(t['buildingClearance']>=.45 for t in TREE_AUDIT)
    # The existing camera/circle occupies radius <= 4m; authored scenery stays beyond 6m.
    assert all(distance_to_footprint(0,0,o)>6 for o in OCCUPIED), 'Scenery intrudes on protected seat circle'
    return dict(parcels=PARCELS,density=audit_dense_layout(),landmarks=['auberge','forge','boulangerie','drapier','grange','marché','puits'],
                footprints=OCCUPIED,trees=TREE_AUDIT,minimumTreeClearance=min(t['buildingClearance'] for t in TREE_AUDIT),
                protectedCircleRadius=6,minimumBuildingRadius=min(distance_to_footprint(0,0,o) for o in OCCUPIED),backdrop=backdrop)


def export(asset):
    for name,(verts,faces) in BATCH.items():
        data=bpy.data.meshes.new(asset+'_'+name);data.from_pydata(verts,[],faces);data.update()
        obj=bpy.data.objects.new(asset+'_'+name,data);bpy.context.collection.objects.link(obj)
        data.materials.append(bpy.data.materials[name])
        for index in SMOOTH_FACES.get(name,[]):data.polygons[index].use_smooth=True
        if name.startswith(('Timber','Oak','Forged')):
            mod=obj.modifiers.new('Soft crafted edges','BEVEL');mod.width=.018;mod.segments=1
            mod=obj.modifiers.new('Weighted surface normals','WEIGHTED_NORMAL')
    objects=[o for o in bpy.context.scene.objects if o.type=='MESH']
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objects: obj.select_set(True)
    bpy.context.view_layer.objects.active=objects[0]
    blend=SOURCES/('village-'+asset+'.blend')
    bpy.ops.wm.save_as_mainfile(filepath=str(blend))
    target=OUT/(asset+'.fbx')
    bpy.ops.export_scene.fbx(filepath=str(target),use_selection=True,object_types={'MESH'},
        axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,
        use_mesh_modifiers=True,mesh_smooth_type='FACE',use_triangles=True,path_mode='STRIP')
    triangles=0
    deps=bpy.context.evaluated_depsgraph_get()
    for obj in objects:
        data=obj.evaluated_get(deps).to_mesh();data.calc_loop_triangles();triangles+=len(data.loop_triangles)
        obj.evaluated_get(deps).to_mesh_clear()
    result=dict(sourceBlend=str(blend.relative_to(ROOT)),fbx=str(target.relative_to(ROOT)),triangles=triangles,
                meshes=len(objects),sha256=hashlib.sha256(target.read_bytes()).hexdigest(),
                sourceSha256=hashlib.sha256(blend.read_bytes()).hexdigest())
    for obj in objects: bpy.data.objects.remove(obj,do_unlink=True)
    BATCH.clear()
    SMOOTH_FACES.clear()
    print('VILLAGE_ASSET_READY',asset,triangles,flush=True)
    return result


def main():
    parser=argparse.ArgumentParser(description='Original village with reproducible random paving')
    parser.add_argument('--ground-seed',type=int,default=2709202611)
    args=parser.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
    for path in (OUT,SOURCES,REPORT):path.mkdir(parents=True,exist_ok=True)
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    bpy.context.scene.unit_settings.system='METRIC';bpy.context.scene.unit_settings.scale_length=1
    sys.path.insert(0,str(Path(__file__).parent))
    from village_ground import generate_ground
    ground_report=generate_ground(SimpleNamespace(**globals()),seed=args.ground_seed)
    assets={'ground':export('ground')}
    layout=compose_village()
    assets['buildings']=export('buildings')
    (OUT/'palette.json').write_text(json.dumps({'materials':list(PALETTE.values())},indent=2))
    data=dict(assets=assets,materials=PALETTE,origin='Original local Blender generator; no downloaded asset or texture',
              coordinateContract='Metres; Blender Z up exported FBX -Z/Y; occupied ring radius 4.35m at or below 0; outer decorative relief rejoins props before radius 8.2m',
              groundReport=ground_report,groundGenerator='tools/blender/village_ground.py',
              houses=len(WALLS),inn=1,streets=3,layout=layout,generator='tools/blender/build_village.py')
    (REPORT/'village-build.json').write_text(json.dumps(data,indent=2))
    print('VILLAGE_COMPLETE',flush=True)


if __name__=='__main__':main()
