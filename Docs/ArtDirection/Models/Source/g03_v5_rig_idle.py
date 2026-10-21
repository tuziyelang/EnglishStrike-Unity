"""Add a non-deforming, rigid-piece Blender armature and 64-frame idle animation
for the pre-existing G03 V4 full 3D scene. Art milestone, not Unity validated.
Expected source: run g03_v4_fabricate.py first in Blender 5.2.
"""
import bpy, math
from mathutils import Matrix,Vector
S=bpy.context.scene
hero=bpy.data.objects.get('G03_HERO_EXPORT_ROOT')
assert hero and 'CORE_G03_RedWeakPoint' in bpy.data.objects

# Rest pose source maps; preserve identity rigid parts and exact placements.
arm_data=bpy.data.armatures.new('G03_MechanicalArmatureData')
arm=bpy.data.objects.new('G03_MechanicalArmature',arm_data)
bpy.context.collection.objects.link(arm)
arm.show_in_front=False
arm.display_type='WIRE'
arm.parent=hero
bpy.context.view_layer.objects.active=arm
arm.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')

spec={
  'ROOT_Pelvis':((0,0,1.64),(0,0,1.88),None),
  'Spine':((0,0,1.80),(0,0,2.68),'ROOT_Pelvis'),
  'NeckHead':((0,0,2.68),(0,0,3.06),'Spine'),
}
for s,x in [('L',-.405),('R',.405)]:
    spec['UpperLeg_'+s]=((x,.04,1.74),(x,.04,1.18),'ROOT_Pelvis')
    spec['LowerLeg_'+s]=((x,.04,1.18),(x,.04,.32),'UpperLeg_'+s)
    spec['Foot_'+s]=((x,.04,.32),(x,-.32,.09),'LowerLeg_'+s)
    ax=x/abs(x)*.92
    spec['UpperArm_'+s]=((ax*.78,0,2.48),(ax,0,1.84),'Spine')
    spec['ForeArm_'+s]=((ax,0,1.84),(ax,-.01,1.29),'UpperArm_'+s)
    spec['Hand_'+s]=((ax,-.01,1.29),(ax,-.09,1.04),'ForeArm_'+s)
for name,(head,tail,parent) in spec.items():
    eb=arm_data.edit_bones.new(name)
    eb.head=head;eb.tail=tail
    if parent:eb.parent=arm_data.edit_bones[parent]
    eb.use_connect=False
bpy.ops.object.mode_set(mode='OBJECT')
bpy.context.view_layer.update()

# Character bodies need independent joints; parent meshes to the semantic bone whose
# motion should carry them. Transform in world space must remain unchanged in rest pose.
def choose(name):
    if name.startswith(('HEAD_','SOCKET_RobotHead','SOCKET_Eyes')):return 'NeckHead'
    if name.startswith(('TORSO_','ABDOMEN_','CORE_','BACK_','CHEST_')):return 'Spine'
    if name.startswith(('CHASSIS_Trunk','CHASSIS_Cervical')):return 'Spine'
    if name.startswith(('CHASSIS_Pelvis','HIP_')):return 'ROOT_Pelvis'
    if name.startswith('SOCKET_CoreHitPoint'):return 'Spine'
    for s in ('L','R'):
        if name.startswith(('SOCKET_Foot'+s,)):return 'Foot_'+s
        if name.startswith(('SOCKET_'+('Left' if s=='L' else 'Right')+'Hand',)):return 'Hand_'+s
        if name.startswith('SOCKET_LeftMuzzle'):return 'ForeArm_L'
        if name.startswith(('SHOULDER_'+s,'JOINT_'+s+'_Shoulder')):return 'UpperArm_'+s
        if name.startswith('JOINT_'+s+'_Hip'):return 'ROOT_Pelvis'
        if name.startswith('JOINT_'+s+'_Elbow'):return 'UpperArm_'+s
        if name.startswith('JOINT_'+s+'_Knee'):return 'LowerLeg_'+s
        if name.startswith('FOOT_'+s):return 'Foot_'+s
        if name.startswith('HAND_'+s):return 'Hand_'+s
        if name.startswith('LEG_'+s):
            if any(v in name for v in ('Shin','Calf','Hydraulic','Knee')):return 'LowerLeg_'+s
            return 'UpperLeg_'+s
        if name.startswith('ARM_'+s):
            if any(v in name for v in ('Forearm','ForeArm','Carbine','GunBarrel','Plasma','Muzzle')):return 'ForeArm_'+s
            return 'UpperArm_'+s
    return 'Spine'

objects=[o for o in bpy.data.objects if o.parent==hero and o.name != arm.name]
assert len(objects)>=270
before={o.name:o.matrix_world.copy() for o in objects}
for obj in objects:
    m=before[obj.name]
    obj.parent=arm;obj.parent_type='BONE';obj.parent_bone=choose(obj.name)
    obj.matrix_world=m
bpy.context.view_layer.update()
max_shift=max((before[o.name].translation-o.matrix_world.translation).length for o in objects)
assert max_shift<0.001, 'Rig displaced part(s) in the rest pose: %.5f meters' % max_shift

# Rigid-piece animation: 30 fps, subtle breathing/aiming weight shift; no walking gait.
S.render.fps=30;S.frame_start=1;S.frame_end=65
arm.animation_data_create()
action=bpy.data.actions.new('G03_IdleScan_2sec_LOOP')
arm.animation_data.action=action
for pb in arm.pose.bones:
    pb.rotation_mode='XYZ'

# Continuous idle seam: frame 1 == frame 65. Numbers are radians.
frames=[1,17,33,49,65]
# Spine breathing ±0.9 degrees, head looks slightly left/right, shoulder actuators flex.
values={
    'Spine':[(0,0,0),(.006,0,.006),(.013,0,0),(.006,0,-.006),(0,0,0)],
    'NeckHead':[(0,0,0),(.002,0,-.052),(0,0,0),(.003,0,.052),(0,0,0)],
    'UpperArm_L':[(0,0,0),(-.018,0,-.010),(0,0,0),(.007,0,.006),(0,0,0)],
    'UpperArm_R':[(0,0,0),(.012,0,.014),(0,0,0),(-.013,0,-.010),(0,0,0)],
    'ForeArm_L':[(0,0,0),(-.009,0,0),(0,0,0),(.004,0,0),(0,0,0)],
    'ForeArm_R':[(0,0,0),(.006,0,0),(0,0,0),(-.007,0,0),(0,0,0)],
    'ROOT_Pelvis':[(0,0,0),(.005,0,0),(0,0,0),(-.005,0,0),(0,0,0)],
}
for name,values_at_frames in values.items():
    pb=arm.pose.bones[name]
    for f,v in zip(frames,values_at_frames):
        pb.rotation_euler=v
        pb.keyframe_insert(data_path='rotation_euler',frame=f,group=name)

# Keyframe interpolation smooth in Blender. GLTF exports angular rotation as sampling/keys.
try:
    for fcurve in action.fcurves:
        for kp in fcurve.keyframe_points:kp.interpolation='BEZIER'
except AttributeError:
    pass # Blender 5.2 layered Actions use channelbags instead of action.fcurves.
S.frame_set(1)
S.camera=bpy.data.objects['CAM_G03_StudioFront']
S['G03_rig']='18 mechanical bones with bone-parented rigid pieces'
S['G03_idle']='64 frame 30fps breathing/neck scan, seam keyed to match start'
S['G03_status']='V5 authoring, not mobile test nor production-ready animations'
# Measure motion vs rest of landmark, and loop seam in world-space.
anchor=bpy.data.objects['SOCKET_Eyes']
S.frame_set(1);p1=anchor.matrix_world.translation.copy()
S.frame_set(17);p2=anchor.matrix_world.translation.copy()
S.frame_set(65);p65=anchor.matrix_world.translation.copy()
S.frame_set(1)
result={
 'bones':len(arm_data.bones),
 'rigged_parts':len(objects),
 'rest_max_displacement_m':round(max_shift,7),
 'animation_action':action.name,
 'idle_frames':[1,17,33,49,65],
 'head_motion_m':round((p2-p1).length,6),
 'loop_seam_error_m':round((p65-p1).length,8),
}