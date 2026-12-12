"""Seated anonymous villager, body only. Front is -Y, dimensions in metres.

Editable pattern-like meshes: no character head, rig, lights, cameras or materials.
"""
import math
import bpy
from mathutils import Vector


def build_body(materials, collection):
    """Build and return named body objects in ``collection`` using supplied materials."""
    made = []

    def mesh(name, verts, faces, mat, smooth=True, subdiv=0, thick=0):
        data = bpy.data.meshes.new(name + ' mesh')
        data.from_pydata(verts, [], faces)
        data.update()
        obj = bpy.data.objects.new(name, data)
        collection.objects.link(obj)
        data.materials.append(materials[mat])
        for poly in data.polygons:
            poly.use_smooth = smooth
        if thick:
            mod = obj.modifiers.new('Woven fabric thickness', 'SOLIDIFY')
            mod.thickness = thick
            mod.offset = 0
        if subdiv:
            mod = obj.modifiers.new('Tailored surface', 'SUBSURF')
            mod.levels = subdiv
            mod.render_levels = subdiv
        made.append(obj)
        return obj

    def line(name, pts, radius, mat, cyclic=False):
        data = bpy.data.curves.new(name + ' path', 'CURVE')
        data.dimensions = '3D'
        data.resolution_u = 12
        data.bevel_depth = radius
        data.bevel_resolution = 2
        spl = data.splines.new('POLY')
        spl.points.add(len(pts)-1)
        for item, pt in zip(spl.points, pts):
            item.co = (*pt, 1)
        spl.use_cyclic_u = cyclic
        obj = bpy.data.objects.new(name, data)
        collection.objects.link(obj)
        data.materials.append(materials[mat])
        made.append(obj)
        return obj

    def patch(name, rows, mat, thick=.005, subdiv=1):
        n = len(rows[0]); v = [p for row in rows for p in row]
        f = [(j*n+i,j*n+i+1,(j+1)*n+i+1,(j+1)*n+i)
             for j in range(len(rows)-1) for i in range(n-1)]
        return mesh(name,v,f,mat,subdiv=subdiv,thick=thick)

    def loft(name, stations, mat, sides=20, frame='vertical', fold=0, subdiv=1):
        """Oval rings with coherent cross-section. Stations are (center, rx, ry)."""
        if fold and mat in ('shirt','trousers'):
            original=stations; stations=[]
            for k in range(len(original)-1):
                for step in range(6):
                    t=step/6
                    p0=Vector(original[max(0,k-1)][0]);p1=Vector(original[k][0]);p2=Vector(original[k+1][0]);p3=Vector(original[min(len(original)-1,k+2)][0])
                    point=.5*((2*p1)+(-p0+p2)*t+(2*p0-5*p1+4*p2-p3)*t*t+(-p0+3*p1-3*p2+p3)*t**3)
                    stations.append((tuple(point),original[k][1]*(1-t)+original[k+1][1]*t,original[k][2]*(1-t)+original[k+1][2]*t))
            stations.append(original[-1])
        verts=[]; faces=[]; previous_axis=None
        for j,(p,ra,rb) in enumerate(stations):
            c=Vector(p)
            if frame=='vertical':
                ax=Vector((1,0,0)); by=Vector((0,1,0))
            else:
                a=Vector(stations[max(0,j-1)][0]); b=Vector(stations[min(len(stations)-1,j+1)][0])
                direction=(b-a).normalized()
                reference=previous_axis if previous_axis is not None else (Vector((1,0,0)) if abs(direction.x)<.85 else Vector((0,0,1)))
                ax=(reference-direction*reference.dot(direction)).normalized(); by=direction.cross(ax).normalized()
                previous_axis=ax
            for i in range(sides):
                theta=i*math.tau/sides
                # Long, sparse waves read as tension creases in cloth, not skin texture.
                t=j/max(1,len(stations)-1)
                wave=fold*.24*math.sin(4*theta+t*4)
                if fold:
                    # Sparse creases converge on the bent elbow or knee; adjacent
                    # ridges and troughs are cut into the cloth itself.
                    for at,width,strength in ((.38,.028,.45),(.59,.024,.8),(.75,.018,1),(.87,.021,.75)):
                        q=t-at-.018*math.sin(2*theta+at*3)
                        side=.4+.6*(.5+.5*math.sin(theta+.8))
                        wave+=fold*strength*side*(math.exp(-(q/width)**2)-.60*math.exp(-((q-width*1.7)/(width*.9))**2))
                verts.append(tuple(c+ax*((ra+wave)*math.cos(theta))+by*((rb+wave)*math.sin(theta))))
            if j:
                k=(j-1)*sides; h=j*sides
                for i in range(sides):
                    q=(i+1)%sides
                    faces.append((k+i,k+q,h+q,h+i))
        faces.append(tuple(reversed(range(sides))))
        faces.append(tuple((len(stations)-1)*sides+i for i in range(sides)))
        return mesh(name,verts,faces,mat,subdiv=subdiv)

    def ribbon(name, path, width, mat):
        rows=[]
        for p in path:
            rows.append([(p[0]-width/2,p[1],p[2]),(p[0]+width/2,p[1],p[2])])
        return patch(name,rows,mat,.002,0)

    def box(name, center, dims, mat, bevel=0):
        x,y,z=center; a,b,c=(d/2 for d in dims)
        v=[(x+sx*a,y+sy*b,z+sz*c) for sz in (-1,1) for sy in (-1,1) for sx in (-1,1)]
        f=[(0,2,3,1),(4,5,7,6),(0,1,5,4),(2,6,7,3),(0,4,6,2),(1,3,7,5)]
        obj=mesh(name,v,f,mat,False)
        if bevel:
            m=obj.modifiers.new('Soft worn edges','BEVEL');m.width=bevel;m.segments=2
            obj.modifiers.new('Weighted normals','WEIGHTED_NORMAL')
        return obj

    # A single draped linen shell.  The upper rim is cut into an actual deep V;
    # it has no top cap, so the skin and neck can be seen inside the opening.
    shirt_profile = [
        (.695,1.184,.211,.155),(.722,1.183,.219,.164),
        (.758,1.170,.228,.171),(.811,1.159,.234,.175),
        (.871,1.144,.239,.176),(.925,1.121,.247,.174),
        (.980,1.098,.259,.173),(1.035,1.081,.269,.168),
        (1.089,1.060,.269,.162),(1.138,1.043,.254,.153),
        (1.175,1.030,.239,.144),(1.197,1.023,.183,.112),
        (1.215,1.014,.125,.085),(1.225,1.005,.076,.067)]
    n=64; vertices=[]; faces=[]
    for j,(z,cy,rx,ry) in enumerate(shirt_profile):
        gap = (0 if z<1.135 else
               .080 if z<1.155 else
               .230 if z<1.180 else
               .390 if z<1.190 else
               .530 if z<1.210 else .745)
        for i in range(n):
            # Continuous body sheet with a progressively widening real slit.
            angle=-math.pi/2+gap+i*(math.tau-2*gap)/(n-1)
            x=rx*math.cos(angle)
            crease=(.006*math.sin(5*angle+z*4)+
                    .009*math.exp(-((z-.83)/.067)**2)*math.cos(9*angle+1.1)+
                    .005*math.exp(-((z-1.00)/.11)**2)*math.cos(4*angle-1.5))
            y=cy+(ry+crease)*math.sin(angle)
            vertices.append((x,y,z))
        if j:
            for i in range(n-1):
                faces.append(((j-1)*n+i,(j-1)*n+i+1,j*n+i+1,j*n+i))
    mesh('Linen shirt | draped shell and cut V neck',vertices,faces,'shirt',subdiv=1,thick=.006)
    # Shirt tail escapes the belt slightly and is irregular at the seated lap.
    patch('Linen shirt | hanging front tail',[
        [(-.190,1.073,.714),(-.095,1.020,.714),(0,1.005,.714),(.095,1.020,.714),(.190,1.073,.714)],
        [(-.194,1.069,.682),(-.095,1.016,.673),(0,1.000,.661),(.095,1.017,.680),(.194,1.071,.692)],
        [(-.183,1.073,.652),(-.092,1.022,.630),(0,1.011,.622),(.102,1.029,.648),(.185,1.083,.667)]
    ],'shirt',.005,1)
    # Subtle exposed collarbone and chest wedge occupies the open shirt V.
    loft('Skin | continuous chest and neck',[
        ((0,1.06,1.09),.10,.10),((0,1.04,1.15),.092,.090),
        ((0,1.01,1.187),.077,.073),((0,.992,1.215),.065,.061),
        ((0,.980,1.256),.061,.058),((0,.963,1.292),.064,.058)],
        'skin',40,subdiv=2)
    # Pointed linen collar lies folded down over the chest, unlike a standing band.
    for sign,label in ((-1,'Left'),(1,'Right')):
        # Two crease-connected triangular panels form a folded cloth collar.
        verts=[(sign*.056,.925,1.220),(sign*.096,.947,1.211),
               (sign*.151,.965,1.183),(sign*.128,.916,1.153),
               (sign*.108,.896,1.133),(sign*.079,.907,1.171),
               (sign*.095,.922,1.182)]
        ob=mesh(label+' linen | folded collar with pointed tip',verts,
                [(0,1,6,5),(1,2,3,6),(6,3,4,5)],'shirt',smooth=True,thick=.003)
        bevel=ob.modifiers.new('Soft collar edge','BEVEL');bevel.width=.001;bevel.segments=2
    for z in (.985,1.035):
        box(f'Shirt | button {z:.3f}',(-.023,.896,z),(.008,.006,.008),'shirt_seam',.0015)
    # Continuous sleeveless waistcoat, including the sides and back.  Its front
    # angular slit widens at the chest; the high side rim dips around each armhole.
    vest_profile=[
        (.723,1.184,.230,.176,.070),(.760,1.176,.238,.184,.075),
        (.815,1.158,.247,.188,.090),(.871,1.143,.253,.189,.117),
        (.927,1.119,.263,.188,.155),(.983,1.099,.274,.187,.208),
        (1.040,1.082,.282,.182,.285),(1.090,1.062,.282,.176,.370),
        (1.142,1.045,.272,.168,.485),(1.178,1.031,.255,.156,.555),
        (1.199,1.024,.196,.125,.650),(1.214,1.014,.136,.095,.765)]
    nv=64; vs=[]; fs=[]
    for j,(z,cy,rx,ry,gap) in enumerate(vest_profile):
        for i in range(nv):
            # One long C-shaped strip from one opening edge, over the back, to
            # the opposite edge.  Every cross-section is connected.
            angle=-math.pi/2+gap + i*(math.tau-2*gap)/(nv-1)
            x=rx*math.cos(angle)
            side_distance=min(abs(math.atan2(math.sin(angle),math.cos(angle))),
                              abs(math.atan2(math.sin(angle-math.pi),math.cos(angle-math.pi))))
            armhole=0
            if j>=len(vest_profile)-3:
                armhole=.030*math.exp(-(side_distance/.43)**2)
            # Wide yet low-amplitude tailored darts built into the textile.
            wrinkle=(.004*math.sin(3*angle+z*5)+
                     .004*math.exp(-((z-.82)/.09)**2)*math.cos(8*angle))
            y=cy+(ry+wrinkle)*math.sin(angle)
            vs.append((x,y,z-armhole))
        if j:
            for i in range(nv-1):
                fs.append(((j-1)*nv+i,(j-1)*nv+i+1,j*nv+i+1,j*nv+i))
    mesh('Moss waistcoat | continuous tailored shell',vs,fs,'vest',subdiv=1,thick=.009)
    # Buttons are attached to the continuous front, inside its actual opening.
    for z in (.770,.831,.892,.950,1.005):
        t=(z-.723)/(1.178-.723)
        cy=1.184+(1.031-1.184)*t
        ry=.176+(.156-.176)*t
        gap=.07+(.555-.07)*(t**1.5)
        x=-.245*math.sin(gap)
        y=cy-ry*math.cos(gap)-.008
        box('Waistcoat | horn button', (x-.012,y,z),(.011,.005,.011),'boots',.002)
    # Seat and two bent trouser legs. Each ring owns a different contour; no ball-joint knees.
    loft('Wool twill | trouser seat',[
        ((0,1.336,.572),.255,.190),((0,1.325,.610),.262,.192),
        ((0,1.290,.654),.246,.180),((0,1.276,.705),.222,.16)],'trousers',32,fold=.006,subdiv=2)
    for sign,label in [(-1,'Left'),(1,'Right')]:
        path=[
            ((sign*.145,1.33,.607),.133,.129),
            ((sign*.195,1.205,.593),.142,.133),
            ((sign*.247,1.035,.568),.147,.136),
            ((sign*.284,.835,.534),.149,.133),
            ((sign*.318,.692,.515),.139,.126),
            ((sign*.323,.632,.489),.132,.121),
            ((sign*.316,.628,.405),.128,.119),
            ((sign*.309,.632,.315),.127,.119),
            ((sign*.312,.621,.239),.110,.111),
            ((sign*.315,.619,.205),.104,.104)]
        loft(label+' wool twill | bent leg',path,'trousers',28,'path',.017,2)
        # Surface modulation above carries broad tension folds. Fine floating
        # curve ridges are intentionally avoided at bent joints.
        # Boot: forged sole outline, separate heel/upper/tongue/quarter and wrapped cuff.
        x=sign*.315
        loft(label+' boot | sturdy leather shaft',[
            ((x,.625,.102),.116,.116),((x,.628,.158),.113,.115),
            ((x,.63,.207),.114,.113),((x,.636,.258),.119,.117)],'boots',24,fold=.003,subdiv=1)
        loft(label+' boot | instep and toe',[
            ((x,.652,.094),.104,.065),((x,.585,.087),.113,.073),
            ((x,.465,.078),.118,.071),((x,.375,.071),.111,.061),
            ((x,.328,.068),.083,.041)],'boots',24,'path',fold=.002,subdiv=2)
        # Defined stacked sole and lower welt, with a projecting broad toe.
        loft(label+' boot | sole',[
            ((x,.500,.018),.129,.219),((x,.496,.034),.136,.227),
            ((x,.495,.045),.133,.224)],'sole',28,subdiv=1)
        box(label+' boot | square heel',(x,.669,.035),(.206,.130,.047),'sole',.014)
        line(label+' boot | welt seam',[(x-sign*.132,.565,.048),(x-sign*.132,.43,.048),(x-sign*.097,.319,.049),(x,.293,.049),(x+sign*.098,.319,.049),(x+sign*.134,.436,.048),(x+sign*.130,.566,.048)],.0024,'sole')
        patch(label+' boot | central tongue',[
            [(x-sign*.050,.515,.101),(x,.499,.108),(x+sign*.050,.515,.101)],
            [(x-sign*.052,.520,.161),(x,.507,.169),(x+sign*.052,.520,.161)],
            [(x-sign*.056,.533,.230),(x,.515,.237),(x+sign*.056,.533,.230)]
        ],'boots',.007,1)
        for i,z in enumerate((.136,.169,.202)):
            line(label+f' boot | crossed lacing {i+1}',[(x-sign*.053,.507,z-.012),(x,.489,z),(x+sign*.053,.507,z+.012)],.002,'sole')
        # Rolled gaiter cuff and strap around outside of shaft.
        loft(label+' boot | turnover cuff',[
            ((x,.631,.237),.120,.119),((x,.636,.268),.126,.124),
            ((x,.637,.281),.119,.121)],'boots',24,subdiv=1)
        line(label+' boot | cuff stitch',[(x-sign*.12,.613,.259),(x-sign*.07,.512,.260),(x,.503,.262),(x+sign*.07,.512,.260),(x+sign*.12,.613,.259)],.0022,'sole')
        # Rectangular side buckle, rather than a metallic bead.
        bx=x+sign*.116; by=.607; bz=.258
        for a,b in [((bx-.019,by,bz-.013),(bx+.019,by,bz-.013)),((bx+.019,by,bz-.013),(bx+.019,by,bz+.013)),((bx+.019,by,bz+.013),(bx-.019,by,bz+.013)),((bx-.019,by,bz+.013),(bx-.019,by,bz-.013))]:
            line(label+' boot | cuff buckle edge',[a,b],.0024,'metal')

    # Leather belt traces actual lower torso, over waistcoat hem.
    line('Worn leather | belt',[(-.225,1.156,.727),(-.18,1.081,.727),(-.10,1.018,.729),(0,1.008,.731),(.10,1.018,.729),(.18,1.081,.727),(.225,1.156,.727)],.018,'boots')
    for x in (-.17,.17):
        box('Belt keeper', (x,1.08,.727),(.022,.012,.050),'sole',.003)
    # Angular brass rectangular frame and functional prong.
    frame=[(-.038,.981,.701),(.038,.981,.701),(.038,.981,.748),(-.038,.981,.748)]
    for i in range(4):
        line('Belt | brass buckle frame',[frame[i],frame[(i+1)%4]],.0033,'metal')
    line('Belt | brass prong',[(0,.975,.722),(.029,.969,.723)],.0025,'metal')

    # Forward forearms rest loosely over the lap. Sleeve silhouette is tapered from
    # deltoid to elbow and breaks into folded lower cuff, not spherical shoulder caps.
    for sign,label in [(-1,'Left'),(1,'Right')]:
        stations=[
            ((sign*.200,1.063,1.177),.054,.058),
            ((sign*.230,1.045,1.166),.060,.061),
            ((sign*.258,1.026,1.145),.068,.068),
            ((sign*.282,1.001,1.119),.074,.073),
            ((sign*.300,.971,1.083),.082,.078),
            ((sign*.316,.931,1.043),.079,.076),
            ((sign*.328,.889,1.001),.075,.074),
            ((sign*.337,.845,.955),.073,.071),
            ((sign*.340,.802,.911),.071,.069),
            ((sign*.339,.766,.872),.074,.070),
            ((sign*.331,.738,.845),.078,.073),
            ((sign*.319,.715,.822),.080,.074),
            ((sign*.310,.696,.805),.075,.071)]
        loft(label+' linen | shoulder joined long sleeve',stations,'shirt',48,'path',.020,2)
        # Exposed forearm is long, tapered and anatomically offset toward lap.
        loft(label+' skin | forearm',[
            ((sign*.316,.689,.803),.064,.061),
            ((sign*.287,.657,.776),.060,.057),
            ((sign*.231,.617,.748),.053,.050),
            ((sign*.165,.575,.731),.046,.043),
            ((sign*.106,.560,.725),.039,.038)],'skin',20,'path',subdiv=2)
        loft(label+' linen | rolled cuff',[
            ((sign*.328,.709,.820),.083,.079),
            ((sign*.319,.682,.798),.079,.075),
            ((sign*.307,.666,.789),.068,.064)],'shirt',24,'path',fold=.004,subdiv=2)
        # Palm meshes: hands interlock gently above knees. Four defined tapered digits
        # per hand; nail/knuckle hints are subtle rather than a row of cylinders.
        hand_lift = .020 if sign < 0 else 0
        loft(label+' skin | palm',[
            ((sign*.111,.556,.723+hand_lift),.043,.032),
            ((sign*.071,.533,.718+hand_lift),.052,.035),
            ((sign*.031,.515,.705+hand_lift),.044,.030)],'skin',16,'path',subdiv=2)
        for d in range(4):
            yy=.500+d*.013
            xx=sign*(.011+d*.018)
            zz=.706+hand_lift-d*.002
            loft(label+f' skin | articulated finger {d+1}',[
                ((xx,yy,zz),.010,.009),
                ((xx-sign*.005,yy-.020,zz-.024),.0085,.0075),
                ((xx-sign*.008,yy-.024,zz-.047),.006,.006)],
                'skin',10,'path',subdiv=1)
        loft(label+' skin | angled thumb',[
            ((sign*.112,.528,.727+hand_lift),.014,.013),
            ((sign*.090,.490,.711+hand_lift),.012,.010),
            ((sign*.062,.481,.695+hand_lift),.008,.008)],'skin',12,'path',subdiv=1)
        for i in range(2):
            line(label+f' hand | knuckle contour {i+1}',[(sign*(.050+i*.025),.502+i*.015,.712),(sign*(.061+i*.025),.499+i*.015,.710)],.0008,'skin_shadow')
    return made
