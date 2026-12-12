import bpy,math
from mathutils import Vector,Matrix
from pathlib import Path
OUT=Path('/Users/sayanth/Desktop/werewolf/art/blender/loup-rig-v01')
s=bpy.context.scene;s.frame_set(1);S=2.1/.994725
o=s.objects['Wolf_Body'];rig=s.objects['Wolf_Rig']
def smooth(a,b,v):
 t=max(0,min(1,(v-a)/(b-a)));return t*t*(3-2*t)
pivot=Vector((0,-.235,.827))*S;rot=Matrix.Rotation(math.radians(8),3,'X')
bpy.context.view_layer.objects.active=rig
bpy.ops.object.mode_set(mode='EDIT');b=rig.data.edit_bones['Jaw'];b.head=pivot;b.tail=Vector((0,-.293,.757))*S;bpy.ops.object.mode_set(mode='OBJECT')
for v in o.data.vertices:
 x,y,z=v.co/S
 if y<-.181 and z>.70 and abs(x)<.095:
  line=.825+.75*(y+.24)
  jw=(1-smooth(line-.002,line+.002,z))*smooth(.70,.73,z)*(1-smooth(-.218,-.181,y))*(1-smooth(.055,.095,abs(x)))
  for gi in [g.group for g in v.groups]:o.vertex_groups[gi].remove([v.index])
  o.vertex_groups['Head'].add([v.index],1-jw,'REPLACE');o.vertex_groups['Jaw'].add([v.index],jw,'REPLACE')
 else:jw=0
 o.data.shape_keys.key_blocks['MouthOpen'].data[v.index].co=v.co+jw*(rot@(v.co-pivot)+pivot-v.co)
for name,center,radii in [('Mouth_Lining',(0,-.277,.803),(.018,.046,.012)),('Tongue',(0,-.284,.789),(.014,.023,.004))]:
 ob=s.objects[name];ob.hide_set(False)
 R=Matrix.Rotation(.63,3,'X')
 for i in range(15):
  ph=math.pi*i/14
  for j in range(32):
   th=math.tau*j/32;k=i*32+j
   p=(Vector(center)+R@Vector((radii[0]*math.sin(ph)*math.cos(th),radii[1]*math.sin(ph)*math.sin(th),radii[2]*math.cos(ph))))*S
   ob.data.vertices[k].co=p;ob.data.shape_keys.key_blocks['Basis'].data[k].co=p
   influence=1 if name=='Tongue' else (1-smooth(.794*S,.823*S,p.z))
   ob.data.shape_keys.key_blocks['MouthOpen'].data[k].co=p+influence*(rot@(p-pivot)+pivot-p)
ob=s.objects['Mouth_Lining'];center=Vector((0,-.277,.803))*S
for key in ob.data.shape_keys.key_blocks:
 for v in key.data:v.co=center+(v.co-center)*.78+Vector((0,.010,.008))*S
s.frame_set(30)
