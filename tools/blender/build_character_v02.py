"""Rebuild the original character as an isolated art study, with real Blender renders."""
import argparse
import hashlib
import json
from pathlib import Path
import sys
import bpy
from mathutils import Vector

HERE=Path(__file__).resolve().parent
ROOT=HERE.parent.parent
sys.path.insert(0,str(HERE))

def rgb(color):
    color=color.lstrip('#'); values=[int(color[i:i+2],16)/255 for i in (0,2,4)]
    return tuple(c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4 for c in values)

def material(name,color,rough=.6,variation=None,fabric=False,skin=False,attribute=False):
    mat=bpy.data.materials.new(name);mat.diffuse_color=(*rgb(color),1);mat.use_nodes=True
    nd=mat.node_tree.nodes;lk=mat.node_tree.links;p=nd.get('Principled BSDF')
    p.inputs['Base Color'].default_value=mat.diffuse_color
    p.inputs['Roughness'].default_value=rough
    p.inputs['Specular IOR Level'].default_value=.28
    if attribute:
        a=nd.new('ShaderNodeVertexColor');a.layer_name='SkinTone';lk.new(a.outputs['Color'],p.inputs['Base Color'])
    tex=nd.new('ShaderNodeTexCoord')
    if variation:
        noise=nd.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=27 if fabric else 5
        noise.inputs['Detail'].default_value=3
        lk.new(tex.outputs['Object'],noise.inputs['Vector'])
        ramp=nd.new('ShaderNodeValToRGB')
        ramp.color_ramp.elements[0].color=(*rgb(color),1)
        ramp.color_ramp.elements[1].color=(*rgb(variation),1)
        lk.new(noise.outputs['Fac'],ramp.inputs['Fac']);lk.new(ramp.outputs['Color'],p.inputs['Base Color'])
    if fabric:
        noise=nd.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=720;noise.inputs['Detail'].default_value=2
        lk.new(tex.outputs['Object'],noise.inputs['Vector'])
        wave=nd.new('ShaderNodeTexWave');wave.wave_type='BANDS';wave.bands_direction='X'
        wave.inputs['Scale'].default_value=360;wave.inputs['Distortion'].default_value=.35
        lk.new(tex.outputs['Object'],wave.inputs['Vector'])
        mix=nd.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=.35
        lk.new(noise.outputs['Fac'],mix.inputs[1]);lk.new(wave.outputs['Color'],mix.inputs[2])
        bump=nd.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.24;bump.inputs['Distance'].default_value=.0008
        lk.new(mix.outputs[0],bump.inputs['Height']);lk.new(bump.outputs['Normal'],p.inputs['Normal'])
        p.inputs['Sheen Weight'].default_value=.16;p.inputs['Sheen Roughness'].default_value=.8
    if skin and attribute:
        ra=nd.new('ShaderNodeVertexColor');ra.layer_name='SkinRoughness';lk.new(ra.outputs['Color'],p.inputs['Roughness'])
    if skin:
        p.inputs['Subsurface Weight'].default_value=.035
        p.inputs['Subsurface Radius'].default_value=(.7,.3,.16)
        noise=nd.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=175;noise.inputs['Detail'].default_value=2
        lk.new(tex.outputs['Generated'],noise.inputs['Vector'])
        bump=nd.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.16;bump.inputs['Distance'].default_value=.00045
        lk.new(noise.outputs['Fac'],bump.inputs['Height']);lk.new(bump.outputs['Normal'],p.inputs['Normal'])
    return mat

def materials():
    m={
      'skin':material('Skin — warm natural tone','BD8D6D',.66,skin=True),
      'skin_face':material('Face — painted vertex colour','BD8D6D',.66,skin=True,attribute=True),
      'skin_lid':material('Lids and cartilage','BD8D6D',.64,skin=True),
      'skin_shadow':material('Warm recesses','86533E',.66),
      'teeth':material('Warm ivory teeth','D0C1A3',.40),
      'mouth_inner':material('Mouth cavity','35221E',.84),
      'lip_line':material('Mouth and nostril recess','623526',.7),
      'shirt':material('Woven flax linen','B7A286',.85,'D8C9AD',True),
      'shirt_seam':material('Linen seam thread','AA9374',.89),
      'vest':material('Moss wool waistcoat','393E2B',.83,'62613F',True),
      'vest_seam':material('Vest edge and stitching','77704B',.88),
      'trousers':material('Dark earth twill','36291F',.84,'554431',True),
      'boots':material('Worn chestnut leather','302017',.52,'593A25'),
      'sole':material('Dark leather soles','201C17',.67),
      'metal':material('Aged brass','9B7840',.44),
      'hair':material('Chestnut hair','25170F',.61,'4C2E1A'),
      'hair_light':material('Chestnut warm locks','322016',.6,'5B3820'),
      'hair_high':material('Hair subtle strand highlight','4F3320',.60),
      'hair_groove':material('Hair carved groove','24150E',.6),
      'brow':material('Deep brown eyebrows','302016',.66),
      'stubble':material('Subtle jaw stubble','5A4434',.88),
      'eye_white':material('Ivory sclera','D6C9AD',.27),
      'iris':material('Amber iris','5D3820',.3),
      'iris_detail':material('Iris radial colour','5D3820',.27,attribute=True),
      'eye_glint':material('Eye reflected studio light','FFFAEC',.1),
      'pupil':material('Pupil','0B0B0A',.18),
    }
    m['metal'].node_tree.nodes['Principled BSDF'].inputs['Metallic'].default_value=.7
    return m

def aim(ob,point):ob.rotation_euler=(Vector(point)-ob.location).to_track_quat('-Z','Y').to_euler()
def area(name,point,target,energy,color,size):
    data=bpy.data.lights.new(name,'AREA');data.energy=energy;data.shape='DISK';data.size=size;data.color=rgb(color)
    ob=bpy.data.objects.new(name,data);bpy.context.scene.collection.objects.link(ob);ob.location=point;aim(ob,target)

def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('--draft',action='store_true')
    parser.add_argument('--head-only',action='store_true')
    parser.add_argument('--view',choices=['portrait','full'],default='portrait')
    parser.add_argument('--output-dir',type=Path,default=ROOT/'art/blender/character-study-v02')
    args=parser.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
    args.output_dir.mkdir(parents=True,exist_ok=True)
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    mat=materials()
    col=bpy.data.collections.new('Character_V02');bpy.context.scene.collection.children.link(col)
    from villager_head_v02 import build_head
    head=build_head(mat,col)
    body=[]
    if not args.head_only:
        from villager_body_v02 import build_body
        body=build_body(mat,col)
    # An understated studio support makes the actual seated pose inspectable.
    wood=material('Studio bench oak','4B3424',.72,'715238')
    def cube(name,point,size,mat,bevel=.009):
        bpy.ops.mesh.primitive_cube_add(size=1,location=point);ob=bpy.context.object;ob.name=name
        ob.scale=size;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
        ob.data.materials.append(mat)
        mod=ob.modifiers.new('Crafted edge','BEVEL');mod.width=bevel;mod.segments=3
        ob.modifiers.new('Face normals','WEIGHTED_NORMAL');return ob
    for y in (1.20,1.40):cube('Bench seat plank',(0,y,.445),(1.65,.19,.05),wood)
    for x in (-.62,.62):
        for y in (1.20,1.43):cube('Bench leg',(x,y,.225),(.085,.085,.43),wood)
    cube('Bench cross rail',(0,1.40,.22),(1.34,.065,.11),wood)
    ground=material('Studio ground','565654',.92)
    cube('Studio floor',(0,1,-.045),(200,200,.08),ground,.002)
    backdrop=material('Studio backdrop','77746E',.95)
    cube('Seamless backdrop',(0,6,5),(200,.08,20),backdrop,.001)
    scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.device='CPU'
    scene.cycles.samples=24 if args.draft else 96;scene.cycles.use_denoising=True
    scene.cycles.max_bounces=7
    scene.view_settings.view_transform='AgX';scene.view_settings.exposure=.2
    scene.render.image_settings.file_format='PNG'
    world=bpy.data.worlds.new('Studio ambient');scene.world=world;world.use_nodes=True
    world.node_tree.nodes['Background'].inputs['Color'].default_value=(*rgb('9DA7B9'),1)
    world.node_tree.nodes['Background'].inputs['Strength'].default_value=.22
    area('Large soft key',(-2.8,-3.6,4.2),(0,1,1.1),450,'FFE8CD',1.8)
    area('Cool fill',(3,-2,2.7),(0,1,1.1),80,'D9E6FF',3)
    area('Shoulder and hair rim',(1.4,3.5,3.6),(0,1,1.1),350,'F5DCB4',2)
    data=bpy.data.cameras.new('Character review camera');cam=bpy.data.objects.new('Character review camera',data)
    scene.collection.objects.link(cam);scene.camera=cam
    if args.view=='portrait':
        cam.location=(1.30,-2.75,1.52);aim(cam,(0,.92,1.36));data.lens=165
        scene.render.resolution_x=960 if args.draft else 1600
        scene.render.resolution_y=1100 if args.draft else 1840
    else:
        cam.location=(1.9,-4.5,2.0);aim(cam,(0,1,.81));data.lens=68
        scene.render.resolution_x=960 if args.draft else 1600
        scene.render.resolution_y=1200 if args.draft else 2000
    scene.render.resolution_percentage=100
    scene.render.filepath=str(args.output_dir/('character-'+args.view+('-draft' if args.draft else '')+'.png'))
    scene['status']='Original sculpt study V02 after rejection of V01; not rigged or game-ready.'
    scene['reference']='docs/art/concepts/01-personnage-et-feu-v1.png, reference only, not used as a texture.'
    scene['assets_origin']='Original geometry and procedural or vertex-painted materials; no imported assets.'
    sources={}
    for name in ('build_character_v02.py','villager_head_v02.py','villager_body_v02.py'):
        path=HERE/name
        if path.exists():
            text=bpy.data.texts.new('Source_'+name);text.write(path.read_text())
            sources[str(path.relative_to(ROOT))]=hashlib.sha256(path.read_bytes()).hexdigest()
    if bpy.context.screen:
        for ar in bpy.context.screen.areas:
            if ar.type=='VIEW_3D':ar.spaces.active.region_3d.view_perspective='CAMERA'
    for ob in bpy.context.selected_objects:ob.select_set(False)
    blend=args.output_dir/'character-study-v02.blend'
    bpy.ops.wm.save_as_mainfile(filepath=str(blend))
    manifest={'blender':bpy.app.version_string,'head_objects':len(head),'body_objects':len(body),
      'base_vertices':sum(len(o.data.vertices) for o in col.objects if o.type=='MESH'),
      'external_libraries':len(bpy.data.libraries),
      'external_images':[im.filepath for im in bpy.data.images if im.source=='FILE' and im.filepath],
      'source_sha256':sources}
    (args.output_dir/'manifest.json').write_text(json.dumps(manifest,indent=2)+'\n')
    bpy.ops.render.render(write_still=True)
    print('RENDERED',scene.render.filepath)

if __name__=='__main__':main()
