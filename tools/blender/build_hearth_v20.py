"""Original editable hearth: leaning split logs, irregular stones and charcoal."""
import bpy, math, random
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[2]; random.seed(200927)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
materials={}
for name,col in [('CharredWood',(.055,.026,.015,1)),('HearthStone',(.19,.17,.14,1)),('Coal',(.06,.015,.005,1))]:
 m=bpy.data.materials.new(name);m.diffuse_color=col;materials[name]=m
for i in range(5):
 a=i*math.tau/5+.09*random.random()
 bottom=Vector((.43*math.cos(a),.43*math.sin(a),.13))
 top=Vector((.17*math.cos(a+.7),.17*math.sin(a+.7),.48+random.uniform(-.08,.10)))
 d=top-bottom
 bpy.ops.mesh.primitive_cylinder_add(vertices=14,radius=random.uniform(.048,.064),depth=d.length,location=(top+bottom)/2)
 o=bpy.context.object;o.name=f'CharredLog_{i}';o.rotation_euler=d.to_track_quat('Z','Y').to_euler()
 for v in o.data.vertices:
  v.co.x*=random.uniform(.89,1.11);v.co.y*=random.uniform(.9,1.1)
 o.data.materials.append(materials['CharredWood'])
 mod=o.modifiers.new('Worn split edges','BEVEL');mod.width=.014;mod.segments=2
 bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=mod.name)
 for p in o.data.polygons:p.use_smooth=True
for i in range(13):
 a=i*math.tau/13;r=.66+random.uniform(-.03,.03)
 bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=1,location=(r*math.cos(a),r*math.sin(a),.12))
 o=bpy.context.object;o.name=f'RoundedHearthStone_{i}';o.scale=(random.uniform(.15,.20),random.uniform(.12,.17),random.uniform(.09,.14));o.rotation_euler.z=a
 for v in o.data.vertices:v.co*=random.uniform(.93,1.07)
 o.data.materials.append(materials['HearthStone'])
 for p in o.data.polygons:p.use_smooth=True
for i in range(48):
 a=random.random()*math.tau;r=math.sqrt(random.random())*.48
 bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=random.uniform(.025,.065),location=(r*math.cos(a),r*math.sin(a),.065))
 o=bpy.context.object;o.name=f'Coal_{i}';o.scale.z=.45;o.data.materials.append(materials['Coal'])
out=R/'art/blender/phase01/fire-v20';out.mkdir(parents=True,exist_ok=True)
bpy.data.texts.load(str(Path(__file__).resolve()))
bpy.ops.wm.save_as_mainfile(filepath=str(out/'hearth.blend'),compress=True)
export=R/'Unity/Assets/Art/Exports/Circle/hearth-v20.fbx'
bpy.ops.export_scene.fbx(filepath=str(export),object_types={'MESH'},add_leaf_bones=False,axis_forward='-Z',axis_up='Y',bake_anim=False)
print('HEARTH_V20',export)
