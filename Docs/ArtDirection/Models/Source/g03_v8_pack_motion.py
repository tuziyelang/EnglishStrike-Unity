"""G-03 packed mechanical motion library for 3D-Jutsu's single active-action GLB export.
This source requires the existing G03 V7 scene, with Idle, Walk, Fire, Hit actions.
Packed action timeline: idle 1-65, walk 71-103, fire 111-134, hit 141-164.
This does not make independent GLB named clips; use timeline frame ranges for Unity importer.
"""
import bpy

rig = bpy.data.objects['G03_MechanicalArmature']
scene = bpy.context.scene
assert rig.type == 'ARMATURE' and len(rig.pose.bones)==15
assert rig.animation_data is not None

# Resolve clean fresh builds as well as historical Blender *.001 suffixes.
def find_source(prefix):
    matches=[a for a in bpy.data.actions if a.name==prefix or a.name.startswith(prefix+'.')]
    assert matches, 'Missing animation source action: '+prefix
    return sorted(matches,key=lambda a:(a.use_fake_user,a.name))[-1].name

clips=[
  (find_source('G03_IdleScan_2sec_LOOP'),1,65,1,[1,17,33,49,65]),
  (find_source('G03_WalkPatrol_32f_LOOP'),71,103,1,[1,5,9,13,17,21,25,29,33]),
  (find_source('G03_FireRecoil_24f'),111,134,1,[1,4,7,10,16,24]),
  (find_source('G03_HitReact_24f'),141,164,1,[1,3,7,11,17,24]),
]
source_actions={name:bpy.data.actions[name] for name,*_ in clips}
saved=[]
for name,first,last,source_first,frames in clips:
    action=source_actions[name]
    rig.animation_data.action=action
    for frame in frames:
        scene.frame_set(frame)
        transforms={}
        for bone in rig.pose.bones:
            transforms[bone.name] = (tuple(bone.location),tuple(bone.rotation_euler),tuple(bone.scale))
        saved.append((name, first+frame-source_first, transforms))

pack_name='G03_4Motion_PackedSequence_IdleWalkFireHit'
old=bpy.data.actions.get(pack_name)
if old:
    old.use_fake_user=False
    if old.users==0:bpy.data.actions.remove(old)
pack=bpy.data.actions.new(pack_name)
pack.use_fake_user=True
rig.animation_data.action=pack
for name,target_frame,transforms in saved:
    scene.frame_set(target_frame)
    for p in rig.pose.bones:
        loc,rot,scale=transforms[p.name]
        p.location=loc
        p.rotation_mode='XYZ'
        p.rotation_euler=rot
        p.scale=scale
        p.keyframe_insert(data_path='location',frame=target_frame,group=p.name)
        p.keyframe_insert(data_path='rotation_euler',frame=target_frame,group=p.name)
        p.keyframe_insert(data_path='scale',frame=target_frame,group=p.name)

for name, start, end, *_ in clips:
    prefix=name.split('_')[1].split('Scan')[0].split('Patrol')[0].split('Recoil')[0].split('React')[0]
    for label,frame in (('START',start),('END',end)):
        marker=scene.timeline_markers.new('G03_'+prefix.upper()+'_'+label,frame=frame)

for source in source_actions.values():source.use_fake_user=True
scene.frame_start=1
scene.frame_end=164
scene.frame_set(1)
scene['G03_v8_motion_export']='Packed action single GLB animation with four named time ranges 1-65, 71-103, 111-134, 141-164. Unity NOT tested.'
result={'active_action':rig.animation_data.action.name,'action_keys':len(saved),'ranges':[{'source':c[0],'start':c[1],'end':c[2]} for c in clips],
        'markers':[(m.name,m.frame) for m in scene.timeline_markers],'count_actions':len(bpy.data.actions)}