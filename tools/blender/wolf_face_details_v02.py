import bpy,math
from mathutils import Vector
from pathlib import Path
s=bpy.context.scene;o=s.objects['Wolf_Body_Detail'];rig=s.objects['Wolf_Rig_v02'];S=2.1/.994725
OUT=Path('/Users/sayanth/Desktop/werewolf/art/blender/loup-rig-v02')
def sm(a,b,v):
 t=max(0,min(1,(v-a)/(b-a)));return t*t*(3-2*t)
attr=o.data.attributes['NoseRepair']
for i,v in enumerate(o.data.vertices):
 x,y,z=v.co/S;q=(x/.027)**2+((z-.807)/.014)**2
 attr.data[i].value=(1-sm(.72,1.13,q))*(1-sm(-.335,-.324,y))
# Eye caps conform to original socket contours; detailed iris colouring is vertex-based.
for sign,side in [(1,'L'),(-1,'R')]:
 verts=[];cols=[];faces=[];rings=22;segments=96
 for i in range(rings+1):
  r=i/rings
  for j in range(segments):
   a=math.tau*j/segments;u=r*math.cos(a);v=r*math.sin(a)
   x=sign*(.035+u*.010);z=.865+v*.0048+u*.002
   hit,loc,nor,idx=o.ray_cast(Vector((x*S,-2,z*S)),Vector((0,1,0)))
   y=-.274+(abs(x)-.035)*.65-.0020*(1-r*r)
   verts.append((x*S,y*S,z*S))
   # Defined golden iris surrounded by a dark limbal ring and sclera.
   rr=math.sqrt(((u+.10)*.010/.0042)**2+(v*.0048/.0042)**2)
   theta=math.atan2(v,u+.10);striations=.88+.12*math.sin(theta*37+rr*17)
   iris=(.34*striations,.115*striations,.017)
   edge=sm(.88,1.06,rr);pupil=1-sm(.30,.37,rr)
   col=tuple((iris[k]*(1-edge)+(.008,.005,.004)[k]*edge)*(1-pupil)+(.001,.0007,.0005)[k]*pupil for k in range(3))
   cols.append((*col,1))
 for i in range(rings):
  for j in range(segments):
   a=i*segments+j;b=i*segments+(j+1)%segments;faces.append((a,b,b+segments,a+segments))
 me=bpy.data.meshes.new('EyeSurface_'+side);me.from_pydata(verts,[],faces);me.update()
 ob=bpy.data.objects.new('Wolf_Eye_'+side,me);s.collection.objects.link(ob)
 ca=me.color_attributes.new(name='IrisColor',type='FLOAT_COLOR',domain='POINT')
 for i,c in enumerate(cols):ca.data[i].color=c
 mat=bpy.data.materials.new('Wolf_Eye_Material_'+side);mat.use_nodes=True
 p=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED');p.inputs['Roughness'].default_value=.38
 at=mat.node_tree.nodes.new('ShaderNodeVertexColor');at.layer_name='IrisColor';mat.node_tree.links.new(at.outputs['Color'],p.inputs['Base Color'])
 me.materials.append(mat)
 for p in me.polygons:p.use_smooth=True
 vg=ob.vertex_groups.new(name='Head');vg.add(list(range(len(verts))),1,'REPLACE');mod=ob.modifiers.new('Eye follows head','ARMATURE');mod.object=rig;ob.parent=rig
s.frame_set(1);s.render.filepath=str(OUT/'visage-detail-test.png');bpy.ops.render.render(write_still=True)
