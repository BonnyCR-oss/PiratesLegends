import bpy
import math
import os
from mathutils import Euler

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


def rotate_bone_armature_space(arm, bone_name, rx_deg, ry_deg, rz_deg):
    pb = arm.pose.bones.get(bone_name)
    if not pb:
        return
    rest_rot = pb.bone.matrix_local.to_3x3()
    world_delta = Euler((math.radians(rx_deg), math.radians(ry_deg), math.radians(rz_deg)), "YXZ").to_matrix()
    local_delta = rest_rot.inverted() @ world_delta @ rest_rot
    pb.rotation_mode = "QUATERNION"
    pb.rotation_quaternion = local_delta.to_quaternion()


def blend_poses(a, b, t):
    keys = set(a.keys()) | set(b.keys())
    out = {}
    for k in keys:
        va = a.get(k, (0.0, 0.0, 0.0))
        vb = b.get(k, (0.0, 0.0, 0.0))
        out[k] = (
            va[0] + (vb[0] - va[0]) * t,
            va[1] + (vb[1] - va[1]) * t,
            va[2] + (vb[2] - va[2]) * t,
        )
    return out


def set_keyframe(arm, frame, pose_dict):
    bpy.context.scene.frame_set(frame)
    reset_pose(arm)
    hips = arm.pose.bones.get("mixamorig:Hips")
    if hips:
        hips.location = (0.0, 0.0, 0.0)
        hips.keyframe_insert(data_path="location", frame=frame)
    for bname, (rx, ry, rz) in pose_dict.items():
        rotate_bone_armature_space(arm, bname, rx, ry, rz)
    for pb in arm.pose.bones:
        if any(k in pb.name for k in ["Hips", "Spine", "Neck", "Head", "Shoulder", "Arm", "ForeArm", "Hand", "UpLeg", "Leg", "Foot"]):
            pb.keyframe_insert(data_path="rotation_quaternion", frame=frame)


def export_anim(arm, action_name, out_filename, frame_end):
    scene = bpy.context.scene
    scene.render.fps = 30
    scene.frame_start = 1
    scene.frame_end = frame_end
    if arm.animation_data and arm.animation_data.action:
        arm.animation_data.action.name = action_name
    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    out_path = os.path.join(OUT_DIR, out_filename)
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
    print(f"Exported FLUID {out_filename} ({frame_end} frames @ 30fps)")


# Natural, relaxed pirate dual-saber stance (graceful, not stiff!)
GUARD = {
    "mixamorig:Hips":          (4, 14, 0),
    "mixamorig:Spine":         (6, 0, 0),
    "mixamorig:Spine1":        (4, -5, 0),
    "mixamorig:Spine2":        (3, -6, 0),
    "mixamorig:Neck":          (-4, -3, 0),
    "mixamorig:Head":          (-5, 0, 0),
    "mixamorig:RightShoulder": (0, -6, 6),
    "mixamorig:RightArm":      (-18, -20, 32),
    "mixamorig:RightForeArm":  (-54, 18, 0),
    "mixamorig:RightHand":     (10, 0, 8),
    "mixamorig:LeftShoulder":  (0, 6, -6),
    "mixamorig:LeftArm":       (-16, 24, -36),
    "mixamorig:LeftForeArm":   (-58, -14, 0),
    "mixamorig:LeftHand":      (8, 0, -8),
    "mixamorig:LeftUpLeg":     (-14, 10, -6),
    "mixamorig:LeftLeg":       (18, 0, 0),
    "mixamorig:RightUpLeg":    (10, -12, 6),
    "mixamorig:RightLeg":      (12, 0, 0),
}


# ==================== 1. FLUID BASIC ATTACK 1 (32 frames @ 30fps = 1.07s, smooth organic arc!) ====================
def build_basic_1():
    arm = load_rig()
    # Smooth overlapping action: Hips & legs coil first -> shoulder/arm trails -> fluid sweeping diagonal cleave -> gentle recovery
    windup = dict(GUARD)
    windup.update({
        "mixamorig:Hips":          (6, -34, -4),
        "mixamorig:Spine":         (4, -18, -4),
        "mixamorig:Spine1":        (2, -18, -3),
        "mixamorig:Spine2":        (-2, -16, 0),
        "mixamorig:Neck":          (-2, 32, 0),
        "mixamorig:Head":          (0, 42, 4),
        "mixamorig:RightShoulder": (-10, -24, -22),
        "mixamorig:RightArm":      (-56, -48, -42),
        "mixamorig:RightForeArm":  (-68, 16, 0),
        "mixamorig:RightHand":     (-22, -14, 0),
        "mixamorig:LeftArm":       (-34, 44, -22),
        "mixamorig:LeftForeArm":   (-46, -18, 0),
        "mixamorig:RightUpLeg":    (18, -16, 10),
        "mixamorig:RightLeg":      (22, 0, 0),
    })
    # Hip leads forward while arm is still drawing back (true organic kinetic overlap!)
    hip_lead = blend_poses(windup, GUARD, 0.35)
    hip_lead.update({
        "mixamorig:Hips":          (10, 12, 3),
        "mixamorig:Spine":         (10, 6, 4),
        "mixamorig:RightArm":      (-64, -28, -16),  # Arm trailing behind hips!
        "mixamorig:RightForeArm":  (-48, 14, 0),
        "mixamorig:LeftUpLeg":     (-24, 12, -8),
        "mixamorig:LeftLeg":       (26, 0, 0),
    })
    # Sweeping arc apex right in front of chest
    arc_mid = dict(GUARD)
    arc_mid.update({
        "mixamorig:Hips":          (12, 30, 5),
        "mixamorig:Spine":         (12, 18, 5),
        "mixamorig:Spine1":        (10, 16, 4),
        "mixamorig:Spine2":        (8, 12, 3),
        "mixamorig:Head":          (-12, -38, 0),
        "mixamorig:RightShoulder": (12, 22, 10),
        "mixamorig:RightArm":      (-62, 38, 28),
        "mixamorig:RightForeArm":  (-18, 16, 0),
        "mixamorig:RightHand":     (22, 14, 14),
        "mixamorig:LeftArm":       (14, -24, -46),
        "mixamorig:LeftForeArm":   (-42, 0, 0),
        "mixamorig:LeftUpLeg":     (-28, 14, -8),
        "mixamorig:LeftLeg":       (30, 0, 0),
    })
    # Graceful full follow-through across left hip
    follow = dict(arc_mid)
    follow.update({
        "mixamorig:Hips":          (12, 42, 6),
        "mixamorig:Spine":         (12, 20, 6),
        "mixamorig:Spine1":        (10, 20, 5),
        "mixamorig:Spine2":        (8, 18, 4),
        "mixamorig:Head":          (-12, -48, -4),
        "mixamorig:RightShoulder": (14, 28, 16),
        "mixamorig:RightArm":      (-16, 76, 56),
        "mixamorig:RightForeArm":  (-22, 22, 0),
        "mixamorig:RightHand":     (32, 18, 18),
        "mixamorig:LeftArm":       (26, -42, -52),
        "mixamorig:LeftForeArm":   (-28, 0, 0),
    })
    settle = blend_poses(follow, GUARD, 0.35)

    set_keyframe(arm, 1,  GUARD)
    set_keyframe(arm, 7,  windup)
    set_keyframe(arm, 11, hip_lead)
    set_keyframe(arm, 15, arc_mid)
    set_keyframe(arm, 20, follow)
    set_keyframe(arm, 25, settle)
    set_keyframe(arm, 32, GUARD)
    export_anim(arm, "FirePirate_Basic1", "ANIM_FirePirate_Basic1.fbx", 32)


# ==================== 2. FLUID BASIC ATTACK 2 (32 frames @ 30fps, sweeping rising left slash!) ====================
def build_basic_2():
    arm = load_rig()
    windup = dict(GUARD)
    windup.update({
        "mixamorig:Hips":          (10, 38, 6),
        "mixamorig:Spine":         (10, 18, 6),
        "mixamorig:Spine1":        (8, 18, 4),
        "mixamorig:Spine2":        (6, 16, 4),
        "mixamorig:Head":          (-12, -46, -4),
        "mixamorig:LeftShoulder":  (8, 24, 12),
        "mixamorig:LeftArm":       (20, 52, -52),
        "mixamorig:LeftForeArm":   (-42, -16, 0),
        "mixamorig:LeftHand":      (-20, 12, 0),
        "mixamorig:RightArm":      (-18, 56, 46),
        "mixamorig:RightForeArm":  (-52, 20, 0),
        "mixamorig:LeftUpLeg":     (18, 16, -8),
        "mixamorig:LeftLeg":       (22, 0, 0),
    })
    hip_lead = blend_poses(windup, GUARD, 0.35)
    hip_lead.update({
        "mixamorig:Hips":          (6, -14, -3),
        "mixamorig:Spine":         (4, -8, -4),
        "mixamorig:LeftArm":       (6, 26, -34),
        "mixamorig:RightUpLeg":    (-24, -12, 8),
        "mixamorig:RightLeg":      (26, 0, 0),
    })
    arc_mid = dict(GUARD)
    arc_mid.update({
        "mixamorig:Hips":          (2, -34, -5),
        "mixamorig:Spine":         (0, -18, -5),
        "mixamorig:Spine1":        (-2, -16, -4),
        "mixamorig:Head":          (-2, 40, 0),
        "mixamorig:LeftShoulder":  (-10, -24, -14),
        "mixamorig:LeftArm":       (-56, -42, -20),
        "mixamorig:LeftForeArm":   (-18, -16, 0),
        "mixamorig:LeftHand":      (22, -14, -14),
        "mixamorig:RightArm":      (16, 32, 48),
        "mixamorig:RightForeArm":  (-38, 0, 0),
        "mixamorig:RightUpLeg":    (-28, -14, 8),
        "mixamorig:RightLeg":      (30, 0, 0),
    })
    follow = dict(arc_mid)
    follow.update({
        "mixamorig:Hips":          (-2, -44, -6),
        "mixamorig:Spine":         (-4, -20, -6),
        "mixamorig:Spine1":        (-4, -20, -5),
        "mixamorig:Head":          (6, 50, 4),
        "mixamorig:LeftShoulder":  (-16, -30, -22),
        "mixamorig:LeftArm":       (-74, -72, -14),
        "mixamorig:LeftForeArm":   (-22, -18, 0),
        "mixamorig:LeftHand":      (28, -18, -16),
        "mixamorig:RightArm":      (28, 46, 54),
        "mixamorig:RightForeArm":  (-26, 0, 0),
    })
    settle = blend_poses(follow, GUARD, 0.35)

    set_keyframe(arm, 1,  GUARD)
    set_keyframe(arm, 7,  windup)
    set_keyframe(arm, 11, hip_lead)
    set_keyframe(arm, 15, arc_mid)
    set_keyframe(arm, 20, follow)
    set_keyframe(arm, 25, settle)
    set_keyframe(arm, 32, GUARD)
    export_anim(arm, "FirePirate_Basic2", "ANIM_FirePirate_Basic2.fbx", 32)


# ==================== 3. FLUID BASIC ATTACK 3 (38 frames @ 30fps, sweeping X-Finisher!) ====================
def build_basic_3():
    arm = load_rig()
    charge = dict(GUARD)
    charge.update({
        "mixamorig:Hips":          (-4, 0, 0),
        "mixamorig:Spine":         (-6, 0, 0),
        "mixamorig:Spine1":        (-6, 0, 0),
        "mixamorig:Spine2":        (-4, 0, 0),
        "mixamorig:Head":          (10, 0, 0),
        "mixamorig:RightShoulder": (8, 24, 10),
        "mixamorig:RightArm":      (-38, 54, 36),
        "mixamorig:RightForeArm":  (-68, 22, 0),
        "mixamorig:LeftShoulder":  (8, -24, -10),
        "mixamorig:LeftArm":       (-38, -54, -36),
        "mixamorig:LeftForeArm":   (-68, -22, 0),
        "mixamorig:LeftUpLeg":     (-22, 12, -10),
        "mixamorig:LeftLeg":       (28, 0, 0),
        "mixamorig:RightUpLeg":    (-18, -12, 10),
        "mixamorig:RightLeg":      (24, 0, 0),
    })
    thrust = dict(GUARD)
    thrust.update({
        "mixamorig:Hips":          (14, 0, 0),
        "mixamorig:Spine":         (14, 0, 0),
        "mixamorig:Spine1":        (12, 0, 0),
        "mixamorig:Spine2":        (10, 0, 0),
        "mixamorig:Head":          (-18, 0, 0),
        "mixamorig:RightShoulder": (12, 16, 0),
        "mixamorig:RightArm":      (-64, 24, 14),
        "mixamorig:RightForeArm":  (-16, 12, 0),
        "mixamorig:RightHand":     (26, 10, 14),
        "mixamorig:LeftShoulder":  (12, -16, 0),
        "mixamorig:LeftArm":       (-64, -24, -14),
        "mixamorig:LeftForeArm":   (-16, -12, 0),
        "mixamorig:LeftHand":      (26, -10, -14),
        "mixamorig:LeftUpLeg":     (-32, 10, -8),
        "mixamorig:LeftLeg":       (34, 0, 0),
        "mixamorig:RightUpLeg":    (28, -10, 8),
        "mixamorig:RightLeg":      (12, 0, 0),
    })
    cleave_wide = dict(thrust)
    cleave_wide.update({
        "mixamorig:Hips":          (8, 0, 0),
        "mixamorig:Spine":         (6, 0, 0),
        "mixamorig:Spine1":        (4, 0, 0),
        "mixamorig:Head":          (-12, 0, 0),
        "mixamorig:RightShoulder": (-8, -28, -12),
        "mixamorig:RightArm":      (16, -64, 44),
        "mixamorig:RightForeArm":  (-16, 0, 0),
        "mixamorig:RightHand":     (20, -14, 0),
        "mixamorig:LeftShoulder":  (-8, 28, 12),
        "mixamorig:LeftArm":       (16, 64, -44),
        "mixamorig:LeftForeArm":   (-16, 0, 0),
        "mixamorig:LeftHand":      (20, 14, 0),
    })
    settle = blend_poses(cleave_wide, GUARD, 0.40)

    set_keyframe(arm, 1,  GUARD)
    set_keyframe(arm, 9,  charge)
    set_keyframe(arm, 15, thrust)
    set_keyframe(arm, 22, cleave_wide)
    set_keyframe(arm, 29, settle)
    set_keyframe(arm, 38, GUARD)
    export_anim(arm, "FirePirate_Basic3", "ANIM_FirePirate_Basic3.fbx", 38)


# ==================== 4. DEFENSIVE BLOCK / GUARD (30 frames @ 30fps, looping) ====================
def build_block_guard():
    arm = load_rig()
    block_a = {
        "mixamorig:Hips":          (10, 22, 0),
        "mixamorig:Spine":         (10, 6, 0),
        "mixamorig:Spine1":        (8, -10, 0),
        "mixamorig:Spine2":        (6, -12, 0),
        "mixamorig:Neck":          (-8, -4, 0),
        "mixamorig:Head":          (-10, -4, 0),
        "mixamorig:RightShoulder": (12, 26, 10),
        "mixamorig:RightArm":      (-56, 52, 34),
        "mixamorig:RightForeArm":  (-88, 28, 0),
        "mixamorig:RightHand":     (18, -16, 26),
        "mixamorig:LeftShoulder":  (12, -26, -10),
        "mixamorig:LeftArm":       (-54, -50, -34),
        "mixamorig:LeftForeArm":   (-86, -28, 0),
        "mixamorig:LeftHand":      (18, 16, -26),
        "mixamorig:LeftUpLeg":     (-24, 16, -10),
        "mixamorig:LeftLeg":       (28, 0, 0),
        "mixamorig:RightUpLeg":    (18, -18, 12),
        "mixamorig:RightLeg":      (22, 0, 0),
    }
    block_b = dict(block_a)
    block_b.update({
        "mixamorig:Spine1":        (10, -10, 0),
        "mixamorig:Spine2":        (8, -12, 0),
        "mixamorig:RightArm":      (-58, 53, 35),
        "mixamorig:LeftArm":       (-56, -51, -35),
    })

    set_keyframe(arm, 1,  block_a)
    set_keyframe(arm, 16, block_b)
    set_keyframe(arm, 30, block_a)
    export_anim(arm, "FirePirate_Block", "ANIM_FirePirate_Block.fbx", 30)


if __name__ == "__main__":
    build_basic_1()
    build_basic_2()
    build_basic_3()
    build_block_guard()
    print("ALL 4 FLUID FirePirate animations exported successfully!")
