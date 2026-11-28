import bpy
import math
import os
from mathutils import Vector, Matrix, Quaternion, Euler

SRC_FBX = "/home/bonnycr/Proyectos/ProyectoGame/PiratesLegends/Assets/_PirateLegends/Art/Characters/FirePirate/Models/CHR_FirePirate_Mixamo.fbx"
OUT_DIR = "/home/bonnycr/Proyectos/ProyectoGame/PiratesLegends/Assets/_PirateLegends/Art/Characters/FirePirate/Animations"
os.makedirs(OUT_DIR, exist_ok=True)


def load_rig():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=SRC_FBX)
    arm = [o for o in bpy.data.objects if o.type == "ARMATURE"][0]
    for obj in list(bpy.data.objects):
        if obj.type != "ARMATURE":
            bpy.data.objects.remove(obj, do_unlink=True)
    arm.animation_data_clear()
    arm.animation_data_create()
    return arm


def reset_pose(arm):
    for pb in arm.pose.bones:
        pb.rotation_mode = "QUATERNION"
        pb.matrix_basis.identity()
    bpy.context.view_layer.update()


def set_bone_armature_rot(arm, bone_name, rx_deg, ry_deg, rz_deg):
    pb = arm.pose.bones.get(bone_name)
    if not pb:
        return
    rest_rot = pb.bone.matrix_local.to_3x3()
    world_delta = Euler((math.radians(rx_deg), math.radians(ry_deg), math.radians(rz_deg)), "YXZ").to_matrix()
    local_delta = rest_rot.inverted() @ world_delta @ rest_rot
    pb.rotation_mode = "QUATERNION"
    pb.rotation_quaternion = local_delta.to_quaternion()


def aim_bone_y_to_dir(pb, desired_dir_arm, desired_up_arm=None):
    """Rotates pose bone so its local +Y axis points along desired_dir_arm (in Armature space)."""
    bpy.context.view_layer.update()
    cur_mat = pb.matrix.to_3x3()
    cur_y = (cur_mat @ Vector((0, 1, 0))).normalized()
    tgt_y = desired_dir_arm.normalized()
    q_align = cur_y.rotation_difference(tgt_y)
    new_mat = q_align.to_matrix() @ cur_mat

    if desired_up_arm is not None:
        cur_z = (new_mat @ Vector((0, 0, 1))).normalized()
        proj_up = (desired_up_arm - tgt_y * desired_up_arm.dot(tgt_y))
        proj_cz = (cur_z - tgt_y * cur_z.dot(tgt_y))
        if proj_up.length > 1e-4 and proj_cz.length > 1e-4:
            q_twist = proj_cz.normalized().rotation_difference(proj_up.normalized())
            new_mat = q_twist.to_matrix() @ new_mat

    # Convert desired Armature-space rotation into pb.rotation_quaternion
    parent_mat = pb.parent.matrix.to_3x3() if pb.parent else Matrix.Identity(3)
    rest_local = (pb.parent.bone.matrix_local.to_3x3().inverted() @ pb.bone.matrix_local.to_3x3()) if pb.parent else pb.bone.matrix_local.to_3x3()
    # pb.matrix = parent_mat @ rest_local @ basis_rot  =>  basis_rot = (parent_mat @ rest_local)^-1 @ new_mat
    basis_rot = (parent_mat @ rest_local).inverted() @ new_mat
    pb.rotation_mode = "QUATERNION"
    pb.rotation_quaternion = basis_rot.to_quaternion()
    bpy.context.view_layer.update()


def solve_arm_ik(arm, side, target_pos_arm, pole_pos_arm, hand_forward_arm=None, hand_up_arm=None):
    """
    Exact 2-bone analytical IK in Armature space (+X=Left, +Y=Up, +Z=Forward; rig height ~100 units):
    Places Hand at target_pos_arm with Elbow bending cleanly toward pole_pos_arm!
    """
    upper_pb = arm.pose.bones.get(f"mixamorig:{side}Arm")
    fore_pb  = arm.pose.bones.get(f"mixamorig:{side}ForeArm")
    hand_pb  = arm.pose.bones.get(f"mixamorig:{side}Hand")
    if not upper_pb or not fore_pb or not hand_pb:
        return

    bpy.context.view_layer.update()
    S = upper_pb.head.copy()  # Shoulder pos in Armature space
    L1 = (fore_pb.head - upper_pb.head).length
    L2 = (hand_pb.head - fore_pb.head).length

    to_tgt = target_pos_arm - S
    dist = to_tgt.length
    max_reach = (L1 + L2) * 0.992
    min_reach = abs(L1 - L2) + 0.5
    if dist < 1e-4:
        to_tgt = Vector((0, 0, 1))
        dist = min_reach
    dist = max(min_reach, min(max_reach, dist))
    dir_t = to_tgt.normalized()

    # Compute bend plane using pole_pos_arm
    to_pole = pole_pos_arm - S
    pole_perp = to_pole - dir_t * to_pole.dot(dir_t)
    if pole_perp.length < 1e-4:
        pole_perp = Vector((0, -1, 0))
    pole_perp.normalize()

    # Law of cosines for elbow position E
    cos_a = max(-1.0, min(1.0, (L1 * L1 + dist * dist - L2 * L2) / (2.0 * L1 * dist)))
    sin_a = math.sqrt(max(0.0, 1.0 - cos_a * cos_a))
    E = S + dir_t * (L1 * cos_a) + pole_perp * (L1 * sin_a)
    H = S + dir_t * dist

    # Aim UpperArm S -> E, then ForeArm E -> H
    aim_bone_y_to_dir(upper_pb, E - S)
    aim_bone_y_to_dir(fore_pb, H - E)
    if hand_forward_arm is not None:
        aim_bone_y_to_dir(hand_pb, hand_forward_arm, hand_up_arm)


def apply_frame(arm, frame, torso_dict, r_hand_cfg, l_hand_cfg):
    """
    torso_dict: {bone_name: (rx, ry, rz)} for Hips, Spine, Head, Legs
    r_hand_cfg / l_hand_cfg: (target_vec, pole_vec, hand_fwd_vec_or_None, hand_up_vec_or_None)
    """
    bpy.context.scene.frame_set(frame)
    reset_pose(arm)
    hips = arm.pose.bones.get("mixamorig:Hips")
    if hips:
        hips.location = (0.0, 0.0, 0.0)
        hips.keyframe_insert(data_path="location", frame=frame)

    for bname, (rx, ry, rz) in torso_dict.items():
        set_bone_armature_rot(arm, bname, rx, ry, rz)
    bpy.context.view_layer.update()

    if r_hand_cfg:
        solve_arm_ik(arm, "Right", *r_hand_cfg)
    if l_hand_cfg:
        solve_arm_ik(arm, "Left", *l_hand_cfg)

    # Auto-ground Hips Y so lowest foot sits at EXACT Idle foot height (Y = +6.2) — ZERO ground sinking!
    bpy.context.view_layer.update()
    lf = arm.pose.bones.get("mixamorig:LeftFoot")
    rf = arm.pose.bones.get("mixamorig:RightFoot")
    if hips and lf and rf:
        min_foot_y = min(lf.head.y, rf.head.y)
        lift_y = 6.2 - min_foot_y
        hips.location = (0.0, lift_y, 0.0)
        hips.keyframe_insert(data_path="location", frame=frame)
        bpy.context.view_layer.update()

    for pb in arm.pose.bones:
        if any(k in pb.name for k in ["Hips", "Spine", "Neck", "Head", "Shoulder", "Arm", "ForeArm", "Hand", "UpLeg", "Leg", "Foot"]):
            pb.keyframe_insert(data_path="rotation_quaternion", frame=frame)


def export_anim(arm, action_name, filename, frame_end):
    scene = bpy.context.scene
    scene.render.fps = 30
    scene.frame_start = 1
    scene.frame_end = frame_end
    if arm.animation_data and arm.animation_data.action:
        arm.animation_data.action.name = action_name
    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    out_path = os.path.join(OUT_DIR, filename)
    bpy.ops.export_scene.fbx(
        filepath=out_path,
        use_selection=True,
        object_types={"ARMATURE"},
        bake_anim=True,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=False,
        bake_anim_force_startend_keying=True,
        bake_anim_step=1.0,
        add_leaf_bones=False,
        apply_unit_scale=True,
    )
    print(f"Exported IK {filename} ({frame_end} frames @ 30fps)")


# Rig Armature coordinate reference (from CHR_FirePirate_Mixamo.fbx):
#   Hips y=+6.6, Chest/Shoulders y=+28.0, Head y=+35.1, Feet y=-40.6
#   Right Shoulder ~ (-9.8, 28.1, -1.8), Left Shoulder ~ (+9.8, 28.1, -1.8)
#   Arm reach L1+L2 ~ 23.0 units! So full reach forward is z ~ +21, y ~ 28!

TORSO_GUARD = {
    "mixamorig:Hips":       (4, 14, 0),
    "mixamorig:Spine":      (5, -4, 0),
    "mixamorig:Spine1":     (4, -5, 0),
    "mixamorig:Spine2":     (3, -5, 0),
    "mixamorig:Head":       (-6, 0, 0),
    "mixamorig:LeftUpLeg":  (-16, 10, -6),
    "mixamorig:LeftLeg":    (20, 0, 0),
    "mixamorig:RightUpLeg": (12, -12, 6),
    "mixamorig:RightLeg":   (14, 0, 0),
}
R_GUARD = (Vector((-14, 20, 14)), Vector((-24, 14, -4)), Vector((-4, 6, 12)), None)
L_GUARD = (Vector(( 14, 21, 13)), Vector(( 24, 14, -4)), Vector(( 4, 6, 12)), None)


# ==================== 1. BASIC ATTACK 1: ACTION-RPG RIGHT DIAGONAL CLEAVE ====================
def build_basic_1():
    arm = load_rig()
    t_wind = dict(TORSO_GUARD)
    t_wind.update({
        "mixamorig:Hips":       (6, -34, -4),
        "mixamorig:Spine":      (4, -18, -4),
        "mixamorig:Spine1":     (2, -16, -2),
        "mixamorig:Head":       (-2, 46, 0),
        "mixamorig:RightUpLeg": (18, -16, 8),
        "mixamorig:RightLeg":   (24, 0, 0),
    })
    t_hit = dict(TORSO_GUARD)
    t_hit.update({
        "mixamorig:Hips":       (12, 36, 5),
        "mixamorig:Spine":      (10, 18, 5),
        "mixamorig:Spine1":     (8, 16, 4),
        "mixamorig:Head":       (-12, -46, 0),
        "mixamorig:LeftUpLeg":  (-28, 12, -8),
        "mixamorig:LeftLeg":    (32, 0, 0),
        "mixamorig:RightUpLeg": (24, -8, 8),
        "mixamorig:RightLeg":   (12, 0, 0),
    })

    # Frame 1: Guard
    apply_frame(arm, 1, TORSO_GUARD, R_GUARD, L_GUARD)
    # Frame 6: High-Right Wind-Up (right hand cocked high & wide right!)
    apply_frame(arm, 6, t_wind,
        (Vector((-22, 40, -2)), Vector((-32, 28, -12)), Vector((-10, 10, -4)), None),
        (Vector(( 10, 22, 16)), Vector(( 22, 16, -2)),  Vector((  0, 4, 12)), None))
    # Frame 10: Explosive Mid-Slash right across the front strike zone!
    apply_frame(arm, 10, t_hit,
        (Vector((  0, 26, 22)), Vector((-18, 24,  6)),  Vector(( 12, -4, 10)), None),
        (Vector(( 22, 18, -4)), Vector(( 28, 14, -14)), Vector(( 10, -4, -6)), None))
    # Frame 14: Sweeping Low-Left Follow-Through!
    apply_frame(arm, 14, t_hit,
        (Vector(( 14, 10, 14)), Vector(( -2, 18, 14)),  Vector(( 14, -8,  4)), None),
        (Vector(( 24, 16, -8)), Vector(( 28, 14, -16)), Vector(( 12, -6, -8)), None))
    # Frame 24: Smooth Return to Guard
    apply_frame(arm, 24, TORSO_GUARD, R_GUARD, L_GUARD)
    export_anim(arm, "FirePirate_Basic1", "ANIM_FirePirate_Basic1.fbx", 24)


# ==================== 2. BASIC ATTACK 2: ACTION-RPG RISING LEFT REVERSE SLASH ====================
def build_basic_2():
    arm = load_rig()
    t_wind = dict(TORSO_GUARD)
    t_wind.update({
        "mixamorig:Hips":      (10, 38, 5),
        "mixamorig:Spine":     (8, 18, 4),
        "mixamorig:Spine1":    (6, 16, 4),
        "mixamorig:Head":      (-10, -48, 0),
        "mixamorig:LeftUpLeg": (18, 16, -8),
        "mixamorig:LeftLeg":   (24, 0, 0),
    })
    t_hit = dict(TORSO_GUARD)
    t_hit.update({
        "mixamorig:Hips":       (2, -38, -5),
        "mixamorig:Spine":      (0, -18, -5),
        "mixamorig:Spine1":     (-2, -16, -4),
        "mixamorig:Head":       (4, 48, 0),
        "mixamorig:RightUpLeg": (-28, -12, 8),
        "mixamorig:RightLeg":   (32, 0, 0),
        "mixamorig:LeftUpLeg":  (24, 8, -8),
        "mixamorig:LeftLeg":    (12, 0, 0),
    })

    apply_frame(arm, 1, TORSO_GUARD, R_GUARD, L_GUARD)
    # Frame 6: Low-Left Wind-Up (left hand cocked low-left!)
    apply_frame(arm, 6, t_wind,
        (Vector((-12, 18, 14)), Vector((-24, 14, -4)),  Vector(( -6, 2, 10)), None),
        (Vector(( 22, 10, -2)), Vector(( 30, 14, -14)), Vector(( 10, -8, -2)), None))
    # Frame 10: Rising Slash across front strike zone!
    apply_frame(arm, 10, t_hit,
        (Vector((-22, 18, -4)), Vector((-28, 14, -14)), Vector((-10, -4, -6)), None),
        (Vector((  0, 28, 22)), Vector(( 18, 20,  6)),  Vector((-12,  8, 10)), None))
    # Frame 14: High-Right Follow-Through!
    apply_frame(arm, 14, t_hit,
        (Vector((-24, 16, -8)), Vector((-28, 14, -16)), Vector((-12, -6, -8)), None),
        (Vector((-12, 42, 12)), Vector((  4, 34, 14)),  Vector((-12, 10,  4)), None))
    # Frame 24: Smooth Return
    apply_frame(arm, 24, TORSO_GUARD, R_GUARD, L_GUARD)
    export_anim(arm, "FirePirate_Basic2", "ANIM_FirePirate_Basic2.fbx", 24)


# ==================== 3. BASIC ATTACK 3: HEROIC TWIN X-CLEAVE FINISHER ====================
def build_basic_3():
    arm = load_rig()
    t_charge = dict(TORSO_GUARD)
    t_charge.update({
        "mixamorig:Hips":       (-4, 0, 0),
        "mixamorig:Spine":      (-4, 0, 0),
        "mixamorig:Spine1":     (-4, 0, 0),
        "mixamorig:Head":       (8, 0, 0),
        "mixamorig:LeftUpLeg":  (-22, 12, -8),
        "mixamorig:LeftLeg":    (28, 0, 0),
        "mixamorig:RightUpLeg": (-18, -12, 8),
        "mixamorig:RightLeg":   (24, 0, 0),
    })
    t_cleave = dict(TORSO_GUARD)
    t_cleave.update({
        "mixamorig:Hips":       (14, 0, 0),
        "mixamorig:Spine":      (12, 0, 0),
        "mixamorig:Spine1":     (10, 0, 0),
        "mixamorig:Head":       (-16, 0, 0),
        "mixamorig:LeftUpLeg":  (-32, 10, -8),
        "mixamorig:LeftLeg":    (34, 0, 0),
        "mixamorig:RightUpLeg": (28, -10, 8),
        "mixamorig:RightLeg":   (12, 0, 0),
    })

    apply_frame(arm, 1, TORSO_GUARD, R_GUARD, L_GUARD)
    # Frame 7: Both sabers crossed tight over chest (coiled spring!)
    apply_frame(arm, 7, t_charge,
        (Vector((  7, 26, 14)), Vector((-16, 18,  4)), Vector((  8, 4, 10)), None),
        (Vector(( -7, 26, 14)), Vector(( 16, 18,  4)), Vector(( -8, 4, 10)), None))
    # Frame 12: Explosive X-Drive straight forward!
    apply_frame(arm, 12, t_cleave,
        (Vector(( -8, 24, 22)), Vector((-22, 20,  4)), Vector(( -4, 0, 14)), None),
        (Vector((  8, 24, 22)), Vector(( 22, 20,  4)), Vector((  4, 0, 14)), None))
    # Frame 17: Wide Heroic Double-Cleave Follow-Through!
    apply_frame(arm, 17, t_cleave,
        (Vector((-26, 20,  4)), Vector((-28, 16, -10)), Vector((-14, -4, 2)), None),
        (Vector(( 26, 20,  4)), Vector(( 28, 16, -10)), Vector(( 14, -4, 2)), None))
    # Frame 28: Smooth Return
    apply_frame(arm, 28, TORSO_GUARD, R_GUARD, L_GUARD)
    export_anim(arm, "FirePirate_Basic3", "ANIM_FirePirate_Basic3.fbx", 28)


# ==================== 4. DEFENSIVE BLOCK / GUARD (CROSSED SABERS IN FRONT OF CHEST!) ====================
def build_block_guard():
    arm = load_rig()
    t_blk = dict(TORSO_GUARD)
    t_blk.update({
        "mixamorig:Hips":       (8, 18, 0),
        "mixamorig:Spine":      (8, -6, 0),
        "mixamorig:Spine1":     (6, -8, 0),
        "mixamorig:Head":       (-8, 0, 0),
        "mixamorig:LeftUpLeg":  (-22, 14, -8),
        "mixamorig:LeftLeg":    (26, 0, 0),
        "mixamorig:RightUpLeg": (16, -16, 10),
        "mixamorig:RightLeg":   (20, 0, 0),
    })
    r_blk1 = (Vector((  6, 28, 15)), Vector((-16, 18, 6)), Vector(( 10, 10, 6)), None)
    l_blk1 = (Vector(( -6, 28, 15)), Vector(( 16, 18, 6)), Vector((-10, 10, 6)), None)
    r_blk2 = (Vector((  6, 29, 15)), Vector((-16, 19, 6)), Vector(( 10, 10, 6)), None)
    l_blk2 = (Vector(( -6, 29, 15)), Vector(( 16, 19, 6)), Vector((-10, 10, 6)), None)

    apply_frame(arm, 1,  t_blk, r_blk1, l_blk1)
    apply_frame(arm, 16, t_blk, r_blk2, l_blk2)
    apply_frame(arm, 30, t_blk, r_blk1, l_blk1)
    export_anim(arm, "FirePirate_Block", "ANIM_FirePirate_Block.fbx", 30)


# ==================== 5 & 6. PISTOL AIM & PISTOL SHOOT (DEAD-STRAIGHT FORWARD +Z!) ====================
TORSO_AIM = {
    "mixamorig:Hips":       (4, 24, 0),
    "mixamorig:Spine":      (4, 6, 0),
    "mixamorig:Spine1":     (4, 4, 0),
    "mixamorig:Spine2":     (2, 4, 0),
    "mixamorig:Neck":       (-2, -16, 0),
    "mixamorig:Head":       (-2, -20, 3),
    "mixamorig:RightUpLeg": (-18, -12, 6),
    "mixamorig:RightLeg":   (20, 0, 0),
    "mixamorig:LeftUpLeg":  (14, 14, -6),
    "mixamorig:LeftLeg":    (16, 0, 0),
}
# Right hand straight out in front of right shoulder; hand_fwd = (0, 0, +1) DEAD-STRAIGHT FORWARD!
R_AIM    = (Vector(( -8, 28, 21)), Vector((-16, 16, 6)), Vector((0, 0.02, 1)), Vector((0, 1, 0)))
R_AIM_B  = (Vector(( -8, 28.4, 21)), Vector((-16, 16, 6)), Vector((0, 0.03, 1)), Vector((0, 1, 0)))
R_RECOIL = (Vector(( -8, 34, 18)), Vector((-16, 18, 5)), Vector((0, 0.48, 0.88)), Vector((0, 0.88, -0.48)))
L_AIM    = (Vector(( 16, 16,  6)), Vector(( 24, 12, -6)), Vector((0, -4, 10)), None)


def build_pistol_aim():
    arm = load_rig()
    apply_frame(arm, 1,  TORSO_AIM, R_AIM,   L_AIM)
    apply_frame(arm, 16, TORSO_AIM, R_AIM_B, L_AIM)
    apply_frame(arm, 30, TORSO_AIM, R_AIM,   L_AIM)
    export_anim(arm, "FirePirate_PistolAim", "ANIM_FirePirate_PistolAim.fbx", 30)


def build_pistol_shoot():
    arm = load_rig()
    t_rec = dict(TORSO_AIM)
    t_rec.update({"mixamorig:Spine1": (0, 8, 0), "mixamorig:Spine2": (-3, 8, 0)})
    apply_frame(arm, 1,  TORSO_AIM, R_AIM,    L_AIM)
    apply_frame(arm, 4,  t_rec,     R_RECOIL, L_AIM)
    apply_frame(arm, 10, TORSO_AIM, R_AIM_B,  L_AIM)
    apply_frame(arm, 16, TORSO_AIM, R_AIM,    L_AIM)
    export_anim(arm, "FirePirate_PistolShoot", "ANIM_FirePirate_PistolShoot.fbx", 16)


if __name__ == "__main__":
    build_block_guard()
    build_pistol_aim()
    build_pistol_shoot()
    print("Grounded BlockGuard, PistolAim & PistolShoot exported cleanly (feet at Y=+6.2)!")
