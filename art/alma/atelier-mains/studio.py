import bpy as b, numpy as np,sys
from mathutils import Vector
from pathlib import Path
args=sys.argv[sys.argv.index('--')+1:]
w,samples=map(int,args[:2])
views={
 'vote':[((43.92,36.77,128.7),(.06,-1,.316),25.8),((43.5,37,128.6),(.83,.6,.34),24.2),((44.43,37.91,128.3),(.12,-.09,-1),28.75)],
 'appui':[((-4.09,37.66,104.56),(.07,-.39,1),25.83),((-.94,37.74,104.62),(.82,-.36,.198),24)],
 'prise':[((42.5,21.8,145.19),(.24,-1,.12),22.8),((41.96,21.92,145.07),(.96,-.24,-.06),21.4),((42,22,145.3),(.68,.59,.41),22.38)],
 'hanche':[((-12.9,16.19,99.81),(-.31,-1,.102),25.41),((-13.15,16.01,99.74),(.37,-1,.239),25.18)],
 'pieds':[((-1.86,2.,9.21),(-.27,-1,.068),55.3),((10,0,8),(.17,-1,.065),36)]}
palette={'Peau':(.49,.382,.337),'Ongle':(.612,.335,.275),'Bois':(.12,.052,.031),'Bronze':(.344,.145,.036),'Or':(.86,.42,.063),'Fer':(.125,.064,.049),'Nuit':(.05,.035,.123),'Indigo':(.099,.078,.191),'Bleuet':(.217,.168,.331),'Cuir':(.146,.059,.034),'Cognac':(.31,.124,.061),'Talon':(.047,.025,.019),'Lacet':(.49,.226,.096),'Ombre':(.091,.039,.025),'Sol':(.084,.068,.065),'Jupe':(.059,.137,.146)}
def aim(cam,pos,target):
 cam.location=pos;cam.rotation_euler=(target-Vector(pos)).to_track_quat('-Z','Y').to_euler()
for job in args[2:]:
 name,ver=job.split('-')
 b.ops.wm.read_factory_settings(use_empty=True)
 s=b.context.scene;s.render.engine='CYCLES';s.cycles.samples=samples;s.cycles.use_denoising=False;s.cycles.max_bounces=3
 s.render.use_persistent_data=True
 s.view_settings.view_transform='AgX';s.view_settings.look='AgX - Medium High Contrast'
 s.world=b.data.worlds.new('Ambiance');s.world.use_nodes=True
 nt=s.world.node_tree;bg=nt.nodes['Background'];bg.inputs[0].default_value=(.184,.158,.185,1)
 def new(typ):return nt.nodes.new('ShaderNode'+typ)
 def link(a,i,c,j):nt.links.new(a.outputs[i],c.inputs[j])
 light=new('LightPath');mix=new('MixShader');paper=new('Background');tc=new('TexCoord');ramp=new('ValToRGB');rad=new('VectorMath');rad.operation='DISTANCE'
 rad.inputs[1].default_value=(.51,.55,0);ramp.color_ramp.elements[0].color=(.135,.103,.104,1);ramp.color_ramp.elements[1].position=.756;ramp.color_ramp.elements[1].color=(.011,.012,.024,1)
 link(light,0,mix,0);link(bg,0,mix,1);link(paper,0,mix,2);link(mix,0,nt.nodes['World Output'],0)
 link(tc,'Window',rad,0);link(rad,'Value',ramp,0);link(ramp,0,paper,0)
 def make(n,d):
  ob=b.data.objects.new(n,d);s.collection.objects.link(ob);return ob
 data=np.load('renders/'+job+'.npz',allow_pickle=False)
 for i in range(len(data.files)//4):
  label,m=str(data['n%d'%i]),str(data['m%d'%i])
  v=data['v%d'%i]*np.array([.01,-.01,.01],dtype='f4')
  f=data['f%d'%i][:,::-1].copy()
  mesh=b.data.meshes.new(label);ob=make(label,mesh)
  mesh.vertices.add(len(v));mesh.vertices.foreach_set('co',v.flatten())
  mesh.loops.add(f.size);mesh.loops.foreach_set('vertex_index',f.flatten())
  mesh.polygons.add(len(f));mesh.polygons.foreach_set('loop_start',np.arange(0,f.size,3,dtype='i4'));mesh.polygons.foreach_set('use_smooth',np.ones(len(f),dtype=bool))
  mesh.update()
  mat=b.data.materials.new(m);mat.use_nodes=True;node=mat.node_tree.nodes['Principled BSDF']
  node.inputs['Base Color'].default_value=(*palette[m],1);node.inputs['Roughness'].default_value=.36 if m in ['Or','Fer','Bronze','Ongle','Cuir'] else .64
  if m in ['Or','Fer','Bronze']:node.inputs['Metallic'].default_value=.72
  if m=='Peau' and 'nuances' in data.files:
   col=mesh.color_attributes.new(name='Color',type='FLOAT_COLOR',domain='POINT')
   rgba=np.column_stack([data['nuances']*np.array(palette[m])[None,:],np.ones(len(v))]).astype('f4')
   col.data.foreach_set('color',rgba.flatten())
   attr=mat.node_tree.nodes.new('ShaderNodeVertexColor');attr.layer_name='Color'
   mat.node_tree.links.new(attr.outputs[0],node.inputs['Base Color'])
  if m=='Bois':
   nt=mat.node_tree
   tex=new('TexCoord');scale=new('VectorMath');scale.operation='MULTIPLY';scale.inputs[1].default_value=(.98,13,9)
   noise=new('TexNoise');noise.inputs['Scale'].default_value=6;noise.inputs['Detail'].default_value=5;noise.inputs['Distortion'].default_value=.32
   bump=new('Bump');bump.inputs['Strength'].default_value=.14;bump.inputs['Distance'].default_value=.0019
   cr=new('ValToRGB')
   for a,k,pos in zip(cr.color_ramp.elements,(.27,1.39),(.23,.72)):a.color=(*np.array(palette[m])*k,1);a.position=pos
   for tup in [(tex,'Object',scale,0),(scale,0,noise,0),(noise,0,cr,0),(noise,0,bump,'Height'),(bump,0,node,'Normal'),(cr,0,node,0)]:link(*tup)
  mesh.materials.append(mat)
 cam=make('Caméra',b.data.cameras.new('Objectif'));s.camera=cam;cam.data.type='ORTHO'
 center=Vector(views[name][0][0])*.01;center.y*=-1
 for n,p,power,size,c in [
 ('Fenêtre',(-.47,-.39,.69),8.55,.406,(1.,.812,.63)),('Liseré',(.32,.33,.45),7.15,.28,(1,.707,.402)),('Bleu',(.45,-.24,.23),1.75,.46,(.64,.738,1)),('Reflet',(-.3,.66,.24),6,.35,(.59,.66,1))]:
  l=make(n,b.data.lights.new(n,'AREA'));aim(l,center+Vector(p),center);l.data.shape='DISK';l.data.size=size;l.data.color=c;l.data.energy=power
 if name=='prise':
  l=make('Lucioles',b.data.lights.new('Lucioles','POINT'));l.location=(.428,-.231,1.24);l.data.energy=1.57;l.data.color=(1,.33,.073);l.data.shadow_soft_size=.07
 s.render.resolution_x=w;s.render.resolution_y=int(w*.82);s.render.resolution_percentage=100
 for j,(focus,angle,span) in enumerate(views[name]):
  if j<int(__import__("os").environ.get("DEBUT",0)):continue
  if j>=int(__import__('os').environ.get('VUES',10)):break
  pos=Vector(focus)*.01;pos.y*=-1;cam.data.ortho_scale=span*.01;aim(cam,pos+Vector(angle)*2,pos)
  if j==0 and ver=='2' and w>=760:
   b.context.preferences.filepaths.save_version=0
   b.ops.wm.save_as_mainfile(filepath=str(Path('sources/'+name+'.blend').resolve()),compress=True)
   b.ops.export_scene.gltf(filepath=str(Path('sources/'+name+'.glb').resolve()),export_format='GLB',export_yup=True)
  s.render.filepath=str(Path('renders/'+job+'-'+str(j)+'-raw.png').resolve())
  b.ops.render.render(write_still=True)
