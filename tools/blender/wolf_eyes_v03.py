import bpy,math
from mathutils import Vector
from pathlib import Path
s=bpy.context.scene;o=s.objects['Wolf_Body_Detail'];rig=s.objects['Wolf_Rig_v02'];S=2.1/.994725
OUT=Path('/Users/sayanth/Desktop/werewolf/art/blender/loup-rig-v02')
def sm(a,b,v):
 t=max(0,min(1,(v-a)/(b-a)));return t*t*(3-2*t)
# Eye caps conform to original socket contours; detailed iris colouring is vertex-based.
for sign,side in [(1,'L'),(-1,'R')]:
 verts=[];cols=[];faces=[];rings=22;segments=96
 for i in range(rings+1):
  r=i/rings
  for j in range(segments):
   a=math.tau*j/segments;u=r*math.cos(a);v=r*math.sin(a)
   x=sign*(.035+u*.010);z=.862+v*.0055+u*.003
   hit,loc,nor,idx=o.ray_cast(Vector((x*S,-2,z*S)),Vector((0,1,0)))
   y=-.282+(abs(x)-.035)*.65-.0035*(1-r*r)
   verts.append((x*S,y*S,z*S))
   # Defined golden iris surrounded by a dark limbal ring and sclera.
   rr=math.sqrt(((u-.22)*.010/.0061)**2+(v*.0055/.0061)**2)
   theta=math.atan2(v,u-.22);striations=.88+.12*math.sin(theta*37+rr*17)
   iris=(.25*striations,.082*striations,.009)
   edge=sm(.88,1.06,rr);pupil=1-sm(.40,.46,rr)
   col=tuple((iris[k]*(1-edge)+(.008,.005,.004)[k]*edge)*(1-pupil)+(.001,.0007,.0005)[k]*pupil for k in range(3))
   cols.append((*col,1))
 for i in range(rings):
  for j in range(segments):
   a=i*segments+j;b=i*segments+(j+1)%segments;faces.append((a+segments,b+segments,b,a))
 me=bpy.data.meshes.new('EyeSurface_'+side);me.from_pydata(verts,[],faces);me.update()
 ob=bpy.data.objects.new('Wolf_Eye_'+side,me);s.collection.objects.link(ob)
 ca=me.color_attributes.new(name='IrisColor',type='FLOAT_COLOR',domain='POINT')
 for i,c in enumerate(cols):ca.data[i].color=c
 mat=bpy.data.materials.new('Wolf_Eye_Material_'+side);mat.use_nodes=True
 p=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED');p.inputs['Roughness'].default_value=.27
 at=mat.node_tree.nodes.new('ShaderNodeVertexColor');at.layer_name='IrisColor';mat.node_tree.links.new(at.outputs['Color'],p.inputs['Base Color'])
 p.inputs['Specular IOR Level'].default_value=.16
 me.materials.append(mat)
 for p in me.polygons:p.use_smooth=True
 vg=ob.vertex_groups.new(name='Head');vg.add(list(range(len(verts))),1,'REPLACE');mod=ob.modifiers.new('Eye follows head','ARMATURE');mod.object=rig;ob.parent=rig
s.frame_set(1);s.render.filepath=str(OUT/'eyes-v03-test.png');bpy.ops.render.render(write_still=True)
