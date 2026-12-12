"""Original continuous facial surface and layered hair for the second art study.

The face is sculpted analytically across one continuous surface.  No downloaded
mesh or image texture is used. Coordinates below are local head proportions.
"""
import math
import random
import bpy
import bmesh
from mathutils import Vector


def build_head(materials, collection, center=(0, .92, 1.365), scale=.128):
    made = []
    def mesh(name, vertices, faces, mat, colors=None):
        data = bpy.data.meshes.new(name + '_mesh')
        data.from_pydata(vertices, [], faces)
        data.update()
        ob = bpy.data.objects.new(name, data)
        collection.objects.link(ob)
        data.materials.append(mat)
        for p in data.polygons:
            p.use_smooth = True
        if colors:
            attr = data.color_attributes.new(name='SkinTone', type='FLOAT_COLOR', domain='POINT')
            for item, value in zip(attr.data, colors):
                item.color = (*value, 1)
        if colors:
            rough=data.color_attributes.new(name='SkinRoughness',type='FLOAT_COLOR',domain='POINT')
            for item,p in zip(rough.data,vertices):
                x,y,z=p
                value=.62-.13*math.exp(-(x/.19)**2-((z+.02)/.4)**2)-.07*math.exp(-(x/.65)**2-((z-.75)/.2)**2)
                item.color=(value,value,value,1)
        made.append(ob)
        return ob

    def curve(name, pts, radius, mat, radii=None):
        data=bpy.data.curves.new(name+'_curve', 'CURVE')
        data.dimensions='3D'; data.resolution_u=12
        data.bevel_depth=radius; data.bevel_resolution=3
        spline=data.splines.new('BEZIER'); spline.bezier_points.add(len(pts)-1)
        for i,(bp,p) in enumerate(zip(spline.bezier_points,pts)):
            bp.co=p; bp.handle_left_type='AUTO'; bp.handle_right_type='AUTO'
            bp.radius=radii[i] if radii else 1
        ob=bpy.data.objects.new(name,data); collection.objects.link(ob)
        data.materials.append(mat); made.append(ob)
        return ob

    def lerp(a,b,t): return a*(1-t)+b*t
    def gauss(v,c,w): return math.exp(-((v-c)/w)**2)
    def linear(v): return v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4
    skin_base = (.73,.515,.385)
    def skin_color(x,y,z):
        color=list(skin_base)
        cheek=gauss(abs(x),.60,.24)*gauss(z,-.14,.22)
        nose=gauss(x,0,.24)*gauss(z,-.14,.21)
        lip=gauss(x,0,.33)*gauss(z,-.62,.085)
        beard=gauss(x,0,.69)*gauss(z,-.80,.23)
        freckle=.008*math.sin(x*182+math.sin(z*98))*math.sin(z*219)
        for i,delta in enumerate((.068,-.013,-.025)):
            color[i]+=cheek*delta+nose*delta*.7
        for i,delta in enumerate((.035,-.031,-.028)):
            color[i]+=lip*delta
        for i,delta in enumerate((-.035,-.007,.008)):
            color[i]+=beard*delta+freckle
        return tuple(linear(max(.01,min(1,v))) for v in color)

    profile=[
      (-1.16,.06,.42,.25),(-1.09,.32,.60,.37),(-.99,.54,.72,.49),
      (-.82,.70,.70,.58),(-.60,.78,.71,.64),(-.36,.84,.68,.71),
      (-.12,.91,.67,.78),(.12,.93,.66,.82),(.33,.91,.65,.85),
      (.54,.87,.71,.84),(.78,.86,.75,.78),(1.00,.79,.70,.67),
      (1.19,.60,.53,.49),(1.32,.28,.26,.26),(1.36,.012,.012,.012)]
    def shape(z):
        for i in range(len(profile)-1):
            a,b=profile[i:i+2]
            if z<=b[0]:
                t=(z-a[0])/(b[0]-a[0]); t=max(0,min(1,t))
                # A cubic Hermite spline keeps plane changes without stacked rings.
                out=[]
                for k in range(1,4):
                    prev=profile[max(0,i-1)]; after=profile[min(len(profile)-1,i+2)]
                    m0=(b[k]-prev[k])/(b[0]-prev[0])*(b[0]-a[0])
                    m1=(after[k]-a[k])/(after[0]-a[0])*(b[0]-a[0])
                    out.append((2*t**3-3*t*t+1)*a[k]+(t**3-2*t*t+t)*m0+(-2*t**3+3*t*t)*b[k]+(t**3-t*t)*m1)
                return out
        return profile[-1][1:]

    def face_y(x,z):
        width,depth,back=shape(z)
        t=max(-.9999,min(.9999,x/max(width,.001)))
        y=-depth*(max(0,1-t*t)**.29)
        # Planes of cheeks, orbital cavities, brows, jaw and muzzle.
        y-=.085*math.exp(-((abs(x)-.58)/.26)**4)*gauss(z,-.13,.25)
        y+=.035*gauss(abs(x),.405,.235)*gauss(z,.255,.165)
        y-=.10*gauss(abs(x),.43,.27)*gauss(z,.50,.085)
        y+=.05*gauss(abs(x),.78,.17)*gauss(z,.49,.30)
        y-=.022*gauss(x,0,.43)*gauss(z,-.49,.22)
        y+=.070*gauss(abs(x),.59,.20)*gauss(z,-.48,.19)
        y-=.058*math.exp(-(x/.38)**4)*gauss(z,-.91,.14)
        # Continuous nose: bridge, tip, wings; no sphere glued on the face.
        y-=.24*gauss(x,0,.102)*gauss(z,.20,.37)
        y-=.40*gauss(x,.007,.158)*gauss(z,-.14,.139)
        y-=.14*gauss(abs(x),.16,.072)*gauss(z,-.21,.085)
        y+=.045*gauss(abs(x),.145,.04)*gauss(z,-.265,.032)
        # Philtrum, cupid's bow, full but restrained lower lip.
        y+=.014*gauss(x,0,.043)*gauss(z,-.42,.105)
        mz=-.505+.055*(abs(x)/.31)**2+.018*x/.31
        y-=.028*(gauss(x,-.09,.093)+gauss(x,.09,.093))*gauss(z,mz+.025,.035)
        y-=.041*gauss(x,0,.255)*gauss(z,mz-.029,.036)
        y+=.016*gauss(x,0,.24)*gauss(z,-.718,.038)
        # Nasolabial crease follows the mouth, shallow enough for stylization.
        fold_x=.19+max(0,-z-.23)*.35
        y+=.018*gauss(abs(x),fold_x,.029)*gauss(z,-.43,.20)
        return y

    vertices=[]; faces=[]; colors=[]
    nz,na=168,192
    for j in range(nz+1):
        z=lerp(profile[0][0],profile[-1][0],j/nz)
        width,depth,back=shape(z)
        for i in range(na):
            a=math.tau*i/na
            x=width*math.sin(a)
            y=face_y(x,z) if math.cos(a)>=0 else back*(-math.cos(a))**.8
            vertices.append((x,y,z)); colors.append(skin_color(x,y,z))
            if j:
                p=(j-1)*na+i; q=(j-1)*na+(i+1)%na
                faces.append((p,q,q+na,p+na))
    faces += [tuple(reversed(range(na))),tuple(nz*na+i for i in range(na))]
    head_surface=mesh('Face — continuous cheek jaw nose and forehead',vertices,faces,materials['skin_face'],colors)
    smooth=head_surface.modifiers.new('Sculpt surface continuity','SUBSURF');smooth.levels=1;smooth.render_levels=1

    # Carve genuine apertures into the face.  Eyeballs and oral cavity are
    # separate internal volumes; no facial skin remains behind their opening.
    bpy.context.view_layer.objects.active=head_surface
    head_surface.select_set(True)
    bpy.ops.object.modifier_apply(modifier=smooth.name)
    head_surface.select_set(False)
    def carve(name,outline):
        n=len(outline)
        verts=[(x,y,z) for y in (-1.8,.15) for x,z in outline]
        faces=[tuple(reversed(range(n))),tuple(n+i for i in range(n))]
        faces += [(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
        cut=mesh(name,verts,faces,materials['skin'])
        bm=bmesh.new();bm.from_mesh(cut.data);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(cut.data);bm.free()
        boolean=head_surface.modifiers.new(name,'BOOLEAN');boolean.operation='DIFFERENCE';boolean.solver='EXACT';boolean.object=cut
        bpy.context.view_layer.objects.active=head_surface
        bpy.ops.object.modifier_apply(modifier=boolean.name)
        made.remove(cut);bpy.data.objects.remove(cut,do_unlink=True)

    # Small asymmetric closed-mouth smile, with a recessed mouth cavity.
    outline=[];mouth_vs=[];mouth_fs=[]
    for branch in (1,-1):
        indices=range(49) if branch==1 else reversed(range(49))
        for i in indices:
            x=lerp(-.31,.31,i/48);edge=(abs(x)/.31)**2
            mid=-.505+.055*edge+.018*x/.31
            z=mid+branch*.013*(1-edge)
            outline.append((x,z))
    carve('Mouth opening',outline)
    for x,z in outline:mouth_vs.append((x,face_y(x,z)+.045,z))
    mesh('Recessed oral cavity',mouth_vs,[tuple(reversed(range(len(mouth_vs))))],materials['mouth_inner'])
    for s in (-1,1):
        # Very short nostril creases under the nose, not black pasted dots.
        points=[]
        for i in range(8):
            x=s*lerp(.082,.184,i/7); z=-.257+.014*math.sin(math.pi*i/7)
            points.append((x,face_y(x,z)-.005,z))
        curve('Nostril crease '+str(s),points,.012,materials['lip_line'],[.3,.7,1,1,1,.8,.5,.2])

    def eye_surface(localx,localz,side):
        return -.435-math.sqrt(max(.001,.28**2-localx**2-localz**2))
    for side in (-1,1):
        cx=side*.415; cz=.258 + (.006 if side>0 else 0)
        upper_height=.122 if side>0 else .138
        lower_height=-.066
        eye_outline=[]
        for upper in (True,False):
            seq=range(65) if upper else reversed(range(65))
            for i in seq:
                u=i/64;dx=(u-.5)*.48
                dz=(upper_height if upper else lower_height)*math.sin(math.pi*u)**.78+.012*side*dx/.24
                eye_outline.append((cx+dx,cz+dz))
        carve('Eye socket '+str(side),eye_outline)
        # Full ocular globe provides real curvature and volume behind the lids.
        vs=[];fs=[];nlon=96;nlat=48
        for j in range(nlat+1):
            phi=math.pi*j/nlat
            for i in range(nlon):
                theta=math.tau*i/nlon
                vs.append((cx+.28*math.sin(phi)*math.cos(theta),-.435+.28*math.sin(phi)*math.sin(theta),cz+.28*math.cos(phi)))
                if j:
                    k=(j-1)*nlon+i;q=(j-1)*nlon+(i+1)%nlon;fs.append((k,q,q+nlon,k+nlon))
        globe=mesh('Eye '+str(side)+' — complete ocular globe',vs,fs,materials['eye_white'])
        bm=bmesh.new();bm.from_mesh(globe.data);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(globe.data);bm.free()
        for upper in (False,True):
            pts=[]
            for i in range(33):
                u=i/32; dx=(u-.5)*.48
                dz=(upper_height if upper else lower_height)*math.sin(math.pi*u)**.78+.012*side*dx/.24
                pts.append((cx+dx,eye_surface(dx,dz,side)-.011,cz+dz))
            curve(('Upper' if upper else 'Lower')+' eyelid rim '+str(side),pts,
                  .019 if upper else .011,materials['skin_lid'],
                  [.2+.8*math.sin(math.pi*i/32)**.35 for i in range(33)])
            # Broad skin band connects lid to face so no eyeball floats in a socket.
            vs=[]; fs=[]
            for j in range(6):
                t=j/5
                for i,p in enumerate(pts):
                    x,y,z=p
                    z += (1 if upper else -1)*(.19 if upper else .22)*t*math.sin(math.pi*i/32)**.4
                    x += .082*t*(1 if x>=cx else -1)*(abs(x-cx)/.24)**2
                    y=lerp(y,face_y(x,z)-.002,t)
                    dx=x-cx;dz=z-cz
                    if dx*dx+dz*dz < .28**2:
                        y=min(y,eye_surface(dx,dz,side)-.006)
                    vs.append((x,y,z))
                    if i and j:
                        n=j*len(pts)+i; fs.append((n-len(pts)-1,n-len(pts),n,n-1))
            if not upper: fs=[tuple(reversed(f)) for f in fs]
            mesh(('Upper' if upper else 'Lower')+' orbital skin '+str(side),vs,fs,materials['skin_face'],[skin_color(*p) for p in vs])
        # Iris built as a curved radial disk with original striated colour rings.
        gx=.018; gz=.015; radius=.085
        vs=[]; fs=[]; cols=[]
        for j in range(13):
            r=radius*j/12
            for i in range(96):
                a=math.tau*i/96; dx=gx+r*math.cos(a); dz=gz+r*math.sin(a)
                arch=math.sin(math.pi*max(0,min(1,(dx/.48+.5))))**.78
                dz=max((lower_height+.003)*arch+.012*side*dx/.24, min((upper_height-.003)*arch+.012*side*dx/.24,dz))
                vs.append((cx+dx,eye_surface(dx,dz,side)-.014,cz+dz))
                stripe=.5+.5*math.sin(i*9.37+math.sin(i*2.72)*2+j*.36)
                outer=1-.55*(j/12)**8
                inner=.68+.32*j/12
                cols.append(tuple(linear(v*outer*inner) for v in (.28+.15*stripe,.16+.11*stripe,.062+.057*stripe)))
                if j:
                    n=(j-1)*96+i; m=(j-1)*96+(i+1)%96;fs.append((n,m,m+96,n+96))
        fs=[tuple(reversed(f)) for f in fs]
        mesh('Amber iris '+str(side),vs,fs,materials['iris_detail'],cols)
        pts=[(cx+gx+.035*math.cos(math.tau*i/64),eye_surface(gx+.035*math.cos(math.tau*i/64),gz+.035*math.sin(math.tau*i/64),side)-.019,cz+gz+.035*math.sin(math.tau*i/64)) for i in range(64)]
        mesh('Pupil '+str(side),pts,[tuple(reversed(range(64)))],materials['pupil'])
        gx2=gx-.022;gz2=gz+.024
        glint=[(cx+gx2+.009*math.cos(math.tau*i/24),eye_surface(gx2,gz2,side)-.024,cz+gz2+.009*math.sin(math.tau*i/24)) for i in range(24)]
        mesh('Eye catchlight '+str(side),glint,[tuple(reversed(range(24)))],materials['eye_glint'])
        # Upper lash/waterline is thin brown rather than graphic black eyeliner.
        pts=[]
        for i in range(22):
            u=.06+.88*i/21; dx=(u-.5)*.48; dz=upper_height*math.sin(math.pi*u)**.78+.012*side*dx/.24
            pts.append((cx+dx,eye_surface(dx,dz,side)-.032,cz+dz-.004))
        curve('Upper lash edge '+str(side),pts,.004,materials['brow'],[.1+.7*math.sin(math.pi*i/21) for i in range(22)])
        # Thick individual eyebrows, lifted at the inner end, overlapping short hairs.
        browpts=[]
        for i in range(17):
            t=i/16; x=side*(.19+.53*t)
            z=.44+.055*math.sin(math.pi*t)+.012*t+(.048 if side<0 else 0)
            browpts.append((x,face_y(x,z)-.04,z))
        curve('Expressive eyebrow '+str(side),browpts,.034,materials['brow'],[.35+.65*math.sin(math.pi*i/16)**.5 for i in range(17)])
        for i in range(32):
            t=i/31; x=side*(.18+.54*t);z=.44+.055*math.sin(math.pi*t)+.012*t+(.048 if side<0 else 0)
            points=[(x-side*.018,face_y(x,z)-.071,z-.018),(x,face_y(x,z)-.075,z+.006),(x+side*.025,face_y(x,z)-.06,z+.026)]
            curve('Brow hair',points,.003,materials['hair_high'],[.7,1,.1])

    # Shaped ear with helix, recessed concha and antihelix; one continuous dish.
    for side in (-1,1):
        vs=[]; fs=[]; cs=[]
        for j in range(13):
            r=j/12
            for i in range(64):
                a=math.tau*i/64
                x=side*(.91+.145*r*math.cos(a)+.022*r*math.sin(a))
                z=-.04+.29*r*math.sin(a)
                y=-.015-.12*math.exp(-((r-.8)/.22)**2)+.06*(1-r)
                vs.append((x,y,z));cs.append(skin_color(x,y,z))
                if j:
                    a0=(j-1)*64+i;b0=(j-1)*64+(i+1)%64
                    fs.append((a0,b0,b0+64,a0+64))
        mesh('Sculpted ear '+str(side),vs,fs,materials['skin_face'],cs)
        curve('Ear antihelix '+str(side),[(side*.94,-.073,-.17),(side*.99,-.079,-.06),(side*.97,-.082,.075),(side*.90,-.078,.16)],.024,materials['skin_lid'],[.3,.8,1,.4])

    # Scalp follows an uneven hairline, hidden under overlapping swept locks.
    vs=[]; fs=[]
    for j in range(30):
        t=j/29
        for i in range(96):
            a=math.tau*i/96; front=max(0,math.cos(a))
            bottom=-.40+1.47*front**.45+.035*math.sin(3*a)
            z=lerp(bottom,1.43,t)
            zz=min(1.355,z-.07);w,d,b=shape(zz)
            x=(w+.045)*math.sin(a);y=-(d+.05)*math.cos(a) if math.cos(a)>=0 else -(b+.07)*math.cos(a)
            if t>.92:
                f=(1-t)/.08;x*=f;y*=f
            vs.append((x,y,z))
            if j:
                p=(j-1)*96+i;q=(j-1)*96+(i+1)%96;fs.append((p,q,q+96,p+96))
    mesh('Hair foundation with uneven hairline',vs,fs,materials['hair'])

    def catmull(points,t):
        k=min(len(points)-2,int(t*(len(points)-1))); f=t*(len(points)-1)-k
        p0=Vector(points[max(0,k-1)]);p1=Vector(points[k]);p2=Vector(points[k+1]);p3=Vector(points[min(len(points)-1,k+2)])
        return .5*((2*p1)+(-p0+p2)*f+(2*p0-5*p1+4*p2-p3)*f*f+(-p0+3*p1-3*p2+p3)*f**3)
    def lock(name,points,width,depth,mat,normal=(0,-1,0)):
        vs=[];fs=[];frames=[];rows=40;sides=16
        for j in range(rows+1):
            t=j/rows;c=catmull(points,t)
            tangent=(catmull(points,min(.99999,t+.003))-catmull(points,max(0,t-.003))).normalized()
            outward=Vector(normal);across=tangent.cross(outward).normalized();outward=across.cross(tangent).normalized()
            taper=(.28+.72*math.sin(math.pi*(t*.8+.14)))*(1-t)**.56+.007
            w=width*taper;d=depth*taper
            frames.append((c,across,outward,w,d))
            for i in range(sides):
                a=math.tau*i/sides
                rib=1+.075*math.cos(6*a+t*2)
                p=c+across*(w*math.cos(a))+outward*(d*math.sin(a)*rib)
                vs.append(tuple(p))
                if j:
                    p0=(j-1)*sides+i;q=(j-1)*sides+(i+1)%sides;fs.append((p0,q,q+sides,p0+sides))
        fs.append(tuple(reversed(range(sides))));fs.append(tuple(rows*sides+i for i in range(sides)))
        mesh(name,vs,fs,mat)
        for f in (-.53,.32):
            pts=[]
            for j in range(5 if f<0 else 11,35 if f<0 else 38):
                c,a,n,w,d=frames[j]
                pts.append(tuple(c+a*(w*f)+n*(d*math.sqrt(1-f*f)+.002)))
            curve(name+' carved strand',pts,.0013,materials['hair_high' if f<0 else 'hair_groove'],
                  [.1+.75*max(0,math.sin(math.pi*j/(len(pts)-1)))**.6 for j in range(len(pts))])

    locks=[
      ([(.40,-.40,1.25),(.22,-.65,1.54),(-.20,-.83,1.40),(-.62,-.84,1.05),(-.81,-.76,.92)],.24,.105),
      ([(.31,-.36,1.33),(.14,-.52,1.66),(-.28,-.69,1.48),(-.74,-.63,1.23),(-.91,-.58,1.28)],.20,.095),
      ([(.43,-.48,1.20),(.31,-.83,1.41),(-.06,-.93,1.18),(-.27,-.88,.88),(-.44,-.83,.77)],.20,.082),
      ([(.26,-.50,1.32),(.12,-.73,1.43),(-.38,-.89,1.14),(-.72,-.79,.76),(-.88,-.69,.68)],.22,.09),
      ([(-.15,-.38,1.44),(-.39,-.58,1.42),(-.66,-.72,1.15),(-.94,-.65,1.02),(-1.04,-.53,1.10)],.21,.105),
      ([(-.29,-.39,1.31),(-.52,-.71,1.04),(-.79,-.76,.79),(-.94,-.64,.49),(-1.04,-.49,.55)],.18,.085),
      ([(-.57,-.44,1.03),(-.78,-.64,.80),(-.96,-.51,.54),(-.94,-.39,.18),(-.85,-.35,.06)],.16,.08),
      ([(.43,-.40,1.31),(.65,-.51,1.34),(.80,-.52,1.04),(.85,-.45,.80),(.94,-.34,.78)],.19,.09),
      ([(.52,-.23,1.35),(.75,-.28,1.38),(.89,-.32,1.03),(.96,-.28,.85),(1.04,-.19,.90)],.17,.075),
      ([(.66,-.29,1.12),(.77,-.51,.85),(.87,-.42,.60),(.85,-.28,.24),(.78,-.25,.14)],.15,.075),
      ([(.17,.03,1.43),(.0,-.24,1.61),(-.42,-.25,1.51),(-.73,-.20,1.35),(-.94,-.12,1.28)],.25,.115),
      ([(-.14,.19,1.37),(-.44,.10,1.48),(-.83,-.05,1.14),(-1.01,-.04,.85),(-1.09,.0,.93)],.20,.12),
    ]
    locks += [
      ([(.36,-.60,1.23),(.23,-.83,1.31),(.06,-.85,1.18),(-.10,-.79,1.08),(-.19,-.78,.94)],.11,.047),
      ([(.38,-.52,1.27),(.20,-.55,1.58),(.05,-.37,1.71),(-.05,-.28,1.60),(.05,-.32,1.54)],.075,.039),
      ([(-.39,-.68,1.19),(-.68,-.85,1.01),(-.93,-.76,.85),(-1.10,-.61,.81),(-1.12,-.52,.93)],.080,.045),
      ([(-.74,-.39,.89),(-.89,-.60,.53),(-.92,-.58,.23),(-1.01,-.40,.19),(-1.03,-.29,.31)],.096,.042),
      ([(.73,-.33,1.23),(.87,-.45,1.03),(.98,-.35,.94),(1.08,-.19,.98),(1.03,-.12,1.11)],.083,.04),
    ]
    for i,(points,width,depth) in enumerate(locks):
        lock('Swept chestnut lock %02d'%i,points,width,depth,materials['hair' if i%3 else 'hair_light'])
    for side in (-1,1):
        for j in range(5):
            a=.37+j*.22
            pts=[(side*(.79-.09*j),.20+j*.105,.75),
                 (side*(.96-.07*j),.25+j*.1,.32),
                 (side*(.90-.07*j),.28+j*.1,-.12),
                 (side*(.84-.09*j),.27+j*.09,-.43),
                 (side*(.94-.10*j),.21+j*.10,-.46)]
            lock('Back layered hair '+str(side)+' '+str(j),pts,.145,.068,materials['hair'],(side*.6,-.5,.1))

    for j in range(10):
        drift=j*.037
        curve('Loose fine hair wisp',[(.24-drift,-.47,1.38),(.18-drift,-.47,1.67),(-.02-drift,-.33,1.74),(-.15-drift,-.20,1.61)],.0035,materials['hair'],[1,.8,.45,.05])
    # Subtle original stubble sits on the jaw and muzzle; not an opaque beard mask.
    rng=random.Random(2718)
    for i in range(290):
        x=rng.uniform(-.64,.64);z=rng.uniform(-1.015,-.48)
        if abs(x)<.34 and -.74<z<-.48: continue
        width=shape(z)[0]
        if abs(x)>width*.90:continue
        y=face_y(x,z)-.003
        curve('Fine jaw stubble',[(x,y,z),(x+.003,y-.002,z+.008)],.0013,materials['stubble'],[1,.12])

    root=bpy.data.objects.new('Head pose — editable transform',None)
    collection.objects.link(root)
    root.location=center;root.scale=(scale,)*3
    root.rotation_euler=(math.radians(-3),math.radians(-3),math.radians(-6))
    for obj in made: obj.parent=root
    made.append(root)
    return made
