"""Reversible rig study of user loup.glb. Run in inspected Loup_Inspection scene."""
import bpy, math, json, hashlib
from pathlib import Path
from mathutils import Vector, Matrix
ROOT=Path('/Users/sayanth/Desktop/werewolf')
OUT=ROOT/'art/blender/loup-rig-v01'
OUT.mkdir(exist_ok=True,parents=True)
s=bpy.context.scene
assert s.name=='Loup_Inspection'
o=s.objects.get('node_0')
assert o and o.type=='MESH'
bpy.context.view_layer.objects.active=o
o.select_set(True)
# Preserve the original in its supplied file; copy geometry for work.
o.data=o.data.copy();o.name='Wolf_Body'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.mesh.remove_doubles(threshold=.000002)
bpy.ops.object.mode_set(mode='OBJECT')
m=o.modifiers.new('Working mesh reduction','DECIMATE')
m.ratio=100000/1493564
m.use_collapse_triangulate=True
bpy.ops.object.modifier_apply(modifier=m.name)
print('REDUCED',len(o.data.vertices),len(o.data.polygons),flush=True)
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'loup-base-allege.blend'))
