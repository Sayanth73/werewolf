"""Original editable mayor mantle and stylized wolf head; no external assets.
Run with Blender -b --python tools/blender/build_role_accessories.py.
JSON exports evaluated meshes in Unity coordinates for an unambiguous runtime import.
"""
import bpy, math, json
from pathlib import Path
from mathutils import Vector
ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / 'art/blender/role-accessories-v01'
OUT = ROOT / 'Unity/Assets/Resources/RoleAccessories'
SOURCE.mkdir(parents=True, exist_ok=True); OUT.mkdir(parents=True, exist_ok=True)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)

def material(name, color):
    m=bpy.data.materials.new(name); m.diffuse_color=(*color,1); return m
fur=material('Fourrure ardoise',(.19,.24,.28)); light=material('Museau ivoire',(.52,.57,.56))
dark=material('Truffe charbon',(.035,.045,.052)); iris=material('Iris ambre',(.95,.56,.12))
ear=material('Oreilles intérieur',(.32,.22,.23)); cloth=material('Manteau vert profond',(.09,.27,.21))
gold=material('Laiton patiné',(.66,.43,.15))
def ellipsoid(name, loc, scale, mat):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=20, location=loc)
    o=bpy.context.object; o.name=name; o.scale=scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    o.data.materials.append(mat)
    for p in o.data.polygons:p.use_smooth=True
    return o

def cone_between(name,a,b,r1,r2,mat):
    d=Vector(b)-Vector(a)
    bpy.ops.mesh.primitive_cone_add(vertices=24,radius1=r1,radius2=r2,depth=d.length, location=(Vector(a)+Vector(b))/2)
    o=bpy.context.object; o.name=name; o.rotation_euler=d.to_track_quat('Z','Y').to_euler();o.data.materials.append(mat)
    bevel=o.modifiers.new('Bords doux','BEVEL');bevel.width=.012;bevel.segments=3
    for p in o.data.polygons:p.use_smooth=True

# Head centered at its base; forward is -Y in Blender, +Z in Unity.
ellipsoid('Crâne loup',(0,.005,.14),(.22,.18,.255),fur)
ellipsoid('Bajoue gauche',(-.145,-.08,.075),(.065,.10,.095),fur)
ellipsoid('Bajoue droite',(.145,-.08,.075),(.065,.10,.095),fur)
ellipsoid('Museau',(0,-.22,.07),(.11,.17,.08),light)
ellipsoid('Truffe',(0,-.34,.098),(.085,.045,.052),dark)
ellipsoid('Mâchoire',(0,-.205,.001),(.112,.125,.037),fur)
for x in [-1,1]:
    cone_between('Oreille', (x*.145,.015,.27),(x*.19,.018,.52),.105,.012,fur)
    cone_between('Oreille intérieure',(x*.145,-.061,.30),(x*.183,-.02,.475),.049,.004,ear)
    ellipsoid('Contour œil',(x*.113,-.15,.177),(.071,.042,.048),dark)
    ellipsoid('Iris',(x*.113,-.185,.177),(.029,.018,.024),iris)
    ellipsoid('Pupille',(x*.113,-.200,.177),(.014,.008,.025),dark)
    brow=ellipsoid('Arcade',(x*.11,-.16,.222),(.084,.052,.025),fur);brow.rotation_euler.y=x*-.21
    for i in range(3):
        cone_between('Mèche joue',(x*(.14+i*.022),.02,.03+i*.025),(x*(.22+i*.017),-.018,-.10+i*.026),.047,.003,fur)

def export(name):
    parts=[];deps=bpy.context.evaluated_depsgraph_get()
    for obj in bpy.context.scene.objects:
        if obj.type!='MESH':continue
        ev=obj.evaluated_get(deps); mesh=ev.to_mesh();mesh.calc_loop_triangles()
        verts=[];norms=[];idx=[]
        for v in mesh.vertices:
            p=obj.matrix_world@v.co
            n=obj.matrix_world.to_3x3()@v.normal
            verts.extend(round(k,6) for k in (p.x,p.z,-p.y))
            norms.extend(round(k,6) for k in (n.x,n.z,-n.y))
        for tri in mesh.loop_triangles:idx.extend(tri.vertices)
        c=obj.data.materials[0].diffuse_color
        parts.append(dict(name=obj.name,vertices=verts,normals=norms,triangles=idx,color=list(c)))
        ev.to_mesh_clear()
    (OUT/(name+'.json')).write_text(json.dumps(dict(parts=parts),separators=(',',':')))
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/(name+'.blend')))

export('wolf-head')
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
# Shoulder mantle with an open front, asymmetrical folds and weighted hem.
verts=[]; faces=[]; cols=48;rows=12
for j in range(rows):
    t=j/(rows-1)
    for i in range(cols):
        a=.80+(2*math.pi-1.60)*i/(cols-1)
        radius=.21+.10*math.sin(t*math.pi*.7)+.012*math.sin(a*9)*t
        verts.append((math.sin(a)*radius,-math.cos(a)*radius*.70,.05-.42*t+.008*math.cos(a*7)*t))
for j in range(rows-1):
    for i in range(cols-1):
        a=j*cols+i;faces.append((a,a+1,a+cols+1,a+cols))
mesh=bpy.data.meshes.new('Manteau tissu');mesh.from_pydata(verts,[],faces);mesh.update()
o=bpy.data.objects.new('Manteau du maire',mesh);bpy.context.collection.objects.link(o);o.data.materials.append(cloth)
sol=o.modifiers.new('Épaisseur tissu','SOLIDIFY');sol.thickness=.008
sub=o.modifiers.new('Plis arrondis','SUBSURF');sub.levels=1
for p in mesh.polygons:p.use_smooth=True
for i in range(19):
    x=-.16+i*.32/18;z=-.035-.08*(1-(x/.16)**2)
    ellipsoid('Maillon chaîne',(x,-.155,z),(.016,.012,.021),gold)
ellipsoid('Médaillon civique',(0,-.177,-.155),(.05,.012,.062),gold)
export('mayor-mantle')
print('ROLE_ACCESSORIES_EXPORTED')
