import bpy,math
from mathutils import Vector
from pathlib import Path
s=bpy.context.scene;o=s.objects['Wolf_Body_Detail'];S=2.1/.994725
OUT=Path('/Users/sayanth/Desktop/werewolf/art/blender/loup-yeux-v03')
def sm(a,b,v):
 t=max(0,min(1,(v-a)/(b-a)));return t*t*(3-2*t)
mat=o.data.materials[0].copy();mat.name='Wolf_Original_With_EyeSocket_Cleanup';o.data.materials[0]=mat
at=o.data.attributes.get('EyeSocketRepair') or o.data.attributes.new('EyeSocketRepair','FLOAT','POINT')
for i,v in enumerate(o.data.vertices):
 x,y,z=v.co/S;ax=abs(x);zz=z-.3*(ax-.035)
 q=((ax-.036)/.0128)**2+((zz-.862)/.0085)**2
 at.data[i].value=(1-sm(.75,1.22,q))*(1-sm(-.264,-.24,y))
nt=mat.node_tree;p=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED');old=p.inputs['Base Color'].links[0].from_socket
n=nt.nodes.new('ShaderNodeAttribute');n.attribute_name='EyeSocketRepair';mix=nt.nodes.new('ShaderNodeMixRGB');mix.inputs[2].default_value=(.028,.014,.009,1)
nt.links.new(old,mix.inputs[1]);nt.links.new(n.outputs['Fac'],mix.inputs[0]);nt.links.new(mix.outputs[0],p.inputs['Base Color'])
for ob in s.objects:
 if ob.name.startswith('Wolf_Eye_'):
  for v in ob.data.vertices:
   # Seat the cap slightly further under the natural upper lid.
   v.co.y+=.0018*S
s.frame_set(1);s.cycles.samples=32;s.render.resolution_x=900;s.render.resolution_y=1050
cam=s.camera
for name,pos,target in [('trois-quarts',(2,-4,1.9),(0,-.47,1.78)),('face',(0,-4,1.85),(0,-.47,1.78))]:
 cam.location=pos;cam.rotation_euler=(Vector(target)-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=.65;s.render.filepath=str(OUT/(name+'.png'));bpy.ops.render.render(write_still=True)
