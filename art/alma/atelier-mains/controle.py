from volume import *
from vtkmodules.util.numpy_support import numpy_to_vtk,numpy_to_vtkIdTypeArray
from vtkmodules.vtkFiltersCore import vtkImplicitPolyDataDistance
from vtkmodules.vtkCommonDataModel import vtkCellArray,vtkPolyData
from vtkmodules.vtkCommonCore import vtkPoints
import sys
from scipy.spatial import cKDTree
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
def sdf(v,f):
 pts=vtkPoints();pts.SetData(numpy_to_vtk(np.ascontiguousarray(v),deep=True))
 c=vtkCellArray();c.SetData(3,numpy_to_vtkIdTypeArray(f.flatten().astype('i8'),deep=True))
 obj=vtkPolyData();obj.SetPoints(pts);obj.SetPolys(c)
 d=vtkImplicitPolyDataDistance();d.SetInput(obj)
 def dist(p):return np.array([d.EvaluateFunction(q) for q in p])*10
 assert dist([[80,50,170]])[0]>0
 return dist
def metric(pose,ver):
 ls=unwrap('renders/'+pose+'-'+str(ver)+'.npz')
 data={name:(v,f) for name,m,v,f in ls}
 if pose=='pieds':
  v,f=data['Semelle']
  for s in [-1,1]:
   p=np.array_split(v,2)[(s+1)//2];x,y,z=p.T;ang=(37 if s>0 else 13)*s*pi/180
   depth=sin(ang)*(x+2-12.5*s)+cos(ang)*(y+5.1*s)
   print(pose,s,'avant-pied entre 8 et 15 cm',round(float(10*z[(depth>8)&(depth<15)].min()),3),'mm')
  return
 hand,tri=data['Main et avant-bras']
 a,b,c=tri.T
 edge=coo_matrix((np.ones(3*len(a)),(np.r_[a,b,c],np.r_[b,c,a])),shape=(len(hand),len(hand))).tocsr()
 e=edge+edge.T
 print(pose,'triangles',len(tri),'Euler',len(hand)-e.nnz//2+len(tri),'composantes',connected_components(e,directed=False)[0], 'arêtes non-manifold',int((e.data!=2).sum()))
 if pose=='appui':
  zone=hand[hand[:,1]>23]
  print('plateau mini',round(float(10*(zone[:,2].min()-102.5)),3),'mm')
  nails=data['Ongles'][0]
  for n in np.split(nails,5 if ver==2 else 4):
   seg=hand[np.linalg.norm(hand[:,:2]-n[:,:2].mean(0),axis=1)<1.45]
   print(' ',n[:,:2].mean(0).round(1),round(float(10*(seg[:,2].min()-102.5)),3))
 if pose in ['prise','hanche']:
  d=sdf(hand,tri)
  if pose=='prise':
   v=data['Anse'][0];dist=d(v)
   print('anse',round(dist.min(),2),v[dist.argmin()].round(2))
   print('min chaque bande de 1cm',[(k,float(round(min(dist[(v[:,0]>k)&(v[:,0]<k+1)&(v[:,2]>146)]),2))) for k in range(38,47)])
  else:
   for name,mat,p,f in ls:
    if name in ('Ceinture','Tablier témoin','Noeud'):
     q=p[(p[:,0]<0)&(p[:,1]>0)&(p[:,2]>90)&(p[:,2]<110)]
     if len(q):
      z=d(q)
      print(name,round(z.min(),2),q[z.argmin()].round(2))
if __name__=='__main__':
 for v in [1,2]:
  print('V',v)
  for m in ['vote','appui','prise','hanche','pieds']:
   if len(sys.argv)==1 or (m+'-'+str(v)) in sys.argv:metric(m,v)
