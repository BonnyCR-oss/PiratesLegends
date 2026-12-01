import os
import math
import bpy
import mathutils

BASE_DIR = "/home/bonnycr/Proyectos/ProyectoGame/PiratesLegends"
MODEL_FBX = os.path.join(BASE_DIR, "Assets/_PirateLegends/Art/Characters/iceCharacter/Models/Frostbound_Unity_Cloth.fbx")
IDLE_FBX  = os.path.join(BASE_DIR, "Assets/_PirateLegends/Frostbound/Animations/Idleforunity.fbx")
WALK_FBX  = os.path.join(BASE_DIR, "Assets/_PirateLegends/Frostbound/Animations/Frostbound_Optimizado_Mixamo@Walking.fbx")
RUN_FBX   = os.path.join(BASE_DIR, "Assets/_PirateLegends/Frostbound/Animations/FastRun2.fbx")


def clamp(v, lo, hi):
    return max(lo, min(hi, v))


def fix_base_model():
    print("\n=== [1/4] Fixing Frostbound_Unity_Cloth.fbx (Weights & Clean Bind Pose) ===")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=MODEL_FBX)

    arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
    mesh_obj = bpy.data.objects.get("Frostbound_Cuerpo")

    # 1. Remove stale embedded walk action so base FBX exports in clean rest pose
    if arm.animation_data:
        arm.animation_data.action = None
    for act in list(bpy.data.actions):
        bpy.data.actions.remove(act)

    # Reset all pose bones to identity
    bpy.context.view_layer.objects.active = arm
    for pb in arm.pose.bones:
        pb.location = (0.0, 0.0, 0.0)
        pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
        pb.rotation_euler = (0.0, 0.0, 0.0)
        pb.scale = (1.0, 1.0, 1.0)

    if mesh_obj:
        # 2. Hard-clean Foot / Ankle / Shin vertex weights on BOTH Left and Right legs!
        #    Eliminates UpLeg/Leg pulling on the boot (which deformed the Left Foot!) and
        #    keeps heel/arch/ankle 100% rigid with Foot, shin 100% with Leg, and toe flex only at the front!
        l_toe_bone = arm.data.bones.get("mixamorig:LeftToeBase")
        r_toe_bone = arm.data.bones.get("mixamorig:RightToeBase")
        l_toe_y = (arm.matrix_world @ l_toe_bone.head_local).y if l_toe_bone else -0.18
        r_toe_y = (arm.matrix_world @ r_toe_bone.head_local).y if r_toe_bone else -0.19

        vg_map = {vg.name: vg.index for vg in mesh_obj.vertex_groups}
        sides = [
            ("LEFT",  lambda p: p.x >= 0.0,
             vg_map.get("mixamorig:LeftUpLeg"), vg_map.get("mixamorig:LeftLeg"),
             vg_map.get("mixamorig:LeftFoot"),  vg_map.get("mixamorig:LeftToeBase"), l_toe_y),
            ("RIGHT", lambda p: p.x < 0.0,
             vg_map.get("mixamorig:RightUpLeg"), vg_map.get("mixamorig:RightLeg"),
             vg_map.get("mixamorig:RightFoot"),  vg_map.get("mixamorig:RightToeBase"), r_toe_y),
        ]

        cleaned_verts = 0
        for sname, cond, upleg_i, leg_i, foot_i, toe_i, toe_y in sides:
            if None in (upleg_i, leg_i, foot_i, toe_i):
                continue
            for v in mesh_obj.data.vertices:
                wco = mesh_obj.matrix_world @ v.co
                if wco.z > 0.42 or not cond(wco):
                    continue

                # Clear any stray cross-side or upper-body weights below knee (z < 0.42)
                allowed = {upleg_i, leg_i, foot_i, toe_i}
                for g in list(v.groups):
                    if g.group not in allowed:
                        mesh_obj.vertex_groups[g.group].remove([v.index])

                if wco.z < 0.145:
                    # Solid boot body: 0% UpLeg, 0% Leg! Only Foot (+ gentle ToeBase at very front tip)
                    mesh_obj.vertex_groups[upleg_i].remove([v.index])
                    mesh_obj.vertex_groups[leg_i].remove([v.index])
                    if wco.y < toe_y - 0.015:
                        t = clamp((toe_y - 0.015 - wco.y) / 0.045, 0.0, 0.65)
                        mesh_obj.vertex_groups[foot_i].add([v.index], 1.0 - t, 'REPLACE')
                        mesh_obj.vertex_groups[toe_i].add([v.index], t, 'REPLACE')
                    else:
                        mesh_obj.vertex_groups[foot_i].add([v.index], 1.0, 'REPLACE')
                        mesh_obj.vertex_groups[toe_i].remove([v.index])
                    cleaned_verts += 1
                elif wco.z < 0.235:
                    # Ankle cuff: 0% UpLeg, 0% ToeBase! Smooth transition from Foot (z=0.145) to Leg (z=0.235)
                    mesh_obj.vertex_groups[upleg_i].remove([v.index])
                    mesh_obj.vertex_groups[toe_i].remove([v.index])
                    leg_t = clamp((wco.z - 0.145) / 0.090, 0.0, 1.0)
                    mesh_obj.vertex_groups[leg_i].add([v.index], leg_t, 'REPLACE')
                    mesh_obj.vertex_groups[foot_i].add([v.index], 1.0 - leg_t, 'REPLACE')
                    cleaned_verts += 1
                elif wco.z < 0.36:
                    # Lower/mid shin: 0% Foot, 0% ToeBase, 0% UpLeg! 100% Leg!
                    mesh_obj.vertex_groups[upleg_i].remove([v.index])
                    mesh_obj.vertex_groups[foot_i].remove([v.index])
                    mesh_obj.vertex_groups[toe_i].remove([v.index])
                    mesh_obj.vertex_groups[leg_i].add([v.index], 1.0, 'REPLACE')
                    cleaned_verts += 1
                else:
                    # Upper shin (0.36..0.42): remove any stray Foot/ToeBase weights
                    mesh_obj.vertex_groups[foot_i].remove([v.index])
                    mesh_obj.vertex_groups[toe_i].remove([v.index])

        print(f"  Hard-cleaned boot/ankle/shin weights on {cleaned_verts} vertices (Left + Right).")

        # 3. Limit ALL vertices to max 4 bone influences (Unity GPU SkinWeights.FourBones) & normalize!
        bpy.ops.object.select_all(action='DESELECT')
        mesh_obj.select_set(True)
        bpy.context.view_layer.objects.active = mesh_obj
        bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4)
        bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False)

        gt4 = sum(1 for v in mesh_obj.data.vertices if len([g for g in v.groups if g.weight > 0.001]) > 4)
        print(f"  Post-cleanup vertices with >4 weights: {gt4}")

    # Export clean base FBX
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(
        filepath=MODEL_FBX,
        use_selection=True,
        object_types={'ARMATURE', 'MESH'},
        add_leaf_bones=False,
        bake_anim=False,
        path_mode='AUTO',
    )
    print("  Saved clean base model:", MODEL_FBX)


def fix_animation_fbx(fbx_path, label, yaw_damp=0.55, foot_twist_damp=0.25, foot_pitch_limit=24.0, toe_limit=18.0, pin_hips_xz=True, make_seamless=True):
    print(f"\n=== Fixing {label}: {os.path.basename(fbx_path)} ===")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=fbx_path)

    arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
    act = arm.animation_data.action
    f0, f1 = int(round(act.frame_range[0])), int(round(act.frame_range[1]))
    frames = list(range(f0, f1 + 1))

    hips_pb = arm.pose.bones["mixamorig:Hips"]
    foot_names = ["mixamorig:LeftFoot", "mixamorig:RightFoot"]
    toe_names  = ["mixamorig:LeftToeBase", "mixamorig:RightToeBase"]

    # Pass 1: Sample original Hips world yaw & local location across all frames
    world_yaws = []
    hips_locs = []
    for f in frames:
        bpy.context.scene.frame_set(f)
        wmat = arm.matrix_world @ hips_pb.matrix
        e = wmat.to_euler('XYZ')
        world_yaws.append(e.z)
        hips_locs.append(hips_pb.location.copy())

    mean_yaw = sum(world_yaws) / len(world_yaws)
    mean_x = sum(p.x for p in hips_locs) / len(hips_locs)
    mean_z = sum(p.z for p in hips_locs) / len(hips_locs)
    print(f"  Original HipsYaw avg={math.degrees(mean_yaw):.1f} deg (min={math.degrees(min(world_yaws)):.1f}, max={math.degrees(max(world_yaws)):.1f})")

    # Sample all pose bone rotations & hips loc per frame so we can modify cleanly
    sampled_rots = {pb.name: [] for pb in arm.pose.bones}
    sampled_hips_loc = []

    arm_world_inv = arm.matrix_world.inverted()
    arm_world_rot_inv = arm_world_inv.to_3x3()
    arm_world_rot = arm.matrix_world.to_3x3()

    for idx, f in enumerate(frames):
        bpy.context.scene.frame_set(f)

        # Compute corrective world-Z rotation for Hips:
        # Remove mean_yaw completely AND damp excessive yaw oscillation around 0
        orig_yaw = world_yaws[idx]
        target_yaw = (orig_yaw - mean_yaw) * yaw_damp
        delta_yaw = target_yaw - orig_yaw
        corr_world = mathutils.Matrix.Rotation(delta_yaw, 3, 'Z')

        # Apply world-Z correction to Hips pose rotation in bone local space
        # hips world rot = arm_world_rot @ bone_rest_rot @ pb_rot
        # new hips world rot = corr_world @ old_hips_world_rot
        rest_mat3 = hips_pb.bone.matrix_local.to_3x3()
        old_pb_rot3 = (hips_pb.rotation_quaternion.to_matrix() if hips_pb.rotation_mode == 'QUATERNION' else hips_pb.rotation_euler.to_matrix())
        old_world_rot3 = arm_world_rot @ rest_mat3 @ old_pb_rot3
        new_world_rot3 = corr_world @ old_world_rot3
        new_pb_rot3 = rest_mat3.inverted() @ arm_world_rot_inv @ new_world_rot3
        new_hips_q = new_pb_rot3.to_quaternion()

        # Pin Hips X/Z in-place if requested (keep Y vertical bounce!)
        loc = hips_pb.location.copy()
        if pin_hips_xz:
            loc.x = (loc.x - mean_x) * 0.25
            loc.z = (loc.z - mean_z) * 0.15
        sampled_hips_loc.append(loc)

        for pb in arm.pose.bones:
            if pb.name == "mixamorig:Hips":
                sampled_rots[pb.name].append(new_hips_q)
            else:
                q = pb.rotation_quaternion.copy() if pb.rotation_mode == 'QUATERNION' else pb.rotation_euler.to_quaternion()
                # Clean foot twist & extreme pitch so boots NEVER deform!
                if pb.name in foot_names:
                    e = q.to_euler('XYZ')
                    e.x = math.radians(clamp(math.degrees(e.x), -foot_pitch_limit, foot_pitch_limit))
                    e.y *= foot_twist_damp
                    e.z *= foot_twist_damp
                    q = e.to_quaternion()
                elif pb.name in toe_names:
                    e = q.to_euler('XYZ')
                    e.x = math.radians(clamp(math.degrees(e.x), -toe_limit, toe_limit))
                    e.y *= 0.2
                    e.z *= 0.2
                    q = e.to_quaternion()
                sampled_rots[pb.name].append(q)

    # Make loop 100% seamless by blending last 2 frames to match frame 0
    if make_seamless and len(frames) >= 4:
        for bname, qlist in sampled_rots.items():
            q0 = qlist[0]
            qn = qlist[-1]
            if q0.dot(qn) < 0:
                qn = -qn
            qlist[-1] = q0.copy()
            qlist[-2] = qlist[-2].slerp(q0, 0.35)
        sampled_hips_loc[-1] = sampled_hips_loc[0].copy()
        sampled_hips_loc[-2] = sampled_hips_loc[-2].lerp(sampled_hips_loc[0], 0.35)

    # Pass 2: Create a clean new Action and bake all frames
    new_act = bpy.data.actions.new(name=act.name + "_Clean")
    arm.animation_data.action = new_act

    for pb in arm.pose.bones:
        pb.rotation_mode = 'QUATERNION'

    for idx, f in enumerate(frames):
        bpy.context.scene.frame_set(f)
        hips_pb.location = sampled_hips_loc[idx]
        hips_pb.keyframe_insert(data_path="location", frame=f)
        for pb in arm.pose.bones:
            pb.rotation_quaternion = sampled_rots[pb.name][idx]
            pb.keyframe_insert(data_path="rotation_quaternion", frame=f)

    # Remove old action so only the clean one exports, and match exact scene frame range + Unity takeName "mixamo.com"!
    bpy.data.actions.remove(act)
    new_act.name = "mixamo.com"
    bpy.context.scene.name = "mixamo.com"
    bpy.context.scene.frame_start = f0
    bpy.context.scene.frame_end = f1

    # Verify new Hips yaw
    new_yaws = []
    for f in frames:
        bpy.context.scene.frame_set(f)
        e = (arm.matrix_world @ hips_pb.matrix).to_euler('XYZ')
        new_yaws.append(math.degrees(e.z))
    print(f"  FIXED HipsYaw avg={sum(new_yaws)/len(new_yaws):.1f} deg (min={min(new_yaws):.1f}, max={max(new_yaws):.1f}) frames={f0}..{f1}")

    # Export clean skeleton-only animation FBX (strip any leftover mesh from Walking.fbx!)
    for o in list(bpy.data.objects):
        if o.type == 'MESH':
            bpy.data.objects.remove(o, do_unlink=True)
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(
        filepath=fbx_path,
        use_selection=True,
        object_types={'ARMATURE'},
        add_leaf_bones=False,
        bake_anim=True,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=False,
        bake_anim_simplify_factor=0.0,
    )
    print(f"  Exported clean {label}: {fbx_path}")


if __name__ == "__main__":
    fix_base_model()
    fix_animation_fbx(IDLE_FBX, "IDLE", yaw_damp=0.40, foot_twist_damp=0.05, foot_pitch_limit=10.0, toe_limit=6.0, pin_hips_xz=True, make_seamless=True)
    fix_animation_fbx(WALK_FBX, "WALK", yaw_damp=0.60, foot_twist_damp=0.08, foot_pitch_limit=18.0, toe_limit=10.0, pin_hips_xz=True, make_seamless=True)
    fix_animation_fbx(RUN_FBX,  "RUN",  yaw_damp=0.45, foot_twist_damp=0.05, foot_pitch_limit=20.0, toe_limit=10.0, pin_hips_xz=True, make_seamless=True)
    print("\nALL FROSTBOUND RIG & ANIMATION FIXES COMPLETE!")
