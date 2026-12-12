from volume import *
def anse(old):
 O=np.array([43.23,22.,0])
 arc=[[-5.6,0,131],[-6.34,0,138.65],[-5.86,0,143.02],[-3.45,0,145.02],[0,0,145.11],[3.5,0,145.02],[5.96,0,143.11],[6.46,0,138.65],[5.6,0,131]]
 if not old:arc=[[-5.6,0,131],[-7.1,0,138.37],[-7.28,0,142.17],[-6.67,0,144.06],[-4.73,0,144.92],[-2.8,0,145.05],[-.1,0,145.05],[2.95,0,144.98],[5.64,0,144.32],[6.9,0,142.23],[6.83,0,138.65],[5.6,0,131]]
 cord('Anse','Fer',O+path(arc,120 if old else 221),.397,12 if old else 22)
 for s in [-1,1]:oval('Lanterne','Bronze',O+[s*5.74,0,132.4],(.68,.85,.84))
 for mat,curve in [('Bronze',[(0,129.9),(5.67,129.85),(6.59,130.05),(6.45,130.7),(5.37,131.25),(4,132.17),(2.38,132.98),(2.48,133.32),(0,133.21)]),('Fer',[(1.76,132.52),(2.49,134.3),(2.39,135.8),(3.1,136.13),(3.38,136.57),(1.64,136.97),(.85,137.76),(0,137.81)])]:
  u=path(curve,5*len(curve));a=circle(103)
  sheet('Lanterne',mat,O+vec(u[:,0,None]*sin(a),u[:,0,None]*cos(a),u[:,1,None]),True,True)
 for r,z,w in [(6.39,130.59,.2),(4.83,131.68,.1),(2.55,133.06,.19),(3.22,136.46,.15)]:
  a=lin(131)*2*pi;cord('Lanterne','Or',O+vec(r*sin(a),r*cos(a),z),w)
 for a in circle(16):oval('Lanterne','Or',O+[2.42*sin(a),2.42*cos(a),134.89],(.17,.16,.51))
def table():
 for j in range(-1,4):
  x=lin(180)[None,:]*198-99
  y0=23+17.2*j
  loc=np.array([[0,-2.63],[0,-.86],[.32,-.21],[.85,0],[16.27,0],[16.79,-.18],[17.07,-.65],[17.07,-3.99],[16.72,-4.42],[.3,-4.42],[0,-4.15],[0,-2.63]])
  w=loc[:,0,None]+.051*sin(x*.22)
  sheet('Table','Bois',vec(x,y0+w,102.50+loc[:,1,None]))
def tissu():
 a=circle(216)[None,:];t=lin(70)[:,None]
 def belt(a,t):
  fold=.44*sin(12*t+1.8*sin(4*a)+.21*cos(14*a))+.46*sin(3*a+6*t)
  return vec((18.77+fold-.9*sin(t*2.8))*sin(a),(16.55+fold-.53*sin(pi*t))*cos(a)+.78+1.14*ease(-cos(a),.36,1)*ease(t,.62,1),103.74-7.15*t+.6*cos(2*a-2.76*t)+.67*sin(a))
 sheet('Ceinture','Indigo',belt(a,t),True)
 for u in [0,1]:cord('Ceinture','Bleuet',belt(np.linspace(-pi,pi,276),u),.26)
 z=126-46*t
 phi=24*a+1.2*sin(a*6-4*t)
 w=(.51*sin(phi)+.27*sin(11*a+3*t)+.21*sin(39*t+2.1*a))*ease(abs(z-100),1,10)
 r=17.26+.296*abs(z-100)+w
 sheet('Tablier témoin','Nuit',vec(r*sin(a),(r*.861+.82*sin(10*t))*cos(a),z+.46*sin(4*a)),True)
 for s in [-1,1]:
  a=lin(126)*pi*2
  center=vec(6.3+s*(1+4.83*(1-cos(a))),17+1.75*sin(a)-.95*s*(1-cos(a)),100.45+1.92*sin(a)+.92*(1-cos(a)))
  cord('Noeud','Indigo',center,1.98,18,ref=(0,1,0),flat=.52)
 cord('Noeud','Indigo',path([(5,16,98),(5.1,18.8,99.3),(6,20.3,100.6),(7.7,19.7,102.25),(8.1,16,103)],39),2.6,26,ref=(0,0,1),flat=.93)
def chaussures(old):
 for s in [-1,1]:
  r0=(37 if s>0 else 13)*s*pi/180;O=np.array([12.5*s-2,-5.1*s,0])
  def local(p):
   x,y,z=np.moveaxis(p,-1,0)
   return O+vec(cos(r0)*x+sin(r0)*y,cos(r0)*y-sin(r0)*x,z)
  a=circle(96);t=lin(66)[:,None]
  zz=np.linspace(43,8,47)[:,None];r=3.8+2.2*exp(-((zz-39)/10)**2)+.11*cos(a*27+zz*.12)
  sheet('Bas','Ombre',local(vec(r*sin(a),r*1.097*cos(a),zz)),True)
  def form(t,a):
   keys=np.array([(0,5.07,5.7,6,16),(.07,5.49,5.93,6.14,15.32),(.14,5.08,5.23,5.64,14.2),(.33,4.67,6.17,5.5,11.9),(.48,4.87,8.76,5.68,9.54),(.57,5.06,12.72,5.74,8.33),(.65,5.48,16.47,5.65,7.5),(.78,5.71,18.26,5.77,5.83),(.93,5.42,18.66,5.75,3.8),(1,5.36,18.46,5.73,2.33)])
   w,f,b,z=np.moveaxis(P(keys[:,0],keys[:,1:])(t),-1,0)
   c=cos(a)
   detail=exp(-((t-.31)/.21)**2)*(.37*sin(43*t+2*c+sin(3*a))+.17*sin(72*t+3*sin(4*a)))
   x=(w+detail)*sin(a)*(1+.081*c-.12*exp(-((c+.3)/.35)**2)*ease(t,.48,.84))
   y=(f-b)/2+((f+b)/2+detail)*c
   return local(vec(x,y,z-.92*exp(-(t/.15)**2)*c+.49*ease(t,.7,1)*ease(c,.36,1)))
  sheet('Bottines','Cuir',form(t,a),True)
  for r,m,u in [(.5,'Cognac',0),(.14,'Lacet',.066),(.57,'Talon',.91),(.46,'Cognac',.94),(.77,'Talon',1)]:cord('Bottines',m,form(u,lin(136)*2*pi),r,10)
  v=lin(48)[:,None];w=1-ease(v,.91,1)
  y=6.42+w*12.86*cos(a)
  z=2.8-1.96*v+ease(cos(a),.3,1)*.84 if old else (2.8-2.8*ease(v,0,.935)+(.87*(1-ease(y,4.15,8.75))+.72*ease(y,14.87,19.33))*ease(v,.06,.86))
  sheet('Semelle','Talon',local(vec(w*5.97*sin(a)*(1+.07*cos(a)),y,z)),True)
  sheet('Talon','Talon',local(vec(5.2*w*sin(a),-.63+5.7*w*cos(a),1.72-1.72*v)),True)
  for side in [-1,1]:
   cord('Patte','Cognac',form(lin(55)*.579,.72*side),.36)
   for i in range(4):
    h=.1+i*.126
    p=form(h,.645*side);oval('Oeillets','Or',p,(.49,.45,.42))
    v=lin(32);j=form(h+v*.104,.638*side*(1-2*v))+vec(0,sin(pi*v)*.32,i*.08+.19*sin(pi*v))
    cord('Lacets','Lacet',j,.151,7)
   a=lin(49)*2*pi
   p=form(.13,0)+vec(side*1.7*(1-cos(a)),.69+.68*sin(2*a),1.52*sin(a))
   cord('Lacets','Lacet',p,.19)
   cord('Lacets','Lacet',path([p[0],p[0]+[side*2.9,1.8,-1.6],p[0]+[side*4.25,1.85,-4.1],p[0]+[side*4.6,1.6,-6.46]]),.167)
 sheet('Sol','Sol',vec(np.array([[-300,300]]),np.array([[-300],[300]]),-.002))
