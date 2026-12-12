"""Independent release checks on the surface, not the pose controls."""
from controle import *
from itertools import product
import hashlib
from PIL import Image
from pathlib import Path
def mesh(name,version=2):return {n:(v,f) for n,m,v,f in unwrap(f'renders/{name}-{version}.npz')}
def validate(name):
 d=mesh(name)
 p,f=d['Main et avant-bras']
 a,b,c=f.T
 e=coo_matrix((np.ones(3*len(f)),(np.r_[a,b,c],np.r_[b,c,a])),shape=(len(p),len(p))).tocsr()
 e=e+e.T
 assert np.isfinite(p).all()
 assert connected_components(e,directed=False)[0]==1
 assert np.all(e.data==2)
 assert len(p)-e.nnz//2+len(f)==2
 assert np.einsum('ij,ij->',p[a],np.cross(p[b],p[c]))>0
 nails=d['Ongles'][0];dist=sdf(p,f)
 for n in np.split(nails,5):
  off=dist(n)
  assert (off>0).mean()>.6 and off.max()<.87 and min(off)<0
 if name=='appui':
  for n in np.split(nails,5):
   tip=p[np.linalg.norm(p[:,:2]-n[:,:2].mean(0),axis=1)<1.45]
   assert abs(tip[:,2].min()-102.5)<.01
  assert p[p[:,1]>23,2].min()>102.49
 if name=='prise':
  v,t=d['Anse']
  samples=np.vstack([v,v[t].mean(1),.5*(v[t[:,0]]+v[t[:,1]]),.5*(v[t[:,1]]+v[t[:,2]]),.5*(v[t[:,0]]+v[t[:,2]])])
  gap=dist(samples)
  print('Distance signée minimale entre la surface de l’anse et la main, en mm',float(np.round(gap.min(),3)))
  assert abs(gap.min())<.25
  for cen in (39.4,41.6,43.8,45.8):
   low=gap[(abs(samples[:,0]-cen)<.99)&(samples[:,2]>146)].min()
   assert abs(low)<.39
 if name=='hanche':
  v,t=d['Ceinture']
  pick=v[(v[:,0]<0)&(v[:,1]>0)]
  assert dist(pick).min()>-.5
 print(name,'OK')
for name in ['vote','appui','prise','hanche']:validate(name)
for pose1,pose2,expected in [('prise','hanche',252144),('vote','appui',248444)]:
 assert sum(len(mesh(name,1)['Main et avant-bras'][1]) for name in [pose1,pose2])==expected
for s,p in zip([-1,1],np.array_split(mesh('pieds')['Semelle'][0],2)):
 x,y,z=p.T;ang=(37 if s>0 else 13)*s*pi/180
 h=sin(ang)*(x+2-12.5*s)+cos(ang)*(y+5.1*s)
 assert z.min()>=-.001 and z[(h>8)&(h<15)].min()<=.001
print('Semelles OK')
if '--final' in sys.argv:
 files=[]
 for name,count in zip(['vote','appui','prise','hanche','pieds'],[3,2,3,2,2]):
  for i,k in product(range(count),(1,2)):
   f=Path('mobile')/f'{name}-{k}-{i}.jpg'
   with Image.open(f) as img:
    assert img.size==(808,662)
    img.verify()
   files.append(hashlib.sha256(f.read_bytes()).hexdigest())
 assert len(files)==len(set(files))==24
 print('24 images distinctes, lisibles et de taille identique')
