"""Squelette, clips et fichiers de travail. À exécuter via studio.py."""
import bpy
from pathlib import Path
from math import sin,pi
from rig import rig,animer

def mimiques(objects,assis):
    def smooth(f,a,b):
        t=max(0,min(1,(f-a)/(b-a)))
        return t*t*(3-2*t)
    for obj in objects:
        keyset=obj.data.shape_keys
        if not keyset:continue
        for k in keyset.key_blocks[1:]:
            for f in range(1,73):
                def pulse(a,b,c,d):return smooth(f,a,b)*(1-smooth(f,c,d))
                def blink(a):return pulse(a,a+2,a+3,a+6)
                # Le regard amorce la désignation et revient avant le poignet.
                values={'Look':.55*pulse(8,14,42,51) if assis else .29*pulse(18,23,46,58),
                        'Blink.L':blink(9 if assis else 41),
                        'Blink.R':blink(9.3 if assis else 41.35),
                        'Brow.L':.32*pulse(12,25,34,60) if assis else .22*pulse(18,33,40,58),
                        'Brow.R':.082*pulse(13,27,32,54),
                        'Smile':.24*pulse(18,35,44,68) if assis else .32*pulse(20,33,45,64),
                        'Part':.21*pulse(14,26,33,42) if assis else .08*pulse(10,24,36,56),
                        'MouthOpen':.117*pulse(16,24,28,37) if assis else .04*pulse(15,29,32,48),
                        'Pucker':.082*pulse(35,42,44,51) if assis else 0.}
                k.value=values[k.name]
                k.keyframe_insert('value',frame=f)
        for fc in keyset.animation_data.action.fcurves:
            for p in fc.keyframe_points:p.interpolation='LINEAR'

def exporter(s,objects,assis,cadre,format='tout'):
    w=s.render.resolution_x
    title='Assise' if assis else 'Debout'
    out=Path('export').resolve()
    out.mkdir(exist_ok=True)
    arma=rig(objects,assis)
    if not assis:
        lampe=bpy.data.objects['Lucioles'] if bpy.data.objects['Lucioles'].type=='LIGHT' else next(o for o in s.objects if o.type=='LIGHT' and o.name.startswith('Lucioles'))
        mw=lampe.matrix_world.copy()
        lampe.parent=arma
        lampe.parent_type='BONE'
        lampe.parent_bone='Lantern.L'
        lampe.matrix_world=mw
    action=animer(arma,assis)
    mimiques(objects,assis)
    s.frame_set(32 if assis else 1)
    cadre('table' if assis else '0')
    bpy.context.preferences.filepaths.save_version=0
    s.render.filepath='//rendus/'+title+'-'
    if format=='sequence':
        Path('mobile-rendu').mkdir(exist_ok=True)
        for f in range(1,73,2):
            s.frame_set(f)
            s.render.filepath=str(Path(f'mobile-rendu/{title}-{(f-1)//2:03d}.png').resolve())
            bpy.ops.render.render(write_still=True)
        return
    bpy.ops.object.select_all(action='DESELECT')
    arma.select_set(True)
    bpy.context.view_layer.objects.active=arma
    if format in ('tout','blend'):
        bpy.ops.wm.save_as_mainfile(filepath=str(out/(title+'.blend')),compress=True)
    for o in objects:o.select_set(True)
    if format in ('tout','glb'):
        bpy.ops.export_scene.gltf(filepath=str(out/(title+'.glb')),export_format='GLB',use_selection=True,
            export_yup=True,export_skins=True,export_morph=True,export_morph_normal=False,export_morph_animation=True,
            export_animation_mode='SCENE',export_anim_scene_split_object=False,export_animations=True,
            export_nla_strips_merged_animation_name=action.name,export_force_sampling=True,
            export_optimize_animation_size=True,export_frame_range=True,export_vertex_color='ACTIVE')
        finaliser_glb(out/(title+'.glb'),action.name)
    if format in ('tout','fbx'):
        for o in objects:
            if o['zone']=='decor':o.select_set(False)
        bpy.ops.export_scene.fbx(filepath=str(out/(title+'.fbx')),use_selection=True,object_types={'ARMATURE','MESH'},
            use_mesh_modifiers=False,mesh_smooth_type='FACE',axis_forward='-Z',axis_up='Y',add_leaf_bones=False,
            bake_anim=True,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0.,
            path_mode='STRIP',use_custom_props=False)

def finaliser_glb(path,action):
    """Expose les maillages pondérés à la racine selon la recommandation glTF.
    Accepter uniquement un parent fixe, sans transformation, généré par Blender.
    Les courbes et les tableaux binaires de sommets ne sont pas retouchés.
    """
    import json,struct
    raw=path.read_bytes()
    count,kind=struct.unpack_from('<I4s',raw,12)
    assert kind==b'JSON'
    d=json.loads(raw[20:20+count])
    assert len(d['scenes'])==len(d['animations'])==1
    d['animations'][0]['name']=action
    # Le bois de la table est procédural dans Cycles. glTF prend le blanc
    # par défaut quand il ne sait pas exporter la rampe de bruit.
    for mat in d['materials']:
        if mat.get('name')=='Bois':
            mat['pbrMetallicRoughness'].setdefault('baseColorFactor',[.12,.052,.031,1.])
    roots=d['scenes'][0]['nodes']
    for idx in list(roots):
        parent=d['nodes'][idx]
        if 'children' not in parent:continue
        kids=parent['children']
        moved=[i for i in kids if 'skin' in d['nodes'][i]]
        if not moved:continue
        assert set(parent)=={'name','children'}
        assert all(c['target']['node']!=idx for c in d['animations'][0]['channels'])
        assert all(not {'matrix','translation','rotation','scale'}.intersection(d['nodes'][i]) for i in moved)
        parent['children']=[i for i in kids if i not in moved]
        roots.extend(moved)
    payload=json.dumps(d,separators=(',',':'),ensure_ascii=False).encode()
    payload+=b' '*(-len(payload)%4)
    rest=raw[20+count:]
    path.write_bytes(raw[:8]+struct.pack('<II4s',20+len(payload)+len(rest),len(payload),kind)+payload+rest)
