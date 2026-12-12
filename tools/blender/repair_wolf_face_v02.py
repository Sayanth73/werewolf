"""Restore user source geometry, transfer existing rig, localized procedural face repair."""
import bpy,math,json,time
from pathlib import Path
from mathutils import Vector,Matrix
from mathutils.kdtree import KDTree
OUT=Path('/Users/sayanth/Desktop/werewolf/art/blender/loup-rig-v02');S=2.1/.994725
oldscene=bpy.data.scenes['Loup_Inspection'];old=oldscene.objects['Wolf_Body'];oldscene.frame_set(1)
s=bpy.data.scenes.new('Loup_Visage_v02');bpy.context.window.scene=s
s.world=oldscene.world
mapping={}
for ob in oldscene.objects:
 if ob==old:continue
 c=ob.copy()
 if ob.data:c.data=ob.data.copy()
 s.collection.objects.link(c);mapping[ob]=c
rig=mapping[oldscene.objects['Wolf_Rig']];rig.name='Wolf_Rig_v02'
for oldob,c in mapping.items():
 if c.parent in mapping:c.parent=mapping[c.parent]
 for m in c.modifiers:
  if m.type=='ARMATURE':m.object=rig
s.camera=mapping[oldscene.camera]
source=next(o for o in bpy.data.scenes['Wolf_Sharpness_Diagnostic'].objects if o.type=='MESH')
o=source.copy();o.data=source.data.copy();s.collection.objects.link(o);o.name='Wolf_Body_Detail'
bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
# Existing skeletal weights transferred at rest; detailed mouth weights calculated explicitly.
tree=KDTree(len(old.data.vertices))
for v in old.data.vertices:tree.insert(v.co,v.index)
tree.balance()
groups={g.name:o.vertex_groups.new(name=g.name) for g in old.vertex_groups}
cached=[{old.vertex_groups[g.group].name:g.weight for g in v.groups if g.weight>1e-6} for v in old.data.vertices]
def smooth(a,b,v):
 t=max(0,min(1,(v-a)/(b-a)));return t*t*(3-2*t)
weights=[]
for v in o.data.vertices:
 x,y,z=v.co/S
 if y<-.181 and z>.70 and abs(x)<.095:
  line=.825+.75*(y+.24);jw=(1-smooth(line-.002,line+.002,z))*smooth(.70,.73,z)*(1-smooth(-.218,-.181,y))*(1-smooth(.055,.095,abs(x)))
  d={'Head':1-jw,'Jaw':jw}
 else:
  _,idx,_=tree.find(v.co);d=cached[idx];jw=d.get('Jaw',0)
 for n,w in d.items():
  if w>1e-6:groups[n].add([v.index],w,'REPLACE')
 weights.append(jw)
for p in o.data.polygons:p.use_smooth=True
o.parent=rig;m=o.modifiers.new('Detailed wolf skin','ARMATURE');m.object=rig;m.use_deform_preserve_volume=True
basis=o.shape_key_add(name='Basis');key=o.shape_key_add(name='MouthOpen');pivot=Vector((0,-.235,.827))*S;R=Matrix.Rotation(math.radians(8),3,'X')
for i,v in enumerate(o.data.vertices):key.data[i].co=v.co+weights[i]*(R@(v.co-pivot)+pivot-v.co)
# Preserve the tested opening curve and update the mouth-insert drivers to the restored mesh.
if old.data.shape_keys.animation_data:
 o.data.shape_keys.animation_data_create();o.data.shape_keys.animation_data.action=old.data.shape_keys.animation_data.action
for ob in s.objects:
 if ob.type=='MESH' and ob.data.shape_keys and ob!=o:
  ad=ob.data.shape_keys.animation_data
  if ad:
   for fc in ad.drivers:
    for var in fc.driver.variables:
     for target in var.targets:
      if target.id==old:target.id=o
# Local material mask replaces damaged nose colouring without editing the original texture.
mat=o.data.materials[0].copy();mat.name='Wolf_Face_Local_Repair';o.data.materials[0]=mat
attr=o.data.attributes.new('NoseRepair','FLOAT','POINT')
for i,v in enumerate(o.data.vertices):
 x,y,z=v.co/S
 # Truffle at the tip, smoothly feathered into existing cream muzzle.
 q=(x/.031)**2+((z-.801)/.019)**2
 attr.data[i].value=(1-smooth(.72,1.17,q))*(1-smooth(-.327,-.306,y))
nt=mat.node_tree;p=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED')
previous=p.inputs['Base Color'].links[0].from_socket
an=nt.nodes.new('ShaderNodeAttribute');an.attribute_name='NoseRepair'
mix=nt.nodes.new('ShaderNodeMixRGB');mix.inputs[2].default_value=(.019,.014,.012,1)
nt.links.new(an.outputs['Fac'],mix.inputs[0]);nt.links.new(previous,mix.inputs[1]);nt.links.new(mix.outputs[0],p.inputs['Base Color'])
# Fine nose grain in shader space; no raster upscaling and no external texture.
tex=nt.nodes.new('ShaderNodeTexNoise');tex.inputs['Scale'].default_value=450;tex.inputs['Detail'].default_value=2
bump=nt.nodes.new('ShaderNodeBump');bump.inputs['Distance'].default_value=.0003
nt.links.new(an.outputs['Fac'],bump.inputs['Strength']);nt.links.new(tex.outputs['Fac'],bump.inputs['Height'])
if p.inputs['Normal'].is_linked:nt.links.new(p.inputs['Normal'].links[0].from_socket,bump.inputs['Normal'])
nt.links.new(bump.outputs['Normal'],p.inputs['Normal'])
s.render.engine=oldscene.render.engine;s.cycles.samples=24;s.cycles.use_denoising=True
s.render.resolution_x=900;s.render.resolution_y=1050;s.render.resolution_percentage=100;s.render.image_settings.file_format=oldscene.render.image_settings.file_format
s.view_settings.view_transform=oldscene.view_settings.view_transform
s.frame_start=1;s.frame_end=120;s.render.fps=24;s.frame_set(1)
cam=s.camera;cam.location=(2,-4,1.9);cam.rotation_euler=(Vector((0,-.47,1.78))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=.65
bpy.ops.file.pack_all();bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'loup-visage-v02.blend'))
s.render.filepath=str(OUT/'restauration-geometrie.png');bpy.ops.render.render(write_still=True)
print('RESTORED',len(o.data.vertices),len(o.data.polygons))
