import sys,os,numpy as np
sys.path.insert(0,os.getcwd());sys.dont_write_bytecode=True
import bpy as b
from rig import *
from time import monotonic

def meshpos(mesh):
 v=np.empty((len(mesh.vertices),3),'f4')
 mesh.vertices.foreach_get('co',v.ravel());return v

def run(case):
 assis='vote' in case
 b.ops.wm.read_factory_settings(use_empty=True)
 objects=[]
 with np.load('brut/'+case+'.npz') as data:
  for i in range(int(data['nombre'])):
   n=str(data[f'n{i}']);m=str(data[f'm{i}'])
   v=data[f'v{i}']*np.array([.01,-.01,.01],dtype='f4')
   f=data[f'f{i}'][:,::-1].copy()
   mesh=b.data.meshes.new(n);obj=b.data.objects.new(n,mesh)
   b.context.collection.objects.link(obj)
   mesh.vertices.add(len(v));mesh.vertices.foreach_set('co',v.flatten())
   mesh.loops.add(f.size);mesh.loops.foreach_set('vertex_index',f.flatten())
   mesh.polygons.add(len(f));mesh.polygons.foreach_set('loop_start',np.arange(0,f.size,3,dtype='i4'))
   mesh.update()
   obj['zone']=str(data[f'z{i}'])
   objects.append(obj)
   for k in [k for k in data.files if k.startswith(f'k{i}_')]:
    if not mesh.shape_keys:obj.shape_key_add(name='Basis')
    key=obj.shape_key_add(name=k.split('_',1)[1])
    key.data.foreach_set('co',(data[k]*np.array([.01,-.01,.01],dtype='f4')).flatten())
 print(case,len(objects),'meshes',sum(len(o.data.vertices) for o in objects),'verts',flush=True)
 a=rig(objects,assis)
 def evaluated(o):
  return meshpos(o.evaluated_get(b.context.evaluated_depsgraph_get()).data)
 def locate(label,zone):
  return next(o for o in objects if o['zone']==zone and label.lower() in o.name.lower())
 appui=locate('Main et','bras.R')
 left=locate('Main et','bras.L')
 apppos=meshpos(appui.data)
 leftpos=meshpos(left.data)
 def checkweights():
  use=set(); max_rest=0
  for o in objects:
   if o['zone']=='decor':
    assert o.parent is None and not o.modifiers
    continue
   assert o.parent==a and len(o.modifiers)==1
   use.update(o.vertex_groups.keys())
   assert all(len(v.groups)<=4 and abs(sum(g.weight for g in v.groups)-1)<1e-5 for v in o.data.vertices)
   max_rest=max(max_rest,np.abs(evaluated(o)-meshpos(o.data)).max())
  print('bones',len(a.data.bones),'mesh groups',len(use),'nonskinned',set(a.data.bones.keys())-use,'max rest delta mm',max_rest*1000,flush=True)
  assert max_rest<.000002
 checkweights()
 start=monotonic()
 act=animer(a,assis)
 print('animated',act.name,act.frame_range,'curves',len(act.fcurves),'time',monotonic()-start,flush=True)
 lb=a.pose.bones['Index.03.L'];rb=a.pose.bones['Index.03.R'];head=a.pose.bones['Head']
 if not assis:
  handle=locate('Anse','lanterne'); grip=np.array(a.data.bones['Hand.L'].matrix_local.inverted())
  handle_ref=meshpos(handle.data) @ grip[:3,:3].T + grip[:3,3]
 edge=np.empty((len(left.data.edges),2),dtype='i4');left.data.edges.foreach_get('vertices',edge.ravel())
 lengths=lambda p:np.linalg.norm(p[edge[:,0]]-p[edge[:,1]],axis=1)
 rest=lengths(leftpos);valid=rest>.0005
 trajectory=[]; metrics=[];regions=[]
 from mathutils.bvhtree import BVHTree
 polys=[tuple(p.vertices) for p in left.data.polygons]
 nail=locate('Ongles','bras.L')
 idxs=[v.index for v in nail.data.vertices if v.groups[0].group==nail.vertex_groups['Index.03.L'].index]
 if assis:
  eligible=apppos[:,1]<-.231
  print('appui mm au-dessus table', (apppos[eligible,2].min()-1.025)*1000)
 for f in range(1,73):
  b.context.scene.frame_set(f)
  Q=np.array([i.matrix for i in a.pose.bones])
  if f in [1,6,16,27,36,54,72]:
   for obj in objects:
    if obj['zone']=='decor': continue
    verts=evaluated(obj)
    assert np.isfinite(verts).all(), (obj.name,f)
    if obj['zone'].startswith('bottes'):
     assert np.abs(verts-meshpos(obj.data)).max()<1e-5
  if f==1: print('Action',act.name, len(a.data.bones), flush=True)

  assert np.isfinite(Q).all()
  if f==1:first=Q
  palmdelta=np.linalg.norm(evaluated(appui)-apppos,axis=1).max()
  lpos=evaluated(left);diff=lengths(lpos)[valid]/rest[valid]
  if assis or f in [1,36,72]:
   tree=BVHTree.FromPolygons(lpos.tolist(),polys,all_triangles=True)
   collision=[(i,j) for i,j in tree.overlap(tree) if i<j and not set(polys[i]).intersection(polys[j])]
   nn=evaluated(nail)[idxs]
   signed=[]
   for v in nn:
    q,normal,j,dis=tree.find_nearest(v)
    signed.append((Vector(v)-q).dot(normal)*1000.)
   print('Frame',f,'self hit',len(collision),'nail signed range mm',np.round(np.percentile(signed,[0,50,100]),3),flush=True)
  tracked=np.flatnonzero(valid)[np.argmax(diff)]
  minz=lpos[:,2].min()
  lamperr=0
  if not assis:
   cur=np.array(a.pose.bones['Hand.L'].matrix.inverted())
   xyz=evaluated(handle) @ cur[:3,:3].T+cur[:3,3]
   lamperr=np.linalg.norm(xyz-handle_ref,axis=1).max()
  trajectory.append([*lb.tail,*rb.tail,*head.tail])
  metrics.append([palmdelta*1000,minz*1000,lamperr*1000,diff.min(),diff.max(),np.quantile(diff,.999)])
  regions.append(leftpos[edge[tracked]].mean(axis=0))
 print('loop',np.abs(Q-first).max(),flush=True)
 print('metrique mm décalage droite; minz gauche; anse; arêtes mini/maxi/p999',flush=True)
 for fn in [np.min,np.max]:print(fn(metrics,axis=0),flush=True)
 print('worst point',regions[np.argmax(np.array(metrics)[:,4])])
 print('tip xyz main gauche, droite, tete aux images 1 6 16 26 32 44 56 72')
 print((np.array(trajectory)[[0,5,15,25,31,43,55,71]]*100).round(3),flush=True)
 print('amplitude cm',np.ptp(trajectory,axis=0)*100,flush=True)
 print('performance time',monotonic()-start,flush=True)
import hashlib
for case in sys.argv[sys.argv.index('--')+1:]:
 print('Source',case,hashlib.sha256(open('brut/'+case+'.npz','rb').read()).hexdigest(),flush=True)
 run(case)
