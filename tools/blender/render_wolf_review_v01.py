import bpy,math,json
from pathlib import Path
from mathutils import Vector
OUT=Path('/Users/sayanth/Desktop/werewolf/art/blender/loup-rig-v01')
s=bpy.context.scene
s.cycles.samples=12
s.render.resolution_x=700;s.render.resolution_y=800
cam=s.camera
for name,frame,pos,target,scale in [('corps-repos',1,(3,-5,2.7),(0,0,1.08),2.48),('corps-mouvement',30,(3,-5,2.7),(0,0,1.08),2.48),('bouche-repos',1,(2,-4,1.9),(0,-.47,1.78),.62),('bouche-ouverte',30,(2,-4,1.9),(0,-.47,1.78),.62)]:
 s.frame_set(frame);cam.location=pos;cam.rotation_euler=(Vector(target)-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale
 s.render.filepath=str(OUT/(name+'.png'));bpy.ops.render.render(write_still=True)
 print('RENDERED',name,flush=True)
