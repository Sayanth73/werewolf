"""Alma · deux poses de référence, une nomenclature d'os.

Fonction rig(objects, assis=False), puis animer(arma, assis=False) si souhaité.
Les entrées sont des maillages Blender en mètres, dans le repère global, avec
l'attribut 'zone'. Les repères d'atelier ci-dessous sont en cm, Y vers l'avant.
La table et les accessoires de décor restent hors de l'armature.
"""
from math import pi, sin, cos, radians
import bpy
from mathutils import Vector, Matrix, Quaternion, Euler
import numpy as np

# Repères anatomiques extraits de mains.py, avant la correction de posture.
# Pour chaque doigt, rayon, 3 charnières, centre de la pulpe terminale.
_DIGITS = {
    'vote':
    [
        [0.97, [41.97356, 35.43683, 129.6454], [45.03782, 37.09306, 131.52801], [46.94929, 38.22827, 132.44594], [48.26661, 39.07147, 133.01408]],
        [0.965, [43.21948, 35.13666, 127.95596], [44.18842, 38.82523, 128.04435], [42.36901, 39.97562, 127.11761], [41.34536, 38.19411, 127.0561]],
        [0.889, [43.52782, 34.84411, 125.76705], [44.16865, 38.09806, 125.84784], [42.41339, 39.10233, 125.13982], [41.31858, 37.39179, 125.03961]],
        [0.793, [43.53353, 34.55513, 123.72782], [43.87665, 37.30332, 123.82139], [42.18554, 38.16146, 123.33207], [41.01955, 36.52189, 123.19316]],
        [1.095, [37.24662, 34.44466, 126.71023], [37.89173, 36.33285, 127.39483], [39.09047, 38.33807, 128.52652], [41.17116, 39.45652, 128.74076]],
    ],
    'appui':
    [
        [0.94, [-3.36363, 35.16679, 105.39], [-0.13106, 36.87836, 105.07], [1.8152, 37.9629, 103.91], [3.00062, 38.80515, 103.12]],
        [0.961, [-4.342, 37.03226, 105.53], [-1.11873, 39.49029, 104.94], [0.76771, 40.85019, 103.6], [2.03633, 41.67057, 103.11]],
        [0.89, [-6.09961, 38.30208, 105.23], [-3.3884, 40.82862, 104.48], [-1.92303, 42.31966, 103.51], [-0.96412, 43.2467, 103.085]],
        [0.78, [-7.99864, 39.11626, 104.73], [-6.13387, 41.55042, 104.34], [-4.97861, 42.83571, 103.51], [-4.19009, 43.68615, 103.009]],
        [1.115, [-6.8287, 31.85763, 104.21], [-4.76518, 31.51825, 103.84], [-1.99534, 31.83096, 103.32], [-0.3408, 33.06312, 103.26]],
    ],
    'prise':
    [
        [0.91, [39.88, 19.46, 146.36244], [40.06, 22.94, 146.48244], [40.05, 23.81, 144.45244], [39.99, 22.68, 143.30244]],
        [0.946, [42.07, 19.46, 146.29142], [42.25, 22.87, 146.41142], [42.24, 23.69, 144.48142], [42.18, 22.605, 143.39142]],
        [0.88, [44.25, 19.46, 146.07198], [44.43, 22.8, 146.19198], [44.42, 23.57, 144.36198], [44.36, 22.53, 143.33198]],
        [0.792, [46.28, 19.46, 145.80124], [46.46, 22.73, 145.92124], [46.45, 23.45, 144.19124], [46.39, 22.455, 143.22124]],
        [1.02, [39.89, 19.54, 141.33], [39.64, 21.58, 141.55], [40.39, 24.03, 141.36], [42.56, 24.41, 142.08]],
    ],
    'hanche':
    [
        [0.928, [-16.26212, 15.93761, 102.37693], [-12.64, 16.64, 103.66], [-10.22, 16.41, 103.27], [-8.61, 15.94, 102.57]],
        [0.948, [-15.80641, 16.23456, 100.18006], [-12.15, 17.11, 101.31], [-9.52, 17.17, 100.93], [-7.83, 16.44, 100.24]],
        [0.9, [-16.02741, 15.90753, 98.06077], [-12.78, 16.76, 99.01], [-10.45, 16.64, 98.4], [-8.98, 16.005, 97.81]],
        [0.79, [-16.47052, 15.27637, 95.92503], [-14.35, 16.21, 96.59], [-12.51, 15.28, 96.12], [-11.27, 14.01, 95.77]],
        [1.085, [-20.40176, 12.2856, 101.96056], [-19.37, 12.21, 103.18], [-17.41, 11.48, 105.55], [-15.24, 10.68, 106.57]],
    ],
}
_FINGER = ('Index','Middle','Ring','Pinky','Thumb')
_AXIS = np.array((.01, -.01, .01))


def _smooth(t, a, b):
    u = np.clip((t-a)/(b-a), 0., 1.)
    return u*u*(3.-2.*u)


def _unit(x):
    return x / max(float(np.linalg.norm(x)), 1.e-10)


def _posture(points, seated):
    p = np.array(points, dtype=float)
    if not seated:
        x, y, z = np.moveaxis(p, -1, 0).copy()
        p[...,0] += 2.37*_smooth(z,62,99)-2.93*_smooth(z,92,137)
        p[...,2] += .058*x*_smooth(z,89,127)
    return p


def _landmarks(seated):
    sides = {}
    for side, sign in (('R',-1), ('L',1)):
        if sign == 1:
            key = 'vote' if seated else 'prise'
            elbow = [27.45,13,111.72] if seated else [31,8.5,115.3]
            wrist = [36.08,31.37,124.23] if seated else [38.83,17.42,137.36]
        else:
            key = 'appui' if seated else 'hanche'
            elbow = [-26,14.1,108] if seated else [-36,3,110.2]
            wrist = [-11.79,31.96,104.75] if seated else [-23.11,11.11,98.9]
        arm = _posture([[16*sign,-.6,125.8],elbow,wrist],seated)
        digits = _posture([j[1:] for j in _DIGITS[key]],seated)
        radius = np.array([j[0] for j in _DIGITS[key]])
        foot = np.array([12.5*sign-1,35+3*sign,28] if seated else
                        [12.5*sign-2,-5.1*sign,0],dtype=float)
        turn = radians(sign * (9 if seated else (13 if sign==-1 else 37)))
        front = np.array([sin(turn),cos(turn),0])
        knee = ([11*sign-2,34+3*sign,74] if seated else [11*sign-1,2-2*sign,48.5])
        leg = np.array([[10*sign+(0 if seated else 1.4),-1,83.2],knee,
                        foot+[0,0,9.8],foot+12.8*front+[0,0,4],foot+19*front+[0,0,3.4]])
        sides[side] = (arm,digits,radius,leg)
    return sides


def _skeleton(arma, markers, seated):
    edit = arma.data.edit_bones
    def bone(name, a, b, parent=None, flex=None):
        ob = edit.new(name)
        ob.head, ob.tail = Vector(a*_AXIS), Vector(b*_AXIS)
        if parent is not None:
            ob.parent = edit[parent]
        if flex is not None:
            ob.align_roll(Vector(flex))
        return ob

    def joint(pt): return _posture(pt,seated)
    bone('Root', [0,0,0],[0,0,12])
    bone('Hips', joint([0,-1,82]),joint([0,-1,96]),'Root')
    bone('Spine', joint([0,-1,96]),joint([0,-1,111]),'Hips')
    bone('Chest', joint([0,-1,111]),joint([0,-.3,131.9]),'Spine')
    head = joint([-1.05 if seated else -.7, .55 if seated else -.2, 143.8])
    bone('Neck', joint([0,-.3,131.9]),head,'Chest')
    bone('Head', head,head+[0,-1,19],'Neck')
    for side, (arm,digits,radii,leg) in markers.items():
        s = '.'+side
        shoulder, elbow, wrist = arm
        bone('Clavicle'+s, joint([3 if side=='L' else -3,0,128]),shoulder,'Chest')
        bone('UpperArm'+s,shoulder,elbow,'Clavicle'+s)
        bone('LowerArm'+s,elbow,wrist,'UpperArm'+s)
        center = digits[:4,0].mean(axis=0)
        bone('Hand'+s,wrist,center,'LowerArm'+s)
        # L'axe X local ferme les articulations vers la paume. Son orientation
        # se propage tout au long de la chaîne, même sur les doigts repliés.
        palm = _unit(np.cross((center-wrist)*_AXIS,(digits[0,0]-digits[3,0])*_AXIS))
        if side == 'R': palm = -palm
        for i, row in enumerate(digits):
            parent = 'Hand'+s
            v = np.diff(row,axis=0)*_AXIS
            axis = _unit(np.cross(v[0],palm))
            if i == 4 or np.dot(_unit(v[0]),_unit(v[1])) < .8:
                axis = _unit(np.cross(v[0],v[1]))
            for j in range(3):
                name = f'{_FINGER[i]}.{j+1:02d}{s}'
                joint_bone = bone(name,row[j],row[j+1],parent,_unit(np.cross(axis,v[j])))
                joint_bone.use_connect = j != 0
                parent = name
        parent = 'Hips'
        for j,group in enumerate(('UpperLeg','LowerLeg','Foot','Toes')):
            name = group+s
            bone(name,leg[j],leg[j+1],parent)
            parent = name
    if not seated:
        bone('Lantern.L',[42.67,22,147.49],[42.67,22,134.3],'Hand.L')


def _arms(p, side, markers, nails):
    arm, digits, radius, _ = markers[side]
    s = '.'+side
    groups = {}
    shoulder,elbow,wrist = arm
    toward = _unit(wrist-elbow)
    bisector = _unit(toward+_unit(elbow-shoulder))
    palm = _unit(digits[:4,0].mean(axis=0)-wrist)
    to_wrist = (p-elbow) @ toward
    hinged = np.maximum((p-elbow) @ bisector, to_wrist - 4.)
    fore = _smooth(hinged,-6.3,6.7)
    base = _smooth((p-wrist) @ _unit(toward+palm),-4.8,3.2)
    groups['UpperArm'+s] = (1.-fore)*(1.-base)
    groups['LowerArm'+s] = fore*(1.-base)
    groups['Hand'+s] = base.copy()
    idx = np.flatnonzero(base > .99)
    if not len(idx): return groups

    # Each finger is modelled as three tapered segments. Smooth interpolation
    # along the arc only, never across the two sides of a bent or closed fist.
    x = p[idx]
    dist, arc, kin = [], [], []
    for i, joints in enumerate(digits):
        a = joints[:-1]
        step = np.diff(joints,axis=0)
        length = np.linalg.norm(step,axis=1)
        t = np.einsum('ijk,jk->ij',x[:,None]-a,step) / (length*length)
        u = np.clip(t,0,1)
        rel = x[:,None]-a-u[...,None]*step
        rr = radius[i]*np.array([1.24 if i==4 else 1.15,1.044,.903,.74])
        score = np.linalg.norm(rel,axis=2) - (rr[:-1]+u*np.diff(rr))
        if nails: score[:,:2] = 1000.
        near = score.argmin(axis=1)
        distance = score.min(axis=1)
        arclength = np.r_[0.,length.cumsum()]
        travel = arclength[:-1]+u*length
        # Extrapolate back into the metacarpal for a soft knuckle.
        travel[:,0] = np.minimum(t[:,0],1.)*length[0]
        preferred = travel[np.arange(len(x)),near]
        blend = np.exp(-((score-distance[:,None])/.29)**2-((travel-preferred[:,None])/1.63)**2)
        arc.append((blend*travel).sum(axis=1)/blend.sum(axis=1))
        dist.append(distance)
        kin.append(arclength)
    score = np.array(dist).T
    if nails:
        winner = score.argmin(axis=1)
        influences = np.eye(5)[winner]
    else:
        relative = score-score.min(axis=1,keepdims=True)
        influences = np.exp(-np.square(relative/.17))
        influences /= influences.sum(axis=1,keepdims=True)
    for i, finger in enumerate(_FINGER):
        if nails:
            mass = influences[:,i]
            parts = (np.zeros_like(mass),np.zeros_like(mass),mass)
        else:
            r = radius[i]
            mass = (influences[:,i] * _smooth(arc[i],-1.44*r,1.51*r)
                    * _smooth(score[:,i],.74*r,.12*r))
            mid = _smooth(arc[i],kin[i][1]-1.37*r,kin[i][1]+1.37*r)
            end = _smooth(arc[i],kin[i][2]-.89*r,kin[i][2]+.89*r)
            parts = (mass*(1.-mid),mass*(mid-end),mass*end)
        groups['Hand'+s][idx] -= mass*base[idx]
        for j, part in enumerate(parts):
            arr = groups[f'{finger}.{j+1:02d}{s}'] = np.zeros(len(p))
            arr[idx] = part*base[idx]
    return groups


def _clothes(p,name,markers,seated):
    x,y,z = p.T
    if any(token in name for token in ('Manches','Revers','Coutures')):
        groups = {'Chest':np.zeros(len(p))}
        for side in ('R','L'):
            shoulder,elbow,wrist = markers[side][0]
            which = (x >= 0) if side=='L' else (x < 0)
            v = elbow-shoulder
            f = ((p-shoulder)@v) / (v@v)
            upper = _smooth(f,.018,.54)
            collar = _smooth(f,-.07,.24)
            groups['UpperArm.'+side] = upper*which
            groups['Clavicle.'+side] = collar*(1.-upper)*which
            groups['Chest'] += (1.-collar)*(1.-upper)*which
        return groups
    # Identical weighting for cloth, trims, embroidery and the lining beneath.
    to_spine = _smooth(z,97.2,106.8)
    chest = _smooth(z,105.4,117.4)
    low = _smooth(z,95.,78.) if not seated else _smooth(z,96.,83.)
    if seated:
        shin = _smooth(z,85.,60.)*_smooth(y,1.,34.)
        low *= _smooth(y,-4.,31.)
    else:
        shin = _smooth(z,65.,33.)
    mask_l = _smooth(x,-14.,14.)
    return {'Chest':chest*to_spine,'Spine':(1.-chest)*to_spine,
            'Hips':(1.-to_spine)*(1.-low),
            'UpperLeg.R':low*(1.-mask_l)*(1.-shin),'LowerLeg.R':low*(1.-mask_l)*shin,
            'UpperLeg.L':low*mask_l*(1.-shin),'LowerLeg.L':low*mask_l*shin}


def _webs(mesh,p,w,side):
    # Soften the transition through the interdigital webs by smoothing over
    # real mesh edges, never across a gap between two adjacent finger pads.
    edges = np.empty((len(mesh.edges),2),dtype=np.int32)
    mesh.edges.foreach_get('vertices',edges.ravel())
    hand = w['LowerArm.'+side]+w['UpperArm.'+side] < .0001
    edges = edges[hand[edges].all(axis=1)]
    if not len(edges): return
    i,j = edges.T
    length = np.linalg.norm(p[i]-p[j],axis=1)
    confidence = 1./np.maximum(length,.037)
    total = np.bincount(i,confidence,len(p))+np.bincount(j,confidence,len(p))
    coef = .59/np.maximum(total,1.e-9)
    passes = max(1,min(8,round(.13/max(.01,float(np.median(length)))**2)))
    for key,v in w.items():
        if not v.any() or key.startswith(('LowerArm.', 'UpperArm.')): continue
        for _ in range(passes):
            weighted = np.bincount(i,v[j]*confidence,len(p))+np.bincount(j,v[i]*confidence,len(p))
            v += (weighted-total*v)*coef


def _weights(ob,zone,markers,seated):
    if zone == 'tete': return 'Head'
    if zone == 'lanterne': return 'Hand.L' if seated else 'Lantern.L'
    pos = np.empty((len(ob.data.vertices),3),dtype=np.float32)
    ob.data.vertices.foreach_get('co',pos.ravel())
    xf = np.asarray(ob.matrix_world)
    p = (pos @ xf[:3,:3].T+xf[:3,3])/_AXIS
    if zone == 'cou':
        neck = _smooth(p[:,2],128.,136.)
        head = _smooth(p[:,2],135.4,143.9)
        return {'Chest':1.-neck,'Neck':neck*(1.-head),'Head':neck*head}
    if zone == 'costume': return _clothes(p,ob.name,markers,seated)
    if zone.startswith('bras.'):
        nails = 'ongle' in ob.name.lower()
        w = _arms(p,zone[-1],markers,nails)
        if not nails: _webs(ob.data,p,w,zone[-1])
        return w
    if zone.startswith('bottes.'):
        side = zone[-1]
        leg = markers[side][-1]
        ankle = leg[2]
        toe_dir = _unit(leg[4,:2]-leg[3,:2])
        toe = _smooth((p[:,:2]-ankle[:2]) @ toe_dir,10.4,15.9)
        heel = _smooth(p[:,2]-ankle[2],3.8,-2.8)
        return {'LowerLeg.'+side:1.-heel,'Foot.'+side:heel*(1.-toe),'Toes.'+side:heel*toe}
    raise ValueError(f'Zone inconnue pour {ob.name}: {zone}')


def _bind(ob,arma,weights):
    vg = ob.vertex_groups
    if isinstance(weights,str):
        vg.new(name=weights).add(list(range(len(ob.data.vertices))),1.,'REPLACE')
    else:
        names = list(weights)
        raw = np.maximum(0.,np.column_stack(list(weights.values())))
        if not np.isfinite(raw).all() or (raw.sum(axis=1) < .999).any():
            raise ValueError('Pondération incomplète sur '+ob.name)
        # Quantisation à 10 bits avec distribution du reste. Au plus quatre
        # influences de somme un par sommet, y compris entre deux phalanges.
        n = min(len(names),4)
        order = np.argsort(-raw,axis=1)[:,:n]
        w = np.take_along_axis(raw,order,axis=1)
        code = np.rint(w/w.sum(axis=1,keepdims=True)*1023).astype(np.int32)
        code[:,0] += 1023-code.sum(axis=1)
        row, col = np.nonzero(code)
        packed = order[row,col]*1024+code[row,col]
        ids = np.argsort(packed)
        bins, start = np.unique(packed[ids],return_index=True)
        indices = row[ids]
        last = np.r_[start[1:],len(indices)]
        for key,a,b in zip(bins,start,last):
            name = names[key//1024]
            group = vg.get(name) or vg.new(name=name)
            group.add(indices[a:b].tolist(),float(key%1024)/1023,'REPLACE')
    mw = ob.matrix_world.copy()
    ob.parent = arma
    ob.matrix_world = mw
    mod = ob.modifiers.new('Alma · Peau','ARMATURE')
    mod.object = arma
    mod.use_deform_preserve_volume = False
    mod.use_bone_envelopes = False
    mod.use_vertex_groups = True


def rig(objects,assis=False):
    """Parent meshes to a rest-pose Generic armature. The scene stays unposed."""
    if bpy.context.mode != 'OBJECT': bpy.ops.object.mode_set(mode='OBJECT')
    objects = [o for o in objects if o.type=='MESH' and o.get('zone')!='decor']
    if not objects: raise ValueError('Liste de maillages vide')
    bpy.context.view_layer.update()
    data = bpy.data.armatures.new('Alma · Ossature')
    arma = bpy.data.objects.new('Alma · Assise' if assis else 'Alma · Debout',data)
    bpy.context.collection.objects.link(arma)
    arma['pose_reference'] = 'Assise' if assis else 'Debout'
    arma['main_de_geste'] = 'L'
    bpy.ops.object.select_all(action='DESELECT')
    arma.select_set(True)
    bpy.context.view_layer.objects.active = arma
    markers = _landmarks(assis)
    bpy.ops.object.mode_set(mode='EDIT')
    try:
        _skeleton(arma,markers,assis)
    finally:
        bpy.ops.object.mode_set(mode='OBJECT')
    data.display_type = 'STICK'
    for ob in objects:
        if any(m.type=='ARMATURE' for m in ob.modifiers):
            raise ValueError(f'Armature déjà présente sur {ob.name}')
        _bind(ob,arma,_weights(ob,ob['zone'],markers,assis))
    bpy.context.view_layer.update()
    return arma


def animer(arma,assis=False):
    """Action autonome, 72 images à 24 Hz. Les poses 1 et 72 sont identiques.

    Aucun pilote de géométrie faciale. La prise de la lanterne, la main
    d'appui et les articulations des jambes restent solidaires de leur repère.
    """
    scene = bpy.context.scene
    scene.render.fps, scene.render.fps_base = 24, 1.
    scene.frame_start, scene.frame_end = 1, 72
    start = scene.frame_current
    act = bpy.data.actions.new('Vote' if assis else 'Idle')
    arma.animation_data_create()
    arma.animation_data.action = act
    pose = arma.pose.bones
    rest = {b.name:b.matrix_local.copy() for b in arma.data.bones}
    inv = {name:m.inverted() for name,m in rest.items()}
    axes = {name:m.to_quaternion() for name,m in rest.items()}

    def xyz(x,y,z):
        return Euler(tuple(map(radians,(x,y,z))),'XYZ').to_quaternion()

    def lift(x,y,degrees):
        return Quaternion(Vector((-y,-x,0.)).normalized(),radians(degrees))

    def easing(f,lo,hi):
        u = max(0.,min(1.,(f-lo)/(hi-lo)))
        return u**3*(10.-15.*u+6.*u*u)

    def pulse(f,a,b,c,d): return easing(f,a,b)*(1.-easing(f,c,d))

    def put(name,q,t=None):
        pb = pose[name]
        pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = q
        pb.keyframe_insert('rotation_quaternion',frame=f,group=name)
        if t is not None:
            pb.location = t
            pb.keyframe_insert('location',frame=f,group=name)

    def local(name,q,t=None):
        # Express a world-space direction in the bone's bind frame, while
        # preserving motion inherited from ancestors.
        a = axes[name]
        put(name,a.inverted() @ q @ a, None if t is None else a.inverted() @ Vector(t))

    for f in range(1,73):
        w = (f-1)*(2.*pi/71.)
        inhale = .5-.5*cos(w+.25*sin(w))
        sway = sin(w)
        gesture = pulse(f,6,25,43,68) if assis else 0.
        focus = pulse(f,1,17,46,68) if assis else pulse(f,10,30,39,70)
        nod = pulse(f,20,29,29,43) if assis else pulse(f,35,45,46,60)
        amplitude = .69 if assis else 1.
        local('Spine', xyz(.36*gesture-.38*inhale,.13*sway,.56*gesture))
        local('Chest', xyz(-.51*inhale+.45*gesture,.26*sway,.36*gesture),
              (0.,-.00164*inhale*amplitude,.0039*inhale*amplitude))
        local('Neck', xyz(.54*nod-.62*inhale,-.38*sway,1.63*focus))
        local('Head', xyz(2.42*nod-.64*inhale,.87*sin(w-.25*sin(w))-.72*focus,
                          (3.36 if assis else -4.21)*focus+.51*sway))
        # Cancel the inherited movement at the right shoulder. This keeps
        # all five points of support still, including during the chest lift.
        parent = Matrix.Identity(4)
        for name in ('Spine','Chest'):
            parent = parent @ rest[name] @ pose[name].matrix_basis @ inv[name]
        name = 'UpperArm.R'
        lock = inv[name] @ parent.inverted() @ rest[name]
        put(name,lock.to_quaternion(),lock.to_translation())
        if assis:
            prep = pulse(f,1,6,6,12)
            reach = pulse(f,7,27,42,68)
            return_wrist = pulse(f,10,29,45,71)
            point = pulse(f,9,24,47,70)
            ease_back = pulse(f,30,42,42,58)
            local('Clavicle.L',xyz(.44*gesture,-.82*gesture,-1.72*gesture))
            local('UpperArm.L',lift(.68,.73,-2.58*(1.-gesture)-.37*prep)
                  @ xyz(0.,0.,2.3*(1.-gesture)-.91*gesture))
            local('LowerArm.L',lift(.43,.90,-14.3*(1.-reach)-1.35*prep-1.12*ease_back)
                  @ xyz(0.,0.,-3.38*(1.-reach)))
            local('Hand.L',lift(.88,.47,-7.85*(1.-return_wrist)+.44*gesture)
                  @ xyz(0.,.87*(1.-return_wrist),-2.8*(1.-return_wrist)))
            for i,degree in enumerate((8.75,11.7,6.4),start=1):
                put(f'Index.{i:02d}.L',Quaternion((1,0,0),radians(degree*(1.-point))))
        else:
            # A short arc at the elbow, softer wrist response. The lantern is
            # rigid at the grip, so the handle cannot slip through the fingers.
            local('Clavicle.L',xyz(0.,-.48*inhale,.21*sway))
            local('UpperArm.L',xyz(-.62*inhale,-.47*sway,.61*inhale))
            local('LowerArm.L',xyz(-.65*sin(w-.32),-.72*inhale,.34*sway))
            local('Hand.L',xyz(.75*sin(w-.54),.65*inhale,-.47*inhale))
    for fc in act.fcurves:
        for point in fc.keyframe_points:
            point.interpolation = 'LINEAR'
    scene.frame_set(start if 1 <= start <= 72 else 1)
    return act
