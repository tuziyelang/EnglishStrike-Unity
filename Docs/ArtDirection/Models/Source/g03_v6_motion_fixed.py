"""G-03 mechanical robot animation V6.
Adds rigid-joint Walk, Fire and Hit actions to pre-existing 15-bone rig.
Uses only Blender 5.2 bpy, no paid tools and no imported copyrighted assets.
Requires the existing G03 V5 Blender scene (revision 5); not standalone.
"""
import bpy, math
from mathutils import Vector

rig = bpy.data.objects['G03_MechanicalArmature']
assert rig.type == 'ARMATURE'
scene = bpy.context.scene
scene.render.fps = 30
assert len(rig.pose.bones) == 15
idle = rig.animation_data.action if rig.animation_data else None
assert idle and idle.name == 'G03_IdleScan_2sec_LOOP'

# Even with a rigid mechanical rig, all 15 pivots are actual animated transform nodes.
def create_clip(name, length, poses):
    action = bpy.data.actions.new(name)
    if rig.animation_data is None:
        rig.animation_data_create()
    rig.animation_data.action = action
    for bone in rig.pose.bones:
        bone.rotation_mode = 'XYZ'
        bone.location = (0,0,0)
        bone.rotation_euler = (0,0,0)
        bone.scale = (1,1,1)
    for f, transforms in poses:
        scene.frame_set(f)
        for bone in rig.pose.bones:
            bone.location = transforms.get(bone.name,{}).get('location',(0,0,0))
            bone.rotation_euler = transforms.get(bone.name,{}).get('rotation',(0,0,0))
            bone.keyframe_insert(data_path='location',frame=f,group=bone.name)
            bone.keyframe_insert(data_path='rotation_euler',frame=f,group=bone.name)
            bone.keyframe_insert(data_path='scale',frame=f,group=bone.name)
    return action

# Arms and legs swing counterphase on the sagittal x-axis; feet remain planted in idle.
# Each half-step has a small hip vertical shift to suggest heavy shock-absorbed movement.
walk=[]
for frame in (1,5,9,13,17,21,25,29,33):
    phase=(frame-1)*2*math.pi/32
    stride=math.sin(phase)
    lift=math.sin(2*phase)
    transforms={
      'ROOT_Pelvis':{'location':(0,0,0.018*max(0,lift)),'rotation':(0,0,0.019*math.sin(phase))},
      'Spine':{'rotation':(0.027*math.sin(phase+math.pi),0,0.018*stride)},
      'NeckHead':{'rotation':(-0.014*stride,0,-0.023*stride)},
      'UpperLeg_L':{'rotation':(0.27*stride,0,0.015)},
      'UpperLeg_R':{'rotation':(-0.27*stride,0,-0.015)},
      'LowerLeg_L':{'rotation':(max(0,-stride)*0.28,0,0)},
      'LowerLeg_R':{'rotation':(max(0,stride)*0.28,0,0)},
      'Foot_L':{'rotation':(-0.085*stride,0,0)},
      'Foot_R':{'rotation':(0.085*stride,0,0)},
      'UpperArm_L':{'rotation':(-0.19*stride,0,0)},
      'UpperArm_R':{'rotation':(0.19*stride,0,0)},
      'ForeArm_L':{'rotation':(-0.027*stride,0,0)},
      'ForeArm_R':{'rotation':(0.027*stride,0,0)}
    }
    walk.append((frame,transforms))
walk_action=create_clip('G03_WalkPatrol_32f_LOOP',33,walk)

# A restrained single robotic recoil and settle, separate to shooting gameplay logic.
fire_poses=[]
for frame,recoil in ((1,0),(4,0.04),(7,0.22),(10,0.10),(16,0.03),(24,0)):
    fire_poses.append((frame,{
      'Spine':{'rotation':(-recoil*0.38,0,recoil*.22)},
      'NeckHead':{'rotation':(recoil*.18,0,0)},
      'UpperArm_L':{'rotation':(-recoil*.72,0,.025)},
      'UpperArm_R':{'rotation':(-recoil*.48,0,-.035)},
      'ForeArm_L':{'rotation':(-recoil*.31,0,0)},
      'ForeArm_R':{'rotation':(-recoil*.27,0,0)},
      'ROOT_Pelvis':{'location':(0,recoil*.018,0)}
    }))
fire_action=create_clip('G03_FireRecoil_24f',24,fire_poses)

# Robot staggers away from incoming shot and returns to stable upright ready stance.
hit_poses=[]
for frame,m in ((1,0),(3,0.26),(7,1),(11,.62),(17,.15),(24,0)):
    hit_poses.append((frame,{
      'ROOT_Pelvis':{'location':(0,.022*m,-.023*m),'rotation':(0,0,-.040*m)},
      'Spine':{'rotation':(.14*m,0,-.11*m)},
      'NeckHead':{'rotation':(-.13*m,0,.055*m)},
      'UpperArm_L':{'rotation':(.13*m,0,-.22*m)},
      'UpperArm_R':{'rotation':(-.05*m,0,.21*m)},
      'ForeArm_L':{'rotation':(.11*m,0,0)},
      'ForeArm_R':{'rotation':(.07*m,0,0)},
      'UpperLeg_L':{'rotation':(-.07*m,0,0)},
      'UpperLeg_R':{'rotation':(.07*m,0,0)}
    }))
hit_action=create_clip('G03_HitReact_24f',24,hit_poses)

# Keep idle as the active action when opening the scene, while preserving all clips.
# Blender deletes unreferenced Actions on save/reopen unless explicitly retained.
# This includes all clips other than the active Idle action. Persist each clip.
for clip in (walk_action, fire_action, hit_action):
    clip.use_fake_user = True
rig.animation_data.action=idle
scene.frame_start=1
scene.frame_end=65
scene.frame_set(1)
for p in rig.pose.bones:
    p.rotation_euler = (0,0,0)
    p.location = (0,0,0)
scene.frame_set(1)
scene['G03_v6_motion'] = 'Four Blender actions: idle, walk patrol, fire recoil, hit stagger; engine integration untested'
result={'action_names':[a.name for a in bpy.data.actions],
        'count_actions':len(bpy.data.actions),
        'rig_bones':len(rig.pose.bones),
        'action_slots':[(a.name,len(a.slots)) for a in bpy.data.actions],
        'active_action':rig.animation_data.action.name,
        'export_note':'GLB animation export not validated yet'}