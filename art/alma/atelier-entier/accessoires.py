"""Lanterne aux phalènes et mobilier du conseil. En centimètres, axe Z vertical."""
from volume import *

palette_accessoires = {
    'Bois': (.12,.052,.031), 'Merisier': (.153,.057,.027),
    'Noyer': (.071,.027,.016),
    'Bronze': (.344,.145,.036), 'Fer': (.125,.064,.049), 'Or': (.86,.42,.063),
    'Luciole': (1.,.49,.115), 'Ambre': (1.,.238,.022),
}
O = np.array([42.67,22.,2.44])


class Atelier:
    def __init__(self, detail):
        self.detail = np.clip(detail,.25,1.)
    def n(self, count, minimum=4):
        return max(minimum, int(round(count*self.detail)))
    def tube(self,n,m,p,r,sections=7,**kw):
        cord(n,m,p,r,self.n(sections,4),**kw)
    def grain(self,n,m,c,r):
        a=circle(self.n(9,6)); t=np.linspace(.16,pi-.16,self.n(7,4))[:,None]
        sheet(n,m,c+vec(sin(t)*cos(a),sin(t)*sin(a),cos(t))*r,True,True)
    def tour(self,n,m,base,profil,res=70,aspect=(1.,1.)):
        # Un profil horizontal utilise deux anneaux distincts pour préserver le biseau.
        r,z=np.array(profil).T[:,:,None]
        a=circle(self.n(res,12))
        sheet(n,m,base+vec(aspect[0]*r*sin(a),aspect[1]*r*cos(a),z),True,True)


def phalene(h,centre,taille,angle,lacet,pli):
    """Deux ailes nervurées relevées en V, avec une deuxième paire plus ronde."""
    def point(x,y,z):
        p=vec(x,y,z)@Rotation.from_euler('yz',[angle,lacet],degrees=True).as_matrix().T
        return O+centre+taille*p
    for s in (-1,1):
        for haut in (True,False):
            def aile(t,a):
                # Le sinus fait revenir le bord externe au point d'attache du thorax.
                x=sin(.5*a)*(.93 if haut else .67)
                z=(.17+.49*x+.205*sin(a)+.063*sin(2*a)) if haut else (-.07-.49*x-.26*sin(a))
                return point(s*(.057+x*t),pli*x*t+.105*sin(pi*t)*x,.072*(1-t)+t*z)
            a=lin(h.n(28,16))*2*pi
            u=np.array([.032,.61,.92,1.])[:,None]
            sheet('Lucioles','Luciole',aile(u,a),False,(s<0)==haut)
            h.tube('Lucioles','Ambre',aile(1.,a),taille*.037,5)
            if h.detail>.58:
                for nervure in ([.56,.83,1.06] if haut else [.64,.92]):
                    h.tube('Lucioles','Ambre',aile(lin(6),pi*nervure),.021*taille,4)
        a=lin(h.n(12,6))
        h.tube('Lucioles','Ambre',point(.155*s*a,-.02,.209+.25*a-.1*a**3),.024*taille,5)
    t=lin(h.n(14,8))
    h.tube('Lucioles','Ambre',point(0.,-.03+.094*sin(t*pi),-.394+.7*t),taille*(.022+.077*sin(pi*t)**.65),8)
    h.grain('Lucioles','Luciole',point(0.,-.033,.24),.091*taille)


def lanterne(h):
    def cercle(m,r,z,w):
        a=lin(h.n(84,35))*2*pi
        h.tube('Lanterne',m,O+vec(r*sin(a),r*cos(a),z),w,8)
    h.tour('Lanterne','Fer',O,[(.06,109.87),(4.8,109.87),(5.72,109.91),(6.02,110.05),(6.22,110.33),(6.21,110.62),(6.07,110.86),(5.44,111.12),(4.94,111.42),(4.91,112.17),(5.24,112.4)])
    h.tour('Lanterne','Bronze',O,[(4.61,111.99),(4.99,112.06),(5.27,112.49),(6.04,112.82),(6.26,113.04),(6.32,113.29),(6.16,113.55),(5.53,113.68),(4.55,113.66),(3.91,113.36),(.05,113.23)])
    for m,r,z,w in [('Bronze',5.32,111.13,.083),('Or',4.98,111.67,.124),('Fer',5.29,112.49,.106),('Or',6.21,113.21,.138),('Or',5.63,113.62,.089),('Or',4.27,113.56,.09),('Bronze',5.5,129.78,.146),('Or',5.8,129.52,.096)]:
        cercle(m,r,z,w)
    for a in circle(6)+pi*.5:
        t=lin(h.n(32,17))
        r=5.36+.59*sin(pi*t)
        z=113.44+16.58*t
        def arc(r,z):return O+vec(r*sin(a),r*cos(a),z)
        h.tube('Lanterne','Bronze',arc(r,z),.159+.13*cos(pi*t)**8,10)
        h.tube('Lanterne','Or',arc(r+.134,z),.053,5)
        h.grain('Lanterne','Bronze',arc(5.415,114.04),(.31,.31,.43))
        # Couronne ciselée entre les six montants.
        q=lin(h.n(25,14))
        for s in [-1,1]:
            p=path([(0,129.8),(.77,129.46),(1.12,128.73),(1.55,127.92),(2.17,127.97),(2.19,128.42),(1.78,128.39)],len(q))
            b=a+s*p[:,0]/5.18
            h.tube('Lanterne','Or',O+vec(5.25*sin(b),5.25*cos(b),p[:,1]),.069,5)
            b=a+pi/6+s*.12*sin(q*pi)
            h.tube('Lanterne','Bronze',O+vec(5.35*sin(b),5.35*cos(b),129.8-2.36*q),.085,5)
        b=a+pi/6
        h.grain('Lanterne','Or',O+vec(5.35*sin(b),5.35*cos(b),127.45),(.152,.152,.232))
    phalene(h,[-1.13,.53,116.78],2.47,24,12,.28)
    phalene(h,[1.19,-.41,121.72],2.08,-18,-32,.44)
    phalene(h,[-1.44,.1,125.77],1.49,16,4,.49)
    rng=np.random.default_rng(337)
    for k in range(38 if h.detail>.64 else 26):
        z=114.21+k*.389+(0 if h.detail>.64 else k*.168)
        a=1.93*k+rng.uniform(-.45,.45)
        r=rng.uniform(2.74,4.81)
        h.grain('Lucioles','Luciole' if k%3 else 'Ambre',O+vec(r*sin(a),r*cos(a),z),rng.uniform(.049,.133))


def accessoires(assis=False,detail=1):
    h=Atelier(detail)
    if assis:
        table(h)
        chaise(h)
    else:
        lanterne(h)


def traverse(n,m,c,taille,biseau=.5,angle=0,grain=0):
    """Pièce de menuiserie avec chanfrein arrondi et embouts fermés."""
    x,y,z=np.array(taille)*.5
    r=min(biseau,.67*min(x,y,z))
    a=(np.arange(4)[:,None]*pi/2+lin(4)*pi*.5).flatten()
    ry=np.repeat([1,-1,-1,1],4)*(y-r)+r*cos(a)
    rz=np.repeat([1,1,-1,-1],4)*(z-r)+r*sin(a)
    # Le joint entre deux lames varie légèrement en largeur.
    xx=np.r_[-x,-x+.24*r,-x+.68*r,np.linspace(-x+r,x-r,grain+2),x-.68*r,x-.24*r,x][:,None]
    d=np.r_[1.,.38,.065,np.zeros(grain+2),.065,.38,1.][:,None]
    yy=ry*(1-d*r/y)
    if grain:yy+=.043*sin(.22*xx)+.024*sin(.31*xx+1.29)+.018*sin(.52*xx)
    p=c+twist(vec(xx,yy,rz*(1-d*r/z)),angle)
    sheet(n,m,p,True)
    for k in [0,-1]:
        count=len(a)
        v=np.vstack([p[k],p[k].mean(0)])
        f=np.c_[np.arange(count),np.roll(np.arange(count),-1),np.full(count,count)]
        add(n,m,v,f if k else f[:,::-1])


def table(h):
    # Les deux premiers joints reprennent les appuis des doigts à 102,50 cm.
    for j in range(4):
        traverse('Table','Bois',[0,31.63+j*17.2,100.29],[198.,17.04,4.42],.69,grain=h.n(98,32))
    profil=[(3.21,28),(3.62,28.28),(3.84,28.88),(3.84,30),(3.54,30.62),
            (3.08,31.01),(2.98,31.41),(3.25,32.47),(3.32,33.07),(3.1,33.6),
            (2.86,37.18),(2.8,42.44),(3.47,49.51),(3.77,54.04),(3.76,60.7),
            (3.09,67.6),(2.65,71.4),(2.69,72.2),(3.44,72.9),(3.58,73.8),
            (3.54,74.48),(3.04,74.92),(3.22,75.71),(4.23,77.9),(4.78,80.17),
            (4.76,81.22),(4.24,82.39),(3.91,83.8),(3.9,84.22),(4.56,84.76),
            (4.68,85.22),(4.68,87.36),(4.75,89)]
    for y in (33.,81.96):
        for s in (-1,1):
            base=np.array([83.*s,y,0])
            h.tour('Table','Merisier',base,profil,28)
            h.tour('Table','Noyer',base,[(3.35,73.5),(3.64,73.71),(3.65,74.1),(3.42,74.35)],24)
            traverse('Table','Merisier',base+[0,0,92.63],[9.7,9.7,11.03],.48)
            for z in (89.76,95.85):
                h.grain('Table','Noyer',base+[s*4.8,0,z],[.13,.56,.56])
        # Côté convive, une traverse basse heurterait les genoux et le nœud.
        depth=3.25 if y<50 else 9.7
        traverse('Table','Merisier',[0,y,98.25-depth/2],[157,3.26,depth],.55)
        traverse('Table','Noyer',[0,y,98.62-depth],[157,3.83,1.22],.42)
    for s in (-1,1):
        traverse('Table','Merisier',[83*s,57.5,93.4],[40.14,3.28,9.7],.55,90)
        traverse('Table','Noyer',[83*s,57.5,88.92],[40.14,3.83,1.22],.42,90)


def chaise(h):
    # Piètement luge en fer forgé. Le retour bas passe sous l'ourlet.
    h.tour('Chaise','Merisier',[0,1.1,0],[(.12,67.44),(18.9,67.44),(20.2,67.81),
        (21.18,68.57),(21.67,69.81),(21.4,71.11),(20.69,71.78),(18.74,72),(.12,72)],74,(1,.862))
    for s in (-1,1):
        x=s*15.65
        p=path([(x,7,68.2),(x,11.5,65),(x,12.6,49),(x,13.09,33.68),(x,12.,30.31),
            (x,9.88,29.02),(x,6.3,28.8),(x,-8.,28.8),(x,-23,28.8),(x,-35,28.8),
            (x,-37.3,29.3),(x,-38.35,32.05),(x,-37.85,36.22),(x,-33.26,45.93),
            (s*16.4,-29.1,57.),(s*17.04,-24.8,67.91),(s*17.46,-22.7,72)],h.n(79,46))
        w=.76+.39*ease(p[:,2],32,42)+.18*ease(p[:,2],44,59)
        p[:,2]=np.maximum(w+28,p[:,2])
        h.tube('Chaise','Fer',p,w,14)
        for y in (-30,4.3):
            traverse('Chaise','Fer',[x,y,28.26],[5.1,1.79,.52],.17,90)
        q=path([(s*17.04,-24.8,67.91),(s*17.68,-21.1,76.3),
            (s*17.94,-18.97,86.6),(s*18.4,-18.58,97.81),(s*18.71,-19.28,108.21)],h.n(32,18))
        r=2.1+.42*sin(pi*lin(len(q)))+.28*sin(7*pi*lin(len(q)))**2
        h.tube('Chaise','Merisier',q,r,18)
        h.grain('Chaise','Merisier',q[-1],[2.14,2.14,1.69])
        h.grain('Chaise','Merisier',q[0],[2.14,2.14,1.78])
        for i in [1,-2]:
            ring=q[i]+vec(2.32*sin(lin(36)*2*pi),2.32*cos(lin(36)*2*pi),0)
            h.tube('Chaise','Noyer',ring,.27,7)
    for z,w in [(80.7,1.28),(102.8,2.1),(106.26,1.42)]:
        a=lin(h.n(46,22))*2-1
        h.tube('Chaise','Merisier',vec(18.9*a,-23.72+4.46*a*a,z+1.02*(1-a*a)),w,16)
    for x in [-12,-6,0,6,12]:
        a=lin(h.n(24,12)); d=1-(x/18.9)**2
        p=vec(x*(.933+.067*a),-19.21-d*4.46+.67*sin(a*pi),80.7+1.02*d+a*22.1)
        h.tube('Chaise','Merisier',p,.94-.31*sin(pi*a)**2+.28*g((a-.19)/.066)+.28*g((a-.81)/.066),11)
