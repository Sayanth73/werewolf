import bpy,json
from pathlib import Path
from mathutils import Vector
out=Path('/Users/sayanth/Desktop/werewolf/art/blender/loup-rig-v01/diagnostic-nettete')
original_scene=bpy.context.scene
s=original_scene.copy();s.name='Wolf_Sharpness_Diagnostic';bpy.context.window.scene=s
cam=original_scene.camera.copy();cam.data=cam.data.copy();s.collection.objects.link(cam);s.camera=cam
cam.location=(2,-4,1.9);cam.rotation_euler=(Vector((0,-.47,1.78))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=.65
s.frame_set(1);s.render.resolution_x=1200;s.render.resolution_y=1400;s.render.resolution_percentage=100;s.cycles.samples=64;s.cycles.use_denoising=True
s.render.filepath=str(out/'visage-allege-hd.png');bpy.ops.render.render(write_still=True)
# Unlink only in isolated diagnostic scene. Original scene keeps all assets and rig.
for ob in list(s.objects):
 if ob.type in ('MESH','ARMATURE'):s.collection.objects.unlink(ob)
bpy.ops.import_scene.gltf(filepath='/Users/sayanth/Desktop/werewolf/loup.glb')
ob=next(o for o in s.objects if o.type=='MESH');ob.scale*=2.1/.994725
s.render.filepath=str(out/'visage-original-hd.png');bpy.ops.render.render(write_still=True)
report={'resolution':[1200,1400],'samples':64,'source_triangles':len(ob.data.polygons),'images':[{'name':im.name,'size':list(im.size)} for im in bpy.data.images if im.size[0]>0],'texture_nodes':[{'material':m.name,'image':n.image.name if n.image else None,'interpolation':n.interpolation} for m in ob.data.materials if m and m.use_nodes for n in m.node_tree.nodes if n.type=='TEX_IMAGE']}
(out/'diagnostic.json').write_text(json.dumps(report,indent=2))
bpy.context.window.scene=original_scene
print(json.dumps(report))
