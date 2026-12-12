"""Prépare les surfaces d'Alma en centimètres. Aucun rendu 2D n'est utilisé comme texture."""
from volume import *
from visage import face
from cheveux import cheveux
from couture import costume
from pathlib import Path
from scipy.spatial import cKDTree
import sys,fast_simplification as fs
base=Path('../atelier-mains/renders')
if not base.exists():base=Path('../Alma-Mains/renders')
def groups():
 for (label,mat),parts in pieces.items():
  v=np.concatenate([p for p,f in parts])
  off=np.r_[0,np.cumsum([len(p) for p,f in parts])]
  f=np.concatenate([f+off[k] for k,(p,f) in enumerate(parts)]).astype('i4')
  yield label,mat,v,f
def assemble(name,detail=.58,expr=False):
 assis='vote' in name
 data={};count=0;tris=0
 def add(zone,n,m,v,f,colors=None,morphs=None):
  nonlocal count,tris
  if not np.isfinite(v).all() or f.min()<0 or f.max()>=len(v):raise ValueError(n)
  i=count;count+=1;tris+=len(f)
  data[f'n{i}']=n;data[f'm{i}']=m;data[f'z{i}']=zone
  data[f'v{i}']=v.astype('f4');data[f'f{i}']=f.astype('i4')
  if colors is not None:data[f'c{i}']=colors.astype('f4')
  if morphs:
   for k,w in morphs.items():data[f'k{i}_{k}']=w.astype('f4')
 R=Rotation.from_euler('xyz',[-6,-3,-19] if assis else [5,-5,-18],degrees=True).as_matrix()
 def head(v):return (v*[1.084,1.041,1.075]+[0,.6,15.13])@R.T+([0,.85,137.6] if assis else [-.56,.86,137.6])
 def sculpt(**params):
  pieces.clear();face(max(detail,.57),**params)
  return {(n,m):(v,f) for n,m,v,f in groups()}
 original=sculpt()
 shapes={k:sculpt(**{kk:val}) for k,kk,val in [('MouthOpen','jaw',1),('Pucker','rounding',1),('Smile','grin',1),('Blink.L','blinkL',1),('Blink.R','blinkR',1),('Brow.L','browL',1),('Brow.R','browR',1),('Look','look',1),('Part','part',1)]} if expr else {}
 for (n,m),(v,f) in original.items():
  keys={k:head(a[n,m][0]) for k,a in shapes.items() if np.max(abs(a[n,m][0]-v))>.00001}
  col=None
  if n=='Visage':
   x,y,z=v.T
   warm=g((abs(x)-5.04)/2.3)*g((z+2.94)/1.81)*ease(y,1,4)+.47*g(x/1.5)*g((z+3.5)/1.4)*ease(y,8,10)
   col=1.-mul(warm,np.array([.043,.199,.166]))
  add('tete',n,m,head(v),f,col,keys)
 pieces.clear();cheveux(detail)
 for n,m,v,f in groups():add('tete',n,m,head(v),f)
 pieces.clear();costume(assis,detail)
 for n,m,v,f in groups():
  if not assis:
   x,_,z=v.T.copy()
   v[:,0]+=2.37*ease(z,62,99)-2.93*ease(z,92,137)
   v[:,2]+=.058*x*ease(z,89,127)
  add('cou' if m=='Peau' else 'costume',n,m,v,f)
 for pos,side in zip(['appui','vote'] if assis else ['hanche','prise'],'RL'):
  file=base/(pos+'-2.npz')
  for n,m,v,f in unwrap(file):
   lamp=n in ('Anse','Lanterne')
   if not lamp and n not in ('Main et avant-bras','Ongles'):continue
   col=np.load(file)['nuances'] if m=='Peau' else None
   if detail<.97:
    v0=v
    v,f=fs.simplify(v,f,target_count=max(360,int(len(f)*(.093*detail if m=='Peau' else .43*detail))),agg=6)
    if col is not None:col=col[cKDTree(v0).query(v)[1]]
   if pos=='appui' and m=='Peau':v[:,2]=np.maximum(v[:,2],102.5)
   add('lanterne' if lamp else 'bras.'+side,n,m,v,f,col)
 for n,m,v0,f0 in unwrap(base/'pieds-2.npz'):
  if m=='Sol':continue
  for sign,side in [(-1,'R'),(1,'L')]:
   sel=(v0[f0,0].mean(1)+2)*sign>0
   ids,f=np.unique(f0[sel],return_inverse=True);f=f.reshape(-1,3)
   v=v0[ids].copy()
   if detail<.97:v,f=fs.simplify(v,f,target_count=int(len(f)*.299*detail),agg=6)
   if n in ('Semelle','Talon'):v[:,2]=np.maximum(v[:,2],0.)
   if assis:
    o=[sign*12.5-2,-5.1*sign,0];o2=[sign*12.5-1,35+3*sign,28]
    v=twist(v-o,9*sign-(37 if sign>0 else -13))+o2
   add('bottes.'+side,n,m,v,f)
 if Path('accessoires.py').exists():
  from accessoires import accessoires
  pieces.clear();accessoires(assis,detail)
  for n,m,v,f in groups():add('decor' if assis else 'lanterne',n,m,v,f)
 data['nombre']=count
 Path('brut').mkdir(exist_ok=True)
 np.savez('brut/'+name+'.npz',**data);print(name,count,tris,flush=True)
if __name__=='__main__':
 for name in sys.argv[3:]:assemble(name,float(sys.argv[1]),int(sys.argv[2]))
