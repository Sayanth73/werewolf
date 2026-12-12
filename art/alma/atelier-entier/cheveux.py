"""Coiffure d’Alma. Le repère local est centré sur le crâne, à hauteur des yeux.
Les mèches et le tissu ont des sections modelées dans un repère transporté.
"""
from volume import *


palette_cheveux={
 'Brun':(.031,.020,.022),'Acajou':(.055,.029,.022),
 'Charbon':(.015,.010,.015),'Reflet':(.095,.046,.028),
 'Safran':(.91,.409,.062),'SafranOmbre':(.48,.139,.027),'SafranClair':(1,.626,.169)}
def _repere(p,normal):
 d=unit(np.gradient(p,axis=0));n=np.zeros_like(d)
 n[0]=unit(np.asarray(normal)-np.dot(normal,d[0])*d[0])
 if np.linalg.norm(n[0])<.01:n[0]=unit(np.cross(d[0],[1,.2,.17]))
 for i in range(1,len(d)):
  v=d[i-1]+d[i]
  n[i]=n[i-1]-2*(v@n[i-1])*v/max(1.e-10,v@v)
 return n,unit(np.cross(d,n))

def cheveux(detail=1.):
 scale=float(np.clip(detail,.32,1))**.5
 def ns(n,m=5):return max(m,round(n*scale))
 def brosse(nom,p,r,mat='Brun',normal=(0,1,0),tw=.1,taper=(.15,.14),flat=.71,k=13,trait=0,phase=0):
  n,b=_repere(p,normal)
  t=lin(len(p));a=circle(ns(k,6))
  spin=tw*(t-.5)+.15*sin(t*5.7+phase)
  w=np.cos(spin)[:,None]*n+np.sin(spin)[:,None]*b
  u=np.cos(spin)[:,None]*b-np.sin(spin)[:,None]*n
  amt=(1-.995*(1-ease(t,0,taper[0]))**1.3)*(1-.995*ease(t,1-taper[1],1)**1.5)
  R=amt*r*(1+.095*sin(t*9+phase)+.061*cos(t*15.7+phase))
  def ring(ang):
   rip=1.+.061*cos(4*ang+.8*sin(7*t+phase)+.13)+.077*cos(3*ang+phase)+.045*sin(7*ang+t*2)
   return p+(rip*R)[:,None]*(flat*w*cos(ang)[:,None]+u*sin(ang)[:,None])
  sheet('Coiffure · '+nom,mat,np.stack([ring(v*np.ones_like(t)) for v in a],axis=1),True)
  if trait and (detail>.59 or trait>1):
   for j,angle in enumerate([.45,-.65][:trait]):
    strand=ring(angle+.18*sin(t*5+phase)+.09*(t-.5))
    strand+=(.028+.05*j)*w*sin(t*pi)[:,None]**.6
    inc=1 if detail>.68 else 2
    cord('Coiffure · Filets','Acajou' if j else 'Charbon',strand[::inc],np.minimum(R*(.062 if j else .107),.078)[::inc],ns(5,4))
 def lock(points,width,kind='Boucles',mat='Brun',normal=(0,1,0),tw=.5,flat=.71,taper=(.19,.22),k=13,trait=0,count=38):
  ph=points[1][0]*1.8+points[-1][-1]*.4
  brosse(kind,path(points,ns(count,12)),width,mat,normal,tw,taper,flat,k,trait,ph)
 def brin(points,width=.049,mat='Acajou',count=27):
  p=path(points,ns(count,12));t=lin(len(p))
  cord('Coiffure · Follets',mat,p,width*(.059+.945*sin(t*pi)**.57),ns(5,4))

 # Masse coiffée en arrière. L’implantation est plus basse dans la nuque.
 a=circle(ns(89,48))[None,:];v=lin(ns(28,18))[:,None]
 f=cos(a);s=sin(a)
 t=(.003+.997*v)*(.36*pi+.566*pi*ease(-f,-.78,.92))
 flow=21*a+.84*sin(4*a+t)+t*2.2
 r=1+.013*cos(flow)+.009*cos(2*flow+.8)+.019*sin(6*a-.4+t*3)
 x=9.74*r*s*sin(t)
 y=-.76+(10.72+.66*ease(-f,0,1))*r*f*sin(t)-1.05*ease(t,1.65,2.73)
 z=1.48+(10.87+.24*s)*cos(t)+.12*cos(flow)*sin(t)
 sheet('Coiffure · Racines','Charbon',vec(x,y,z),True)
 # La queue du chignon part d’un point de torsion commun.
 for side in [-1,1]:
  for i,(z0,rr) in enumerate([(-7.31,1.56),(-5.73,1.77),(-3.8,1.53),(-1.52,1.5)]):
   pts=np.array([(2.28,-5.25,z0),(5.51,-5.41,z0-.23),(7.54+.31*i,-5.46,z0+1),(7.43+.34*i,-7.5,z0+3.92),(5.04+i*.25,-10.32,z0+6.4),(3.57,-12.42,z0+10.98),(.4,-10.64,9.25)],float)
   pts[:,0]*=side
   lock(pts,rr,'Nuque','Brun' if i%2==0 else 'Charbon',normal=(0,-1,0),flat=.76,k=10,count=28)
  for i in range(3):
   x0=1.05+2.46*i
   pts=[(side*x0,7.3,5.92-i*.25),(side*(x0+.5),7.87,8.86-.33*i*i),(side*(x0+.91),5.32,10.78-.43*i*i),(side*(x0+.61),1.34,11.74-.35*i*i),(side*(x0+.34),-3.5,11.86-.42*i*i)]
   lock(pts,1.93,'Racines','Brun',normal=(0,1,1),tw=.16,flat=.59,k=10,count=23)
 # Sillon et pointes du chignon. Les trajectoires couvrent une masse à trois lobes.
 B=np.array([-.82,-10.37,10.63])
 def bun(t,a,u=0):
  flow=11*a+.79*sin(3*a+3*t)+1.37*t
  swell=.38*sin(5*a+1.57*t)+.42*sin(3*a-3*t)+.42*cos(flow)+.186*cos(2*flow)
  r=swell*sin(t)**2+u
  return B+vec((8.1+r)*sin(t)*sin(a)-.85*cos(t),(7.89+r)*sin(t)*cos(a)-.74*sin(2*t),(8.47+r)*cos(t))
 t=lin(ns(30))[:,None]*pi*.999+.001
 a=circle(ns(60))[None,:]
 sheet('Coiffure · Chignon','Brun',bun(t,a),True)
 for i,a0 in enumerate(circle(14)):
  t=lin(ns(34,19));ph=2*pi*i*.618
  theta=.12+.37*cos(ph)**2+t*(2.11+.32*sin(i))
  azi=a0+.73*(t-.5)+.18*sin(8*t+ph)+.075*cos(13*t-.3*i)
  outward=.58+.58*cos(8.1*t+.69*i)-1.54*abs(2*t-1)**3
  p=bun(theta,azi,outward)
  brosse('Chignon',p,1.44+.18*sin(ph),'Brun' if i%5 else 'Acajou',p[0]-B,1.82,(.18,.23),.83,12,phase=ph)
 for i in range(6):
  a0=pi+i*2*pi/6
  t=lin(ns(30,18))
  theta=.16+.49*t+.17*sin(t*pi)
  azi=a0+2.5*t
  p=bun(theta,azi,.39+.15*sin(12*t+i)-.95*(2*t-1)**4)
  brosse('Chignon',p,1.67,'Brun',p[0]-B,.74,(.16,.2),.63,11,phase=a0)
 # Local overturned curls on the bun, irregular in handedness, tilt and depth.
 for i,(a0,h,size) in enumerate([(-1.1,12.7,2.74),(-1.71,14.1,2.37),(-2.85,14.8,2.43),(.18,15.76,2.15),(1.63,8.72,2.29),(2.57,8.01,2.84),(-2.32,6.5,2.4)]):
  n=np.array([sin(a0),cos(a0),0]);b=np.array([cos(a0),-sin(a0),0])
  t=lin(ns(35,21))
  a=t*6.43+1.47*i
  r=size*(1.39-1.24*t)
  center=B+n*(7.78-.058*(h-B[2])**2)+[0,0,h-B[2]]
  p=center+(r*cos(a))[:,None]*b+vec(0,0,r*sin(a))+(1.14-.91*cos(pi*t)-1.54*t**4)[:,None]*n
  brosse('Chignon',p,.84,'Brun',n,1.21,(.15,.39),.78,10,phase=a0)
 # Twisted combed sections tuck under the scarf behind the neck.
 for s in [-1,1]:
  for i in range(4):
   x=.78+1.47*i
   pts=[(s*x,-5.64,-7.31),(s*(x-.15),-8.42,-6.91+i*.62),(s*(x-1.02),-10.11,-4.66+i*.84),(s*(x-.76),-11.58,-2.67+i*.85),(s*(x+1.55),-12.91,.07+i*.91),(s*(x+1.27),-12.42,3.86+i*.81),(s*(x-.55),-11.82,7.95+i*.66)]
   lock(pts,1.61,'Nuque','Brun' if i else 'Acajou',(0,-1,0),tw=-.81*s,flat=.68,k=11,count=25)
 # Bias band. Traverse the circumference with a pleated, lightly rolled cotton section.
 C=np.array([0.,-2.32,1.65]);D=np.array([0,.607,.7947]);W=np.array([0,.7947,-.607])
 def scarf(a):
  return 10.79*sin(a),13.56*cos(a)+.5+.15*sin(3*a),-.215+.59*sin(a*2-.65)
 def project(x,d,w):
  return C+vec(x,0,0)+d[...,None]*D+w[...,None]*W
 # Hair pressure flattens the volume beneath the folded cotton.
 for (name,mat),parts in pieces.items():
  if name not in ['Coiffure · Nuque','Coiffure · Racines']:continue
  for points,_ in parts:
   q=points-C
   x=q[:,0];d=q@D;w=q@W
   r=np.hypot(x/10.79,(d-.5)/13.56);a=np.arctan2(x/10.79,(d-.5)/13.56)
   X,Y,S=scarf(a)
   gap=abs(w-S)
   dr=(1-ease(gap,2.43,3.83))*(.055+.02*ease(gap,1,2.65))
   k=np.minimum(1.,(1-dr)/np.maximum(r,.01))
   if name=='Coiffure · Racines' and mat=='Charbon':
    # Extend the crown under the hem to prevent a floating headband.
    k+=np.maximum((.897-r*k),0)/np.maximum(r,.1)*(1-ease(gap,1.97,4.98))*ease(r,.42,.69)
   points[:]=project(x*k,.5+(d-.5)*k,w)
 t=lin(ns(104,66));a=t*2*pi
 x,d,w=scarf(a)
 p=project(x,d,w);N=unit(vec(sin(a),0,0)+cos(a)[:,None]*D)
 side=W
 width=2.06-.11*cos(4*pi*t+.18)+.18*sin(10*pi*t+.36)
 def band(j):
  y=width*j
  r=.159*cos(j*4.6+sin(4*pi*t))+.096*sin(11*j+sin(8*pi*t))-.39*j*j
  return p+side*y[:,None]+N*r[:,None]
 grid=np.stack([band(j) for j in np.linspace(-1,1,ns(22,13))],axis=1)
 sheet('Coiffure · Bandeau','Safran',grid,rev=True)
 for j in [-1,1]:
  fold=np.stack([band(j)-(r1*N+r2*j*W) for r1,r2 in [(0,0),(.41,.021),(.748,.09),(1.31,.49)]],axis=1)
  sheet('Coiffure · Repli','SafranOmbre',fold,rev=(j<0))
 for j in [-1,1]:
  cord('Coiffure · Ourlet','Safran',band(j),.121,ns(8,6))
  cord('Coiffure · Ourlet','SafranClair',band(.892*j)+.041*N,.047,ns(5,4))
 # Binding knot, tucked bow, and two loose tails.
 lock([(-9.87,-1.34,3.2),(-11.28,-2.58,2.91),(-11.39,-3.17,4.03),(-9.94,-2.73,4.64)],1.2,'Noeud','SafranOmbre',(-1,0,0),tw=.97,flat=.84,k=11,count=21)
 lock([(-10.07,-2.54,2.85),(-11.8,-2.61,3.81),(-12.54,-3.4,5.29),(-11.72,-4.55,5.84),(-10.72,-3.66,4.17)],1.07,'Noeud','Safran',(-1,0,0),tw=2.2,flat=.48,k=11,count=26)
 for i,points in enumerate([
  [(-10.42,-2.43,3.95),(-11.58,-2.59,1.52),(-12.44,-2.85,-1.31),(-12.62,-3.89,-3.38),(-13.34,-3.48,-6.83)],
  [(-10.4,-2.55,3.3),(-11.72,-3.51,2.09),(-12.74,-5.46,-.01),(-13.1,-6.71,-2.61),(-12.11,-7.55,-5.64)]]):
  p=path(points,ns(30,17));t=lin(len(p));n,b=_repere(p,(-1,0,0));ang=(1.-2*i)*1.31*sin(6.3*t+.54+.41*i)
  u=n*cos(ang)[:,None]+b*sin(ang)[:,None]
  w=n*sin(ang)[:,None]-b*cos(ang)[:,None]
  def tail(x):
   width=.78+.42*ease(t,0,.24)+.19*sin(6*t+i)
   off=vec(0,0,(.86-1.63*abs(x))*t**11)
   return p+u*(width*x)[:,None]+w*(.22*sin(x*3.7+t*3))[:,None]+off
  sheet('Coiffure · Pans','Safran',np.stack([tail(x) for x in np.linspace(-1,1,ns(11,7))],axis=1))
  for x in (-1,1):cord('Coiffure · Pans','SafranClair',tail(x),.052,ns(5,4))
 # Fine asymmetric breaks against the silhouette.
 for j in range(5):
  a0=2*pi*j/5+.41
  t=lin(ns(25,16))
  q=bun(t*1.55+.34,a0+.56*sin(t*4.71+j),.5+1.63*sin(t*pi))
  cord('Coiffure · Follets','Brun',q,.061*(.05+sin(t*pi)**.51),ns(5,4))
 # Forelocks sculpted as a pair of offset waves, with a smaller central curl.
 for s in [-1,1]:
  def sidepts(nodes):
   return [(s*x,y,z+(.24*s+.16*sin(x*1.4+s))) for x,y,z in nodes]
  lock(sidepts([(.39,6.71,7.59),(3.13,8.18,8.92),(5.12,8.29,8.43),(7.08,7.38,7.5),(9.32,5.24,7.76),(10.82,2.36,7.18),(10.58,.67,8.31),(8.26,-2.61,8.34)]),1.84,'Vagues','Brun',tw=.89,k=15,count=43,trait=1)
  lock(sidepts([(5.44,6.03,6.96),(8.57,5.26,6.13),(10.27,2.68,5.29),(10.22,1.1,5.39),(11.02,-1.51,6.5),(9.43,-4.09,7.44),(7.45,-4.91,10.79)]),1.41,'Vagues','Brun',tw=1.27,k=12,count=35)
  lock(sidepts([(6.54,5.35,4.77),(8.37,5.48,4.11),(9.85,3.31,3.12),(10.72,2.41,1.97),(9.64,2.07,1.25),(8.71,1.79,2.53)]),1.18,'Tempes','Brun',tw=-1.3,k=12,count=30)
  lock(sidepts([(6.1,6.55,4.85),(7.56,5.71,3.28),(8.31,4.8,1.07),(8.71,4.37,.19),(8.31,4.22,-1.15),(8.11,4.12,-2.72)]),.64,'Tempes','Brun',tw=.35,k=11,taper=(.18,.47),count=31)
  lock(sidepts([(8.2,-.79,-1.26),(8.68,-1.43,-3.38),(9.09,-3.7,-5.1),(8.25,-5.42,-6.35),(7.05,-6.42,-5.79),(6.63,-5.41,-4.63)]),.94,'Nuque','Brun',normal=(s,0,0),tw=.94,count=31,k=12)
  brin(sidepts([(8.66,4.9,4.31),(10.75,4.5,5.78),(12.04,1.1,6.99),(12.34,-.47,5.46),(11.44,-1.86,3.61),(10.75,-.85,3.67)]),.055)
  brin(sidepts([(6.2,7.66,4.17),(8.35,7.73,3.94),(10.83,6.1,4.32),(11.82,3.46,6.83),(10.76,1.82,8.37),(9.0,2.84,7.81)]),.066,'Brun')
  brin(sidepts([(7.84,-2.51,-4.78),(8.31,-3.29,-6.7),(7.19,-4.99,-7.43),(6.52,-5.34,-7.34),(6.03,-6.57,-6.72)]),.043,'Brun')
  # Delicate earring with a small enamel bead.
  a=lin(ns(28,19))*2*pi
  cord('Bijou · Dormeuses','Or',vec(s*(9.12+.49*cos(a)),.62+.39*cos(a),-4.52+.85*sin(a)),.09,ns(7,5))
  oval('Bijou · Dormeuses','Or',np.array([s*9.12,.62,-5.34]),(.208,.213,.269))
 lock([(.74,7.44,6.38),(-.56,9.29,8.44),(-2.98,9.82,9.11),(-4.61,9.47,6.96),(-5.76,9.37,5.71),(-7.52,8.66,5.14),(-9.21,7.05,5.42),(-10.42,4.13,6.78),(-10.33,.41,6.21),(-9.54,-1.73,7.53)],1.65,'Frange','Brun',tw=-.38,flat=.81,k=19,count=55,trait=2)
 lock([(-1.21,8.45,7.62),(-2.67,9.04,7.35),(-4.17,9.25,5.79),(-6.13,8.53,4.81),(-8.28,7.08,4.59),(-9.79,5.22,4.79),(-9.03,4.48,6.43)],.86,'Frange','Brun',tw=-.72,k=13,count=37)
 lock([(.03,7.76,7.14),(1.74,9.04,7.88),(3.34,9.35,6.74),(4.89,9.03,5.58),(6.83,8.71,5.69),(8.66,7.63,6.86),(9.61,6.71,7.59),(10.78,3.04,7.53),(9.64,.36,7.72)],1.44,'Frange','Brun',tw=1.09,k=19,flat=.76,count=51,trait=2)
 lock([(1.6,8.05,6.05),(3.55,8.61,5.69),(5.36,8.28,4.68),(7.56,7.51,4.49),(9.51,5.83,4.87),(9.5,4.25,5.3)],.84,'Frange','Charbon',tw=.47,k=12,count=31)
 lock([(.56,8.5,7.32),(-1.51,9.56,7.61),(-2.09,9.74,6.28),(-1.33,9.93,5.12),(-1.76,9.87,4.16),(-2.65,9.76,4.17),(-3.11,9.56,4.57)],.48,'Frange','Brun',tw=1.32,k=12,count=33,taper=(.18,.64))
 lock([(-6.68,6.34,4.53),(-7.02,6.81,2.69),(-6.93,6.57,.9),(-8.03,6.07,-.96),(-8.19,5.84,-2.42),(-7.66,5.37,-3.5),(-7.54,4.72,-4.69),(-8.35,3.73,-7.03),(-8.05,3.44,-8.48),(-7.56,3.27,-8.8)],.756,'Anglaises','Brun',tw=2.17,k=15,count=55,trait=2,taper=(.11,.45))
 lock([(6.82,5.94,4.51),(7.86,5.78,2.67),(8.61,5.28,.52),(8.07,5.18,-1.31),(8.85,4.81,-3.12),(9.38,3.68,-4.2),(9.03,3.14,-5.46),(8.53,3.46,-5.91)],.64,'Anglaises','Brun',tw=-2.04,k=13,count=44,trait=1,taper=(.09,.48))
 lock([(-7.53,5.65,2.86),(-8.56,4.39,1.28),(-9.21,3.18,-.12),(-8.91,2.47,-2.43),(-8.17,1.64,-3.38)],.462,'Anglaises','Brun',tw=-.87,k=10,count=25,taper=(.09,.52))
 brin([(-1.46,10.34,7.67),(-2.29,10.93,7.14),(-3.74,10.86,5.06),(-6.7,9.72,4.11),(-8.25,8.91,4.42),(-10.39,5.85,5.73),(-9.77,4.23,5.11)],.044,'Reflet')
 brin([(-7.25,6.02,2.12),(-8.72,6.97,-.38),(-8.82,6.17,-2.03),(-7.84,5.93,-3.43),(-7.8,4.77,-5.94),(-7.65,4.59,-6.15)],.065,'Brun')
 brin([(3.46,9.66,6.48),(5.51,9.9,4.61),(7.78,8.91,4.88),(9.38,7.46,6.56),(9.64,6.13,7.64)],.054,'Reflet')
