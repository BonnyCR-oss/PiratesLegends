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
    print(f"Exported {filename} ({frame_end} frames @ 30fps)")


# Heroic Pirate Over-The-Shoulder Aim Stance (sighting right down the flintlock barrel!)
AIM_BASE = {
    "mixamorig:Hips":          (6, 28, 0),
    "mixamorig:Spine":         (6, 10, 0),
    "mixamorig:Spine1":        (6, 8, 0),
    "mixamorig:Spine2":        (4, 6, 0),
    "mixamorig:Neck":          (-4, -22, 4),
    "mixamorig:Head":          (-4, -26, 6),      # Cheek slightly canted over right shoulder sighting barrel!
    # Right arm locked straight forward at eye/shoulder level aiming pistol!
    "mixamorig:RightShoulder": (4, 18, 0),
    "mixamorig:RightArm":      (-86, 46, 0),
    "mixamorig:RightForeArm":  (-6, 4, 0),
    "mixamorig:RightHand":     (6, 0, 0),
    # Left arm braced defensively at hip/midsection
    "mixamorig:LeftShoulder":  (2, -16, -6),
    "mixamorig:LeftArm":       (10, -20, -48),
    "mixamorig:LeftForeArm":   (-62, -14, 0),
    "mixamorig:LeftHand":      (0, 0, 0),
    # Grounded duelist footwork
    "mixamorig:RightUpLeg":    (-20, -14, 8),
    "mixamorig:RightLeg":      (22, 0, 0),
    "mixamorig:LeftUpLeg":     (14, 16, -8),
    "mixamorig:LeftLeg":       (18, 0, 0),
}


def build_pistol_aim():
    arm = load_rig()
    aim_breathe = dict(AIM_BASE)
    aim_breathe.update({
        "mixamorig:Spine2":   (6, 6, 0),
        "mixamorig:RightArm": (-87.5, 46, 0),
    })
    set_keyframe(arm, 1,  AIM_BASE)
    set_keyframe(arm, 16, aim_breathe)
    set_keyframe(arm, 30, AIM_BASE)
    export_anim(arm, "FirePirate_PistolAim", "ANIM_FirePirate_PistolAim.fbx", 30)


def build_pistol_shoot():
    arm = load_rig()
    # Frame 1-2: Locked on target -> Frame 5: Crisp Flintlock Blast Recoil -> Frame 11: Smooth dip -> Frame 18: Back on target!
    recoil_peak = dict(AIM_BASE)
    recoil_peak.update({
        "mixamorig:Spine1":        (-2, 14, -2),
        "mixamorig:Spine2":        (-6, 12, -2),
        "mixamorig:Head":          (-2, -30, 6),
        "mixamorig:RightShoulder": (-12, 4, -14),
        "mixamorig:RightArm":      (-114, 38, -8),   # Sharp upward kick from flintlock recoil!
        "mixamorig:RightForeArm":  (-36, 10, 0),
        "mixamorig:RightHand":     (-28, 0, 0),
        "mixamorig:LeftArm":       (18, -28, -54),
    })
    recover_dip = dict(AIM_BASE)
    recover_dip.update({
        "mixamorig:RightArm":      (-80, 48, 2),
        "mixamorig:RightForeArm":  (-12, 4, 0),
        "mixamorig:RightHand":     (10, 0, 0),
    })
    set_keyframe(arm, 1,  AIM_BASE)
    set_keyframe(arm, 2,  AIM_BASE)
    set_keyframe(arm, 5,  recoil_peak)
    set_keyframe(arm, 11, recover_dip)
    set_keyframe(arm, 18, AIM_BASE)
    export_anim(arm, "FirePirate_PistolShoot", "ANIM_FirePirate_PistolShoot.fbx", 18)


if __name__ == "__main__":
    build_pistol_aim()
    build_pistol_shoot()
    print("PistolAim & upgraded PistolShoot exported successfully!")
