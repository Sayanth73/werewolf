"""Contrôles des surfaces de repos et de la réduction des mains avant export."""
import numpy as np,sys
from pathlib import Path
from construire import base
from volume import unwrap
sys.path.append(str(base.parent))
from controle import sdf,coo_matrix,connected_components

def examen(name):
 assis='vote' in name
 data=np.load('brut/'+name+'.npz')
 ns=range(int(data['nombre']))
 shapes=[(str(data[f'z{i}']),str(data[f'n{i}']),str(data[f'm{i}']),data[f'v{i}'],data[f'f{i}']) for i in ns]
 pts=np.vstack([v for a,n,m,v,f in shapes if a!='decor'])
 print(name,'| triangles du personnage',sum(len(f) for a,n,m,v,f in shapes if a!='decor'),'| min-max Z en cm',pts[:,2].min().round(3),pts[:,2].max().round(3))
 for i,(a,n,m,v,f) in enumerate(shapes):
  assert np.isfinite(v).all() and f.min()>=0 and f.max()<len(v)
  if n in ('Narines','Blanc','Sourcil G','Sourcil D') and 'k%d_MouthOpen'%i in data.files:raise AssertionError(n)
  if n=='Blanc' and any(k.startswith('k%d_Brow'%i) for k in data.files):raise AssertionError(n)
  if n=='Semelle':print('   ',a,'écart sol mm',round(float((v[:,2].min()-28*assis)*10),4))
  if n!='Main et avant-bras':continue
  a1,a2,a3=f.T
  edge=coo_matrix((np.ones(3*len(f)),(np.r_[a1,a2,a3],np.r_[a2,a3,a1])),shape=(len(v),len(v))).tocsr()
  e=edge+edge.T
  chi=len(v)-e.nnz//2+len(f)
  print('   ',a,'Euler',chi,'composantes',connected_components(e,directed=False)[0],'arêtes irrégulières',int((e.data!=2).sum()//2))
  assert chi==2 and connected_components(e,directed=False)[0]==1 and np.all(e.data==2)
  dist=sdf(v,f)
  pos=('appui' if a.endswith('R') else 'vote') if assis else ('hanche' if a.endswith('R') else 'prise')
  orig=unwrap(base/(pos+'-2.npz'))[0][2]
  print('    Écart absolu au modèle dense, 95e centile et pic sur 1 sommet sur 9 en mm',np.percentile(abs(dist(orig[::9])),[95,100]).round(3))
  if pos=='appui':print('    Écart appui au plateau mm',round(float((v[v[:,1]>23,2].min()-102.5)*10),4))
  if pos=='prise':
   p,t=next((p,t) for _,l,_,p,t in shapes if l=='Anse')
   pts=np.concatenate((p,p[t].mean(axis=1),.5*(p[t[:,0]]+p[t[:,1]]),.5*(p[t[:,1]]+p[t[:,2]]),.5*(p[t[:,2]]+p[t[:,0]])))
   print('    Écart min anse mm',round(float(dist(pts).min()),3))
  if pos=='hanche':
   for _,l,mat,p,t in shapes:
    if l not in ('Ceinture','Tablier','Noeud','Bavette','Rubans'):continue
    q=p[(p[:,0]<0)&(p[:,1]>0)&(p[:,2]>91)&(p[:,2]<110)]
    if len(q):print('    '+l,mat,'min mm',round(float(dist(q).min()),3))
if __name__=='__main__':
 for job in sys.argv[1:]:examen(job)
