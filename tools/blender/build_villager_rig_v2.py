"""Standing villager rig with usable gaze, IK and individually weighted fingers."""
import json
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

HERE=Path(__file__).resolve().parent
ROOT=HERE.parent.parent
OUT=ROOT/'art/blender/personnage-rig-v02'
sys.path.insert(0,str(HERE))


def active(obj):
    if bpy.context.object and bpy.context.object.mode!='OBJECT':
        bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active=obj


def enum(obj, key, value):
    allowed={item.identifier for item in obj.bl_rna.properties[key].enum_items}
    if value not in allowed:
        raise ValueError(f'{key}: {value} not in {allowed}')
    setattr(obj,key,value)


def weight_check(mesh, rig):
    deform={g.index for g in mesh.vertex_groups if g.name in rig.data.bones and rig.data.bones[g.name].use_deform}
    missing=0;maximum=0;error=0;usage={g.name:0 for g in mesh.vertex_groups}
    for v in mesh.data.vertices:
        influences=[g for g in v.groups if g.group in deform and g.weight>1e-6]
        total=sum(g.weight for g in influences)
        if total<.999:missing+=1
        error=max(error,abs(1-total))
        maximum=max(maximum,len(influences))
        for g in influences:usage[mesh.vertex_groups[g.group].name]+=1
    return {'vertices':len(mesh.data.vertices),'unweighted':missing,'max_influences':maximum,
            'max_normalization_error':error,'weighted_vertex_count_by_bone':usage}


def trim_weights(mesh):
    active(mesh)
    bpy.ops.object.vertex_group_limit_total(limit=4)
    bpy.ops.object.vertex_group_normalize_all(lock_active=False)


def refine_neck_weights(mesh):
    """Continuous neck weights, also identical across coincident UV seam vertices."""
    groups={g.name:g for g in mesh.vertex_groups}
    knots=[(1.425,'Chest'),(1.45,'NeckBase'),(1.475,'Neck'),(1.505,'Head')]
    def smooth(a,b,value):
        t=min(1.0,max(0.0,(value-a)/(b-a)))
        return t*t*(3-2*t)
    for v in mesh.data.vertices:
        z=v.co.z
        if z<=1.415:continue
        # Keep outer shirt collar near its original shoulder/chest weighting.
        neck_mask=1-smooth(.055,.105,abs(v.co.x))
        head_mask=smooth(1.48,1.505,z)
        influence=smooth(1.415,1.44,z)*max(neck_mask,head_mask)
        weights={mesh.vertex_groups[g.group].name:g.weight*(1-influence) for g in v.groups}
        # The jaw projects forward below the back of the skull: keep it rigid too.
        z+=.035*smooth(.07,.12,-v.co.y)*smooth(1.46,1.49,z)
        if z<=knots[0][0]:blend={knots[0][1]:1.0}
        elif z>=knots[-1][0]:blend={knots[-1][1]:1.0}
        else:
            for (za,na),(zb,nb) in zip(knots,knots[1:]):
                if za<=z<=zb:
                    t=(z-za)/(zb-za);t=t*t*(3-2*t)
                    blend={na:1-t,nb:t};break
        for name,weight in blend.items():weights[name]=weights.get(name,0)+weight*influence
        # Copy indices, not RNA element references: removal compacts the group array.
        for group_index in [item.group for item in v.groups]:mesh.vertex_groups[group_index].remove([v.index])
        chosen=sorted(((n,w) for n,w in weights.items() if w>1e-6),key=lambda x:-x[1])[:4]
        total=sum(w for _,w in chosen)
        for name,weight in chosen:groups[name].add([v.index],weight/total,'REPLACE')
    for mod in mesh.modifiers:
        if mod.type=='ARMATURE':mod.use_deform_preserve_volume=True


def widget(name, kind='circle'):
    collection=bpy.data.collections.get('Widgets — commandes')
    if not collection:
        collection=bpy.data.collections.new('Widgets — commandes')
        bpy.context.scene.collection.children.link(collection)
        collection.hide_render=True
    if kind=='cube':
        coords=[(x,y,z) for x in (-1,1) for y in (-1,1) for z in (-1,1)]
        edges=[(i,j) for i,a in enumerate(coords) for j,b in enumerate(coords) if j>i and sum(a[k]!=b[k] for k in range(3))==1]
    else:
        coords=[(math.cos(2*math.pi*i/32),0,math.sin(2*math.pi*i/32)) for i in range(32)]
        edges=[(i,(i+1)%32) for i in range(32)]
        if kind=='target':
            coords.extend([(-1.4,0,0),(1.4,0,0),(0,0,-1.4),(0,0,1.4)])
            edges.extend([(32,33),(34,35)])
    data=bpy.data.meshes.new(name)
    data.from_pydata(coords,edges,[])
    obj=bpy.data.objects.new(name,data)
    collection.objects.link(obj)
    obj.hide_render=True
    obj.hide_set(True)
    return obj


def scalar_driver(owner, path, variable_owner, property_name):
    driver=owner.driver_add(path).driver
    driver.expression='value'
    var=driver.variables.new();var.name='value';var.type='SINGLE_PROP'
    var.targets[0].id=variable_owner
    var.targets[0].data_path=f'["{property_name}"]'


def gaze_driver(rig, bone, axis, fraction):
    fc=rig.pose.bones[bone].driver_add('rotation_euler',axis)
    driver=fc.driver;driver.type='SCRIPTED'
    for name, target, channel in [
        ('tx','CTRL_Regard','LOC_X'),('ty','CTRL_Regard','LOC_Y'),('tz','CTRL_Regard','LOC_Z'),
        ('ax','MCH_GazeAnchor','LOC_X'),('ay','MCH_GazeAnchor','LOC_Y'),('az','MCH_GazeAnchor','LOC_Z'),
        ('body_yaw','Chest','ROT_Z'),
    ]:
        var=driver.variables.new();var.name=name;var.type='TRANSFORMS'
        item=var.targets[0];item.id=rig;item.bone_target=target
        enum(item,'transform_type',channel);enum(item,'transform_space','WORLD_SPACE')
    var=driver.variables.new();var.name='strength';var.type='SINGLE_PROP'
    var.targets[0].id=rig;var.targets[0].data_path='["regard_actif"]'
    if axis==1:
        expr='min(max((atan2(tx-ax,-(ty-ay))-body_yaw+pi)%(2*pi)-pi,-1.309),1.309)'
    else:
        expr='-min(max(atan2(tz-az,sqrt((tx-ax)**2+(ty-ay)**2)),-0.524),0.524)'
    driver.expression=f'({expr})*strength*{fraction}'


def configure_neutral_ik(rig):
    """Derive poles and pole rolls from the actual resting bend plane."""
    active(rig)
    bpy.ops.object.mode_set(mode='EDIT')
    bones=rig.data.edit_bones
    setup={}
    for upper,lower,pole in [('UpperArm','LowerArm','CTRL_Coude'),('UpperLeg','LowerLeg','CTRL_Genou')]:
        for side in ('L','R'):
            base=bones[upper+'.'+side];tip=bones[lower+'.'+side]
            root=base.head.copy();joint=base.tail.copy();end=tip.tail.copy()
            chain_axis=(end-root).normalized()
            projection=root+chain_axis*(joint-root).dot(chain_axis)
            pole_position=joint+(joint-projection).normalized()*.5
            normal=(end-root).cross(pole_position-root)
            projected_axis=normal.cross(joint-root).normalized()
            x_axis=base.matrix.to_3x3().col[0].normalized()
            upper_axis=(joint-root).normalized()
            angle=-math.atan2(upper_axis.dot(x_axis.cross(projected_axis)),x_axis.dot(projected_axis))
            control=bones[pole+'.'+side]
            control.head=pole_position;control.tail=pole_position+Vector((0,0,.10))
            setup[lower+'.'+side]={'pole':pole+'.'+side,'head':list(pole_position),'angle_radians':angle}
    bpy.ops.object.mode_set(mode='OBJECT')
    for name,item in setup.items():
        constraint=next(c for c in rig.pose.bones[name].constraints if c.type=='IK')
        constraint.pole_angle=item['angle_radians']
    rig.update_tag();bpy.context.view_layer.update()
    return setup


def make_rig(mesh):
    from villager_hand_rig import finger_definitions, refine_finger_weights
    arm=bpy.data.armatures.new('Villageois_Squelette_Complet')
    rig=bpy.data.objects.new('RIG_Villageois',arm)
    bpy.context.scene.collection.objects.link(rig)
    rig.show_in_front=True
    active(rig);bpy.ops.object.mode_set(mode='EDIT')
    def bone(name,head,tail,parent=None,deform=True):
        b=arm.edit_bones.new(name);b.head=head;b.tail=tail;b.use_deform=deform
        if parent:b.parent=arm.edit_bones[parent]
        b.use_connect=False
        return b
    bone('Root',(0,0,0),(0,0,.15),deform=False)
    bone('CTRL_Bassin',(0,0,.99),(0,0,1.09),'Root',False)
    bone('Hips',(0,0,.99),(0,0,1.09),'CTRL_Bassin')
    bone('Spine',(0,0,1.09),(0,0,1.22),'Hips')
    bone('SpineUpper',(0,0,1.22),(0,0,1.34),'Spine')
    bone('Chest',(0,0,1.34),(0,0,1.43),'SpineUpper')
    bone('NeckBase',(0,0,1.43),(0,0,1.465),'Chest')
    bone('Neck',(0,0,1.465),(0,0,1.51),'NeckBase')
    bone('Head',(0,0,1.51),(0,0,1.76),'Neck')
    bone('MCH_GazeAnchor',(0,0,1.625),(0,0,1.68),'Chest',False)
    bone('CTRL_Regard',(0,-1.25,1.625),(0,-1.25,1.745),'Root',False)
    for side,sign in [('L',1),('R',-1)]:
        def p(x,y,z):return (sign*x,y,z)
        bone('Shoulder.'+side,p(.10,0,1.405),p(.23,0,1.405),'Chest')
        bone('UpperArm.'+side,p(.23,0,1.405),p(.30,-.025,1.09),'Shoulder.'+side)
        bone('LowerArm.'+side,p(.30,-.025,1.09),p(.345,-.025,.85),'UpperArm.'+side)
        bone('Hand.'+side,p(.345,-.025,.85),p(.390,-.025,.775),'LowerArm.'+side)
        bone('UpperLeg.'+side,p(.115,0,.98),p(.14,-.025,.52),'Hips')
        bone('LowerLeg.'+side,p(.14,-.025,.52),p(.14,0,.115),'UpperLeg.'+side)
        bone('Foot.'+side,p(.14,0,.115),p(.14,-.105,.065),'LowerLeg.'+side)
        bone('Toes.'+side,p(.14,-.105,.065),p(.14,-.18,.055),'Foot.'+side)
        bone('CTRL_Main_IK.'+side,p(.345,-.025,.85),p(.390,-.025,.775),'Root',False)
        bone('CTRL_Coude.'+side,p(.6,.65,1.09),p(.6,.65,1.19),'Root',False)
        bone('CTRL_Pied_IK.'+side,p(.14,0,.115),p(.14,-.105,.065),'Root',False)
        bone('CTRL_Genou.'+side,p(.14,-.70,.52),p(.14,-.70,.62),'Root',False)
    for spec in finger_definitions(mesh,height=1.8):
        bone(spec['name'],spec['head'],spec['tail'],spec['parent'])
    bpy.ops.object.mode_set(mode='OBJECT')
    for pb in rig.pose.bones:pb.rotation_mode='XYZ'
    for name,value,label in [('regard_actif',1.0,'0 = tête centrée ; 1 = suivi de la cible CTRL_Regard'),
                             ('bras_ik',0.0,'0 = rotations directes ; 1 = poignées IK des mains'),
                             ('jambes_ik',0.0,'0 = rotations directes ; 1 = poignées IK des pieds')]:
        rig[name]=value;rig.id_properties_ui(name).update(min=0,max=1,description=label)
    # Gaze follows a target, with an anatomical distribution between neck and head.
    for name,yaw,pitch in [('NeckBase',.20,.15),('Neck',.20,.20),('Head',.60,.65)]:
        gaze_driver(rig,name,1,yaw);gaze_driver(rig,name,0,pitch)
    for side in ('L','R'):
        for chain,target,pole,setting in [('LowerArm','CTRL_Main_IK','CTRL_Coude','bras_ik'),
                                         ('LowerLeg','CTRL_Pied_IK','CTRL_Genou','jambes_ik')]:
            pb=rig.pose.bones[chain+'.'+side]
            con=pb.constraints.new('IK');con.name='IK articulée — '+side
            con.target=rig;con.subtarget=target+'.'+side
            con.pole_target=rig;con.pole_subtarget=pole+'.'+side
            con.chain_count=2;con.use_stretch=False
            pb.ik_stretch=0;pb.parent.ik_stretch=0
            scalar_driver(con,'influence',rig,setting)
        for driven,target,setting in [('Hand','CTRL_Main_IK','bras_ik'),('Foot','CTRL_Pied_IK','jambes_ik')]:
            con=rig.pose.bones[driven+'.'+side].constraints.new('COPY_ROTATION')
            con.target=rig;con.subtarget=target+'.'+side
            enum(con,'target_space','WORLD');enum(con,'owner_space','WORLD')
            scalar_driver(con,'influence',rig,setting)
    ik_setup=configure_neutral_ik(rig)
    controls=arm.collections.new('01 • Commandes')
    body=arm.collections.new('02 • Corps FK')
    fingers=arm.collections.new('03 • Doigts')
    mechanisms=arm.collections.new('04 • Mécanismes')
    mechanisms.is_visible=False
    circle=widget('WGT_Cercle');cube=widget('WGT_Poignee','cube');target=widget('WGT_Regard','target')
    for b in arm.bones:
        if b.name.startswith('MCH_'):mechanisms.assign(b)
        elif b.name.startswith('CTRL_') or b.name=='Root':controls.assign(b)
        elif b.name.split('.')[0] in ('Thumb','Index','Middle','Ring','Pinky'):fingers.assign(b)
        else:body.assign(b)
        palette='THEME03' if b.name.endswith('.L') else ('THEME04' if b.name.endswith('.R') else 'THEME02')
        b.color.palette=palette
        pb=rig.pose.bones[b.name]
        if b.name=='CTRL_Regard':
            pb.custom_shape=target;pb.custom_shape_scale_xyz=(.12,.12,.12)
            pb.custom_shape_rotation_euler.x=math.pi/2
        elif b.name.startswith('CTRL_') and b.name!='CTRL_Bassin':
            pb.custom_shape=cube;pb.custom_shape_scale_xyz=(.035,.035,.035)
        elif b.name in ('Root','CTRL_Bassin','Chest','Head'):
            pb.custom_shape=circle
            radius={'Root':.55,'CTRL_Bassin':.21,'Chest':.24,'Head':.15}[b.name]
            pb.custom_shape_scale_xyz=(radius,radius,radius)
        if pb.custom_shape:pb.use_custom_shape_bone_size=False
    # Heat bind on a light proxy, including all articulated finger bones.
    active(rig);mesh.select_set(True)
    bpy.ops.object.parent_set(type='ARMATURE_AUTO',keep_transform=True)
    trim_weights(mesh)
    finger_report=refine_finger_weights(mesh,rig,height=1.8)
    trim_weights(mesh)
    check=weight_check(mesh,rig)
    if check['unweighted']:raise RuntimeError('Unweighted proxy vertices: '+str(check))
    # Smooth neck transition; skull, pupils and hairstyle remain rigid above it.
    refine_neck_weights(mesh)
    trim_weights(mesh)
    return rig,{'proxy_weights':weight_check(mesh,rig),'finger_weights':finger_report,
                'bone_count':len(arm.bones),'deform_bones':sum(b.use_deform for b in arm.bones),
                'ik_setup':ik_setup}


def main():
    bpy.ops.wm.open_mainfile(filepath=str(ROOT/'art/blender/personnage-anime-v01/personnage-allege-base.blend'))
    scene=bpy.context.scene;scene.name='Villageois debout — squelette complet'
    proxy=next(o for o in scene.objects if o.type=='MESH');proxy.name='Villageois_Proxy_Animation'
    rig,report=make_rig(proxy)
    print('PROXY_RIGGED '+json.dumps(report,default=str),flush=True)
    # Load the current original character from the non-destructive live-session snapshot.
    with bpy.data.libraries.load(str(OUT/'session-avant-rig.blend'),link=False) as (source,destination):
        destination.objects=[n for n in source.objects if n=='Villageois_original_debout']
    dense=destination.objects[0]
    scene.collection.objects.link(dense)
    active(dense);bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    coords=[v.co for v in dense.data.vertices]
    low=Vector([min(v[i] for v in coords) for i in range(3)])
    high=Vector([max(v[i] for v in coords) for i in range(3)])
    original_height=high.z-low.z
    offset=Vector(((high.x+low.x)/2,0,low.z))
    scale=1.8/original_height
    for v in dense.data.vertices:v.co=(v.co-offset)*scale
    dense.data.update();dense.name='Villageois_Original_Articule'
    before=[dense.data.vertices[i].co.copy() for i in range(0,len(dense.data.vertices),500)]
    active(proxy);dense.select_set(True)
    bpy.ops.object.data_transfer(data_type='VGROUP_WEIGHTS',vert_mapping='POLYINTERP_NEAREST',
                                layers_select_src='ALL',layers_select_dst='NAME',use_create=True)
    trim_weights(dense)
    dense.parent=rig;dense.matrix_parent_inverse=rig.matrix_world.inverted()
    modifier=dense.modifiers.new('Squelette du villageois','ARMATURE');modifier.object=rig
    refine_neck_weights(dense)
    report['original_weights']=weight_check(dense,rig)
    if report['original_weights']['unweighted']:raise RuntimeError('Unweighted original vertices')
    proxy.hide_render=True;proxy.hide_set(True)
    rig['notice']='Déplacer CTRL_Regard pour viser ; bras_ik / jambes_ik pour les poignées ; doigts en FK.'
    rig['eyes']='Yeux et bouche intégrés au mesh : tête/cou orientables, pas de globes oculaires indépendants.'
    rig['original_height_before_normalization']=original_height
    bpy.context.view_layer.update()
    obj=dense.evaluated_get(bpy.context.evaluated_depsgraph_get())
    drift=max((p-obj.data.vertices[i*500].co).length for i,p in enumerate(before))
    report['rest_pose_max_sampled_drift_m']=drift
    report['gaze_yaw_limit_degrees']=75;report['gaze_pitch_limit_degrees']=30
    if drift>.0001:raise RuntimeError(f'Rig changes neutral pose: {drift}')
    active(rig)
    bpy.ops.object.mode_set(mode='POSE')
    arm=rig.data
    bpy.ops.pose.select_all(action='DESELECT')
    arm.bones.active=arm.bones['CTRL_Regard']
    bpy.ops.object.mode_set(mode='OBJECT')
    control_text=bpy.data.texts.get('Commandes_Villageois.py') or bpy.data.texts.new('Commandes_Villageois.py')
    control_text.clear();control_text.write((HERE/'villager_rig_controls.py').read_text())
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'personnage-squelette-complet.blend'))
    (OUT/'rig-report.json').write_text(json.dumps(report,indent=2,default=str)+'\n')
    print('RIG_COMPLETE '+json.dumps(report,default=str),flush=True)


if __name__=='__main__':main()
