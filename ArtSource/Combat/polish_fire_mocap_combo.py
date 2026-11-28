import bpy
import math
import os
from mathutils import Euler

SLASH_SRC = "/home/bonnycr/Proyectos/ProyectoGame/PiratesLegends/Assets/_PirateLegends/Art/Characters/Enemies/CorsarioEspadachin/Animations/Meshy_AI_model@Standing Melee AttackconEspada.fbx"
FINISHER_SRC = "/home/bonnycr/Proyectos/ProyectoGame/PiratesLegends/Assets/_PirateLegends/Art/Characters/FirePirate/Animations/hability1.fbx"
OUT_DIR = "/home/bonnycr/Proyectos/ProyectoGame/PiratesLegends/Assets/_PirateLegends/Art/Characters/FirePirate/Animations"


def add_armature_rot_delta(pb, rx_deg, ry_deg, rz_deg):
    """Layers an additive rotation in Armature space on top of the existing mocap pose!"""
    if not pb:
        return
    rest_rot = pb.bone.matrix_local.to_3x3()
    world_delta = Euler((math.radians(rx_deg), math.radians(ry_deg), math.radians(rz_deg)), "YXZ").to_matrix()
    local_delta = (rest_rot.inverted() @ world_delta @ rest_rot).to_quaternion()
    pb.rotation_mode = "QUATERNION"
    pb.rotation_quaternion = pb.rotation_quaternion @ local_delta


def bake_trimmed_inplace(src_fbx, out_name, f_start, f_end, action_label, boost_action=False):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=src_fbx)
    arm = [o for o in bpy.data.objects if o.type == "ARMATURE"][0]
    for obj in list(bpy.data.objects):
        if obj.type != "ARMATURE":
            bpy.data.objects.remove(obj, do_unlink=True)

    bpy.context.scene.frame_set(f_start)
    bpy.context.view_layer.update()
    hips = arm.pose.bones.get("mixamorig:Hips")
    base_loc = hips.location.copy() if hips else None

    span = max(1, f_end - f_start)
    for f in range(f_start, f_end + 1):
        bpy.context.scene.frame_set(f)
        bpy.context.view_layer.update()
        t = (f - f_start) / float(span)  # 0..1
        # Smooth action bell curve peaking during strike (t ~ 0.45)
        strike = math.sin(t * math.pi) ** 1.2
        wind_to_hit = math.sin((t - 0.15) * math.pi * 1.15) if t > 0.15 else -math.sin(t / 0.15 * math.pi * 0.5) * 0.6

        if boost_action:
            # Amplify full-body action: deeper leg lunge, torso whip, and dynamic off-hand saber sweep!
            add_armature_rot_delta(arm.pose.bones.get("mixamorig:Spine"),      10.0 * strike, 18.0 * wind_to_hit, 0.0)
            add_armature_rot_delta(arm.pose.bones.get("mixamorig:Spine1"),      8.0 * strike, 16.0 * wind_to_hit, 0.0)
            add_armature_rot_delta(arm.pose.bones.get("mixamorig:LeftArm"),    -22.0 * strike, -38.0 * wind_to_hit, -18.0 * strike)
            add_armature_rot_delta(arm.pose.bones.get("mixamorig:LeftForeArm"),-18.0 * strike,  0.0, 0.0)
            add_armature_rot_delta(arm.pose.bones.get("mixamorig:LeftUpLeg"),  -24.0 * strike,  8.0 * strike, -6.0 * strike)
            add_armature_rot_delta(arm.pose.bones.get("mixamorig:LeftLeg"),     28.0 * strike,  0.0, 0.0)
            add_armature_rot_delta(arm.pose.bones.get("mixamorig:RightUpLeg"),  18.0 * strike, -8.0 * strike,  6.0 * strike)
            add_armature_rot_delta(arm.pose.bones.get("mixamorig:RightLeg"),    12.0 * strike,  0.0, 0.0)
            for bname in ["mixamorig:Spine", "mixamorig:Spine1", "mixamorig:LeftArm", "mixamorig:LeftForeArm",
                          "mixamorig:LeftUpLeg", "mixamorig:LeftLeg", "mixamorig:RightUpLeg", "mixamorig:RightLeg"]:
                pb = arm.pose.bones.get(bname)
                if pb:
                    pb.keyframe_insert(data_path="rotation_quaternion", frame=f)

        if hips and base_loc is not None:
            hips.location.x = base_loc.x
            hips.location.z = base_loc.z
            hips.keyframe_insert(data_path="location", frame=f)

    scene = bpy.context.scene
    scene.render.fps = 30
    scene.frame_start = f_start
    scene.frame_end = f_end
    if arm.animation_data and arm.animation_data.action:
        arm.animation_data.action.name = action_label

    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    out_path = os.path.join(OUT_DIR, out_name)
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
    print(f"Baked action-boosted in-place mocap {out_name} (frames {f_start}..{f_end})")


if __name__ == "__main__":
    bake_trimmed_inplace(SLASH_SRC, "ANIM_FirePirate_Basic1.fbx", 10, 56, "FirePirate_Basic1", boost_action=True)
    bake_trimmed_inplace(SLASH_SRC, "ANIM_FirePirate_Basic2.fbx", 10, 56, "FirePirate_Basic2", boost_action=True)
    bake_trimmed_inplace(FINISHER_SRC, "ANIM_FirePirate_Basic3.fbx", 6, 54, "FirePirate_Basic3", boost_action=False)
    print("ALL 3 action-boosted zero-snap mocap basic attacks baked in Blender!")
