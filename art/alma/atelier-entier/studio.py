import bpy as b, numpy as np,sys
from mathutils import Vector
from pathlib import Path
args=sys.argv[sys.argv.index('--')+1:]
w,samples=map(int,args[:2])
name=args[2]
assis='vote' in name
from math import radians,sin,cos
sys.path.insert(0,str(Path(__file__).parent))
palette={'Peau':(.49,.382,.337),'Ongle':(.612,.335,.275),'Bois':(.12,.052,.031),'Bronze':(.344,.145,.036),'Or':(.86,.42,.063),'Fer':(.125,.064,.049),'Nuit':(.05,.035,.123),'Indigo':(.099,.078,.191),'Bleuet':(.217,.168,.331),'Cuir':(.146,.059,.034),'Cognac':(.31,.124,.061),'Talon':(.047,.025,.019),'Lacet':(.49,.226,.096),'Ombre':(.091,.039,.025),'Sol':(.084,.068,.065),'Jupe':(.059,.137,.146)}
def aim(cam,pos,target):
 cam.location=pos;cam.rotation_euler=(target-Vector(pos)).to_track_quat('-Z','Y').to_euler()

palette.update({'Peau':(.558,.451,.387),'Ivoire':(.969,.88,.787),'Bistre':(.132,.064,.045),'OmbrePli':(.247,.159,.137),'Sourcil':(.039,.022,.019),'Bouche':(.039,.009,.013),'Os':(.728,.598,.436),'Limbique':(.029,.015,.011),'Iris':(.089,.054,.033),'Pupille':(.006,.003,.004),'Eclat':(1,.986,.874),'Carmin':(.316,.193,.162),'Commissure':(.073,.024,.028),'Rose':(.484,.298,.259),'Narine':(.151,.076,.054),'Creme':(.909,.731,.526),'Lin':(.8,.584,.405),'Brique':(.396,.117,.071),'Liseron':(.145,.25,.227),'Pollen':(.88,.484,.117)})
palette.update({'Brun': (0.031, 0.02, 0.022), 'Acajou': (0.055, 0.029, 0.022), 'Charbon': (0.015, 0.01, 0.015), 'Reflet': (0.095, 0.046, 0.028), 'Safran': (0.91, 0.409, 0.062), 'SafranOmbre': (0.48, 0.139, 0.027), 'SafranClair': (1, 0.626, 0.169)})

if Path('accessoires.py').exists():
 import ast
 tree=ast.parse(open('accessoires.py').read())
 for nd in tree.body:
  if isinstance(nd,ast.Assign) and getattr(nd.targets[0],'id','')=='palette_accessoires':palette.update(ast.literal_eval(nd.value))
objects=[]
if True:
 b.ops.wm.read_factory_settings(use_empty=True)
 s=b.context.scene;s.render.engine='CYCLES';s.cycles.samples=samples;s.cycles.use_denoising=False;s.cycles.max_bounces=3
 s.render.use_persistent_data=True
 s.view_settings.view_transform='AgX';s.view_settings.look='AgX - Medium High Contrast'
 s.world=b.data.worlds.new('Ambiance');s.world.use_nodes=True
 nt=s.world.node_tree;bg=nt.nodes['Background'];bg.inputs[0].default_value=(.131,.123,.143,1)
 def new(typ):return nt.nodes.new('ShaderNode'+typ)
 def link(a,i,c,j):nt.links.new(a.outputs[i],c.inputs[j])
 light=new('LightPath');mix=new('MixShader');paper=new('Background');tc=new('TexCoord');ramp=new('ValToRGB');rad=new('VectorMath');rad.operation='DISTANCE'
 rad.inputs[1].default_value=(.51,.55,0);ramp.color_ramp.elements[0].color=(.135,.103,.104,1);ramp.color_ramp.elements[1].position=.756;ramp.color_ramp.elements[1].color=(.011,.012,.024,1)
 link(light,0,mix,0);link(bg,0,mix,1);link(paper,0,mix,2);link(mix,0,nt.nodes['World Output'],0)
 link(tc,'Window',rad,0);link(rad,'Value',ramp,0);link(ramp,0,paper,0)
 def make(n,d):
  ob=b.data.objects.new(n,d);s.collection.objects.link(ob);return ob

 data=np.load('brut/'+name+'.npz',allow_pickle=False)
 for i in range(int(data['nombre'])):
  label,m=str(data['n%d'%i]),str(data['m%d'%i])
  v=data['v%d'%i]*np.array([.01,-.01,.01],dtype='f4')
  f=data['f%d'%i][:,::-1].copy()
  mesh=b.data.meshes.new(label);ob=make(label,mesh)
  mesh.vertices.add(len(v));mesh.vertices.foreach_set('co',v.flatten())
  mesh.loops.add(f.size);mesh.loops.foreach_set('vertex_index',f.flatten())
  mesh.polygons.add(len(f));mesh.polygons.foreach_set('loop_start',np.arange(0,f.size,3,dtype='i4'));mesh.polygons.foreach_set('use_smooth',np.ones(len(f),dtype=bool))
  mesh.update()

  ob['zone']=str(data[f'z{i}']);objects.append(ob)
  for k in [k for k in data.files if k.startswith(f'k{i}_')]:
   if not mesh.shape_keys:ob.shape_key_add(name='Basis')
   key=ob.shape_key_add(name=k.split('_',1)[1])
   key.data.foreach_set('co',(data[k]*np.array([.01,-.01,.01],dtype='f4')).flatten())
  mn=m+(' · teint' if 'c%d'%i in data.files else '')
  if mn in b.data.materials and 'c%d'%i not in data.files:
   mesh.materials.append(b.data.materials[mn]);continue
  mat=b.data.materials.new(mn);mat.use_nodes=True;node=mat.node_tree.nodes['Principled BSDF']
  node.inputs['Base Color'].default_value=(*palette[m],1);node.inputs['Roughness'].default_value=.36 if m in ['Or','Fer','Bronze','Ongle','Cuir'] else .64
  if m in ['Or','Fer','Bronze']:node.inputs['Metallic'].default_value=.72
  if 'c%d'%i in data.files:
   col=mesh.color_attributes.new(name='Color',type='FLOAT_COLOR',domain='POINT')
   rgba=np.column_stack([data['c%d'%i]*np.array(palette[m])[None,:],np.ones(len(v))]).astype('f4')
   col.data.foreach_set('color',rgba.flatten())
   attr=mat.node_tree.nodes.new('ShaderNodeVertexColor');attr.layer_name='Color'
   mat.node_tree.links.new(attr.outputs[0],node.inputs['Base Color'])

  if m in ['Eclat','Luciole','Ambre']:
   node.inputs['Emission Color'].default_value=(*palette[m],1);node.inputs['Emission Strength'].default_value={'Eclat':1.72,'Luciole':6,'Ambre':3.7}[m]
  if m in ['Acajou','Reflet','Brun','Charbon']:node.inputs['Roughness'].default_value=.386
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
center=Vector((0,0,1.20))
for n,p,power,size,c in [
 ('Fenêtre',(-1.65,-2.07,2.68),92,1.6,(1,.853,.73)),('Bord',(.61,1.22,2.38),114,.96,(1,.622,.343)),('Velours',(1.76,-.72,1.62),43,1.85,(.71,.816,1.)),('Lune',(-1.25,.61,2.14),69,.85,(.695,.77,1.))]:
 l=make(n,b.data.lights.new(n,'AREA'));aim(l,p,center);l.data.shape='DISK';l.data.size=size;l.data.color=c;l.data.energy=power
if not assis:
 l=make('Lucioles',b.data.lights.new('Lucioles','POINT'));l.location=(.426,-.234,1.24);l.data.energy=2.85;l.data.color=(1,.39,.07);l.data.shadow_soft_size=.085
b.ops.mesh.primitive_cylinder_add(vertices=144,radius=1.31 if assis else .895,depth=.041,location=(0,0,.25945 if assis else -.02055))
floor=b.context.object;floor.name='Podium';floor.data.materials.append(b.data.materials.new('Ardoise'))
material=floor.data.materials[0];material.use_nodes=True;material.node_tree.nodes['Principled BSDF'].inputs[0].default_value=(.053,.046,.058,1)
bev=floor.modifiers.new('Chant','BEVEL');bev.width=.014;bev.segments=5
s.render.resolution_percentage=100
s.render.resolution_x=w
def cadre(view):
 cam.data.type='ORTHO';cam.data.lens=61
 cy=Vector((0.,-.017,1.534));sp=.46;ratio=1.23
 angle=0
 if view in ['face','clin','ouvert','rond','sourire']:angle=18
 elif view in ['profil','parole']:angle=110
 elif view=='plan':
  cy=Vector((.059,-.05,1.304));sp=1.144;ratio=1.
 elif view=='table':
  cam.data.type='PERSP';aim(cam,(-.64,-2.07,1.59),Vector((.089,-.145,1.269)));ratio=.875
 else:
  angle=int(view);sp=1.96;cy=Vector((0,0,.88));ratio=1.415
 if cam.data.type=='ORTHO':
  a=radians(angle);cam.data.ortho_scale=sp
  aim(cam,cy+Vector((sin(a)*5,-cos(a)*5,.33 if sp>1 else .038)),cy)
 s.render.resolution_y=round(w*ratio)
Path('essais').mkdir(exist_ok=True)
if args[3].startswith('export-'):
 from exporter import exporter
 exporter(s,objects,assis,cadre,args[3].split('-')[1]);args=args[:3]
for view in args[3:]:
 cadre(view)
 etats={'parole':{'MouthOpen':1},'clin':{'Blink.L':1,'Blink.R':1},'ouvert':{'MouthOpen':1.,'Brow.R':.41},'rond':{'MouthOpen':.31,'Pucker':1},'sourire':{'Smile':1.,'Brow.L':.54,'Part':.75}}
 for ob in objects:
  if ob.data.shape_keys:
   for key in ob.data.shape_keys.key_blocks[1:]:key.value=etats.get(view,{}).get(key.name,0.)
 s.render.filepath=str(Path('essais/'+name+'-'+view+'-raw.png').resolve())
 b.ops.render.render(write_still=True)
