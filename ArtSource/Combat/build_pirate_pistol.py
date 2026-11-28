import bpy
import bmesh
import math
import os

OUT_DIR = "/home/bonnycr/Proyectos/ProyectoGame/PiratesLegends/Assets/_PirateLegends/Art/Characters/SharedCombat/Models"
os.makedirs(OUT_DIR, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def get_mat(name, base_color, metallic=0.0, roughness=0.5, emission=None, emission_strength=0.0):
    m = bpy.data.materials.get(name)
    if m:
        return m
    m = bpy.data.materials.new(name=name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (*base_color, 1.0)
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = roughness
        if emission and emission_strength > 0.0:
            bsdf.inputs["Emission Color"].default_value = (*emission, 1.0)
            bsdf.inputs["Emission Strength"].default_value = emission_strength
    return m


def add_box(parts, name, size, loc, rot=(0, 0, 0), mat=None):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    if mat:
        o.data.materials.append(mat)
    parts.append(o)
    return o


def add_cyl(parts, name, r1, r2, depth, loc, rot=(0, 0, 0), segs=12, mat=None):
    bpy.ops.mesh.primitive_cone_add(vertices=segs, radius1=r1, radius2=r2, depth=depth, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    if mat:
        o.data.materials.append(mat)
    parts.append(o)
    return o


def add_sphere(parts, name, r, loc, scale=(1, 1, 1), mat=None):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=14, ring_count=10, radius=r, location=loc)
    o = bpy.context.active_object
    o.name = name
    o.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    if mat:
        o.data.materials.append(mat)
    parts.append(o)
    return o


def export_parts(parts, filename):
    bpy.ops.object.select_all(action="DESELECT")
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    if len(parts) > 1:
        bpy.ops.object.join()
    obj = bpy.context.active_object
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    out_path = os.path.join(OUT_DIR, filename)
    bpy.ops.export_scene.fbx(
        filepath=out_path,
        use_selection=True,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        use_space_transform=True,
        bake_space_transform=True,
        axis_forward="-Z",
        axis_up="Y",
        mesh_smooth_type="FACE",
        add_leaf_bones=False,
    )
    print(f"Exported {filename} ({len(obj.data.polygons)} faces)")


# ==================== 1. SHARED PIRATE FLINTLOCK PISTOL ====================
# Grip centered at (0,0,0); Barrel extends along -Y in Blender (-> +Z in Unity!), Top along +Z (-> +Y in Unity!)
def build_pirate_pistol():
    clear_scene()
    m_wood  = get_mat("WP_PistolWood",  (0.28, 0.14, 0.07), 0.0, 0.65)
    m_iron  = get_mat("WP_PistolIron",  (0.16, 0.17, 0.20), 0.88, 0.30)
    m_brass = get_mat("WP_PistolBrass", (0.82, 0.60, 0.22), 0.90, 0.24)

    P = []
    # Curved wooden pirate pistol grip + heavy brass pommel butt-cap (extending backward along +Y and down along -Z)
    add_cyl(P, "GripUpper", 0.022, 0.026, 0.11, (0, 0.02, 0.01), (-0.38, 0, 0), segs=10, mat=m_wood)
    add_cyl(P, "GripLower", 0.028, 0.022, 0.10, (0, 0.065, -0.075), (-0.62, 0, 0), segs=10, mat=m_wood)
    add_sphere(P, "ButtCap", 0.032, (0, 0.095, -0.12), scale=(0.9, 1.15, 1.0), mat=m_brass)

    # Wooden stock body running forward under barrel (along -Y -> Unity +Z)
    add_box(P, "StockBody", (0.042, 0.26, 0.044), (0, -0.11, 0.055), mat=m_wood)
    add_box(P, "StockFore", (0.036, 0.18, 0.034), (0, -0.26, 0.058), mat=m_wood)
    # Ramrod tucked under barrel
    add_cyl(P, "Ramrod", 0.006, 0.006, 0.26, (0, -0.24, 0.038), (math.pi * 0.5, 0, 0), segs=8, mat=m_brass)

    # Octagonal dark-iron pirate barrel + flared muzzle ring (pointing along -Y -> Unity +Z!)
    add_cyl(P, "BarrelRear",  0.019, 0.022, 0.16, (0, -0.08, 0.088), (math.pi * 0.5, 0, 0), segs=8, mat=m_iron)
    add_cyl(P, "BarrelFront", 0.020, 0.019, 0.24, (0, -0.26, 0.088), (math.pi * 0.5, 0, 0), segs=8, mat=m_iron)
    add_cyl(P, "MuzzleFlare", 0.028, 0.022, 0.045, (0, -0.39, 0.088), (math.pi * 0.5, 0, 0), segs=12, mat=m_brass)
    # Brass barrel bands + front iron sight
    add_cyl(P, "Band1", 0.024, 0.024, 0.022, (0, -0.16, 0.082), (math.pi * 0.5, 0, 0), segs=10, mat=m_brass)
    add_cyl(P, "Band2", 0.022, 0.022, 0.020, (0, -0.31, 0.082), (math.pi * 0.5, 0, 0), segs=10, mat=m_brass)
    add_box(P, "FrontSight", (0.006, 0.014, 0.014), (0, -0.38, 0.116), mat=m_brass)

    # Ornate brass trigger guard & iron trigger
    add_box(P, "TriggerGuardB", (0.014, 0.095, 0.008), (0, -0.065, 0.002), mat=m_brass)
    add_box(P, "TriggerGuardF", (0.014, 0.008, 0.040), (0, -0.112, 0.020), mat=m_brass)
    add_box(P, "Trigger",       (0.007, 0.009, 0.032), (0, -0.062, 0.024), (0.25, 0, 0), mat=m_iron)

    # Flintlock side plate, cocked hammer & frizzen pan
    add_box(P, "LockPlate", (0.010, 0.11, 0.032), (0.024, -0.065, 0.068), mat=m_brass)
    add_box(P, "HammerArm", (0.010, 0.016, 0.055), (0.030, -0.045, 0.105), (0.42, 0, 0), mat=m_iron)
    add_box(P, "Frizzen",   (0.012, 0.018, 0.036), (0.028, -0.105, 0.096), (-0.18, 0, 0), mat=m_iron)

    export_parts(P, "WP_PirateFlintlockPistol.fbx")


# ==================== 2. ELEMENTAL BULLET BOLT MESH (REUSABLE FOR FIRE/WIND/ICE!) ====================
def build_elemental_bullet():
    clear_scene()
    m_core = get_mat("VFX_BulletCore", (1.0, 0.65, 0.12), 0.0, 0.1, (1.0, 0.55, 0.08), 8.0)
    me = bpy.data.meshes.new("ElementalBullet")
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.verify()
    rings = 10
    segs = 12
    grid = []
    for r in range(rings + 1):
        t = r / float(rings)  # 0 = nose (+Y), 1 = tapered tail (-Y)
        y = 0.22 - t * 0.72
        rad = math.sin(min(1.0, t * 1.35) * math.pi * 0.5) * (1.0 - t) ** 0.55 * 0.13
        rad = max(0.004, rad)
        row = []
        for s in range(segs):
            a = s * math.pi * 2 / segs
            row.append(bm.verts.new((math.cos(a) * rad, y, math.sin(a) * rad)))
        grid.append(row)
    for r in range(rings):
        v0, v1 = r / float(rings), (r + 1) / float(rings)
        for s in range(segs):
            sn = (s + 1) % segs
            u0, u1 = s / float(segs), (s + 1) / float(segs)
            f = bm.faces.new((grid[r][s], grid[r][sn], grid[r + 1][sn], grid[r + 1][s]))
            f.loops[0][uv_layer].uv = (u0, v0)
            f.loops[1][uv_layer].uv = (u1, v0)
            f.loops[2][uv_layer].uv = (u1, v1)
            f.loops[3][uv_layer].uv = (u0, v1)
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new("ElementalBullet", me)
    bpy.context.collection.objects.link(o)
    o.data.materials.append(m_core)
    export_parts([o], "VFX_ElementalBullet.fbx")


if __name__ == "__main__":
    build_pirate_pistol()
    build_elemental_bullet()
    print("Shared Pirate Flintlock Pistol & Elemental Bullet exported successfully!")
