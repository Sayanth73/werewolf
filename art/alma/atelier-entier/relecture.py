"""Relire les fichiers exportés indépendamment de la scène qui les a produits."""
import bpy as b
from pathlib import Path
for nom in ['Debout','Assise']:
 for extension in ['blend','fbx','glb']:
  fichier=Path('export',nom+'.'+extension).resolve()
  b.ops.wm.read_factory_settings(use_empty=True)
  if extension=='blend':b.ops.wm.open_mainfile(filepath=str(fichier),load_ui=False,use_scripts=False)
  if extension=='fbx':b.ops.import_scene.fbx(filepath=str(fichier),use_anim=True)
  if extension=='glb':b.ops.import_scene.gltf(filepath=str(fichier))
  os=[o for o in b.context.scene.objects if o.type=='ARMATURE']
  assert len(os)==1 and len(os[0].data.bones)>=52
  noms=set(k.name for m in b.data.meshes if m.shape_keys for k in m.shape_keys.key_blocks[1:])
  print('Contrôle',nom,extension,'os',len(os[0].data.bones),'actions',len(b.data.actions),'expressions',sorted(noms),flush=True)
  assert len(b.data.sounds)==0 and len(b.data.movieclips)==0
  assert len(b.data.actions)>0
  assert len(noms)>=9 and 'MouthOpen' in noms
  assert not any(i.source=='FILE' for i in b.data.images)
  assert all(o.type!='SPEAKER' for o in b.context.scene.objects)
  for f in [1,16,31,48,72]:
   b.context.scene.frame_set(f)
   assert all(abs(n)<10 for n in os[0].pose.bones['Head'].matrix.translation)
