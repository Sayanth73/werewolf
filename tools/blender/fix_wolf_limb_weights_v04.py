"""Separate lower arm/hand and thigh envelopes on the detailed wolf, no decimation."""
import bpy,math,json
import numpy as np
from pathlib import Path
s=bpy.data.scenes['Loup_Visage_v02'];bpy.context.window.scene=s
o=s.objects['Wolf_Body_Detail'];rig=s.objects['Wolf_Rig_v02'];S=2.1/.994725
p=np.empty(len(o.data.vertices)*3,dtype=np.float32);o.data.vertices.foreach_get('co',p);p=p.reshape(-1,3)/S
x,y,z=p.T
# The air gap between forearm and thigh is measured from rest-mesh cross sections.
edge=np.interp(z,[.28,.35,.40,.45,.50,.55,.60],[.235,.23,.22,.21,.20,.18,.17])
arm=(np.abs(x)>edge)&(z>.28)&(z<.60)&(y<.13)
trunk=(np.abs(x)<=edge)&(z<.56)
groups={g.index:g.name for g in o.vertex_groups};vg={g.name:g for g in o.vertex_groups}
armnames=[n for n in vg if n.startswith(('Clavicle','UpperArm','LowerArm','Hand','Claw'))]
legnames=[n for n in vg if n.startswith(('UpperLeg','LowerLeg','Hock','Foot'))]+['Hips','Spine']
def weights(point,names):
 distances=[]
 for name in names:
  b=rig.data.bones[name];a=np.array(b.head_local)/S;v=(np.array(b.tail_local)-np.array(b.head_local))/S
  t=np.clip(np.dot(point-a,v)/np.dot(v,v),0,1)
  distances.append(float(np.linalg.norm(point-a-v*t)))
 order=np.argsort(distances)[:3];d=np.array(distances)[order];w=np.exp(-((d-d[0])/.020)**2);w/=w.sum()
 return {names[i]:float(a) for i,a in zip(order,w) if a>.00001}
changed=0
for i in np.flatnonzero(arm|trunk):
 v=o.data.vertices[int(i)];old={groups[g.group]:g.weight for g in v.groups}
 if arm[i]:
  side='.L' if x[i]>0 else '.R';names=[n for n in armnames if n.endswith(side)]
  if z[i]>.48:names=[n for n in names if not n.startswith(('Claw','Hand'))]
  new=weights(p[i],names)
 else:
  new={n:w for n,w in old.items() if n not in armnames}
  if len(new)==len(old):continue
  if sum(new.values())<.0001:
   side='.L' if x[i]>0 else '.R';new=weights(p[i],[n for n in legnames if not n.endswith(('.L','.R')) or n.endswith(side)])
 total=sum(new.values())
 for n in old:vg[n].remove([int(i)])
 for n,w in new.items():vg[n].add([int(i)],w/total,'REPLACE')
 changed+=1
out=Path('/Users/sayanth/Desktop/werewolf/art/blender/loup-rig-v04');out.mkdir(parents=True,exist_ok=True)
report={'changed_vertices':changed,'vertices':len(o.data.vertices),'triangles':len(o.data.polygons),'lower_body_arm_influence_vertices':sum(any(groups[g.group] in armnames and g.weight>1e-6 for g in o.data.vertices[int(i)].groups) for i in np.flatnonzero(trunk))}
(out/'weight-repair.json').write_text(json.dumps(report,indent=2));print(report)
bpy.ops.wm.save_as_mainfile(filepath=str(out/'loup-rig-v04.blend'))
