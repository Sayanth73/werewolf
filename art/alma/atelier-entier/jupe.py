"""Drapage coordonné du jupon, du tablier et de la ceinture d'Alma."""
from volume import *

def bas(t,a,layer=0,assis=False):
    s,c=sin(a),cos(a)
    keys=np.array([(0,16.4,13.95,100),(.112,20.06,17,91.1),(.234,23.48,19.06,82.2),(.4,26.55,20.8,69.07),(.65,31.86,24.61,49.8),(.86,36,27.65,33.16),(1,37.53,29.14,22.77)])
    x,y,z=np.moveaxis(P(keys[:,0],keys[:,1:])(t),-1,0)
    ph=16*a+1.3*sin(4*a+.7*t)+1.44*sin(3*t+a*5)+.37*cos(7*a+3*t)+.52*layer
    pleat=(sin(ph)-.38*cos(2*ph-.74)+.18*sin(ph*3+2*t))*(.64+1.54*t)
    pleat+=.42*sin(29*a+2*t)+.46*cos(9*a-4*t)+.34*sin(47*a+3*cos(11*a)+4*t)*g((t-.174)/.245)
    pleat+=.52*sin(t*23+a*4)*g((t-.15)/.127)
    pleat*=.12+.88*ease(t,.023,.125)
    if layer:
        pleat=.73*pleat+layer*(1.6+.76*t)+.23*sin(11*a-t*3)
    z=z+(1.22*sin(4*a+2*t)+1.07*cos(6*a+1)+.46*sin(ph))*t**2-.84*sin(a)*t
    if assis:
        fan=ease(c,-.29,.94)
        yshift=P([0,.095,.21,.42,.561,.81,1],[0,2.1,9.7,23.8,25,23,20])(t)*fan
        ht=P([0,.096,.18,.43,.58,.78,1],[100,93.2,89.2,88.6,84.1,64,46])(t)
        z=z+(ht-(100-77.23*t))*fan+layer*1.1*fan*g((t-.38)/.196)+8.9*(1-fan)*ease(t,.62,1)
        z+=fan*1.1*sin(4*a+23*t)*g((t-.27)/.22)
        x=x-6*ease(t,.28,.96)
        y=y+1.2*ease(c,-1,1)*ease(t,.25,.64)
        shift=0
    else:
        yshift=0
        shift=-3.2*ease(t,.03,1)
    p=vec((x+pleat)*s+shift,(y+pleat)*c+yshift-.9+1.4*cos(t*3),z)
    if not assis:
        p[...,1]-=(1.53+layer*.59)*g((p[...,0]+11.1)/2.75)*g((p[...,2]-95.7)/2.32)*ease(c,0,.3)
    return p

def belt(a,t):
    fold=.44*sin(12*t+1.8*sin(4*a)+.21*cos(14*a))+.46*sin(3*a+6*t)
    return vec((18.77+fold-.9*sin(t*2.8))*sin(a),(16.55+fold-.53*sin(pi*t))*cos(a)+.78+1.14*ease(-cos(a),.36,1)*ease(t,.62,1),103.74-7.15*t+.6*cos(2*a-2.76*t)+.67*sin(a))

def jupe(h,assis):
    n='Jupon'
    a=circle(h.n(216,84))[None,:]
    t=lin(h.n(62,24))[:,None]
    sheet(n,'Jupe',bas(t,a,0,assis),True)
    for offset,r,m in [(0,.53,'Liseron'),(.026,.22,'Lacet'),(.05,.16,'Liseron')]:
        if h.q<.5 and offset>.04:continue
        aa=np.linspace(-pi,pi,h.n(295,107))
        h.tube(n,m,bas(1-offset,aa,0,assis)+vec(.16*sin(aa),.16*cos(aa),0),r,6)
    for az in np.linspace(-pi,pi,56,endpoint=False):
        v=lin(h.n(8,4))
        for s in [-1,1]:
            az0=az+s*.028*sin(v*pi)
            t=.941-.047*v
            h.tube('Feuilles','Liseron' if s==1 else 'Lacet',bas(t,az0,0,assis)+vec(.19*sin(az0),.19*cos(az0),0),.113,4)
    def edge(a):
        return .724+.061*cos(a*1.78)+.043*cos(a*4-.5)-.062*g((a-1.3)/.58)
    def apron(u,a,d=0):
        # On the lap, a raised fold needs more clearance in Z than along the radius.
        bend=ease(cos(a),-.29,.94)*g((u-.44)/.35) if assis else 0
        return bas(u*edge(a),a,1,assis)+vec(d*sin(a),d*cos(a)*(1-.54*bend),d*(.23+.77*bend))
    a=lin(h.n(163,72))[None,:]*4.41-2.24
    sheet('Tablier','Nuit',apron(lin(h.n(53,20))[:,None],a))
    for t,m,r in [(1,'Indigo',.44),(.974,'Lacet',.115),(.952,'Indigo',.2)]:
        aa=np.linspace(-2.24,2.17,h.n(226,84))
        h.tube('Ourlet',m,apron(t,aa,.16),r,6)
    for aa in [-2.24,2.17]:
        h.tube('Ourlet','Indigo',apron(lin(h.n(63)),aa,.04),.43,6)
    for a in np.linspace(-2.18,2.11,46):
        q=lin(h.n(8,4))
        h.tube('Ourlet','Lacet',apron(.974-.034*sin(pi*q),a+q*.035,.22),.09,4)
    for a0 in np.linspace(-2.08,2.02,26):
        for s in [-1,1]:
            t=lin(4)-.5
            h.tube('Épis','Lacet',apron(.899+t*.026,a0+t*.039*s,.16),.096,4)
    def pocket(u,v):
        aa=-.82+u*.55+v*.053
        tt=.439+.033*sin(pi*u)+v*.294-.034*abs(2*u-1)**4*v
        return apron(tt,aa,.65+.81*sin(pi*u)*cos(v*1.36))
    u=lin(h.n(33,14))[None,:];v=lin(h.n(24,10))[:,None]
    sheet('Poche','Indigo',pocket(u,v))
    for v in [0,1]:
        h.tube('Poche','Bleuet',pocket(lin(h.n(49)),v),.26,6)
        h.piqure('Poche','Lacet',pocket(lin(91),v*.95+.026)+[-.1,.13,0],.076,6)
    for s in [0,1]:
        h.tube('Poche','Bleuet',pocket(s,lin(h.n(32))),.167,6)
    for s in [.053,.948]:
        h.perle('Poche','Or',pocket(s,.066),(.47,.39,.47))
    u=lin(h.n(33,15))[None,:];v=lin(h.n(32,14))[:,None]
    def towel(u,v):
        a=-.777+u*.273-.05*v
        t=.463+v*(.44+.044*sin(u*4))-.063*sin(u*3)
        d=1.78+.84*sin(11*u+v)*(.42+.69*v)+.4*sin(u*7-2*v)+.4*sin(3*v)
        return apron(t,a,(d+.61)*ease(v,0,.09))
    sheet('Torchon','Lin',towel(u,v))
    for v0,w in [(.733,.024),(.806,.063),(.93,.021)]:
        sheet('Torchon','Brique',towel(u,v0+lin(4)[:,None]*w)+[-.065,.095,.055 if assis else .023])
    h.tube('Torchon','Creme',towel(u[0],1),.24,6)
    a=circle(h.n(136,66))[None,:]
    sheet('Ceinture','Indigo',belt(a,lin(h.n(36,17))[:,None]),True)
    for v in [0,1]:
        h.tube('Ceinture','Bleuet',belt(np.linspace(-pi,pi,h.n(193,82)),v),.26,6)
    t=lin(h.n(57,22))[:,None];u=lin(h.n(17,8))[None,:]
    for s in [-1,1]:
        a=.31+.11*s+.077*sin(t*5)+s*t*.296+(u-.5)*(.275+.07*t)
        v=t*(.422+.074*s+.064*abs(u-.55))+.02
        p=apron(v,a,3.32+1.24*sin(4*t+2*s)+.47*sin(9*u+6*t))
        p[:,:,2]+=.55*s*sin(u*pi)
        sheet('Rubans','Indigo',p)
        for r in [0,-1]:h.tube('Rubans','Bleuet',p[:,r],.18,6)
        for r in [-2,-5]:h.tube('Rubans','Lacet',p[r],.12,5)
        a=lin(h.n(72,34))*pi*2
        center=vec(6.3+s*(1+4.83*(1-cos(a))),17+1.75*sin(a)-.95*s*(1-cos(a)),100.45+1.92*sin(a)+.92*(1-cos(a)))
        h.tube('Noeud','Indigo',center,1.98,12,flat=.52,ref=(0,1,0))
    h.fil('Noeud','Indigo',[(5,16,98),(5.1,18.8,99.3),(6,20.3,100.6),(7.7,19.7,102.25),(8.1,16,103)],2.6,35,n=16,flat=.93)
    h.fil('Noeud','Bleuet',[(4,16.1,97),(4,20,98.81),(5,22.59,100.62),(6.1,21.67,102.18),(7.2,18.8,104)],.19,28,n=6)
