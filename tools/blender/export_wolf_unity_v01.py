"""Export full-resolution reviewed wolf to Unity; no geometry reduction.
Plugin ref03 §2 / ref04 §§1–2,5,8: private visual only, speech permission unchanged.
"""
import bpy,json,math
from pathlib import Path
from mathutils import Vector
ROOT=Path('/Users/sayanth/Desktop/werewolf');OUT=ROOT/'Unity/Assets/Art/Exports/StandingWolf';OUT.mkdir(parents=True,exist_ok=True)
src=bpy.context.scene;assert src.name=='Loup_Visage_v02'
s=bpy.data.scenes.new('Wolf_Unity_Export');bpy.context.window.scene=s;s.render.engine='CYCLES';s.cycles.samples=1
mapping={}
for ob in src.objects:
 if ob.type not in ('MESH','ARMATURE'):continue
 c=ob.copy();c.data=ob.data.copy();s.collection.objects.link(c);mapping[ob]=c
rig=next(c for c in mapping.values() if c.type=='ARMATURE');rig.name='WolfSkeleton';rig.animation_data_clear()
for p in rig.pose.bones:p.matrix_basis.identity()
for orig,ob in mapping.items():
 if ob.parent in mapping:ob.parent=mapping[ob.parent]
 for m in ob.modifiers:
  if m.type=='ARMATURE':m.object=rig
 if ob.type=='MESH':
  if ob.data.shape_keys:
   ob.data.shape_keys.animation_data_clear()
   for k in ob.data.shape_keys.key_blocks:k.value=0
  for i,mat in enumerate(ob.data.materials):ob.data.materials[i]=mat.copy()
  ob.hide_render=False;ob.hide_set(False)
body=next(c for c in mapping.values() if c.type=='MESH' and len(c.data.vertices)>100000)
# Save source normal map unchanged; URP importer handles normal-map encoding.
normal=next(n.image for n in body.data.materials[0].node_tree.nodes if n.type=='TEX_IMAGE' and n.image and 'normal' in n.image.name)
normal.filepath_raw=str(OUT/'wolf-normal.png');normal.file_format='PNG';normal.save()
contract=[]
for ob in [c for c in mapping.values() if c.type=='MESH']:
 isbody=ob==body;iseye='Eye_' in ob.name
 mat=ob.data.materials[0];mat.name='Wolf-'+('Body' if isbody else 'EyeL' if 'Eye_L' in ob.name else 'EyeR' if iseye else 'Tongue' if 'Tongue' in ob.name else 'Cavity')
 texture=''
 if isbody or iseye:
  if iseye:
   uv=ob.data.uv_layers.new(name='UVMap')
   for loop in ob.data.loops:
    i,j=divmod(loop.vertex_index,96);r=i/22;a=math.tau*j/96;uv.data[loop.index].uv=((r*math.cos(a)+1)/2,(r*math.sin(a)+1)/2)
  size=4096 if isbody else 512
  im=bpy.data.images.new(mat.name+'-Color',width=size,height=size,alpha=False)
  n=mat.node_tree.nodes.new('ShaderNodeTexImage');n.image=im;mat.node_tree.nodes.active=n
  bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob
  s.render.bake.use_pass_direct=False;s.render.bake.use_pass_indirect=False;s.render.bake.use_pass_color=True;s.render.bake.margin=8
  # Bake the actual base colour, unaffected by metallic/roughness textures.
  p=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
  output=next(n for n in mat.node_tree.nodes if n.type=='OUTPUT_MATERIAL')
  previous=[(l.from_socket,l.to_socket) for l in output.inputs['Surface'].links]
  emission=mat.node_tree.nodes.new('ShaderNodeEmission')
  if p.inputs['Base Color'].is_linked:mat.node_tree.links.new(p.inputs['Base Color'].links[0].from_socket,emission.inputs['Color'])
  else:emission.inputs['Color'].default_value=p.inputs['Base Color'].default_value
  mat.node_tree.links.new(emission.outputs[0],output.inputs['Surface'])
  bpy.ops.object.bake(type='EMIT')
  mat.node_tree.nodes.remove(emission)
  for a,b in previous:mat.node_tree.links.new(a,b)
  texture=mat.name.lower()+'-color.png';im.filepath_raw=str(OUT/texture);im.file_format='PNG';im.save()
 p=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
 contract.append({'object':ob.name,'material':mat.name,'color':[1,1,1,1] if texture else list(p.inputs['Base Color'].default_value),'texture':texture,'normal':'wolf-normal.png' if isbody else '', 'smoothness':.18 if isbody else 1-p.inputs['Roughness'].default_value,'triangles':len(ob.data.polygons),'blendshapes':[] if not ob.data.shape_keys else [k.name for k in ob.data.shape_keys.key_blocks]})
 print('TEXTURE_READY',mat.name,flush=True)
bpy.ops.object.select_all(action='DESELECT')
for ob in mapping.values():ob.select_set(True)
bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=str(OUT/'wolf-standing.fbx'),use_selection=True,object_types={'MESH','ARMATURE'},add_leaf_bones=False,use_armature_deform_only=False,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,use_mesh_modifiers=False,bake_anim=False,path_mode='STRIP',embed_textures=False,use_triangles=True)
(OUT/'materials.json').write_text(json.dumps({'source':'art/blender/loup-rig-v04/loup-rig-v04.blend','fullResolution':True,'materials':contract},indent=2))
bpy.context.window.scene=src
print('WOLF_EXPORTED',OUT)
