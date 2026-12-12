"""Optional live Blender sidebar for the villager rig. No persistent auto-run."""
import bpy
from mathutils import Vector


def find_rig(context):
    obj=context.object
    if obj and obj.type=='ARMATURE' and 'CTRL_Regard' in obj.pose.bones:return obj
    return next((o for o in context.scene.objects if o.type=='ARMATURE' and 'CTRL_Regard' in o.pose.bones),None)


class VILLAGER_OT_select_control(bpy.types.Operator):
    bl_idname='villager.select_control'
    bl_label='Choisir une commande'
    bl_options={'REGISTER','UNDO'}
    bone_name:bpy.props.StringProperty()
    def execute(self,context):
        rig=find_rig(context)
        if not rig:return {'CANCELLED'}
        if context.object and context.object.mode!='OBJECT':bpy.ops.object.mode_set(mode='OBJECT')
        bpy.ops.object.select_all(action='DESELECT')
        rig.select_set(True);context.view_layer.objects.active=rig
        bpy.ops.object.mode_set(mode='POSE')
        bpy.ops.pose.select_all(action='DESELECT')
        rig.pose.bones[self.bone_name].select=True
        rig.data.bones.active=rig.data.bones[self.bone_name]
        return {'FINISHED'}


class VILLAGER_OT_gaze(bpy.types.Operator):
    bl_idname='villager.gaze'
    bl_label='Essayer une direction de regard'
    bl_options={'REGISTER','UNDO'}
    direction:bpy.props.FloatProperty(default=0)
    def execute(self,context):
        rig=find_rig(context)
        if not rig:return {'CANCELLED'}
        pb=rig.pose.bones['CTRL_Regard']
        pb.location=pb.bone.matrix_local.to_3x3().inverted() @ Vector((self.direction,0,0))
        rig['regard_actif']=1.0
        rig.update_tag()
        context.view_layer.update()
        return {'FINISHED'}


class VILLAGER_OT_reset(bpy.types.Operator):
    bl_idname='villager.reset_pose'
    bl_label='Revenir debout, au repos'
    bl_options={'REGISTER','UNDO'}
    def execute(self,context):
        rig=find_rig(context)
        if not rig:return {'CANCELLED'}
        for pb in rig.pose.bones:
            pb.location=(0,0,0);pb.rotation_euler=(0,0,0);pb.scale=(1,1,1)
        rig['bras_ik']=0.0;rig['jambes_ik']=0.0;rig['regard_actif']=1.0
        rig.update_tag()
        context.view_layer.update()
        return {'FINISHED'}


class VILLAGER_PT_controls(bpy.types.Panel):
    bl_label='Villageois — articulations'
    bl_idname='VILLAGER_PT_controls'
    bl_space_type='VIEW_3D'
    bl_region_type='UI'
    bl_category='Villageois'
    @classmethod
    def poll(cls,context):return find_rig(context) is not None
    def draw(self,context):
        rig=find_rig(context);layout=self.layout
        layout.label(text='Regard : tête et cou')
        layout.prop(rig,'["regard_actif"]',text='Suivi de la cible',slider=True)
        op=layout.operator('villager.select_control',text='Choisir la cible du regard')
        op.bone_name='CTRL_Regard'
        layout.label(text='G pour déplacer la cible')
        row=layout.row(align=True)
        for text,direction in [('Gauche',1.0),('Centre',0),('Droite',-1.0)]:
            op=row.operator('villager.gaze',text=text);op.direction=direction
        layout.separator()
        for label,setting,bone,pole,pole_label in [('Bras','bras_ik','CTRL_Main_IK','CTRL_Coude','Coude'),('Jambes','jambes_ik','CTRL_Pied_IK','CTRL_Genou','Genou')]:
            layout.prop(rig,f'["{setting}"]',text=label+' : IK',slider=True)
            row=layout.row(align=True)
            for side,text in [('L','Gauche'),('R','Droite')]:
                op=row.operator('villager.select_control',text=label+' '+text)
                op.bone_name=bone+'.'+side
            row=layout.row(align=True)
            for side,text in [('L','gauche'),('R','droit')]:
                op=row.operator('villager.select_control',text=pole_label+' '+text)
                op.bone_name=pole+'.'+side
        layout.label(text='Ajuster aussi coudes et genoux')
        layout.label(text='pour guider une forte flexion.')
        layout.separator()
        layout.label(text='Corps et doigts : sélectionner, puis R')
        for name in ('02 • Corps FK','03 • Doigts'):
            col=rig.data.collections.get(name)
            if col:layout.prop(col,'is_visible',text=name)
        layout.operator('villager.reset_pose')


CLASSES=(VILLAGER_OT_select_control,VILLAGER_OT_gaze,VILLAGER_OT_reset,VILLAGER_PT_controls)


def register():
    for cls in CLASSES:
        old=getattr(bpy.types,cls.__name__,None)
        if old:bpy.utils.unregister_class(old)
        bpy.utils.register_class(cls)


if __name__=='__main__':register()
