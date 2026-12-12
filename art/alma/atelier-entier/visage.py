"""Alma. Sculpted expression surfaces, neutral eye line at local height zero."""
from volume import *
# Vertical profile. Height, half width, front, back and angularity of the jaw.
skull=np.array([
 [-12.17,.08,5.21,5.05,.85],[-12.05,1.47,6.6,3.13,.765],[-11.6,2.86,7.63,.75,.78],
 [-10.72,4.61,8.19,-2.74,.83],[-9.15,5.969,8.42,-5.6,.826],[-7.72,6.774,8.47,-6.85,.811],
 [-6.12,7.413,8.75,-8,.846],[-4.35,8.11,8.73,-8.9,.863],[-2.65,8.58,8.56,-9.55,.889],
 [-1.25,8.53,8.48,-9.9,.931],[.1,8.32,8.44,-10.04,.96],[1.98,8.48,8.53,-10,.94],[3.8,8.51,8.21,-9.7,.954],
 [5.41,8.28,7.64,-9.16,.961],[7.7,6.81,6.4,-7.18,.962],[9.6,3.6,3.55,-3.51,.995],[10.24,.07,.1,-.1,1]])
prof=P(skull[:,0],skull[:,1:])
def relief(x,z,grin=0):
 u=abs(x);h=g((u-3.69)/2.5)
 # Eye sockets below the ridge of the orbital bone. Planes of the cheek.
 o=-1.053*h*g((z-.124*(u-3.51)) /1.35)+.27*h*g((z-1.72-.172*(u-3.6))/.87)
 o+=.741*g((u-4.84)/2.32)*g((z+2.67-.083*u+.25*grin)/1.58)
 o+=.253*g((u-2.9)/2.01)*g((z+2.38)/1.61)-.136*g((u-4.02)/2.4)*g((z+1.09-.15*(u-4))/.21)
 # Dorsum, tip, columella, ala and philtrum
 o+=1.219*g(x/(1.23+.26*g((z-1.)/1.7)))*g((z+2.2)/2.23)
 o+=1.487*g((x-.09)/1.433)*g((z+3.28)/1.016)+.514*g((x-.035)/.68)*g((z+3.79)/.706)
 o+=1.278*g((u-1.298)/.684)*g((z+3.69)/.606)-.229*g((u-1.98)/.285)*g((z+3.89)/.49)
 o-=.263*g((u-1.12)/.59)*g((z+4.093)/.187)
 o+=.145*g((u-.489)/.291)*g((z+4.94)/.79)-.105*g(x/.235)*g((z+4.92)/.56)
 o+=.24*g(x/3.91)*g((z+6.21)/1.87)-.25*g(x/2.63)*g((z+7.97)/.584)+.173*g(x/2.9)*g((z+9.49)/1.136)
 o-=.22*g((u-3.94)/.572)*g((z+6.18-.205*x/4)/.518)
 o-=.093*g((u-4.31)/.98)*g((z+5.12-.36*(u-3.9))/1.16)
 return o
def plane(x,z,grin=0):
 r,front,back,powr=np.moveaxis(prof(np.clip(z,-12.17,10.24)),-1,0)
 q=np.clip(x/r,-1,1);c=np.sqrt(1-q*q)
 return (front+back)*.5+(front-back)*.5*c**powr+relief(x,z,grin)*ease(c,.09,.69)
def plate(x,z,lift=0):
 return vec(x,plane(x,z)+lift,z)
def face(detail=1.,jaw=0.,rounding=0.,grin=0.,blinkL=0.,blinkR=0.,browL=0.,browR=0.,look=0.,part=0.):
 def num(n,mini=5):return max(mini,int(round(n*detail)))
 # More samples near the lips and eyes than behind the ears.
 a=circle(num(192,104))[None,:];a=a-.622*sin(a)
 zz=P([0,.09,.201,.325,.55,.69,.85,1],[10.23,6.37,2.25,-.66,-4.49,-6.91,-9.3,-12.169])(lin(num(149,86)))[:,None]
 r,front,back,ex=np.moveaxis(prof(zz),-1,0)
 x=r*sin(a);c=cos(a)
 y=(front+back)*.5+(front-back)*.5*np.sign(c)*abs(c)**ex+relief(x,zz,grin)*ease(c,.09,.69)
 z=zz+.232*g((abs(x)-4.95)/2.27)*g((zz+2.68)/1.77)*grin*ease(c,.2,.72)
 # Move the mandible from below the philtrum only. Keep the nose immobile.
 j=ease(zz,-4.75,-9.19)*(.59*ease(c,-.81,.35)+.41*ease(y,-4,7))
 z=z-j*jaw*1.34
 y=y-.36*jaw*j
 # Hollow behind the mouth.
 m=ease(c,.5,.91)*g(x/3.78)*g((zz+6.63)/1.039)
 y-=m*(.225+.129*jaw)
 sheet('Visage','Peau',vec(x,y,z),True)
 for s in (-1,1):
  # concha and helix
  a=circle(num(39,24))[None,:];t=lin(num(16,9))[:,None]
  u=t*sin(a);v=t*cos(a)
  ex0=8.68+1.29*u+.39*v
  z=-2.09+2.62*v
  y=.39-.6*u+.81*g((t-.766)/.21)-.44*g(t/.59)+.27*v
  sheet('Oreilles','Peau',vec(s*ex0,y,z),True,rev=s==1)
  pts=path([(8.28,.56,-3.94),(8.74,.45,-2.69),(8.86,.36,-1.46),(9.28,.34,-.74),(9.52,.39,-.52)],num(29,14))
  cord('Oreilles','Peau',pts*[s,1,1],.17*sin(lin(len(pts))*pi)**.55+.028,7)
  # Nostril crescent follows the local alar surface.
  q=lin(num(36,16))[None,:];v=lin(7)[:,None]
  x=s*(.604+.999*q);z=-4.012+.221*(2*q-1)**2+.074*q+.209*sin(q*pi)**.69*(v-.52)
  sheet('Narines','Narine',plate(x,z,.051*sin(pi*v)+.012),False,s>0)
  # A short sculpted fold continues the smile beyond the lip.
  q=lin(num(19,9))
  x=s*(4.108+.396*q+.44*grin-.305*jaw-rounding*1.12)
  z=-6.286+.166*s+.676+.115*(q>0)*q+.385*q**1.6+.41*grin
  cord('Sourire','Commissure',plate(x,z,.022),.043*(1-q**1.66)+.004,6)
  def eye(u):
   z=.175+.361*u-.097*u*u
   cap=np.maximum(0.,1-u*u)
   return z+.801*cap**.735,z-.809*cap**.741
  def ex(u):return s*(3.79+2.29*u)
  blink=blinkL if s==1 else blinkR
  def ball(u,z):
   x=ex(u)
   return 8.22-.681*u-.862*u*u-.218*(z-.136-.2*u)**2
  def lid(u):
   up,down=eye(u)
   return up-.81*blink*(up-down),down+.19*blink*(up-down)
  u=-cos(lin(num(64,34))*pi)[None,:]
  t=lin(num(20,12))[:,None]
  H,L=lid(u)
  z=L+(H-L)*t
  sheet('Blanc','Ivoire',vec(ex(u),ball(u,z),z),False,s>0)
  # Iris fitted and trimmed to the changing lid boundaries.
  for partname,mat,rr,d,z0,xx in [('ourlet','Limbique',.995,.016,.185,-.179),('ambre','Iris',.896,.033,.182,-.179),('centre','Pupille',.435,.055,.19,-.179),('point','Eclat',.139,.086,.51,-.179-.343*s),('reflet','Eclat',.051,.084,.062,-.179+.214*s)]:
   vv=-cos(lin(num(31,15))*pi)[None,:]
   ui=(xx+vv*rr+s*look*.599)/2.274
   R=rr*sqrt(np.maximum(0,1-vv**2))
   hi,lo=lid(ui)
   lo=lo+.003;hi=np.maximum(lo,hi-.003)
   bot=np.clip(z0-R,lo,hi);top=np.clip(z0+R,lo,hi)
   zz=bot+lin(num(10,5))[:,None]*(top-bot)
   sheet('Iris '+partname,mat,vec(ex(ui),ball(ui,zz)+d,zz),False,s>0)
  # Simultaneous lids and lashes. Brow shapes never affect the eyeballs.
  for upper in [False,True]:
   b=H if upper else L
   q=lin(num(13,9))[:,None]
   ext=.73 if upper else .531
   x=ex(u)+s*.285*q*u
   z=b+(1 if upper else -1)*q*(ext+.13*(1-u*u))
   Y=plane(x,z)
   y=ball(u,b)+(Y-ball(u,b))*ease(q,0,.976)+.071*(1-q)+(.161 if upper else .12)*sin(pi*q)*(1-.49*u*u)-.065*q
   sheet('Paupières','Peau',vec(x,y,z),False,(s>0)==upper)
   p=vec(ex(u),ball(u,b)+.118,b)[0]
   rr=(.053+.129*ease(u[0],-.94,.31)) if upper else (.022+.041*ease(u[0],-.69,.67))
   cord('Cils' if upper else 'Ligne d’eau','Charbon' if upper else 'Bistre',p,rr,7)
   if upper:
    v=lin(num(17,8));x=ex(1)+s*v*.672;z=H[0,-1]+.48*v**1.32
    y=ball(1,H[0,-1])+.097-.416*v
    cord('Cils','Charbon',vec(x,y,z),.146*(1-v**1.7)+.006,7)
    vv=.66*u[0]+.08
    z=lid(vv)[0]+.51*(1-vv**2)
    p=vec(ex(vv),np.maximum(plane(ex(vv),z),ball(vv,z))+.059,z)
    cord('Pli','OmbrePli',p,.031*sin(lin(len(vv))*pi)+.006,5)
  # Expressive asymmetrical swept brows
  b=browL if s>0 else browR
  p=path([( .94,2.04+s*.342+.44*b),(1.25,1.72+s*.357+.76*b),(2.17,1.77+s*.345+.89*b),(3.87,2.613+s*.26+.88*b),(5.37,3.15+s*.16+.64*b),(6.58,2.95+.41*b),(7.61,2.11+.21*b)],num(46,25))
  q=lin(len(p));x=s*p[:,0];z=p[:,1]
  rad=P([0,.08,.31,.62,.81,1],[.018,.515,.499,.452,.297,.01])(q)
  a=circle(11)[None,:]
  zz=z[:,None]+rad[:,None]*cos(a);xx=x[:,None]
  yy=plane(xx,zz)+.074+rad[:,None]*sin(a)*.552
  sheet('Sourcil '+('G' if s>0 else 'D'),'Sourcil',vec(xx,yy,zz),True,rev=s>0)
 # The boundary of each lip is shared with the inner cavity. The corners remain pinned.
 u=-cos(lin(num(83,52))*pi)[None,:];t=lin(num(18,11))[:,None]
 k=np.maximum(0,1-u*u);v=abs(u)
 w=4.108-rounding*1.12+.44*grin-.305*jaw
 x=u*w
 mid=-6.286+.166*u+.676*v**5+.124*g((v-.37)/.284)+.41*grin*v**2
 op=k**.724*(.043+.97*jaw+.48*part+.231*rounding)
 top=mid+.262*op+.091*part*k
 low=mid-1.42*op
 base=plane(x,mid)
 stick=.405*rounding*k
 for upper in (False,True):
  brink=top if upper else low
  thick=(.67+.215*g((v-.283)/.183)-.142*g(v/.19)) if upper else .941
  z=brink+(1 if upper else -1)*k**.927*thick*t
  y=base+stick+k*(.326*(1-t)+(.306 if upper else .336)*sin(t*pi))-t**4*(.098+.346*k+stick)-.24*jaw*k*(not upper)
  # Return the lip rim into the mucosa, including when the lips purse.
  inner=vec(x,y,z)[0]
  rear=inner.copy();rear[:,1]-=(.32+.215*jaw)*k[0]+.073
  sheet('Muqueuse','Bouche',np.stack((inner,rear)),False,not upper)
  sheet('Lèvre haute' if upper else 'Lèvre basse','Carmin' if upper else 'Rose',vec(x,y,z),False,upper)
  cord('Contour','Commissure',vec(x,y,z)[0],.057*k[0]+.014,6)
 z=low+(top-low)*t
 cap=base+.132*k+stick-.21*jaw*k
 sheet('Intérieur','Bouche',vec(x,cap,z),False,True)
 # Show the incisor arc progressively. A thin shadow separates individual teeth.
 for i in range(8):
  r=-.826+(i+lin(num(12,7)))*.2065
  q=r[None,:]
  k=np.maximum(.0,1-q*q)
  mid=-6.286+.166*q+.676*abs(q)**5+.124*g((abs(q)-.37)/.284)+.41*grin*abs(q)**2
  high=mid+.262*k**.724*(.043+.97*jaw+.48*part+.231*rounding)+.091*part*k
  extent=.36*ease(jaw+part,0,.33)*k**.925*(.72+.28*sin(lin(len(r))*pi)**.4)
  x=w*q;z=high-.056*(jaw+part)*k-extent*(1-t)
  y=plane(x,mid)+.211*k+.405*rounding*k-.126*jaw*k+.019*sin(lin(len(r))*pi)
  sheet('Incisives','Os',vec(x,y,z),False,True)
