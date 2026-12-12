"""Export the reviewed v04 face, preserving standing animations and voice gates.
Reference plugin04 §§1–2,5,8. Run on the character-face-v04 source, not review scene.
"""
import bpy, json, shutil
from pathlib import Path

root=Path(__file__).resolve().parents[2]
out=root/'art/blender/face-retopology-v04'
destination=root/'Unity/Assets/Art/Exports/StandingCharacter/character-standing.fbx'
backup=out/'before-integration-character-standing.fbx'
if not backup.exists(): shutil.copy2(destination,backup)
proxy=bpy.data.objects['Villageois_Proxy_Animation'];rig=bpy.data.objects['RIG_Villageois']
assert rig.animation_data.action.name=='IdleStanding'
keys=proxy.data.shape_keys.key_blocks
keys['JawOpen'].name='MouthOpen'  # Existing energy-based driver, no phoneme inference.
for key in keys:key.value=0
scene=bpy.context.scene;scene.frame_start=1;scene.frame_end=529;scene.frame_set(1)
bpy.ops.object.select_all(action='DESELECT')
for obj in (rig,proxy):obj.hide_set(False);obj.select_set(True)
bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=str(destination),use_selection=True,
 object_types={'MESH','ARMATURE'},add_leaf_bones=False,use_armature_deform_only=False,
 axis_forward='-Z',axis_up='Y',apply_unit_scale=True,use_mesh_modifiers=False,
 bake_anim=True,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,
 bake_anim_step=1,bake_anim_simplify_factor=0,path_mode='STRIP',embed_textures=False,use_triangles=True)
texture='Assets/Art/Exports/StandingCharacter/face-v04-color.png'
shutil.copy2(out/'face-color.png',root/'Unity'/texture)
slots=[{'name':'Skin'}]
for i,m in enumerate(proxy.data.materials):
 if i==0:continue
 p=m.node_tree.nodes.get('Principled BSDF')
 slots.append({'name':'FaceSkin' if i==1 else m.name,
  'color': [1,1,1,1] if i==1 else list(p.inputs['Base Color'].default_value),
  'smoothness':1-float(p.inputs['Roughness'].default_value),
  'texture':texture if i==1 else ''})
(out/'mouth-contract.json').write_text(json.dumps({'shapeKey':'MouthOpen','materialSlots':slots,
 'source':'art/blender/face-retopology-v04/character-face-v04.blend',
 'pluginReference':'docs/reference-plugin/04-visibilite-chats-et-interactions.md §§1–2,5,8'},indent=2))
print('FACE_V04_EXPORTED',destination)
