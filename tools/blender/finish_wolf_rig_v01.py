"""Anatomical first-pass wolf rig, mouth lining, jaw control and review poses."""
import bpy, math, json, hashlib
import numpy as np
from pathlib import Path
from mathutils import Vector, Matrix, Quaternion
ROOT=Path('/Users/sayanth/Desktop/werewolf'); OUT=ROOT/'art/blender/loup-rig-v01'
s=bpy.context.scene;o=s.objects['Wolf_Body']
assert not any(x.type=='ARMATURE' for x in s.objects)
S=2.1/.994725
# Bone positions refer to the imported geometry, before normalization.
spec={}
def bone(n,h,t,p=None):spec[n]=(Vector(h),Vector(t),p)
bone('Root',(0,0,0),(0,0,.10))
bone('Hips',(0,.015,.44),(0,.01,.54),'Root')
bone('Spine',(0,.01,.54),(0,.025,.63),'Hips')
bone('Chest',(0,.025,.63),(0,.015,.735),'Spine')
bone('Neck',(0,.015,.735),(0,-.08,.815),'Chest')
bone('Head',(0,-.08,.815),(0,-.15,.925),'Neck')
bone('Jaw',(0,-.193,.807),(0,-.295,.754),'Head')
for side,sign in [('L',1),('R',-1)]:
 def b(n,h,t,p):bone(n+'.'+side,(sign*h[0],h[1],h[2]),(sign*t[0],t[1],t[2]),p if p in spec else p+'.'+side)
 b('Clavicle',(.045,.015,.735),(.175,.015,.725),'Chest')
 b('UpperArm',(.175,.015,.725),(.249,-.035,.590),'Clavicle')
 b('LowerArm',(.249,-.035,.590),(.288,-.075,.440),'UpperArm')
 b('Hand',(.288,-.075,.440),(.304,-.098,.372),'LowerArm')
 for i,(x,z) in enumerate([(.271,.385),(.295,.351),(.319,.348),(.337,.367)]):
  b('Claw'+str(i+1), (x,-.10,z+.025),(x-.008,-.14,z-.015),'Hand')
 b('UpperLeg',(.105,.02,.475),(.175,-.055,.300),'Hips')
 b('LowerLeg',(.175,-.055,.300),(.182,.045,.155),'UpperLeg')
 b('Hock',(.182,.045,.155),(.217,-.075,.054),'LowerLeg')
 b('Foot',(.217,-.075,.054),(.240,-.190,.024),'Hock')
 b('Ear',(.077,-.112,.927),(.112,-.103,.987),'Head')
for i,(h,t) in enumerate(zip([(0,.065,.47),(0,.20,.41),(0,.34,.32),(0,.43,.20)],[(0,.20,.41),(0,.34,.32),(0,.43,.20),(0,.44,.12)])):
 bone('Tail'+str(i+1),h,t,'Hips' if i==0 else 'Tail'+str(i))
ad=bpy.data.armatures.new('Wolf_Skeleton');rig=bpy.data.objects.new('Wolf_Rig',ad);s.collection.objects.link(rig)
bpy.ops.object.select_all(action='DESELECT');rig.select_set(True);bpy.context.view_layer.objects.active=rig
bpy.ops.object.mode_set(mode='EDIT')
for n,(h,t,p) in spec.items():
 b=ad.edit_bones.new(n);b.head=h*S;b.tail=t*S
 if p:b.parent=ad.edit_bones[p]
 b.use_deform=n!='Root'
bpy.ops.object.mode_set(mode='OBJECT');rig.show_in_front=True
# Region-aware distance skinning avoids cross-influence between tail/legs and fingers/thighs.
pts=np.array([tuple(v.co) for v in o.data.vertices]); names=[n for n in spec if n!='Root' and n!='Jaw']
dist=[]
for n in names:
 h,t,_=spec[n];h=np.array(h);d=np.array(t)-h
 u=np.clip(((pts-h)*d).sum(axis=1)/(d*d).sum(),0,1)
 dist.append(np.linalg.norm(pts-(h+u[:,None]*d),axis=1))
dist=np.array(dist).T
x,y,z=pts.T
for j,n in enumerate(names):
 allowed=np.ones(len(pts),dtype=bool)
 if n.startswith('Tail'):allowed=(y>.115)&(z<.53)
 elif n.endswith(('.L','.R')):
  allowed=x>0 if n.endswith('.L') else x<0
  if n.startswith(('Clavicle','UpperArm','LowerArm','Hand','Claw')):allowed &= (np.abs(x)>.16)&(z>.29)
  if n.startswith(('UpperLeg','LowerLeg','Hock','Foot')):allowed &= (z<.56)&~((y>.15)&(np.abs(x)<.10))
  if n.startswith('Ear'):allowed &= z>.924
 elif n in ('Hips','Spine','Chest'):allowed &= ~((y>.15)&(z<.45))
 elif n in ('Head','Neck'):allowed &= z>.65
 dist[~allowed,j]=100
idx=np.argsort(dist,axis=1)[:,:3];ds=np.take_along_axis(dist,idx,axis=1)
w=np.exp(-((ds-ds[:,0,None])/.025)**2);w/=w.sum(axis=1)[:,None]
vg={n:o.vertex_groups.new(name=n) for n in names+['Jaw']}
def smooth(a,b,v):
 t=max(0,min(1,(v-a)/(b-a)));return t*t*(3-2*t)
weights=[]
for i,v in enumerate(o.data.vertices):
 xx,yy,zz=v.co
 d={names[int(j)]:float(a) for j,a in zip(idx[i],w[i]) if a>.0001}
 # The whole muzzle must remain rigid with the skull; only the lower jaw opens.
 hm=smooth(.74,.825,zz)
 if yy<-.19 and zz>.72:hm=1
 if hm:
  d={n:a*(1-hm) for n,a in d.items()};d['Head']=d.get('Head',0)+hm
 # Ramp at hinge, then rigid lower teeth/chin. Opening line follows the actual sloping gape.
 line=.807+.39*(yy+.193)
 jw=(1-smooth(line-.004,line+.002,zz))*smooth(.70,.73,zz)*(1-smooth(-.218,-.181,yy))*(1-smooth(.055,.095,abs(xx)))
 if jw:d={n:a*(1-jw) for n,a in d.items()};d['Jaw']=jw
 d={n:a for n,a in d.items() if a>.0001};total=sum(d.values())
 for n,a in d.items():vg[n].add([i],a/total,'REPLACE')
 weights.append(jw)
 v.co*=S
mod=o.modifiers.new('Wolf deformation','ARMATURE');mod.object=rig;mod.use_deform_preserve_volume=True;o.parent=rig
# Explicit jaw opening blendshape, suitable for the game's amplitude driver later.
o.shape_key_add(name='Basis');key=o.shape_key_add(name='MouthOpen')
pivot=spec['Jaw'][0]*S
rot=Matrix.Rotation(math.radians(8),3,'X')
for i,v in enumerate(o.data.vertices):key.data[i].co=v.co+weights[i]*(rot@(v.co-pivot)+pivot-v.co)
# Mouth lining is a closed, dark volume, hidden behind lips and teeth.
def mat(name,color,roughness):
 m=bpy.data.materials.new(name);m.use_nodes=True
 p=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED');p.inputs['Base Color'].default_value=(*color,1);p.inputs['Roughness'].default_value=roughness
 return m
liningmat=mat('Mouth interior',(.025,.005,.007),.85);tonguemat=mat('Tongue muted',(.17,.044,.048),.60)
def oval(name,center,radii,material,jaw):
 verts=[];faces=[];rings=14;segments=32
 for i in range(rings+1):
  ph=math.pi*i/rings
  for j in range(segments):
   th=math.tau*j/segments
   verts.append(((center[0]+radii[0]*math.sin(ph)*math.cos(th))*S,(center[1]+radii[1]*math.sin(ph)*math.sin(th))*S,(center[2]+radii[2]*math.cos(ph))*S))
 for i in range(rings):
  for j in range(segments):
   a=i*segments+j;b=i*segments+(j+1)%segments;faces.append((a,b,b+segments,a+segments))
 me=bpy.data.meshes.new(name);me.from_pydata(verts,[],faces);me.update();ob=bpy.data.objects.new(name,me);s.collection.objects.link(ob);me.materials.append(material)
 for p in me.polygons:p.use_smooth=True
 g=ob.vertex_groups.new(name='Jaw' if jaw else 'Head');g.add(list(range(len(verts))),1,'REPLACE');md=ob.modifiers.new('Mouth follows skeleton','ARMATURE');md.object=rig;ob.parent=rig
 ob.shape_key_add(name='Basis');k=ob.shape_key_add(name='MouthOpen')
 for i,v in enumerate(me.vertices):
  influence=1 if jaw else (1-smooth(.765*S,.803*S,v.co.z))
  k.data[i].co=v.co+influence*(rot@(v.co-pivot)+pivot-v.co)
 d=k.driver_add('value').driver;d.expression='opening';var=d.variables.new();var.name='opening';var.targets[0].id=o;var.targets[0].data_path='data.shape_keys.key_blocks["MouthOpen"].value'
 return ob
lining=oval('Mouth_Lining',(0,-.230,.786),(.038,.062,.032),liningmat,False)
tongue=oval('Tongue',(0,-.267,.764),(.023,.033,.0055),tonguemat,True)
# Bone rotations are directly editable. Conservative review animation, not final locomotion.
for p in rig.pose.bones:p.rotation_mode='XYZ'
s.render.fps=24;s.frame_start=1;s.frame_end=120
for f in [1,30,60,90,120]:
 phase=math.tau*(f-1)/119
 for n,axis,amount in [('Chest',0,.015),('Neck',1,.045),('Head',1,.16),('Tail1',0,.08),('Tail2',1,.10),('UpperArm.L',2,.035),('UpperArm.R',2,-.035),('LowerArm.L',0,.04),('LowerArm.R',0,-.04),('Ear.L',0,.05),('Ear.R',0,-.05)]:
  p=rig.pose.bones[n];p.rotation_euler[axis]=math.sin(phase)*amount;p.keyframe_insert(data_path='rotation_euler',frame=f)
 key.value=max(0,math.sin(phase))*.7;key.keyframe_insert(data_path='value',frame=f)
s.frame_set(1)
rig['usage']='FK rig: Root/Hips/Spine/Chest/Neck/Head/Jaw, arms/claws, digitigrade legs, ears and tail. MouthOpen blendshape is the preferred speech control; do not double it with Jaw rotation.'
rig['status']='First-pass deformation study; no Unity integration or production walk cycle.'
# Camera and lights for actual material renders.
world=bpy.data.worlds.new('Wolf studio');s.world=world;world.use_nodes=True
bg=next(n for n in world.node_tree.nodes if n.type=='BACKGROUND');bg.inputs[0].default_value=(.16,.18,.21,1);bg.inputs[1].default_value=.4
for name,pos,power,size in [('Key',(-3,-4,5),650,4),('Fill',(3,-2,3),350,3),('Rim',(1,3,4),800,3)]:
 ld=bpy.data.lights.new(name,'AREA');lo=bpy.data.objects.new(name,ld);s.collection.objects.link(lo);lo.location=pos;ld.energy=power;ld.shape='DISK' if 'DISK' in [i.identifier for i in ld.bl_rna.properties['shape'].enum_items] else ld.shape;ld.size=size;lo.rotation_euler=(Vector((0,0,1))-lo.location).to_track_quat('-Z','Y').to_euler()
c=bpy.data.cameras.new('Review');cam=bpy.data.objects.new('Review',c);s.collection.objects.link(cam);s.camera=cam
cam.location=(3,-5,2.7);cam.rotation_euler=(Vector((0,-.1,1.1))-cam.location).to_track_quat('-Z','Y').to_euler();c.type='ORTHO';c.ortho_scale=2.55
try:s.render.engine='CYCLES'
except TypeError:pass
s.cycles.samples=16
s.render.resolution_x=900;s.render.resolution_y=1000;s.render.resolution_percentage=100
s.render.image_settings.file_format='PNG' if 'PNG' in [i.identifier for i in s.render.image_settings.bl_rna.properties['file_format'].enum_items] else s.render.image_settings.file_format
# Numeric audit, with every weight normalized and finite.
maxerr=max(abs(sum(g.weight for g in v.groups)-1) for v in o.data.vertices)
report={'source':'loup.glb','source_sha256':hashlib.sha256((ROOT/'loup.glb').read_bytes()).hexdigest(),'vertices':len(o.data.vertices),'triangles':len(o.data.polygons),'bones':len(ad.bones),'height_m':2.1,'unweighted':sum(not v.groups for v in o.data.vertices),'max_weight_error':maxerr,'jaw_weighted_vertices':sum(w>.01 for w in weights),'status':'Prototype FK + MouthOpen. Original teeth retained; gaze eyes not separately rigged. No Unity integration.'}
(OUT/'rig-report.json').write_text(json.dumps(report,indent=2))
bpy.ops.file.pack_all();bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'loup-rig-v01.blend'))
print(json.dumps(report))
for a in bpy.context.screen.areas:
 if a.type=='VIEW_3D':
  r=a.spaces.active.region_3d;r.view_rotation=Quaternion((1,0,0),math.pi/2);r.view_location=Vector((0,-.25,1.69));r.view_distance=1.0
bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
