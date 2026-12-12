"""Local Blender regression: preserve neutral/nose/body and lip loop order.
Reference plugin04 §§1–2,5,8: art only, no gameplay changes.
"""
import bpy,json,math
from pathlib import Path
root=Path(__file__).resolve().parents[2]
m=bpy.data.objects['Villageois_Proxy_Animation'].data
with bpy.data.libraries.load(str(root/'art/blender/face-retopology-v03/character-face-v03.blend'),link=False) as (src,dst):
 dst.meshes=[m.name] if m.name in src.meshes else []
old=dst.meshes[0]
assert len(old.vertices)==len(m.vertices)
parts=m.attributes['FacePart'].data
# Unity integration lifts the internal tongue; exterior neutral skin is invariant.
neutral=max((a.co-b.co).length for i,(a,b) in enumerate(zip(old.vertices,m.vertices)) if parts[i].value in (0,1))
assert neutral<1e-7
keys=m.shape_keys.key_blocks
results={}
for name in ['JawOpen','Viseme_A','Viseme_O','Viseme_M']:
 k=keys[name]; counts=[]
 for weight in [0,.25,.5,.75,1]:
  pts=[v.co.lerp(k.data[i].co,weight) for i,v in enumerate(m.vertices)]
  assert all(math.isfinite(c) for p in pts for c in p)
  flipped=0
  for face in m.polygons:
   if face.material_index!=1:continue
   vs=[pts[i] for i in face.vertices]
   area=sum(p.x*vs[(j+1)%len(vs)].z-vs[(j+1)%len(vs)].x*p.z for j,p in enumerate(vs))
   if area < -1e-9:flipped+=1
  counts.append(flipped)
 results[name]={'frontProjectionInversionsAtFiveWeights':counts}
# Compare nose and body to previous approved-for-review deformation, not to an assumed anatomy.
keep=[i for i,v in enumerate(m.vertices) if v.co.z>1.564 or v.co.z<1.425]
maxoutside=max((keys['Viseme_O'].data[i].co-old.shape_keys.key_blocks['Viseme_O'].data[i].co).length for i in keep)
assert maxoutside<1e-7
r={'neutralMaxDeltaMetres':neutral,'noseAndBodyMaxDeltaMetres':maxoutside,'poseChecks':results,'scope':'geometric checks, not aesthetic approval or full collision proof'}
(root/'artifacts/art/face-retopology-v04/geometry-review.json').write_text(json.dumps(r,indent=2))
print(r)
assert all(not any(p['frontProjectionInversionsAtFiveWeights']) for p in results.values()), 'Lip support loop inversion'
