"""Centimetres. X is screen right, Y toward the camera, Z up. Winding inverted on export to Blender."""
import numpy as np
from numpy import sin,cos,pi,exp
from scipy.ndimage import gaussian_filter,map_coordinates
from scipy.interpolate import CubicSpline,PchipInterpolator as P
from skimage.measure import marching_cubes
from collections import defaultdict
pieces=defaultdict(list)
def lin(n):return np.linspace(0.,1.,n)
def unit(a):return a/np.maximum(np.linalg.norm(a,axis=-1,keepdims=True),1e-10)
def vec(*a):return np.stack(np.broadcast_arrays(*a),axis=-1)
def ease(t,a,b):
 q=np.clip((t-a)/(b-a),0.,1.);return q*q*(3-2*q)
def circle(n):return np.linspace(-pi,pi,n,endpoint=False)
def path(nodes,n=72):
 p=np.asarray(nodes,dtype=float);s=np.r_[0,np.linalg.norm(np.diff(p,axis=0),axis=1)**.72].cumsum()
 return CubicSpline(s/s[-1],p,bc_type='natural')(lin(n))
def add(name,mat,p,f):
 pieces[name,mat].append((p.reshape(-1,3).astype('f4'),np.array(f,'i4')))
def sheet(n,m,p,loop=False,rev=False,**kw):
 loop=kw.get("wrap",loop)
 h,w,_=p.shape;i=np.arange(w*h).reshape(h,w)
 if loop:i=np.c_[i,i[:,0]]
 l=i[:-1,:-1];r=i[:-1,1:]
 f=np.stack([l,r,l+w,l+w,r,r+w],axis=2).reshape(-1,3)
 add(n,m,p,f[:,::-1] if rev else f)
def cord(n,m,p,r,sides=12,ref=(0,0,1),flat=1):
 t=unit(np.gradient(p,axis=0));v=np.zeros_like(t)
 if abs(t[0]@np.array(ref))>.97:ref=(1,0,0)
 v[0]=unit(np.cross(t[0],ref))
 for i in range(1,len(t)):
  h=t[i]+t[i-1];v[i]=v[i-1]-2*(h@v[i-1])*h/(h@h)
 u=np.cross(t,v)
 a=circle(sides)[None,:,None];rr=np.broadcast_to(r,(len(p),))[:,None,None]
 sheet(n,m,p[:,None]+rr*(cos(a)*v[:,None]+flat*sin(a)*u[:,None]),True)
def oval(n,m,c,r,U=(1,0,0),V=(0,1,0)):
 a=circle(16)[None,:,None];t=lin(13)[:,None,None]*pi
 p=c+sin(t)*(r[0]*cos(a)*U+r[1]*sin(a)*V)+r[2]*cos(t)*np.cross(U,V)
 sheet(n,m,p,True,True)
def write(out,pose):
 data={}
 for i,((label,mat),parts) in enumerate(pieces.items()):
  v=np.concatenate([p for p,f in parts])
  off=np.r_[0,np.cumsum([len(p) for p,f in parts])]
  f=np.concatenate([f+off[k] for k,(p,f) in enumerate(parts)])
  if pose in ('hanche','prise','pieds'):
   if label in ('Anse','Lanterne'):v+=np.array([-.56,0,2.44])
   else:
    x,_,z=v.T.copy()
    v[:,0]+=2.37*ease(z,62,99)-2.93*ease(z,92,137)
    v[:,2]+=.058*x*ease(z,89,127)
  data[f'v{i}']=v;data[f'f{i}']=f;data[f'n{i}']=label;data[f'm{i}']=mat
 if out.endswith("-2.npz") and pose!="pieds":data["nuances"]=np.load("renders/nuances.npy")
 np.savez(out,**data)
def unwrap(file):
 raw=np.load(file,allow_pickle=False)
 return [(str(raw[f'n{i}']),str(raw[f'm{i}']),raw[f'v{i}'],raw[f'f{i}']) for i in range(len(raw.files)//4)]
class Skin:
 def __init__(self,old=False):
  self.old=old;self.sections=[];self.nails=[];self.tip=[];self.digits=[]
 def part(self,points,k=.33,ratio=(1,1,1),normal=None):
  self.sections.append((np.asarray(points,float),k,np.asarray(ratio),normal))
 def finger(self,pts,r=1,tip=None):
  widths=[1.28,1.06,.97,.84,.83,.73,.65]
  radii=np.interp(lin(len(pts)),lin(len(widths)),widths)*r
  self.part(np.c_[pts,radii],.257*r)
  if tip is not None:
   v=unit(np.subtract(pts[-1],pts[-2]));u=unit(np.cross(v,tip));w=np.cross(u,v)
   oval('Ongles','Ongle',pts[-1]+r*(.573*w-.34*v),[.455*r,.724*r,.121*r],u,v)
 def render(self,table=False):
  step=.184 if self.old else .125
  coords=np.vstack([p for p,k,r,n in self.sections])
  low=np.min(coords[:,:3]-coords[:,3,None],axis=0)-3
  high=np.max(coords[:,:3]+coords[:,3,None],axis=0)+3
  grid=np.full(np.ceil((high-low)/step).astype(int),100,dtype='f4')
  for pts,k,ratio,normal in self.sections:
   for a,b in zip(pts,pts[1:]):
    spread=(max(a[3],b[3])+k+.5)*(ratio if normal is None else 1)
    start=np.maximum(0,np.floor((np.minimum(a[:3],b[:3])-spread-low)/step)).astype(int)
    end=np.minimum(grid.shape,np.ceil((np.maximum(a[:3],b[:3])+spread-low)/step)).astype(int)
    sl=tuple(slice(i,j) for i,j in zip(start,end));region=grid[sl]
    d=(b[:3]-a[:3]).astype('f4')
    x,y,z=[np.reshape((np.arange(i,j)*step+lo-o).astype('f4'),np.where(np.arange(3)==h,-1,1)) for h,(i,j,lo,o) in enumerate(zip(start,end,low,a))]
    if normal is not None:
     n=unit(np.asarray(normal,dtype='f4'));l=(1/float(ratio)-1)
     delta=l*(x*n[0]+y*n[1]+z*n[2])
     x=x+n[0]*delta;y=y+n[1]*delta;z=z+n[2]*delta
     d+=n*(l*(n@d))
    else:
     d=(d/ratio).astype('f4');x/=ratio[0];y/=ratio[1];z/=ratio[2]
    f=np.clip((x*d[0]+y*d[1]+z*d[2])/(d@d),0,1)
    segment=np.sqrt((x-d[0]*f)**2+(y-d[1]*f)**2+(z-d[2]*f)**2)-(a[3]+f*(b[3]-a[3]))
    region[:]=np.minimum(segment,region)-.25/k*np.maximum(k-np.abs(segment-region),0)**2
  gaussian_filter(grid,1.03 if self.old else .845,output=grid)
  if table:
   floor=np.float32(102.498)-np.arange(grid.shape[2],dtype='f4')*step-np.float32(low[2])
   np.maximum(grid,floor,out=grid)
   gaussian_filter(grid,.59,output=grid)
  p,f,n,_=marching_cubes(grid,0,spacing=(step,)*3,allow_degenerate=False)
  if np.einsum('ij,ij->',p[f[:,0]],np.cross(p[f[:,1]],p[f[:,2]]))<0:f=f[:,::-1]
  p=p+low
  if self.digits:
   # Bas-relief of the small skin folds on either side of each hinge.
   tones=np.ones((len(p),3),dtype="f4")
   for joints,r,back,thumb in self.digits:
    idx=np.where(np.linalg.norm(p-joints.mean(0),axis=1)<7.3)[0]
    for i in range(4):
     x=p[idx]-joints[i];dist=np.linalg.norm(x,axis=1)/r
     falloff=exp(-(dist/[2.11,1.61,1.42,1.73][i])**2)
     tones[idx]*=1-falloff[:,None]*np.array([.045,.173,.183])[None,:]
     if i==0 or i==3:continue
     up=unit(joints[i]-joints[i-1]);to=unit(joints[i+1]-joints[i]);direction=unit(up+to)
     curved=np.linalg.norm(to-up)
     outer=unit(up-to) if curved>.36 else unit(back-direction*(direction@back))
     side=unit(np.cross(direction,outer))
     u=(x@direction)/r;v=(x@side)/r;w=x@outer/r
     mask=exp(-(dist/1.24)**6-(v/.73)**4)*ease(abs(w),.39,.79)
     center=u+.134*v*v-.055*v
     crease=exp(-((center-.08)/.099)**2)+.51*exp(-((center+.192)/.082)**2)
     relief=(.047*crease-.024*exp(-(center/.316)**2))*mask
     p[idx]-=outer[None,:]*(relief*np.sign(w)*r)[:,None]
     tones[idx]*=1-(mask*crease)[:,None]*np.array([.149,.233,.224])
   np.save('renders/nuances.npy',np.clip(tones,0,1))
  add('Main et avant-bras','Peau',p,f)
  for i,(center,forward,normal,r) in enumerate(self.nails):
   # Rounded nail plate fitted to the actual distal surface, with a very low free edge.
   axis=unit(np.cross(forward,normal));up=np.cross(axis,forward)
   t=lin(23)[:,None];s=lin(21)[None,:]*2-1
   width=.516*r*(.864+.136*sin(pi*t))*(1-.38*(2*t-1)**8)
   pos=(center+((t*1.38-.983+.124*s*s*(1-2*t))*r)[...,None]*forward
        +(s*width)[...,None]*axis)
   lower=np.zeros_like(pos[:,:,0]);upper=lower+.97*r
   for _ in range(12):
    mid=(lower+upper)*.5
    pts=(pos+mid[...,None]*up-low)/step
    sdf=map_coordinates(grid,pts.transpose(2,0,1),order=1)
    lower=np.where(sdf<0,mid,lower);upper=np.where(sdf<0,upper,mid)
   offset=(.054+.02*t-.096*s**6-.099*(1-t)**10-.046*t**12)
   plate=pos+(lower+offset)[...,None]*up
   sheet('Ongles','Ongle',plate)

# Additional surface tools used to model the head, hair and clothing.
from scipy.spatial.transform import Rotation
from numpy import sqrt
norm=unit
def g(x):return exp(-x*x)
def mul(a,b):return np.asarray(a)[...,None]*b
def curve(t,keys):
 ks=np.asarray(keys,float)
 return P(ks[:,0],ks[:,1:])(t)
def axes(p,ref=(0,0,1)):
 t=norm(np.gradient(p,axis=0));u=np.zeros_like(t)
 if abs(t[0]@norm(np.asarray(ref)))>.978:ref=(1,0,0) if abs(t[0,0])<.95 else (0,1,0)
 u[0]=norm(np.cross(t[0],ref))
 for i in range(1,len(t)):
  mid=t[i]+t[i-1]
  u[i]=u[i-1]-2*(u[i-1]@mid)/(mid@mid+1e-20)*mid
 return u,norm(np.cross(t,u)),t
def cord(n,m,p,r=.1,sides=7,flat=1,ref=(0,0,1)):
 p=np.asarray(p,dtype=float);u,v,t=axes(p,ref);a=circle(sides)
 r=np.broadcast_to(np.asarray(r),(len(p),))
 xyz=p[:,None]+r[:,None,None]*(u[:,None,:]*cos(a)[None,:,None]+flat*v[:,None,:]*sin(a)[None,:,None])
 sheet(n,m,xyz,True)
def line(n,m,nodes,r=.1,num=40,**kw):
 cord(n,m,path(nodes,num),r,**kw)
def dash(n,m,p,r=.064,step=6):
 for i in range(0,len(p)-step+1,step):cord(n,m,p[i:i+step-1],r,5)
def twist(p,degrees,pivot=(0,0,0)):
 return (p-pivot)@Rotation.from_euler('z',-degrees,degrees=True).as_matrix().T+pivot
def oval(n,m,O,r,U=(1,0,0),V=(0,1,0),N=18):
 a=circle(N);t=np.linspace(.001,pi-.001,11)[:,None];U=np.array(U);V=np.array(V);W=np.cross(U,V)
 p=O+mul(r[0]*sin(t)*cos(a),U)+mul(r[1]*sin(t)*sin(a),V)+mul(r[2]*cos(t),W)
 sheet(n,m,p,True,True)
