"""Alma — upper body sewing patterns.
Coordinate system as in volume.py, centimetres before the posture offset.
The same ordered loops are emitted for both body positions.
"""
from volume import *
from jupe import jupe

class Atelier:
    def __init__(self, detail):
        self.q=float(np.clip(detail,.25,1.))
    def n(self, count, minimum=4):
        return max(minimum,int(round(count*self.q)))
    def tube(self,name,mat,p,w=.1,n=7,**opts):
        cord(name,mat,np.array(p,float),w,sides=self.n(n,3 if w<.18 else 4),**opts)
    def fil(self,name,mat,pts,w=.1,N=28,**opts):
        self.tube(name,mat,path(pts,self.n(N)),w,**opts)
    def piqure(self,name,mat,p,r=.064,step=6):
        if self.q<.55:return
        for start in range(0,len(p)-step+1,step):
            pts=p[start:start+step-1]
            self.tube(name,mat,pts[[0,len(pts)//2,-1]],r,n=4)
    def perle(self,name,mat,c,r):
        n=self.n(12,6);t=np.linspace(.025,pi-.025,self.n(8,5))[:,None]
        a=circle(n)
        sheet(name,mat,c+vec(r[0]*sin(t)*cos(a),r[1]*sin(t)*sin(a),r[2]*cos(t)),True,True)

def rings(t,keys):
    q=np.array(keys)
    return np.moveaxis(P(q[:,0],q[:,1:])(t),-1,0)

def cou(h,assis):
    a=circle(h.n(94,40))[None,:]
    t=lin(h.n(46,24))[:,None]
    rx,ry,cy,z=rings(t,[(0,4.6,4.2,.34,149),(.24,5.48,5.44,.49,140.9),(.42,5.3,5.07,.18,135.7),(.56,6.09,5.95,-.05,132.9),(.7,12.9,8.32,.45,130.1),(.84,17.86,10.3,1,126),(1,18.8,12,1.5,116)])
    f=cos(a);s=sin(a)
    tension=.35*g((abs(a)-(.87-.6*t))/.17)*g((t-.48)/.21)
    x=(rx+tension)*s+ease(t,.64,.14)*(-1.05 if assis else -.7)
    y=cy+(ry+tension)*f+(.5 if assis else -.4)*ease(t,.66,.15)
    z=z-2.8*ease(t,.34,.72)*g((t-.73)/.23)*f**4*ease(f,0,.5)
    y+=ease(f,.52,1)*(.38*g((z-127-.12*abs(x))/.79)-.65*g(x/2.1)*g((z-127)/1.8))
    sheet('Cou et clavicules','Peau',vec(x,y,z),True)

def bl(t,a):
    rx,ry,cy,z=rings(t,[(0,12.8,10.28,1.8,131),(.105,17.46,11.89,1.6,129),(.22,19.6,12,1,125),(.39,20.05,13.87,1.9,117.2),(.53,19.94,14.1,2.6,112.9),(.69,18.39,13.7,1.26,107.4),(.89,16,12.42,.2,101),(1,16.02,12.8,.1,97)])
    s,f=sin(a),cos(a)
    z=z-(9.32*ease(f,.18,1)+.85*ease(-f,.1,1))*(1-ease(t,0,.355))-.78*sin(a*22+.8)*g(t/.112)-1.92*s*s*g((t-.17)/.16)
    ph=20*a+t*4+1.22*sin(6*a+1.3*t)+.51*cos(7*a-4*t)
    fld=(sin(ph)+.52*cos(ph*2)+.6*sin(14*a-t*7))*(.78-.47*ease(t,0,.5)+.28*g((t-.83)/.2))
    fld+=.46*sin(44*a+3*sin(7*a)+4*t)*g(t/.24)+(.61*sin(29*t+4*s)+.24*sin(47*t+4*a))*g((t-.78)/.147)
    # Keep the gathers inside the apron.
    fld*=1-.65*ease(f,-.05,.58)*ease(t,.24,.53)
    x=(rx+fld)*s
    y=cy+(ry+fld)*f+g((t-.45)/.235)*ease(f,.54,.92)*(1.5-.68*g(a/.14))
    z=z-2.09*ease(abs(s),.64,.9)*g(t/.144)
    # Add enough linen at the shoulder to support the straps.
    y+=2.49*g((abs(x)-12.8)/4.4)*g((z-123.6)/6.67)*ease(f,.13,.52)
    z+=1.12*g((abs(x)-12.5)/3.6)*g((z-125.6)/3.9)*ease(f,.16,.48)
    y-=.47*g((abs(x)-9.47)/5.34)*g((z-115.9)/7.5)*ease(-f,.13,.52)
    return vec(x,y,z)

def bib(t,a):
    rx,ry,cy,z=rings(t,[(0,19.91,15.95,2.89,118.6),(.22,19.91,16.5,3.54,114),(.42,19.99,16.09,3.37,110.9),(.72,18.76,14.17,1.83,105.7),(1,16.92,13.3,.78,99.3)])
    wave=.32*sin(14*a+t*3)*t+.15*sin(22*a-t*7)+.49*sin(20*t+3*a)*g((t-.81)/.23)
    p=vec((rx+wave)*sin(a),cy+(ry+wave)*cos(a),z-.86*cos(a*3+.3)*(1-t)+.24*sin(a*6)*t)
    # Indent the fabric under the thumb on the hip.
    p[...,1]-=1.07*g((p[...,0]+15.08)/2.15)*g((p[...,2]-106.8)/2.46)
    return p

def chemisier(h):
    n='Chemisier';t=lin(h.n(51,22))[:,None];a=circle(h.n(168,77))[None,:]
    sheet(n,'Lin',bl(t,a),True)
    a=np.linspace(-pi,pi,h.n(283,128))
    for i in range(3 if h.q>.52 else 2):
        p=bl(.002+.021*i,a)+vec(.36*sin(a),.45*cos(a),.4-i*.22)
        h.tube('Encolure',['Creme','Lin','Creme'][i],p,[.46,.62,.18][i],8)
    a=np.linspace(-pi,pi,h.n(334,150))[None,:];t=lin(h.n(5,3))[:,None]
    pts=bl(t*.02,a)+vec(.54*sin(a),.49*cos(a),.24)
    height=(1.27+.28*cos(a*37))*(1-.79*ease(abs(sin(a)),.46,.84))
    pts+=t[...,None]*vec(.55*sin(a)*sin(a*48),.63*cos(a)*sin(a*48),height)
    sheet(n,'Creme',pts,False,True)
    h.tube(n,'Creme',pts[-1],.127,5)

def tablier(h):
    t=lin(h.n(38,21))[:,None];a=lin(h.n(88,36))[None,:]*2-1
    edge=lambda u:.776+.551*ease(u,0,1)+.52*u
    sheet('Bavette','Nuit',bib(t,a*edge(t)))
    for s in [-1,1]:
        tt=lin(h.n(73));aa=s*edge(tt)
        for i in range(2 if h.q>.48 else 1):
            h.tube('Galons','Indigo',bib(tt,aa-s*.04*i),[.39,.2][i],6)
        h.piqure('Galons','Lacet',bib(tt,aa-s*.07)+vec(.14*sin(aa),.14*cos(aa),0),.058,5)
    for t0 in [0,.031]:
        a=np.linspace(-edge(t0),edge(t0),h.n(73))
        h.tube('Bavette','Indigo',bib(t0,a),.32 if not t0 else .12,6)
    h.piqure('Bavette','Or',bib(.057,np.linspace(-edge(.057),edge(.057),167))+[0,.14,0],.055,6)
    for s in [-1,1]:
        # Path matched to the blouse at the shoulder and tucked into the belt.
        nodes=np.array([(12.55,16.22,116.2),(12.8,16.17,119.7),(13.52,12.6,125.1),(13,8.69,128.31),(12.28,3.3,130.72),(11.7,-.85,130.89),(11.32,-6,129.98),(11.2,-9.6,126.27),(10.01,-11.3,118),(7.34,-12.55,108.42),(4.32,-12.79,100.77)])
        p=path(nodes,h.n(72,30));p[:,0]*=s;p[:,2]-=.09*g((p[:,1]+1)/6)
        t=unit(np.gradient(p,axis=0))
        u=unit(np.cross(t,[1,0,0]));v=unit(np.cross(u,t))
        theta=s*(.34+.16*g((p[:,2]-122)/6))*ease(p[:,2],116,123)
        theta+=s*.32*ease(-p[:,1],6,10)*ease(p[:,2],99,108)*(1-ease(p[:,2],117,122))
        u,v=(u*cos(theta[:,None])+v*sin(theta[:,None]),v*cos(theta[:,None])-u*sin(theta[:,None]))
        # Slightly domed woven cotton with turned edges and double-stitched margins
        a=circle(h.n(20,12))[None,:,None]
        grid=p[:,None]+v[:,None]*(2.16*np.tanh(1.97*sin(a)))+u[:,None]*.49*cos(a)
        sheet('Bretelles','Indigo',grid,True,True)
        for w in [-1,1]:
            h.tube('Bretelles','Nuit',p+v*(2.035*w)+u*.21,.154,6)
            h.piqure('Bretelles','Lacet',p+v*(1.66*w)+u*.461,.073,5)
        a=np.linspace(0,2*pi,h.n(47,26));co,si=cos(a),sin(a)
        buckle=vec(s*(12.63+2.28*np.tanh(1.97*co)),16.57-.41*si,118.7+1.37*np.tanh(1.8*si))
        h.tube('Boucles','Or',buckle,.193,8)
        h.perle('Boucles','Or',np.array([12.63*s,16.9,116.22]),(.58,.28,.58))
        h.fil('Boucles','Or',[(12.63*s,16.68,118.12),(12.63*s,16.98,117.61),(12.61*s,17.11,116.1)],.13,13)
        arc=bl(lin(h.n(50))*.6,s*(1.11+.18*lin(h.n(50))))+vec(.45*s,.32,0)
        h.tube('Epaule','Creme',arc,.28,6)

def papillon(h):
    def xy(x,y):
        p=bib(.342-y*.056,x/21)
        p[...,1]+=.26
        return p
    for s in [-1,1]:
        for which,nodes in enumerate([[(0,.6),(2.6,2.65),(5.6,3.65),(7.4,3.24),(6.31,.38),(4.4,-.51),(2.1,-.54),(.2,.1)],[(.38,0),(3.3,-.08),(4.84,-1),(4.15,-2.2),(2.33,-3.68),(1.2,-3.02),(.38,-1.42),(.38,0)]]):
            q=path(nodes,h.n(46,18))
            h.tube('Phalène','Or',xy(s*q[:,0],q[:,1]),.159,7)
            for i in ([24,32,43,53] if not which else [20,35,44]):
                point=q[int(round(i*(len(q)-1)/69))]
                uv=path([(.28,0),point*[.6,.34],point],h.n(14,6))
                h.tube('Phalène','Pollen',xy(s*uv[:,0],uv[:,1]),.077,5)
        uv=path([(0,1),(.74,2.3),(1.83,3.35),(2.2,3.1)],h.n(18,8))
        h.tube('Phalène','Or',xy(s*uv[:,0],uv[:,1]),.108,5)
        h.perle('Phalène','Pollen',xy(s*2.21,3.14),(.19,.18,.19))
        if h.q>=.54:
            for i in range(3):h.perle('Phalène','Pollen',xy((4.4+i*.83)*s,2.27),(.115,.14,.12))
    for z,w in [(1.28,.48),(.46,.46),(-.26,.4),(-.8,.33),(-1.34,.23)]:
        h.perle('Phalène','Or',xy(0,z)+[0,.14,0],(w,.36,w*1.13))

def manche(h,s,elbow):
    shoulder=np.array([16*s,-.6,125.8])
    cen=np.linspace(shoulder,np.asarray(elbow),h.n(69,35))
    t=lin(len(cen))[:,None];a=circle(h.n(107,52))
    cen+=vec(1.43*s*sin(pi*t[:,0]),-.56*sin(t[:,0]*pi),1.12*sin(pi*t[:,0]))
    u,v,d=axes(cen,(0,1,0))
    r=P([0,.069,.18,.32,.48,.58,.63,.674,.712,.77,.799,.856,.876,.901,.938,.965,1],[1.1,7.23,10.35,11.6,11.8,10.2,9.26,9.65,10.32,10.69,10.14,8.21,8.94,9.33,8.29,6.28,4.31])(t)
    ph=12*a+s*t*4+1.55*sin(4*a-t*5)+.76*cos(7*a+t*3)
    f=(sin(ph)+.4*sin(2*ph-.8)+.22*sin(27*a+t*11))*(.98-.47*g((t-.37)/.19)-.37*ease(t,.67,1))
    w=.88*sin(6*a+3.34*t)+.24*sin(17*a+t)
    r=r+f+.4*sin(7*a+5*t)+.51*sin(34*t+2*w+2*a)*g((t-.575)/.15)+.42*cos(48*t+1.6*w)*g((t-.81)/.165)
    drape=(1.07*w+1.25*sin(a*2+s*t*3))*ease(t,.25,.62)
    # Ease the cuff into the upper arm at the elbow, concealing the open end.
    r-=1.46*ease(t,.965,1.)
    pts=(cen[:,None]+(r*cos(a))[...,None]*u[:,None]+(r*sin(a))[...,None]*v[:,None]+drape[...,None]*d[:,None])
    sheet('Manches ballon','Lin',pts,True)
    for l,r,m in [(68,.23,'Creme'),(72,.39,'Lin'),(82,.19,'Creme'),(87,.28,'Creme'),(92,.67,'Lin'),(95,.28,'Creme'),(98,.26,'Lin')]:
        j=int(round(l*(len(t)-1)/103))
        if h.q<.5 and l in (68,82,95):continue
        h.tube('Revers',m,np.r_[pts[j],pts[j,:1]],r,7)
    for l in [22,26,88]:
        j=int(round(l*(len(t)-1)/103))
        p=pts[j]+.028*unit(pts[j]-cen[j])
        h.piqure('Coutures','Creme',p,.075,5)

def costume(assis=False,detail=1.):
    h=Atelier(detail)
    cou(h,assis)
    chemisier(h)
    tablier(h)
    papillon(h)
    for s,elbow in zip([-1,1],([[-26,14.1,108],[27.45,13,111.72]] if assis else [[-36,3,110.2],[31,8.5,115.3]])):
        manche(h,s,elbow)
    jupe(h,assis)
