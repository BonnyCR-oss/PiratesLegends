import os
import math
import bpy
import bmesh

BASE_DIR = "/home/bonnycr/Proyectos/ProyectoGame/PiratesLegends"
BOW_FBX  = os.path.join(BASE_DIR, "Assets/_PirateLegends/Frostbound/Models/IceBow.fbx")
ARR_FBX  = os.path.join(BASE_DIR, "Assets/_PirateLegends/Frostbound/Models/IceArrow.fbx")


def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_mats():
    def m(name, col):
        mat = bpy.data.materials.new(name=name)
        mat.diffuse_color = col
        return mat
    return (
        m("Hielo | azul profundo",   (0.08, 0.34, 0.68, 1.0)),
        m("Hielo | caras turquesa",  (0.26, 0.78, 0.96, 1.0)),
        m("Hielo | aristas blancas", (0.86, 0.96, 1.00, 1.0)),
        m("Magia | nucleo cian",     (0.35, 0.98, 1.00, 1.0)),
    )


def add_faceted_tube(bm, pts_radii, sides=6, mat_idx=1):
    rings = []
    for i, (p, rx, ry) in enumerate(pts_radii):
        # Tangent along curve
        p_prev = pts_radii[max(0, i - 1)][0]
        p_next = pts_radii[min(len(pts_radii) - 1, i + 1)][0]
        tz = (p_next[2] - p_prev[2])
        ty = (p_next[1] - p_prev[1])
        length = max(1e-5, math.hypot(ty, tz))
        ny, nz = tz / length, -ty / length  # perpendicular in YZ plane
        ring = []
        for s in range(sides):
            a = s * (math.pi * 2.0 / sides)
            ca, sa = math.cos(a), math.sin(a)
            vx = p[0] + ca * rx
            vy = p[1] + sa * ry * ny
            vz = p[2] + sa * ry * nz
            ring.append(bm.verts.new((vx, vy, vz)))
        rings.append(ring)
    for k in range(len(rings) - 1):
        for s in range(sides):
            ns = (s + 1) % sides
            f = bm.faces.new((rings[k][s], rings[k][ns], rings[k + 1][ns], rings[k + 1][s]))
            f.material_index = mat_idx


def add_crystal_spike(bm, base, tip, r_base, sides=5, mat_idx=2):
    dx, dy, dz = tip[0] - base[0], tip[1] - base[1], tip[2] - base[2]
    L = max(1e-5, math.sqrt(dx * dx + dy * dy + dz * dz))
    ux, uy, uz = dx / L, dy / L, dz / L
    # Orthonormal basis
    ax, ay, az = (1, 0, 0) if abs(ux) < 0.8 else (0, 1, 0)
    bx = uy * az - uz * ay
    by = uz * ax - ux * az
    bz = ux * ay - uy * ax
    bl = max(1e-5, math.sqrt(bx * bx + by * by + bz * bz))
    bx, by, bz = bx / bl, by / bl, bz / bl
    cx = uy * bz - uz * by
    cy = uz * bx - ux * bz
    cz = ux * by - uy * bx

    v_tip = bm.verts.new(tip)
    v_bot = bm.verts.new(base)
    mid_p = (base[0] + dx * 0.22, base[1] + dy * 0.22, base[2] + dz * 0.22)
    ring = []
    for s in range(sides):
        a = s * (math.pi * 2.0 / sides)
        ca, sa = math.cos(a) * r_base, math.sin(a) * r_base
        ring.append(bm.verts.new((mid_p[0] + bx * ca + cx * sa, mid_p[1] + by * ca + cy * sa, mid_p[2] + bz * ca + cz * sa)))
    for s in range(sides):
        ns = (s + 1) % sides
        f1 = bm.faces.new((v_bot, ring[ns], ring[s]))
        f2 = bm.faces.new((ring[s], ring[ns], v_tip))
        f1.material_index = mat_idx
        f2.material_index = mat_idx


def build_royal_ice_bow():
    clear()
    m_deep, m_turq, m_white, m_glow = make_mats()
    mesh = bpy.data.meshes.new("RoyalGlacialGreatbow")
    obj  = bpy.data.objects.new("RoyalGlacialGreatbow", mesh)
    bpy.context.collection.objects.link(obj)
    for mat in (m_deep, m_turq, m_white, m_glow):
        obj.data.materials.append(mat)

    bm = bmesh.new()

    # 1. Sculpted ornate double-recurve crystalline limbs (1.96m tall along Z, belly forward toward -Y = Unity +Z!)
    limb_pts = []
    segs = 28
    for i in range(segs + 1):
        t = (i / segs) * 2.0 - 1.0  # -1..+1
        at = abs(t)
        z = t * 0.96
        # Classic heroic recurve silhouette: bows forward (-Y) at mid-limbs, hooks forward at tips
        y = -0.30 * math.sin(at * math.pi * 0.85) + 0.14 * (at ** 3) - 0.06
        if at < 0.14:
            rx, ry = 0.042, 0.052  # sculpted grip riser
        else:
            rx = 0.068 * (1.0 - at * 0.65) + 0.012
            ry = 0.095 * (1.0 - at * 0.62) + 0.015
        limb_pts.append(((0.0, y, z), rx, ry))
    add_faceted_tube(bm, limb_pts, sides=6, mat_idx=1)

    # 2. Glowing HDR cyan magic core veins running along both sides of the limbs!
    for side in (-1.0, 1.0):
        vein_pts = []
        for i in range(segs + 1):
            t = (i / segs) * 2.0 - 1.0
            at = abs(t)
            z = t * 0.92
            y = -0.30 * math.sin(at * math.pi * 0.85) + 0.14 * (at ** 3) - 0.08
            x = side * (0.045 * (1.0 - at * 0.55) + 0.014)
            vein_pts.append(((x, y, z), 0.014, 0.018))
        add_faceted_tube(bm, vein_pts, sides=5, mat_idx=3)

    # 3. Royal Winged Glacial Hand-Guard / Shield Crest at the center riser!
    for sz in (-1.0, 1.0):
        # Swept forward crystal wings protecting the archer's hand
        add_crystal_spike(bm, (0.0, -0.05, sz * 0.08), ( 0.14, -0.34, sz * 0.30), 0.068, 5, mat_idx=0)
        add_crystal_spike(bm, (0.0, -0.05, sz * 0.08), (-0.14, -0.34, sz * 0.30), 0.068, 5, mat_idx=0)
        add_crystal_spike(bm, (0.0, -0.08, sz * 0.14), ( 0.00, -0.42, sz * 0.24), 0.055, 6, mat_idx=3)

        # Swept jagged ice-blade fins along upper & lower limbs!
        for k, (zt, yt, blade_len) in enumerate([
            (0.32, -0.24, 0.28), (0.48, -0.29, 0.32), (0.64, -0.28, 0.30), (0.80, -0.20, 0.26)
        ]):
            add_crystal_spike(bm, (0.0, yt, sz * zt), (0.0, yt - blade_len, sz * (zt + 0.12)), 0.048, 5, mat_idx=2 if k % 2 == 0 else 1)
            add_crystal_spike(bm, ( 0.05, yt + 0.02, sz * zt), ( 0.13, yt - blade_len * 0.65, sz * (zt + 0.08)), 0.028, 4, mat_idx=3)
            add_crystal_spike(bm, (-0.05, yt + 0.02, sz * zt), (-0.13, yt - blade_len * 0.65, sz * (zt + 0.08)), 0.028, 4, mat_idx=3)

        # Razor recurve crystal horn tips!
        add_crystal_spike(bm, (0.0, -0.06, sz * 0.90), (0.0, 0.10, sz * 1.12), 0.042, 6, mat_idx=2)
        add_crystal_spike(bm, (0.0, -0.10, sz * 0.88), (0.0, -0.26, sz * 1.04), 0.032, 5, mat_idx=3)

    # 4. Ornate grip rings
    for gr in (-0.09, -0.045, 0.0, 0.045, 0.09):
        add_faceted_tube(bm, [((0.0, -0.06, gr - 0.012), 0.054, 0.060), ((0.0, -0.06, gr + 0.012), 0.054, 0.060)], sides=8, mat_idx=2)

    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()

    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.export_scene.fbx(
        filepath=BOW_FBX, use_selection=True, object_types={'MESH'},
        apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
        use_space_transform=True, bake_space_transform=True,
        axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', add_leaf_bones=False
    )
    print("Exported Royal Glacial Greatbow:", BOW_FBX)


def build_royal_ice_arrow():
    clear()
    m_deep, m_turq, m_white, m_glow = make_mats()
    mesh = bpy.data.meshes.new("RoyalGlacialArrow")
    obj  = bpy.data.objects.new("RoyalGlacialArrow", mesh)
    bpy.context.collection.objects.link(obj)
    for mat in (m_deep, m_turq, m_white, m_glow):
        obj.data.materials.append(mat)

    bm = bmesh.new()

    # Shaft along -Y (Unity +Z forward!) from Y=0.0 (nock) to Y=-1.32 (spear tip)
    add_faceted_tube(bm, [
        ((0.0,  0.00, 0.0), 0.016, 0.016),
        ((0.0, -0.92, 0.0), 0.020, 0.020),
    ], sides=6, mat_idx=3)

    # Massive barbed diamond crystal spearhead!
    add_crystal_spike(bm, (0.0, -0.82, 0.0), (0.0, -1.36, 0.0), 0.095, 6, mat_idx=1)
    add_crystal_spike(bm, (0.0, -0.96, 0.0), ( 0.14, -0.78, 0.0), 0.036, 4, mat_idx=2)
    add_crystal_spike(bm, (0.0, -0.96, 0.0), (-0.14, -0.78, 0.0), 0.036, 4, mat_idx=2)
    add_crystal_spike(bm, (0.0, -0.96, 0.0), (0.0, -0.78,  0.14), 0.036, 4, mat_idx=2)
    add_crystal_spike(bm, (0.0, -0.96, 0.0), (0.0, -0.78, -0.14), 0.036, 4, mat_idx=2)

    # 3 sweeping crystalline frost-wing fletchings at the tail
    for i in range(3):
        a = i * (math.pi * 2.0 / 3.0)
        ca, sa = math.cos(a), math.sin(a)
        add_crystal_spike(bm, (0.0, -0.28, 0.0), (ca * 0.13, -0.02, sa * 0.13), 0.026, 4, mat_idx=2)

    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()

    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.export_scene.fbx(
        filepath=ARR_FBX, use_selection=True, object_types={'MESH'},
        apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
        use_space_transform=True, bake_space_transform=True,
        axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', add_leaf_bones=False
    )
    print("Exported Royal Glacial Great-Arrow:", ARR_FBX)


if __name__ == "__main__":
    build_royal_ice_bow()
    build_royal_ice_arrow()
