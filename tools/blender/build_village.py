"""Original, editable medieval exterior. Run in isolated Blender --background --disable-autoexec."""
import bpy
import math
import random
import json
import hashlib
from pathlib import Path
from mathutils import Vector, Matrix

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Unity/Assets/Art/Exports/Village'
SOURCES = ROOT / 'art/blender/phase01'
REPORT = ROOT / 'artifacts/art'
RNG = random.Random(27092026)
PALETTE = {}
BATCH = {}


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


def export(asset):
    for name,(verts,faces) in BATCH.items():
        data=bpy.data.meshes.new(asset+'_'+name);data.from_pydata(verts,[],faces);data.update()
        obj=bpy.data.objects.new(asset+'_'+name,data);bpy.context.collection.objects.link(obj)
        data.materials.append(bpy.data.materials[name])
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
    print('VILLAGE_ASSET_READY',asset,triangles,flush=True)
    return result


def main():
    for path in (OUT,SOURCES,REPORT):path.mkdir(parents=True,exist_ok=True)
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    bpy.context.scene.unit_settings.system='METRIC';bpy.context.scene.unit_settings.scale_length=1
    box(EARTH,(0,0,-.23),(110,110,.22))
    # Each cobble has its own chipped octagonal top. No displacement into the seats.
    for row in range(-62,63):
        y=row*.25
        for col in range(-46,47):
            x=(col+.5*(row%2))*.34
            if x*x+y*y>15.5**2:continue
            stone(x+RNG.uniform(-.018,.018),y+RNG.uniform(-.01,.01),-.012-RNG.random()*.015,
                  .31+RNG.random()*.022,.223+RNG.random()*.017,RNG.choice(STONE))
    # Two street ribbons extend beyond the enclosed square.
    for axis in (0,1):
        for row in range(30,74):
            for col in range(-5,6):
                x=(col+.5*(row%2))*.46;y=row*.48
                if axis: x,y=y,x
                stone(x,y,-.035,.42,.44,RNG.choice(STONE))
    for i in range(700):
        angle=RNG.random()*math.tau;r=RNG.uniform(5.8,15.3)
        x,y=math.cos(angle)*r,math.sin(angle)*r
        if RNG.random()<.45: box(MOSS,(x,y,-.014),(.12,.04,.016))
    assets={'ground':export('ground')}
    # Openings at east and north, varied roof lines and staggered second depth layer.
    placements=[(22,14,5.8,5.2,5.1),(55,15.8,7,6,6.1),(93,15,5,5,4.5),
        (126,15,5.2,5,5.2),(159,14.4,5.2,5.1,4.6),(191,15,5.1,5,5.5),
        (223,15.5,5.8,5.3,4.4),(256,14.8,5.5,5.2,5.2),(288,16,5,5,4.7),(321,15,5.8,5.5,5.3)]
    for i,(degrees,r,w,d,h) in enumerate(placements):
        a=math.radians(degrees);cx=math.cos(a)*r;cy=math.sin(a)*r
        house(cx,cy,w,d,h,math.atan2(-cx,cy),i,inn=i==1)
    for i,(x,y) in enumerate([(6.7,23),(-6.1,24),(6.8,32),(-5.9,34),(24,6.8),(24,-6.8),(32,6.5),(33,-7)]):
        house(x,y,4.6,5.1,4.7+(i%3)*.65,math.atan2(-x,y),i+2)
    # Green edges and taller silhouettes frame the distant roofs.
    for x,y in [(-11,7),(-9,-11),(10,-11),(-19,18),(19,19),(-22,-17),(23,-21)]:
        beam(WOOD,(x,y,0),(x+.25,y,5.2),.45)
        for z,dx,dy,r in [(5.8,0,0,2.1),(5,1.4,0,1.6),(5.3,-1.2,.5,1.65),(6.8,.3,.4,1.55)]: foliage(x+dx,y+dy,z,r)
        for j in range(4): foliage(x+RNG.uniform(-1,1),y+RNG.uniform(-1,1),.35,.5)
    # A modest tower gives the main lane a terminus and silhouette.
    box(STONE[1],(-2,42,6),(4,4,12))
    for z in (3,6,9): box(STONE[3],(-2,42,z),(4.18,4.18,.17))
    for x in (-3,-1):box(DARK,(x,39.97,9.8),(.6,.12,1.3))
    verts=[(-4.8,39.2,12),(.8,39.2,12),(.8,44.8,12),(-4.8,44.8,12),(-2,42,17)]
    mesh(SLATE[0],verts,[(0,1,4),(1,2,4),(2,3,4),(3,0,4),(3,2,1,0)])
    assets['buildings']=export('buildings')
    (OUT/'palette.json').write_text(json.dumps({'materials':list(PALETTE.values())},indent=2))
    data=dict(assets=assets,materials=PALETTE,origin='Original local Blender generator; no downloaded asset or texture',
              coordinateContract='Metres; Blender Z up exported FBX -Z/Y; ground top at or below 0; free centre radius 6m',
              houses=18,inn=1,streets=2,generator='tools/blender/build_village.py')
    (REPORT/'village-build.json').write_text(json.dumps(data,indent=2))
    print('VILLAGE_COMPLETE',flush=True)


if __name__=='__main__':main()
