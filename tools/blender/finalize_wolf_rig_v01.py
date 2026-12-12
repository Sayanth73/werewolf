import bpy,math,json
from pathlib import Path
from mathutils import Vector,Matrix
OUT=Path('/Users/sayanth/Desktop/werewolf/art/blender/loup-rig-v01')
s=bpy.context.scene;o=s.objects['Wolf_Body'];rig=s.objects['Wolf_Rig'];S=2.1/.994725
# Store final mouth geometry and skinning audit, not only the initial study values.
report=json.loads((OUT/'rig-report.json').read_text())
report['max_weight_error']=max(abs(sum(g.weight for g in v.groups)-1) for v in o.data.vertices)
report['jaw_weighted_vertices']=sum(any(g.group==o.vertex_groups['Jaw'].index and g.weight>.01 for g in v.groups) for v in o.data.vertices)
report['render_checks']=['corps-repos.png','corps-mouvement.png','bouche-repos.png','bouche-ouverte.png']
report['limits']=['FK prototype; no IK foot controls','Existing teeth retained; not a reconstructed dental arcade','Eyes remain part of head mesh','Claws grouped per digit, without phalange-level production rig','No Unity integration, no walk cycle']
# Check evaluated meshes at distinct times for finite positions.
checks=[]
for f in [1,30,60,90,120]:
 s.frame_set(f);ev=o.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh()
 checks.append({'frame':f,'finite':all(math.isfinite(c) for v in me.vertices for c in v.co),'vertices':len(me.vertices)})
 ev.to_mesh_clear()
report['deformation_checks']=checks
(OUT/'rig-report.json').write_text(json.dumps(report,indent=2))
s.frame_set(1);cam=s.camera;cam.location=(3,-5,2.7);cam.rotation_euler=(Vector((0,0,1.08))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=2.48
s.render.resolution_x=700;s.render.resolution_y=800
bpy.context.view_layer.objects.active=o
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'loup-rig-v01.blend'))
# Small actual render sequence: full body, then mouth close-up.
(OUT/'frames').mkdir(exist_ok=True)
s.cycles.samples=8;s.render.resolution_x=480;s.render.resolution_y=540

def render_review_batch(start,end):
 for i in range(start,end):
  f=1+round((i%24)*119/23);s.frame_set(f)
  if i<24:pos=(3,-5,2.7);target=(0,0,1.08);scale=2.48
  else:pos=(2,-4,1.9);target=(0,-.47,1.78);scale=.65
  cam.location=pos;cam.rotation_euler=(Vector(target)-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale
  s.render.filepath=str(OUT/'frames'/f'{i:04d}.png');bpy.ops.render.render(write_still=True)
 print('Frames',start,end,'rendered')
print(json.dumps(report))
