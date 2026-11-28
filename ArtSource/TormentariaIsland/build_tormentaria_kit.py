import bpy
import bmesh
import math
import os
import random

OUT_DIR = "/home/bonnycr/Proyectos/ProyectoGame/PiratesLegends/Assets/_PirateLegends/Art/Environment/TormentariaIsland/Models"
os.makedirs(OUT_DIR, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def get_mat(name, base_color, metallic=0.0, roughness=0.65, emission=None, emission_strength=0.0):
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


def make_materials():
    return {
        "stone": get_mat("TM_Stone", (0.28, 0.33, 0.38), 0.05, 0.65),
        "slate": get_mat("TM_Slate", (0.16, 0.21, 0.27), 0.08, 0.50),
        "timber": get_mat("TM_Timber", (0.22, 0.16, 0.12), 0.0, 0.65),
        "copper": get_mat("TM_Copper", (0.18, 0.45, 0.43), 0.65, 0.32),
        "brass": get_mat("TM_Brass", (0.76, 0.56, 0.24), 0.85, 0.25),
        "iron": get_mat("TM_Iron", (0.14, 0.16, 0.19), 0.78, 0.38),
        "window": get_mat("TM_WindowGlow", (0.95, 0.84, 0.52), 0.0, 0.12, (1.0, 0.82, 0.42), 3.4),
        "energy": get_mat("TM_StormEnergy", (0.45, 0.88, 1.0), 0.1, 0.10, (0.35, 0.85, 1.0), 6.0),
        "sail": get_mat("TM_SailCloth", (0.74, 0.77, 0.80), 0.0, 0.82),
        "banner": get_mat("TM_Banner", (0.12, 0.26, 0.46), 0.0, 0.78),
        "beam": get_mat("TM_BeamCone", (0.76, 0.94, 1.0), 0.0, 0.1, (0.75, 0.94, 1.0), 3.0),
    }


def apply_box_uv(obj, scale=0.28):
    me = obj.data
    bm = bmesh.new()
    bm.from_mesh(me)
    uv_layer = bm.loops.layers.uv.verify()
    for face in bm.faces:
        n = face.normal
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        for loop in face.loops:
            co = loop.vert.co
            if az >= ax and az >= ay:
                u, v = co.x * scale, co.y * scale
            elif ax >= ay:
                u, v = co.y * scale, co.z * scale
            else:
                u, v = co.x * scale, co.z * scale
            loop[uv_layer].uv = (u, v)
    bm.to_mesh(me)
    bm.free()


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


def add_cyl(parts, name, r1, r2, depth, loc, rot=(0, 0, 0), segs=16, mat=None):
    bpy.ops.mesh.primitive_cone_add(
        vertices=segs, radius1=r1, radius2=r2, depth=depth, location=loc, rotation=rot
    )
    o = bpy.context.active_object
    o.name = name
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    if mat:
        o.data.materials.append(mat)
    parts.append(o)
    return o


def add_sphere(parts, name, radius, loc, scale=(1, 1, 1), segs=18, rings=12, mat=None):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segs, ring_count=rings, radius=radius, location=loc)
    o = bpy.context.active_object
    o.name = name
    o.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    if mat:
        o.data.materials.append(mat)
    parts.append(o)
    return o


def add_torus(parts, name, major_r, minor_r, loc, rot=(0, 0, 0), maj_segs=28, min_segs=10, mat=None):
    bpy.ops.mesh.primitive_torus_add(
        major_radius=major_r, minor_radius=minor_r,
        major_segments=maj_segs, minor_segments=min_segs,
        location=loc, rotation=rot
    )
    o = bpy.context.active_object
    o.name = name
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    if mat:
        o.data.materials.append(mat)
    parts.append(o)
    return o


def add_gable_roof(parts, name, w, d, h, loc, mat=None, trim_mat=None):
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    hw, hd = w * 0.5, d * 0.5
    v0 = bm.verts.new((-hw, -hd, 0))
    v1 = bm.verts.new((hw, -hd, 0))
    v2 = bm.verts.new((hw, hd, 0))
    v3 = bm.verts.new((-hw, hd, 0))
    v4 = bm.verts.new((0, -hd, h))
    v5 = bm.verts.new((0, hd, h))
    bm.faces.new((v0, v1, v4))
    bm.faces.new((v2, v3, v5))
    bm.faces.new((v1, v2, v5, v4))
    bm.faces.new((v3, v0, v4, v5))
    bm.faces.new((v0, v3, v2, v1))
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    o.location = loc
    if mat:
        o.data.materials.append(mat)
    parts.append(o)
    # Detailed roof ridge beam + front/back fascia eaves
    if trim_mat:
        lx, ly, lz = loc
        add_box(parts, f"{name}_Ridge", (0.36, d + 0.5, 0.36), (lx, ly, lz + h + 0.08), mat=trim_mat)
        slope_len = math.hypot(hw, h) + 0.3
        slope_ang = math.atan2(h, hw)
        for sy in [-hd, hd]:
            add_box(parts, f"{name}_BargeL_{sy}", (slope_len, 0.26, 0.30), (lx - hw * 0.5, ly + sy, lz + h * 0.5), (0, -slope_ang, 0), mat=trim_mat)
            add_box(parts, f"{name}_BargeR_{sy}", (slope_len, 0.26, 0.30), (lx + hw * 0.5, ly + sy, lz + h * 0.5), (0, slope_ang, 0), mat=trim_mat)
    return o


def add_detailed_window(parts, name, loc, w, h, M, facing="Y-", rot_z=0.0):
    """Handcrafted recessed glowing window with timber frame, cross mullions, stone sill & lintel."""
    lx, ly, lz = loc
    # Local offset direction based on facing
    if facing == "Y-":
        rot = (0, 0, rot_z)
        add_box(parts, f"{name}_Glass", (w, 0.14, h), (lx, ly, lz), rot, mat=M["window"])
        # Stone sill & lintel
        add_box(parts, f"{name}_Sill", (w + 0.42, 0.38, 0.22), (lx, ly - 0.10, lz - h * 0.5 - 0.11), rot, mat=M["slate"])
        add_box(parts, f"{name}_Lintel", (w + 0.36, 0.32, 0.24), (lx, ly - 0.08, lz + h * 0.5 + 0.12), rot, mat=M["slate"])
        # Timber frame + mullions
        for sx in [-w * 0.5, w * 0.5]:
            add_box(parts, f"{name}_Jamb_{sx}", (0.14, 0.24, h + 0.1), (lx + sx, ly - 0.04, lz), rot, mat=M["timber"])
        add_box(parts, f"{name}_MulV", (0.10, 0.20, h), (lx, ly - 0.05, lz), rot, mat=M["iron"])
        add_box(parts, f"{name}_MulH", (w, 0.20, 0.10), (lx, ly - 0.05, lz + h * 0.1), rot, mat=M["iron"])
        # Storm shutters
        for side in [-1, 1]:
            add_box(parts, f"{name}_Shut_{side}", (w * 0.34, 0.10, h), (lx + side * (w * 0.68), ly - 0.08, lz), rot, mat=M["timber"])
    else:
        rot = (0, 0, rot_z)
        add_box(parts, f"{name}_Glass", (0.14, w, h), (lx, ly, lz), rot, mat=M["window"])
        add_box(parts, f"{name}_Sill", (0.38, w + 0.42, 0.22), (lx, ly, lz - h * 0.5 - 0.11), rot, mat=M["slate"])
        add_box(parts, f"{name}_Lintel", (0.32, w + 0.36, 0.24), (lx, ly, lz + h * 0.5 + 0.12), rot, mat=M["slate"])
        add_box(parts, f"{name}_MulV", (0.20, 0.10, h), (lx, ly, lz), rot, mat=M["iron"])
        add_box(parts, f"{name}_MulH", (0.20, w, 0.10), (lx, ly, lz + h * 0.1), rot, mat=M["iron"])


def add_detailed_door(parts, name, loc, w, h, M):
    lx, ly, lz = loc
    # Stone door surround + heavy oak planks + iron hinge straps + small threshold step
    add_box(parts, f"{name}_Step", (w + 0.8, 0.9, 0.28), (lx, ly - 0.35, lz - h * 0.5 + 0.12), mat=M["slate"])
    add_box(parts, f"{name}_SurroundL", (0.26, 0.36, h + 0.25), (lx - w * 0.5 - 0.13, ly - 0.04, lz), mat=M["slate"])
    add_box(parts, f"{name}_SurroundR", (0.26, 0.36, h + 0.25), (lx + w * 0.5 + 0.13, ly - 0.04, lz), mat=M["slate"])
    add_box(parts, f"{name}_Arch", (w + 0.52, 0.38, 0.32), (lx, ly - 0.05, lz + h * 0.5 + 0.16), mat=M["slate"])
    add_box(parts, f"{name}_Leaf", (w, 0.20, h), (lx, ly, lz), mat=M["timber"])
    for hz in [-0.32, 0.28]:
        add_box(parts, f"{name}_Hinge_{hz}", (w * 0.78, 0.24, 0.12), (lx, ly - 0.03, lz + h * hz), mat=M["iron"])
    add_sphere(parts, f"{name}_Ring", 0.12, (lx + w * 0.30, ly - 0.14, lz - 0.1), mat=M["brass"])


def add_corner_quoins(parts, name, w, d, h, z_base, M):
    """Alternating stone corner quoins for rich architectural silhouette."""
    steps = max(3, int(h / 0.85))
    dz = h / steps
    for sx in [-w * 0.5, w * 0.5]:
        for sy in [-d * 0.5, d * 0.5]:
            for i in range(steps):
                q_w = 0.58 if (i % 2 == 0) else 0.38
                q_d = 0.38 if (i % 2 == 0) else 0.58
                add_box(parts, f"{name}_Q_{sx}_{sy}_{i}", (q_w, q_d, dz * 0.86),
                        (sx * 0.99, sy * 0.99, z_base + (i + 0.5) * dz), mat=M["slate"])


def add_energy_conduit_lines(parts, name, w, d, z_eave, z_ridge, M, add_roof_rod=True):
    """Adds glowing storm-energy conduit lines along eaves, corners, roof ridge & rooftop lightning collector."""
    hw, hd = w * 0.5 + 0.14, d * 0.5 + 0.14
    # Horizontal glowing energy rails under roof eaves (front, back, left, right)
    add_box(parts, f"{name}_ELineF", (w + 0.3, 0.16, 0.16), (0, -hd, z_eave), mat=M["energy"])
    add_box(parts, f"{name}_ELineB", (w + 0.3, 0.16, 0.16), (0,  hd, z_eave), mat=M["energy"])
    add_box(parts, f"{name}_ELineL", (0.16, d + 0.3, 0.16), (-hw, 0, z_eave), mat=M["energy"])
    add_box(parts, f"{name}_ELineR", (0.16, d + 0.3, 0.16), ( hw, 0, z_eave), mat=M["energy"])
    # Vertical corner energy conduits from foundation up to eave
    for sx in [-hw, hw]:
        for sy in [-hd, hd]:
            add_box(parts, f"{name}_EVert_{sx}_{sy}", (0.16, 0.16, z_eave - 0.8), (sx, sy, (z_eave + 0.8) * 0.5), mat=M["energy"])
    # Glowing ridge conduit + rooftop lightning collector node
    add_box(parts, f"{name}_ERidge", (0.18, d + 0.4, 0.18), (0, 0, z_ridge + 0.24), mat=M["energy"])
    if add_roof_rod:
        add_cyl(parts, f"{name}_ERod", 0.10, 0.04, 2.4, (0, 0, z_ridge + 1.4), segs=6, mat=M["brass"])
        add_sphere(parts, f"{name}_ENode", 0.34, (0, 0, z_ridge + 2.65), mat=M["energy"])


def add_deep_foundation(parts, name, w, d, M, depth=8.0, cylindrical=False):
    """Adds an underground stone retaining skirt (z = -depth .. +0.6) so no building ever floats on sloped terrain."""
    h = depth + 0.6
    zc = -depth * 0.5 + 0.3
    if cylindrical:
        r = max(w, d) * 0.5
        add_cyl(parts, f"{name}_Skirt", r * 1.12, r * 1.01, h, (0, 0, zc), segs=16, mat=M["slate"])
    else:
        add_box(parts, f"{name}_Skirt", (w + 0.5, d + 0.5, h), (0, 0, zc), mat=M["slate"])


def join_and_export(parts, asset_name, uv_scale=0.25):
    bpy.ops.object.select_all(action="DESELECT")
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    if len(parts) > 1:
        bpy.ops.object.join()
    obj = bpy.context.active_object
    obj.name = asset_name
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    apply_box_uv(obj, scale=uv_scale)
    for poly in obj.data.polygons:
        poly.use_smooth = False

    out_path = os.path.join(OUT_DIR, f"TM_{asset_name}.fbx")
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
    print(f"Exported TM_{asset_name}.fbx ({len(obj.data.polygons)} faces)")


# ==================== 1. GRAND LIGHTHOUSE (HIGH DETAIL) ====================
def build_grand_lighthouse():
    clear_scene()
    M = make_materials()
    P = []
    add_deep_foundation(P, "Lh", 18.0, 18.0, M, depth=10.0, cylindrical=True)
    add_cyl(P, "SubBase", 9.0, 8.2, 2.5, (0, 0, 1.25), segs=12, mat=M["slate"])
    add_cyl(P, "Base", 8.0, 7.0, 5.5, (0, 0, 5.2), segs=12, mat=M["slate"])
    add_cyl(P, "BaseRim", 7.5, 7.3, 0.8, (0, 0, 8.2), segs=12, mat=M["stone"])
    add_cyl(P, "TowerLow", 6.2, 4.9, 13.5, (0, 0, 14.8), segs=20, mat=M["stone"])
    add_cyl(P, "TowerHigh", 4.9, 3.8, 12.5, (0, 0, 27.5), segs=20, mat=M["stone"])
    # Heavy stone buttresses + iron tension bands + recessed slit windows
    for z, r in [(12.0, 5.8), (19.5, 5.1), (26.5, 4.5), (32.0, 4.1)]:
        add_torus(P, f"Band_{z}", r, 0.24, (0, 0, z), mat=M["iron"])
    for i in range(6):
        ang = i * math.pi * 2 / 6
        add_box(P, f"Buttress_{i}", (1.3, 2.4, 14.0), (math.cos(ang) * 6.0, math.sin(ang) * 6.0, 8.0), (0, 0, ang), mat=M["slate"])
        add_box(P, f"Corbel_{i}", (0.8, 1.6, 1.8), (math.cos(ang) * 4.5, math.sin(ang) * 4.5, 33.2), (0, 0, ang), mat=M["slate"])
    for wz in [15.5, 22.5, 29.0]:
        add_detailed_window(P, f"TowerWin_{wz}", (0, -5.2 + (wz - 15.5) * 0.08, wz), 1.1, 2.2, M)
    # Gallery deck, ornate iron railing & brass weather vane
    add_cyl(P, "Gallery", 5.4, 5.6, 1.2, (0, 0, 34.0), segs=20, mat=M["slate"])
    for i in range(16):
        a = i * math.pi * 2 / 16
        add_cyl(P, f"Post_{i}", 0.11, 0.11, 1.5, (math.cos(a) * 5.2, math.sin(a) * 5.2, 35.3), segs=6, mat=M["iron"])
    add_torus(P, "RailTop", 5.2, 0.12, (0, 0, 36.0), mat=M["iron"])
    add_torus(P, "RailMid", 5.2, 0.08, (0, 0, 35.2), mat=M["iron"])
    # Lantern glass room + Fresnel brass cage
    add_cyl(P, "LanternBase", 3.6, 3.6, 1.4, (0, 0, 35.2), segs=16, mat=M["iron"])
    add_cyl(P, "LanternCore", 3.1, 3.1, 5.2, (0, 0, 38.2), segs=16, mat=M["energy"])
    for i in range(10):
        a = i * math.pi * 2 / 10
        add_box(P, f"Mullion_{i}", (0.24, 0.24, 5.4), (math.cos(a) * 3.35, math.sin(a) * 3.35, 38.2), (0, 0, a), mat=M["iron"])
    add_sphere(P, "Dome", 3.8, (0, 0, 40.8), scale=(1, 1, 0.85), mat=M["copper"])
    add_cyl(P, "Spire", 0.35, 0.05, 9.0, (0, 0, 47.6), segs=10, mat=M["brass"])
    for rz in [44.2, 46.5, 48.8]:
        add_torus(P, f"Coil_{rz}", 1.2 - (rz - 44.2) * 0.15, 0.12, (0, 0, rz), mat=M["energy"])
    # Detailed Keeper's Cottage attached to base
    add_box(P, "KeeperHouse", (7.6, 6.2, 5.2), (8.6, 0, 3.6), mat=M["stone"])
    add_corner_quoins(P, "KeeperQ", 7.6, 6.2, 5.2, 1.0, M)
    add_gable_roof(P, "KeeperRoof", 8.6, 7.0, 3.0, (8.6, 0, 6.2), mat=M["copper"], trim_mat=M["timber"])
    add_box(P, "KeeperChim", (1.1, 1.1, 3.6), (10.8, 1.6, 8.8), mat=M["slate"])
    add_detailed_door(P, "KeeperDoor", (8.6, -3.15, 2.5), 1.5, 2.6, M)
    add_detailed_window(P, "KeeperWin", (12.45, 0, 3.8), 1.6, 1.8, M, facing="X+")
    # Glowing vertical storm-energy conduits running up the lighthouse tower
    for i in range(4):
        a = i * math.pi * 0.5 + math.pi * 0.25
        add_box(P, f"LhELine_{i}", (0.24, 0.24, 26.0), (math.cos(a) * 5.2, math.sin(a) * 5.2, 21.0), (0, 0, a), mat=M["energy"])
    add_torus(P, "LhERing", 5.45, 0.16, (0, 0, 33.8), mat=M["energy"])
    join_and_export(P, "GrandLighthouse", uv_scale=0.18)


# ==================== 2. LIGHTHOUSE BEAM CONE ====================
def build_lighthouse_beam():
    clear_scene()
    M = make_materials()
    me = bpy.data.meshes.new("LighthouseBeam")
    bm = bmesh.new()
    segs = 28
    length = 155.0
    r0, r1 = 1.6, 26.0
    uv_layer = bm.loops.layers.uv.verify()
    ring0, ring1 = [], []
    for i in range(segs):
        a = i * math.pi * 2 / segs
        ring0.append(bm.verts.new((math.cos(a) * r0, 0.0, math.sin(a) * r0)))
        ring1.append(bm.verts.new((math.cos(a) * r1, length, math.sin(a) * r1)))
    for i in range(segs):
        j = (i + 1) % segs
        f = bm.faces.new((ring0[i], ring0[j], ring1[j], ring1[i]))
        u0, u1 = i / float(segs), (i + 1) / float(segs)
        f.loops[0][uv_layer].uv = (u0, 0.0)
        f.loops[1][uv_layer].uv = (u1, 0.0)
        f.loops[2][uv_layer].uv = (u1, 1.0)
        f.loops[3][uv_layer].uv = (u0, 1.0)
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new("LighthouseBeam", me)
    bpy.context.collection.objects.link(o)
    o.data.materials.append(M["beam"])
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(OUT_DIR, "TM_LighthouseBeam.fbx"),
        use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        use_space_transform=True, bake_space_transform=True, axis_forward="-Z", axis_up="Y",
        mesh_smooth_type="FACE", add_leaf_bones=False,
    )
    print("Exported TM_LighthouseBeam.fbx")


# ==================== 3. NAVIGATION WORKSHOP (GDD SHOP — HIGH DETAIL) ====================
def build_navigation_workshop():
    clear_scene()
    M = make_materials()
    P = []
    add_deep_foundation(P, "NavShop", 18.8, 15.0, M, depth=8.0)
    add_box(P, "Plinth", (18.6, 14.6, 1.5), (0, 0, 0.75), mat=M["slate"])
    add_box(P, "MainHall", (16.4, 11.8, 7.6), (0, 0, 5.2), mat=M["stone"])
    add_corner_quoins(P, "NavQ", 16.4, 11.8, 7.6, 1.4, M)
    add_box(P, "BeltCourse", (16.9, 12.3, 0.45), (0, 0, 5.2), mat=M["slate"])
    add_gable_roof(P, "HallRoof", 17.8, 13.0, 4.6, (0, 0, 9.0), mat=M["copper"], trim_mat=M["timber"])
    # Timber trusses & entrance portico
    for sx in [-7.8, -3.9, 3.9, 7.8]:
        for sy in [-6.0, 6.0]:
            add_box(P, f"Col_{sx}_{sy}", (0.55, 0.55, 7.8), (sx, sy, 5.2), mat=M["timber"])
    add_box(P, "PorchDeck", (10.6, 4.0, 0.6), (0, -7.8, 1.2), mat=M["timber"])
    add_box(P, "PorchRoof", (10.8, 4.2, 0.45), (0, -7.8, 5.4), (0.18, 0, 0), mat=M["copper"])
    for px in [-4.6, -1.7, 1.7, 4.6]:
        add_box(P, f"PorchPost_{px}", (0.36, 0.36, 4.2), (px, -9.2, 3.3), mat=M["timber"])
    add_detailed_door(P, "NavDoor", (0, -5.95, 3.1), 2.5, 3.4, M)
    for wx in [-5.4, 5.4]:
        add_detailed_window(P, f"NavWinF1_{wx}", (wx, -5.95, 3.4), 2.2, 2.0, M)
        add_detailed_window(P, f"NavWinF2_{wx}", (wx, -5.95, 7.0), 2.2, 1.8, M)
    # Astrolabe Observatory Dome + Brass Armillary
    add_cyl(P, "DomeBase", 4.5, 4.2, 3.4, (0, 0.5, 13.2), segs=18, mat=M["slate"])
    add_sphere(P, "AstrolabeDome", 4.2, (0, 0.5, 15.0), scale=(1, 1, 0.9), mat=M["copper"])
    for i in range(6):
        a = i * math.pi / 3
        add_torus(P, f"DomeRib_{i}", 4.25, 0.12, (0, 0.5, 15.0), (math.pi * 0.5, 0, a), mat=M["brass"])
    add_torus(P, "ArmRing1", 3.5, 0.16, (0, 0.5, 21.0), (0.55, 0.25, 0), mat=M["brass"])
    add_torus(P, "ArmRing2", 2.8, 0.14, (0, 0.5, 21.0), (-0.65, 0.4, 0.5), mat=M["brass"])
    add_sphere(P, "NavCore", 1.15, (0, 0.5, 21.0), mat=M["energy"])
    add_cyl(P, "NavNeedle", 0.22, 0.04, 5.8, (0, 0.5, 23.6), segs=8, mat=M["brass"])
    add_energy_conduit_lines(P, "NavShop", 16.4, 11.8, 8.9, 13.6, M, add_roof_rod=False)
    join_and_export(P, "NavigationWorkshop", uv_scale=0.22)


# ==================== 4. STORM OBSERVATORY (MONUMENTAL CATHEDRAL) ====================
def build_storm_observatory():
    clear_scene()
    M = make_materials()
    P = []
    add_deep_foundation(P, "Obs", 34.0, 34.0, M, depth=10.0, cylindrical=True)
    add_cyl(P, "Terrace1", 17.0, 16.2, 1.8, (0, 0, 0.9), segs=16, mat=M["slate"])
    add_cyl(P, "Terrace2", 14.8, 14.2, 1.6, (0, 0, 2.5), segs=16, mat=M["stone"])
    add_cyl(P, "Rotunda", 11.6, 11.1, 14.2, (0, 0, 10.3), segs=20, mat=M["stone"])
    add_torus(P, "RotundaCornice", 11.5, 0.45, (0, 0, 17.3), mat=M["slate"])
    for i in range(4):
        a = i * math.pi * 0.5
        add_box(P, f"Wing_{i}", (7.6, 8.6, 11.2), (math.cos(a) * 10.6, math.sin(a) * 10.6, 8.7), (0, 0, a), mat=M["stone"])
        add_box(P, f"WingWin_{i}", (0.4, 3.2, 6.2), (math.cos(a) * 14.5, math.sin(a) * 14.5, 9.2), (0, 0, a), mat=M["window"])
        add_box(P, f"WingRoof_{i}", (8.2, 9.2, 1.4), (math.cos(a) * 10.6, math.sin(a) * 10.6, 14.8), (0, 0, a), mat=M["copper"])
    for sx in [-8.6, 8.6]:
        add_cyl(P, f"BellTower_{sx}", 2.7, 2.2, 22.5, (sx, -11.2, 13.2), segs=10, mat=M["slate"])
        add_torus(P, f"BellBand_{sx}", 2.6, 0.22, (sx, -11.2, 16.0), mat=M["brass"])
        add_cyl(P, f"BellRoof_{sx}", 2.9, 0.2, 7.8, (sx, -11.2, 28.0), segs=10, mat=M["copper"])
        add_sphere(P, f"BellOrb_{sx}", 0.95, (sx, -11.2, 32.4), mat=M["energy"])
    add_cyl(P, "Drum", 9.8, 9.5, 4.6, (0, 0, 19.4), segs=20, mat=M["slate"])
    add_sphere(P, "GrandDome", 9.6, (0, 0, 22.2), scale=(1, 1, 0.88), mat=M["copper"])
    for i in range(8):
        a = i * math.pi / 4
        add_torus(P, f"DomeRib_{i}", 9.7, 0.24, (0, 0, 22.2), (math.pi * 0.5, 0, a), mat=M["brass"])
    add_cyl(P, "SpireShaft", 1.25, 0.16, 14.5, (0, 0, 36.2), segs=10, mat=M["iron"])
    for rz, rr in [(32.5, 3.1), (35.5, 2.4), (38.5, 1.7)]:
        add_torus(P, f"SpireCoil_{rz}", rr, 0.22, (0, 0, rz), mat=M["energy"])
    # Glowing energy belt & vertical ribs on the Observatory Rotunda
    add_torus(P, "ObsERing1", 11.65, 0.22, (0, 0, 17.6), mat=M["energy"])
    add_torus(P, "ObsERing2", 9.85, 0.20, (0, 0, 21.8), mat=M["energy"])
    join_and_export(P, "StormObservatory", uv_scale=0.16)


# ==================== 5. COLOSSAL STORM SPIRE CITADEL TOWER (SEAMLESS FOUNDATION!) ====================
def build_storm_spire_peak():
    clear_scene()
    M = make_materials()
    P = []
    # Deep underground retaining fortress skirt (extends from z=-28 up to z=+8) so it NEVER shows gaps on terrain!
    add_cyl(P, "DeepFoundation", 28.0, 22.0, 36.0, (0, 0, -10.0), segs=12, mat=M["slate"])
    add_cyl(P, "FortressPlinth", 23.0, 19.5, 10.0, (0, 0, 12.0), segs=12, mat=M["stone"])
    add_torus(P, "PlinthCornice", 20.0, 0.9, (0, 0, 17.0), mat=M["slate"])

    # 8 Heavy gothic flying buttresses anchoring the citadel into the mountain
    for i in range(8):
        a = i * math.pi * 2 / 8
        ca, sa = math.cos(a), math.sin(a)
        add_box(P, f"ButtressBase_{i}", (4.2, 10.0, 34.0), (ca * 17.5, sa * 17.5, 6.0), (0, 0, a), mat=M["slate"])
        add_box(P, f"ButtressMid_{i}", (3.0, 7.5, 28.0), (ca * 13.5, sa * 13.5, 32.0), (0, 0, a), mat=M["stone"])
        # Vertical glowing storm-energy conduit running up each buttress!
        add_box(P, f"ButtressEnergy_{i}", (0.75, 0.75, 52.0), (ca * 18.8, sa * 18.8, 28.0), (0, 0, a), mat=M["energy"])
        add_cyl(P, f"ButtressPinnacle_{i}", 1.8, 0.2, 9.0, (ca * 16.0, sa * 16.0, 48.0), segs=6, mat=M["copper"])
        add_sphere(P, f"ButtressOrb_{i}", 1.1, (ca * 16.0, sa * 16.0, 53.0), mat=M["energy"])

    # Tier 1 & Tier 2 Towering Storm Citadel Keep
    add_cyl(P, "TowerTier1", 15.5, 13.0, 34.0, (0, 0, 34.0), segs=12, mat=M["stone"])
    add_torus(P, "Tier1Rim", 13.8, 0.85, (0, 0, 51.0), mat=M["copper"])
    add_torus(P, "Tier1Energy", 14.2, 0.45, (0, 0, 52.2), mat=M["energy"])
    add_cyl(P, "TowerTier2", 11.2, 8.6, 26.0, (0, 0, 64.0), segs=12, mat=M["slate"])
    add_torus(P, "Tier2Rim", 9.6, 0.75, (0, 0, 77.0), mat=M["copper"])

    # Glowing cathedral-scale storm windows around the tower
    for i in range(6):
        a = i * math.pi * 2 / 6
        add_box(P, f"CitadelWin1_{i}", (0.6, 2.8, 12.0), (math.cos(a) * 14.3, math.sin(a) * 14.3, 35.0), (0, 0, a), mat=M["energy"])
        add_box(P, f"CitadelWin2_{i}", (0.6, 2.2, 9.5), (math.cos(a) * 10.0, math.sin(a) * 10.0, 64.0), (0, 0, a), mat=M["energy"])

    # Upper Copper Dome + Colossal Tesla Lightning Collector Spire (reaches z=122 local!)
    add_sphere(P, "CitadelDome", 8.8, (0, 0, 78.5), scale=(1, 1, 0.85), mat=M["copper"])
    add_cyl(P, "LightningSpire", 3.2, 0.45, 36.0, (0, 0, 100.0), segs=10, mat=M["iron"])
    for rz, rr in [(88.0, 7.6), (96.0, 6.0), (104.0, 4.4), (112.0, 2.8)]:
        add_torus(P, f"SpireBrass_{rz}", rr, 0.45, (0, 0, rz), mat=M["brass"])
        add_torus(P, f"SpireEnergy_{rz}", rr * 0.84, 0.28, (0, 0, rz), mat=M["energy"])
    add_sphere(P, "SummitStormCore", 3.6, (0, 0, 119.5), mat=M["energy"])
    join_and_export(P, "StormSpirePeak", uv_scale=0.10)


# ==================== 6. STORM PYLON ====================
def build_storm_pylon():
    clear_scene()
    M = make_materials()
    P = []
    add_deep_foundation(P, "Pylon", 7.2, 7.2, M, depth=6.0, cylindrical=True)
    add_cyl(P, "PedestalBase", 3.6, 3.2, 1.4, (0, 0, 0.7), segs=8, mat=M["slate"])
    add_cyl(P, "Pedestal", 2.9, 2.4, 2.6, (0, 0, 2.7), segs=8, mat=M["stone"])
    add_cyl(P, "Shaft", 1.85, 1.2, 10.5, (0, 0, 8.8), segs=8, mat=M["stone"])
    for i in range(4):
        a = i * math.pi * 0.5
        add_box(P, f"Fin_{i}", (0.38, 1.5, 9.6), (math.cos(a) * 1.7, math.sin(a) * 1.7, 8.6), (0, 0, a), mat=M["copper"])
    add_cyl(P, "Crown", 2.1, 2.3, 1.0, (0, 0, 14.2), segs=8, mat=M["iron"])
    add_cyl(P, "Rod", 0.36, 0.08, 4.8, (0, 0, 16.9), segs=8, mat=M["brass"])
    for rz, rr in [(15.5, 1.65), (17.0, 1.25), (18.3, 0.85)]:
        add_torus(P, f"Coil_{rz}", rr, 0.15, (0, 0, rz), mat=M["energy"])
    add_sphere(P, "Orb", 0.75, (0, 0, 19.3), mat=M["energy"])
    join_and_export(P, "StormPylon", uv_scale=0.25)


# ==================== 7. LIGHTNING COIL ====================
def build_lightning_coil():
    clear_scene()
    M = make_materials()
    P = []
    add_deep_foundation(P, "Coil", 6.2, 6.2, M, depth=6.0, cylindrical=True)
    add_cyl(P, "SubBase", 3.1, 2.8, 1.0, (0, 0, 0.5), segs=8, mat=M["slate"])
    add_cyl(P, "Base", 2.5, 2.1, 2.0, (0, 0, 2.0), segs=8, mat=M["stone"])
    add_cyl(P, "Core", 0.9, 0.65, 11.5, (0, 0, 8.4), segs=12, mat=M["iron"])
    for i in range(4):
        a = i * math.pi * 0.5
        add_box(P, f"Strut_{i}", (0.35, 1.2, 4.0), (math.cos(a) * 1.3, math.sin(a) * 1.3, 4.2), (0, 0, a), mat=M["brass"])
    for i in range(5):
        z = 4.6 + i * 1.9
        r = 2.15 - i * 0.22
        add_torus(P, f"Ring_{i}", r, 0.18, (0, 0, z), mat=M["copper"])
        add_torus(P, f"Glow_{i}", r * 0.78, 0.10, (0, 0, z + 0.45), mat=M["energy"])
    add_sphere(P, "TopOrb", 1.18, (0, 0, 14.8), mat=M["energy"])
    add_torus(P, "TopHalo", 2.05, 0.13, (0, 0, 14.8), (0.35, 0.2, 0), mat=M["brass"])
    join_and_export(P, "LightningCoil", uv_scale=0.28)


# ==================== 8. STORM BRIDGE ====================
def build_storm_bridge():
    clear_scene()
    M = make_materials()
    P = []
    add_box(P, "Deck", (8.4, 30.0, 1.0), (0, 0, 0.5), mat=M["timber"])
    for sx in [-4.1, 4.1]:
        add_box(P, f"Curb_{sx}", (0.75, 30.0, 1.25), (sx, 0, 1.12), mat=M["stone"])
    for sy in [-12.5, 12.5]:
        add_box(P, f"Abut_{sy}", (10.8, 5.2, 10.5), (0, sy, -4.6), mat=M["slate"])
        for sx in [-4.3, 4.3]:
            add_box(P, f"Tower_{sx}_{sy}", (1.6, 1.6, 9.8), (sx, sy, 5.3), mat=M["stone"])
            add_cyl(P, f"Finial_{sx}_{sy}", 0.95, 0.1, 2.5, (sx, sy, 11.4), segs=6, mat=M["copper"])
            add_sphere(P, f"Lamp_{sx}_{sy}", 0.46, (sx, sy, 12.8), mat=M["energy"])
    for i in range(9):
        t = (i / 8.0) * 2.0 - 1.0
        y = t * 11.5
        z = -1.2 - (t * t) * 4.5
        add_box(P, f"ArchRib_{i}", (7.8, 3.2, 1.4), (0, y, z), (t * 0.55, 0, 0), mat=M["stone"])
    for sx in [-4.3, 4.3]:
        for i in range(10):
            t0 = (i / 10.0) * 2.0 - 1.0
            t1 = ((i + 1) / 10.0) * 2.0 - 1.0
            tm = (t0 + t1) * 0.5
            y = tm * 12.5
            z = 2.6 + (tm * tm) * 6.4
            pitch = (t1 * t1 - t0 * t0) * 6.4 / 2.5
            add_box(P, f"Cable_{sx}_{i}", (0.22, 2.7, 0.22), (sx, y, z), (math.atan(pitch), 0, 0), mat=M["iron"])
    join_and_export(P, "StormBridge", uv_scale=0.22)


# ==================== 9A. STORM WINDMILL TOWER (SEPARATED FROM BLADES FOR ANIMATION!) ====================
def build_storm_windmill():
    clear_scene()
    M = make_materials()
    P = []
    add_deep_foundation(P, "Mill", 11.4, 11.4, M, depth=9.0, cylindrical=True)
    # Stepped coastal stone foundation + timber wrap-around balcony + tapered masonry tower
    add_cyl(P, "Plinth", 5.6, 5.0, 2.0, (0, 0, 1.0), segs=12, mat=M["slate"])
    add_cyl(P, "Base", 4.9, 4.4, 2.8, (0, 0, 3.2), segs=12, mat=M["slate"])
    add_cyl(P, "Tower", 4.3, 2.9, 12.2, (0, 0, 10.4), segs=16, mat=M["stone"])
    # Wooden gallery walkway around mid-tower
    add_cyl(P, "Walkway", 5.2, 5.2, 0.45, (0, 0, 5.2), segs=16, mat=M["timber"])
    for i in range(12):
        a = i * math.pi * 2 / 12
        add_box(P, f"Brace_{i}", (0.24, 1.4, 0.24), (math.cos(a) * 4.6, math.sin(a) * 4.6, 4.5), (0.6, 0, a + math.pi * 0.5), mat=M["timber"])
        add_cyl(P, f"RailPost_{i}", 0.10, 0.10, 1.2, (math.cos(a) * 5.0, math.sin(a) * 5.0, 5.9), segs=6, mat=M["timber"])
    add_torus(P, "WalkRail", 5.0, 0.10, (0, 0, 6.4), mat=M["timber"])
    # Iron reinforcing rings
    for rz, rr in [(9.5, 3.85), (13.5, 3.35)]:
        add_torus(P, f"IronRing_{rz}", rr, 0.14, (0, 0, rz), mat=M["iron"])
    # Conical verdigris copper cap + lightning finial + rotor shaft housing (hub at y=-3.65, z=14.6)
    add_cyl(P, "Cap", 3.5, 0.35, 4.4, (0, 0, 18.6), segs=16, mat=M["copper"])
    add_cyl(P, "CapFinial", 0.16, 0.04, 2.8, (0, 0, 21.8), segs=6, mat=M["brass"])
    add_box(P, "RotorHousing", (1.8, 2.2, 1.8), (0, -2.6, 14.6), mat=M["timber"])
    add_cyl(P, "RotorAxle", 0.55, 0.55, 1.6, (0, -3.7, 14.6), (math.pi * 0.5, 0, 0), segs=12, mat=M["iron"])
    # Door & glowing windows
    add_detailed_door(P, "MillDoor", (0, -4.65, 2.4), 1.6, 2.7, M)
    add_detailed_window(P, "MillWin1", (0, -3.75, 9.2), 1.2, 1.6, M)
    add_detailed_window(P, "MillWin2", (3.75, 0, 9.2), 1.2, 1.6, M, facing="X+")
    # Glowing energy rings & finial orb on the windmill
    add_torus(P, "MillERing1", 4.15, 0.14, (0, 0, 7.6), mat=M["energy"])
    add_torus(P, "MillERing2", 3.45, 0.14, (0, 0, 15.6), mat=M["energy"])
    add_sphere(P, "MillEOrb", 0.45, (0, 0, 23.2), mat=M["energy"])
    join_and_export(P, "StormWindmill", uv_scale=0.22)


# ==================== 9B. ANIMATED WINDMILL BLADES (CENTERED AT ORIGIN FOR SPINNING!) ====================
def build_windmill_blades():
    clear_scene()
    M = make_materials()
    P = []
    # Rotor hub at (0,0,0), blades in the X-Z plane (spins around local Z in Unity after Y-up bake!)
    # Note: Blender Y-axis -> Unity Z-axis. So putting blades in Blender X-Z plane makes them spin cleanly around Unity's local Z axis!
    add_cyl(P, "HubCap", 0.72, 0.55, 0.9, (0, 0, 0), (math.pi * 0.5, 0, 0), segs=12, mat=M["iron"])
    add_sphere(P, "HubNose", 0.52, (0, -0.45, 0), mat=M["brass"])
    for i in range(4):
        a = i * math.pi * 0.5
        ca, sa = math.cos(a), math.sin(a)
        # Main timber spar
        add_box(P, f"Spar_{i}", (0.30, 0.30, 9.4), (ca * 4.7, -0.1, sa * 4.7), (0, a + math.pi * 0.5, 0), mat=M["timber"])
        # Wooden lattice cross-rungs along each sail
        for r_idx in range(6):
            dist = 2.0 + r_idx * 1.35
            rx = ca * dist - sa * 0.85
            rz = sa * dist + ca * 0.85
            add_box(P, f"Rung_{i}_{r_idx}", (1.85, 0.14, 0.14), (rx, -0.16, rz), (0, a, 0), mat=M["timber"])
        # Outer frame bar
        add_box(P, f"OuterBar_{i}", (0.14, 0.14, 7.2), (ca * 5.4 - sa * 1.7, -0.16, sa * 5.4 + ca * 1.7), (0, a + math.pi * 0.5, 0), mat=M["timber"])
        # Taut storm canvas sail
        add_box(P, f"Sail_{i}", (1.65, 0.08, 6.8), (ca * 5.4 - sa * 0.90, -0.22, sa * 5.4 + ca * 0.90), (0, a + math.pi * 0.5, 0), mat=M["sail"])
    join_and_export(P, "WindmillBlades", uv_scale=0.30)


# ==================== 10. STORM WATCHTOWER (HIGH DETAIL) ====================
def build_storm_watchtower():
    clear_scene()
    M = make_materials()
    P = []
    add_deep_foundation(P, "Watch", 8.6, 8.6, M, depth=9.0)
    add_box(P, "SubBase", (8.4, 8.4, 2.0), (0, 0, 1.0), mat=M["slate"])
    add_box(P, "Base", (7.6, 7.6, 3.6), (0, 0, 3.6), mat=M["slate"])
    add_box(P, "Shaft", (6.2, 6.2, 10.6), (0, 0, 10.6), mat=M["stone"])
    add_corner_quoins(P, "WatchQ", 6.2, 6.2, 10.6, 5.3, M)
    add_box(P, "TopDeck", (8.2, 8.2, 1.4), (0, 0, 16.4), mat=M["slate"])
    # Machicolations / stone corbels under overhang
    for side in [-3.4, 3.4]:
        for t in [-2.2, 0, 2.2]:
            add_box(P, f"CorbX_{side}_{t}", (0.7, 0.6, 1.4), (side, t, 15.3), mat=M["slate"])
            add_box(P, f"CorbY_{side}_{t}", (0.6, 0.7, 1.4), (t, side, 15.3), mat=M["slate"])
    for sx in [-3.5, 3.5]:
        for sy in [-3.5, 3.5]:
            add_box(P, f"Merlon_{sx}_{sy}", (1.1, 1.1, 1.8), (sx, sy, 17.9), mat=M["stone"])
            add_box(P, f"Post_{sx}_{sy}", (0.38, 0.38, 3.8), (sx * 0.84, sy * 0.84, 18.8), mat=M["timber"])
    add_cyl(P, "Roof", 5.5, 0.25, 5.0, (0, 0, 22.8), segs=4, rot=(0, 0, math.pi * 0.25), mat=M["copper"])
    add_cyl(P, "Rod", 0.18, 0.04, 3.8, (0, 0, 26.8), segs=6, mat=M["brass"])
    add_detailed_door(P, "WatchDoor", (0, -3.85, 2.8), 1.5, 2.6, M)
    add_detailed_window(P, "WatchWin", (0, -3.15, 11.2), 1.5, 2.2, M)
    add_energy_conduit_lines(P, "Watch", 6.4, 6.4, 16.5, 25.0, M, add_roof_rod=False)
    add_sphere(P, "WatchEOrb", 0.52, (0, 0, 28.6), mat=M["energy"])
    join_and_export(P, "StormWatchtower", uv_scale=0.22)


# ==================== 11. STORM HOUSE A (HANDCRAFTED DETAIL) ====================
def build_storm_house_a():
    clear_scene()
    M = make_materials()
    P = []
    add_deep_foundation(P, "HouseA", 9.4, 8.2, M, depth=7.0)
    add_box(P, "Plinth", (9.2, 8.0, 1.2), (0, 0, 0.6), mat=M["slate"])
    add_box(P, "Body", (8.4, 7.2, 5.4), (0, 0, 3.8), mat=M["stone"])
    add_corner_quoins(P, "HouseAQ", 8.4, 7.2, 5.4, 1.1, M)
    add_gable_roof(P, "Roof", 9.6, 8.4, 4.0, (0, 0, 6.5), mat=M["copper"], trim_mat=M["timber"])
    # Half-timbered gable struts
    for sx in [-4.25, 4.25]:
        add_box(P, f"EaveBeam_{sx}", (0.32, 7.6, 0.32), (sx, 0, 6.45), mat=M["timber"])
    add_box(P, "Chimney", (1.25, 1.25, 4.2), (2.7, 1.6, 9.4), mat=M["slate"])
    add_box(P, "ChimCap", (1.55, 1.55, 0.35), (2.7, 1.6, 11.55), mat=M["stone"])
    # Small storm porch canopy
    add_box(P, "EntryCanopy", (2.6, 1.6, 0.25), (0, -4.3, 4.2), (0.24, 0, 0), mat=M["copper"])
    for px in [-1.1, 1.1]:
        add_box(P, f"EntryPost_{px}", (0.22, 0.22, 3.0), (px, -4.9, 2.6), mat=M["timber"])
    add_detailed_door(P, "Door", (0, -3.65, 2.6), 1.5, 2.7, M)
    for wx in [-2.6, 2.6]:
        add_detailed_window(P, f"WinF_{wx}", (wx, -3.65, 4.0), 1.35, 1.55, M)
    add_detailed_window(P, "WinSide", (4.25, 0, 4.0), 1.4, 1.55, M, facing="X+")
    add_energy_conduit_lines(P, "HouseA", 8.4, 7.2, 6.4, 10.5, M)
    join_and_export(P, "StormHouseA", uv_scale=0.26)


# ==================== 12. STORM HOUSE B (L-SHAPED + BALCONY + DORMER) ====================
def build_storm_house_b():
    clear_scene()
    M = make_materials()
    P = []
    add_deep_foundation(P, "HouseB", 11.8, 9.2, M, depth=7.0)
    add_box(P, "WingSkirt", (5.2, 5.8, 7.6), (-5.4, -2.6, -3.2), mat=M["slate"])
    add_box(P, "Plinth", (11.6, 9.0, 1.3), (0, 0, 0.65), mat=M["slate"])
    add_box(P, "Main", (10.6, 7.8, 6.0), (0, 0, 4.2), mat=M["stone"])
    add_corner_quoins(P, "HouseBQ", 10.6, 7.8, 6.0, 1.2, M)
    add_gable_roof(P, "Roof", 11.8, 8.8, 4.2, (0, 0, 7.2), mat=M["copper"], trim_mat=M["timber"])
    # Side wing
    add_box(P, "SideWing", (4.8, 5.4, 4.8), (-5.4, -2.6, 3.6), mat=M["stone"])
    add_gable_roof(P, "SideRoof", 5.6, 6.2, 2.8, (-5.4, -2.6, 6.0), mat=M["copper"], trim_mat=M["timber"])
    # Detailed timber balcony with railings
    add_box(P, "BalconyDeck", (4.6, 2.0, 0.35), (2.2, -4.8, 4.3), mat=M["timber"])
    for bx in [0.1, 1.5, 2.9, 4.3]:
        add_box(P, f"BalPost_{bx}", (0.16, 0.16, 1.15), (bx, -5.65, 5.0), mat=M["timber"])
    add_box(P, "BalRail", (4.5, 0.16, 0.16), (2.2, -5.65, 5.55), mat=M["timber"])
    add_detailed_door(P, "Door", (2.2, -3.95, 2.65), 1.6, 2.7, M)
    for wx in [-1.8, 2.2, 4.1]:
        add_detailed_window(P, f"WinUp_{wx}", (wx, -3.95, 5.6), 1.3, 1.5, M)
    add_detailed_window(P, "WinWing", (-5.4, -5.35, 3.8), 1.4, 1.5, M)
    add_box(P, "Chimney", (1.3, 1.3, 4.4), (-2.4, 2.0, 10.2), mat=M["slate"])
    add_energy_conduit_lines(P, "HouseB", 10.6, 7.8, 7.1, 11.4, M)
    join_and_export(P, "StormHouseB", uv_scale=0.25)


# ==================== 13. TOWNHOUSE TALL (3-STORY HARBOR MANSARD) ====================
def build_townhouse_tall():
    clear_scene()
    M = make_materials()
    P = []
    add_deep_foundation(P, "TownT", 8.0, 8.8, M, depth=7.0)
    add_box(P, "Base", (7.8, 8.6, 4.2), (0, 0, 2.1), mat=M["slate"])
    add_box(P, "Mid", (8.2, 9.0, 4.2), (0, 0, 6.3), mat=M["stone"])
    add_box(P, "Top", (8.0, 8.8, 3.6), (0, 0, 10.2), mat=M["stone"])
    add_corner_quoins(P, "TownQ", 8.2, 9.0, 7.8, 4.2, M)
    # Stone string courses between stories
    add_box(P, "Course1", (8.5, 9.3, 0.35), (0, 0, 4.2), mat=M["slate"])
    add_box(P, "Course2", (8.5, 9.3, 0.35), (0, 0, 8.4), mat=M["slate"])
    add_gable_roof(P, "Roof", 9.0, 9.8, 4.4, (0, 0, 12.0), mat=M["copper"], trim_mat=M["timber"])
    add_detailed_door(P, "TownDoor", (0, -4.35, 1.8), 1.6, 2.7, M)
    for fz in [6.4, 10.2]:
        for wx in [-2.1, 2.1]:
            add_detailed_window(P, f"Win_{fz}_{wx}", (wx, -4.55, fz), 1.35, 1.7, M)
    add_cyl(P, "LightningRod", 0.10, 0.03, 3.2, (0, -4.4, 17.6), segs=6, mat=M["brass"])
    add_energy_conduit_lines(P, "TownT", 8.2, 9.0, 11.9, 16.4, M)
    join_and_export(P, "TownhouseTall", uv_scale=0.24)


# ==================== 14. STORM TAVERN (TABERNA DEL TRUENO) ====================
def build_storm_tavern():
    clear_scene()
    M = make_materials()
    P = []
    add_deep_foundation(P, "Tavern", 15.6, 12.0, M, depth=7.0)
    add_box(P, "Plinth", (15.4, 11.8, 1.2), (0, 0, 0.6), mat=M["slate"])
    add_box(P, "Floor1", (14.4, 10.6, 4.6), (0, 0, 3.5), mat=M["stone"])
    add_corner_quoins(P, "TavQ", 14.4, 10.6, 4.6, 1.2, M)
    add_box(P, "Floor2", (15.0, 11.2, 4.3), (0, 0, 8.0), mat=M["timber"])
    # Half-timbered vertical & diagonal framing on 2nd floor
    for tx in [-7.2, -3.6, 0, 3.6, 7.2]:
        add_box(P, f"FrameV_{tx}", (0.34, 11.4, 4.3), (tx, 0, 8.0), mat=M["iron"])
    add_gable_roof(P, "Roof", 16.2, 12.4, 4.8, (0, 0, 10.1), mat=M["copper"], trim_mat=M["timber"])
    # Front timber tavern porch + hanging sign bracket + barrels
    add_box(P, "PorchRoof", (9.8, 3.4, 0.45), (0, -6.7, 4.9), (0.20, 0, 0), mat=M["copper"])
    for px in [-4.4, -1.6, 1.6, 4.4]:
        add_box(P, f"Post_{px}", (0.34, 0.34, 3.8), (px, -7.9, 2.9), mat=M["timber"])
    add_box(P, "SignArm", (0.18, 2.4, 0.18), (5.6, -6.4, 5.4), mat=M["iron"])
    add_box(P, "SignBoard", (0.14, 1.6, 1.1), (5.6, -7.0, 4.5), mat=M["brass"])
    add_box(P, "Chimney", (1.7, 1.7, 5.8), (5.2, 2.8, 12.2), mat=M["slate"])
    add_detailed_door(P, "TavDoor", (0, -5.35, 2.8), 2.1, 3.0, M)
    for wx in [-4.8, -2.2, 2.2, 4.8]:
        if abs(wx) > 3.0:
            add_detailed_window(P, f"Win1_{wx}", (wx, -5.35, 3.4), 1.6, 1.8, M)
        add_detailed_window(P, f"Win2_{wx}", (wx, -5.65, 8.0), 1.6, 1.7, M)
    add_energy_conduit_lines(P, "Tavern", 15.0, 11.2, 10.0, 14.9, M)
    join_and_export(P, "StormTavern", uv_scale=0.22)


# ==================== 15. HARBOR WAREHOUSE ====================
def build_harbor_warehouse():
    clear_scene()
    M = make_materials()
    P = []
    add_deep_foundation(P, "Warehouse", 14.6, 10.2, M, depth=7.0)
    add_box(P, "Plinth", (14.4, 10.0, 1.0), (0, 0, 0.5), mat=M["slate"])
    add_box(P, "Walls", (13.6, 9.2, 6.2), (0, 0, 4.1), mat=M["timber"])
    add_gable_roof(P, "Roof", 14.8, 10.4, 3.6, (0, 0, 7.2), mat=M["copper"], trim_mat=M["timber"])
    add_box(P, "BigDoor", (4.0, 0.4, 4.6), (0, -4.65, 3.3), mat=M["iron"])
    add_box(P, "HoistBeam", (0.42, 3.6, 0.42), (0, -5.9, 7.6), mat=M["timber"])
    add_cyl(P, "HoistPulley", 0.35, 0.35, 0.3, (0, -7.4, 7.2), (0, math.pi * 0.5, 0), segs=10, mat=M["brass"])
    for sx in [-6.6, -2.2, 2.2, 6.6]:
        add_box(P, f"Pilaster_{sx}", (0.65, 9.5, 6.2), (sx, 0, 4.1), mat=M["stone"])
    for wx in [-4.4, 4.4]:
        add_detailed_window(P, f"WhWin_{wx}", (wx, -4.65, 4.6), 1.4, 1.5, M)
    add_energy_conduit_lines(P, "Warehouse", 13.6, 9.2, 7.1, 10.8, M)
    join_and_export(P, "HarborWarehouse", uv_scale=0.22)


# ==================== 16. HARBOR GATE ====================
def build_harbor_gate():
    clear_scene()
    M = make_materials()
    P = []
    for sx in [-7.6, 7.6]:
        add_box(P, f"BastionSkirt_{sx}", (6.4, 7.0, 10.0), (sx, 0, -4.5), mat=M["slate"])
        add_box(P, f"Bastion_{sx}", (5.8, 6.4, 12.6), (sx, 0, 6.3), mat=M["slate"])
        add_corner_quoins(P, f"GateQ_{sx}", 5.8, 6.4, 12.6, 0.0, M)
        add_cyl(P, f"Cap_{sx}", 3.8, 0.2, 4.5, (sx, 0, 14.8), segs=4, rot=(0, 0, math.pi * 0.25), mat=M["copper"])
        add_sphere(P, f"Orb_{sx}", 0.75, (sx, 0, 17.5), mat=M["energy"])
    add_box(P, "ArchBridge", (11.2, 5.4, 3.4), (0, 0, 10.1), mat=M["stone"])
    add_box(P, "Crest", (3.2, 5.8, 2.4), (0, 0, 12.8), mat=M["brass"])
    join_and_export(P, "HarborGate", uv_scale=0.20)


# ==================== 17. FORTIFIED STORM CITY WALL (DEEP FOUNDATION + ENERGY PARAPET) ====================
def build_sea_wall():
    clear_scene()
    M = make_materials()
    P = []
    # Deep -10m retaining skirt so wall NEVER floats even on steep coastal cliffs!
    add_box(P, "WallSkirt", (24.4, 5.2, 10.6), (0, 0, -4.8), mat=M["slate"])
    add_box(P, "WallBase", (24.0, 4.4, 9.6), (0, 0, 4.8), mat=M["slate"])
    add_box(P, "Walkway", (24.2, 5.2, 1.0), (0, 0, 9.8), mat=M["stone"])
    # Heavy stone buttresses along the outer wall face
    for bx in [-10.0, -3.5, 3.5, 10.0]:
        add_box(P, f"WallButtress_{bx}", (1.6, 1.4, 16.0), (bx, -2.5, 1.8), mat=M["stone"])
        add_box(P, f"WallVertEnergy_{bx}", (0.28, 0.28, 9.2), (bx, -3.25, 5.0), mat=M["energy"])
    # Crenellated battlements + glowing storm-energy parapet rail
    for i in range(8):
        x = -10.5 + i * 3.0
        add_box(P, f"Merlon_{i}", (1.7, 1.1, 1.8), (x, -2.0, 11.2), mat=M["stone"])
    add_box(P, "ParapetEnergyOuter", (24.2, 0.28, 0.28), (0, -2.65, 9.9), mat=M["energy"])
    add_box(P, "ParapetEnergyInner", (24.2, 0.22, 0.22), (0,  2.65, 9.9), mat=M["energy"])
    join_and_export(P, "SeaWall", uv_scale=0.18)


# ==================== 18. MARKET STALL ====================
def build_market_stall():
    clear_scene()
    M = make_materials()
    P = []
    add_box(P, "Counter", (4.3, 1.9, 1.15), (0, 0, 0.58), mat=M["timber"])
    for sx in [-1.95, 1.95]:
        for sy in [-0.82, 0.82]:
            add_box(P, f"Post_{sx}_{sy}", (0.18, 0.18, 3.3), (sx, sy, 1.65), mat=M["timber"])
    add_box(P, "Awning", (4.9, 2.7, 0.18), (0, 0, 3.35), (0.18, 0, 0), mat=M["banner"])
    add_box(P, "Crate1", (0.85, 0.85, 0.85), (-1.2, 0.1, 1.55), mat=M["timber"])
    add_cyl(P, "Barrel1", 0.42, 0.42, 0.95, (1.1, 0.1, 1.60), segs=12, mat=M["copper"])
    join_and_export(P, "MarketStall", uv_scale=0.35)


# ==================== 19A. COMPASS MONUMENT BASE (SEPARATED RINGS FOR ANIMATION!) ====================
def build_compass_monument():
    clear_scene()
    M = make_materials()
    P = []
    add_cyl(P, "Dais1", 8.0, 7.4, 1.0, (0, 0, 0.5), segs=16, mat=M["slate"])
    add_cyl(P, "Dais2", 6.0, 5.5, 0.9, (0, 0, 1.4), segs=16, mat=M["stone"])
    add_cyl(P, "Pedestal", 2.3, 1.65, 3.6, (0, 0, 3.6), segs=8, mat=M["slate"])
    for i in range(8):
        a = i * math.pi / 4
        length = 5.4 if (i % 2 == 0) else 3.6
        add_box(P, f"Point_{i}", (0.65, length, 0.32), (math.cos(a) * 4.4, math.sin(a) * 4.4, 1.12), (0, 0, a + math.pi * 0.5), mat=M["brass"])
    add_sphere(P, "StormCore", 1.2, (0, 0, 8.6), mat=M["energy"])
    join_and_export(P, "CompassMonument", uv_scale=0.25)


# ==================== 19B. ANIMATED COMPASS ARMILLARY RINGS (CENTERED AT ORIGIN!) ====================
def build_compass_rings():
    clear_scene()
    M = make_materials()
    P = []
    add_torus(P, "Ring1", 3.65, 0.22, (0, 0, 0), (0.5, 0.2, 0), mat=M["brass"])
    add_torus(P, "Ring2", 2.95, 0.18, (0, 0, 0), (-0.7, 0.4, 0.6), mat=M["brass"])
    add_torus(P, "Ring3", 2.15, 0.15, (0, 0, 0), (0.2, -0.8, 1.1), mat=M["copper"])
    join_and_export(P, "CompassRings", uv_scale=0.30)


# ==================== 20. STORM BEACON ====================
def build_storm_beacon():
    clear_scene()
    M = make_materials()
    P = []
    add_cyl(P, "Base", 1.0, 0.74, 1.2, (0, 0, 0.6), segs=8, mat=M["slate"])
    add_cyl(P, "Pole", 0.28, 0.20, 4.3, (0, 0, 3.25), segs=8, mat=M["iron"])
    add_cyl(P, "Lantern", 0.60, 0.60, 1.25, (0, 0, 5.7), segs=8, mat=M["energy"])
    add_cyl(P, "Cap", 0.90, 0.08, 1.05, (0, 0, 6.75), segs=8, mat=M["copper"])
    join_and_export(P, "StormBeacon", uv_scale=0.35)


# ==================== 21. CONDUIT ARCH ====================
def build_conduit_arch():
    clear_scene()
    M = make_materials()
    P = []
    for sx in [-6.4, 6.4]:
        add_box(P, f"Pillar_{sx}", (2.3, 2.3, 10.2), (sx, 0, 5.1), mat=M["slate"])
        add_torus(P, f"Coil_{sx}", 1.45, 0.16, (sx, 0, 8.6), mat=M["copper"])
        add_sphere(P, f"Node_{sx}", 0.72, (sx, 0, 10.8), mat=M["energy"])
    add_box(P, "Crossbeam", (13.8, 1.45, 1.65), (0, 0, 9.7), mat=M["stone"])
    add_cyl(P, "EnergyConduit", 0.26, 0.26, 12.2, (0, 0, 10.8), (0, math.pi * 0.5, 0), segs=8, mat=M["energy"])
    join_and_export(P, "ConduitArch", uv_scale=0.22)


# ==================== 22. HARBOR CRANE ====================
def build_harbor_crane():
    clear_scene()
    M = make_materials()
    P = []
    add_box(P, "Base", (2.9, 2.9, 1.2), (0, 0, 0.6), mat=M["slate"])
    add_box(P, "Mast", (0.72, 0.72, 8.6), (0, 0, 4.9), mat=M["timber"])
    add_box(P, "Boom", (0.52, 7.8, 0.52), (0, -3.2, 8.5), (0.35, 0, 0), mat=M["timber"])
    add_cyl(P, "Cable", 0.08, 0.08, 5.2, (0, -6.4, 7.1), segs=6, mat=M["iron"])
    add_box(P, "Crate", (1.6, 1.6, 1.6), (0, -6.4, 4.0), mat=M["timber"])
    join_and_export(P, "HarborCrane", uv_scale=0.30)


# ==================== 23. PIRATE FLAGPOLE ====================
def build_pirate_flagpole():
    clear_scene()
    M = make_materials()
    P = []
    add_cyl(P, "Base", 0.88, 0.68, 1.0, (0, 0, 0.5), segs=8, mat=M["slate"])
    add_cyl(P, "Mast", 0.18, 0.10, 11.2, (0, 0, 6.1), segs=8, mat=M["timber"])
    add_box(P, "Flag", (0.12, 4.3, 2.4), (0, 2.15, 9.9), (0, 0, 0.08), mat=M["banner"])
    add_sphere(P, "Top", 0.30, (0, 0, 11.8), mat=M["brass"])
    join_and_export(P, "PirateFlagpole", uv_scale=0.30)


# ==================== 24. STORM ROCK ARCH ====================
def build_storm_rock_arch():
    clear_scene()
    M = make_materials()
    P = []
    for sx in [-9.5, 9.5]:
        add_cyl(P, f"Leg_{sx}", 5.2, 3.7, 15.2, (sx, 0, 7.1), (0, sx * 0.015, 0), segs=8, mat=M["slate"])
    for i in range(5):
        t = (i - 2) * 0.5
        add_box(P, f"Span_{i}", (5.8, 6.4, 3.9), (t * 7.6, 0, 15.8 - t * t * 0.7), (0, t * 0.25, 0), mat=M["slate"])
    join_and_export(P, "StormRockArch", uv_scale=0.14)


# ==================== 25. STORM VORTEX RING ====================
def build_storm_vortex_ring():
    clear_scene()
    M = make_materials()
    P = []
    add_torus(P, "VortexOuter", 34.0, 2.2, (0, 0, 0), maj_segs=32, min_segs=10, mat=M["energy"])
    add_torus(P, "VortexInner", 22.0, 1.4, (0, 0, -4.0), maj_segs=28, min_segs=8, mat=M["energy"])
    join_and_export(P, "StormVortexRing", uv_scale=0.05)


# ==================== 26. ORNATE NIGHT STREET LAMP POST ====================
def build_street_lamp():
    clear_scene()
    M = make_materials()
    P = []
    # Deep stone footing + fluted iron pole + double curved arms + warm glowing lanterns + cyan storm finial
    add_cyl(P, "Skirt", 0.72, 0.62, 3.0, (0, 0, -1.2), segs=8, mat=M["slate"])
    add_cyl(P, "Plinth", 0.58, 0.42, 1.2, (0, 0, 0.6), segs=8, mat=M["slate"])
    add_cyl(P, "Pole", 0.16, 0.11, 5.8, (0, 0, 4.1), segs=8, mat=M["iron"])
    add_torus(P, "Collar", 0.24, 0.06, (0, 0, 6.6), mat=M["brass"])
    # Vertical glowing energy strip on pole
    add_box(P, "PoleEnergy", (0.06, 0.24, 4.6), (0, 0, 3.9), mat=M["energy"])
    # Twin horizontal lantern arms + warm glowing glass lanterns
    add_box(P, "CrossArm", (2.4, 0.14, 0.14), (0, 0, 6.8), mat=M["iron"])
    for sx in [-1.1, 1.1]:
        add_cyl(P, f"Cap_{sx}", 0.46, 0.08, 0.45, (sx, 0, 6.62), segs=6, mat=M["copper"])
        add_cyl(P, f"Glass_{sx}", 0.30, 0.24, 0.78, (sx, 0, 6.08), segs=6, mat=M["window"])
        add_cyl(P, f"Bottom_{sx}", 0.24, 0.08, 0.24, (sx, 0, 5.62), segs=6, mat=M["iron"])
    add_cyl(P, "TopRod", 0.08, 0.02, 1.2, (0, 0, 7.5), segs=6, mat=M["brass"])
    add_sphere(P, "TopOrb", 0.18, (0, 0, 8.15), mat=M["energy"])
    join_and_export(P, "StreetLamp", uv_scale=0.45)


# ==================== 27. STORM RESEARCH LABORATORY (SCIENTIFIC DISTRICT) ====================
def build_storm_laboratory():
    clear_scene()
    M = make_materials()
    P = []
    add_deep_foundation(P, "Lab", 26.0, 22.0, M, depth=9.0)
    # Massive stepped octagonal-wing laboratory complex
    add_box(P, "LabBase", (25.0, 21.0, 2.0), (0, 0, 1.0), mat=M["slate"])
    add_box(P, "LabMain", (22.0, 16.0, 9.0), (0, 0, 6.2), mat=M["stone"])
    add_box(P, "LabRoofTrim", (23.0, 17.0, 0.8), (0, 0, 11.0), mat=M["slate"])
    # Twin glowing plasma containment cylinders flanking the entrance
    for sx in [-9.2, 9.2]:
        add_cyl(P, f"TubeBase_{sx}", 2.6, 2.4, 2.2, (sx, -8.5, 2.8), segs=12, mat=M["iron"])
        add_cyl(P, f"TubeCore_{sx}", 1.8, 1.8, 11.0, (sx, -8.5, 9.2), segs=16, mat=M["energy"])
        add_cyl(P, f"TubeCap_{sx}", 2.6, 2.0, 2.0, (sx, -8.5, 15.5), segs=12, mat=M["copper"])
        for tz in [6.0, 9.2, 12.4]:
            add_torus(P, f"TubeRing_{sx}_{tz}", 2.15, 0.16, (sx, -8.5, tz), mat=M["brass"])
    # Armored airlock entrance + glowing lab windows
    add_box(P, "Airlock", (5.6, 3.2, 5.4), (0, -9.2, 4.4), mat=M["iron"])
    add_box(P, "AirlockDoor", (3.2, 0.4, 4.0), (0, -10.85, 3.8), mat=M["energy"])
    for wx in [-5.2, 5.2]:
        add_detailed_window(P, f"LabWin_{wx}", (wx, -8.1, 6.6), 2.8, 2.6, M)
    # Central Research Dome + Tesla Sensor Array
    add_cyl(P, "LabDrum", 7.2, 6.8, 4.2, (0, 0.8, 13.2), segs=20, mat=M["slate"])
    add_sphere(P, "LabDome", 6.8, (0, 0.8, 15.6), scale=(1, 1, 0.82), mat=M["copper"])
    for i in range(6):
        a = i * math.pi / 3
        add_torus(P, f"LabRib_{i}", 6.9, 0.18, (0, 0.8, 15.6), (math.pi * 0.5, 0, a), mat=M["energy"])
    add_cyl(P, "SensorMast", 0.65, 0.12, 11.0, (0, 0.8, 25.5), segs=8, mat=M["iron"])
    for rz, rr in [(23.0, 2.8), (26.0, 2.0), (29.0, 1.3)]:
        add_torus(P, f"SensorRing_{rz}", rr, 0.16, (0, 0.8, rz), mat=M["energy"])
    add_sphere(P, "SensorOrb", 1.1, (0, 0.8, 31.2), mat=M["energy"])
    add_energy_conduit_lines(P, "Lab", 22.0, 16.0, 10.9, 11.2, M, add_roof_rod=False)
    join_and_export(P, "StormLaboratory", uv_scale=0.18)


# ==================== 28. STORM ENERGY REACTOR (POWER FIELD CORE) ====================
def build_energy_reactor():
    clear_scene()
    M = make_materials()
    P = []
    add_deep_foundation(P, "Reactor", 22.0, 22.0, M, depth=9.0, cylindrical=True)
    add_cyl(P, "Dais", 11.0, 10.2, 2.4, (0, 0, 1.2), segs=8, mat=M["slate"])
    add_cyl(P, "RingBase", 9.0, 8.2, 2.0, (0, 0, 3.2), segs=8, mat=M["iron"])
    # Giant glowing central plasma column
    add_cyl(P, "PlasmaCore", 3.4, 3.4, 24.0, (0, 0, 16.0), segs=20, mat=M["energy"])
    for rz in [7.5, 12.0, 16.5, 21.0, 25.5]:
        add_torus(P, f"CoreRing_{rz}", 4.6, 0.35, (0, 0, rz), mat=M["brass"])
    # 4 Massive angled containment buttress pylons
    for i in range(4):
        a = i * math.pi * 0.5 + math.pi * 0.25
        ca, sa = math.cos(a), math.sin(a)
        add_box(P, f"Pylon_{i}", (2.6, 3.6, 22.0), (ca * 7.8, sa * 7.8, 13.5), (0, 0, a), mat=M["slate"])
        add_box(P, f"PylonBar_{i}", (0.45, 0.45, 20.0), (ca * 9.3, sa * 9.3, 13.5), (0, 0, a), mat=M["energy"])
        add_box(P, f"ArchArm_{i}", (1.8, 4.5, 2.0), (ca * 5.6, sa * 5.6, 24.5), (0, 0, a + math.pi * 0.5), mat=M["copper"])
    add_sphere(P, "ReactorCrownOrb", 3.0, (0, 0, 29.8), mat=M["energy"])
    add_torus(P, "ReactorHalo", 5.8, 0.25, (0, 0, 29.8), (0.35, 0.15, 0), mat=M["brass"])
    join_and_export(P, "EnergyReactor", uv_scale=0.18)


# ==================== 29. ENERGY FIELD PYLON (CAMPO DE ENERGÍA) ====================
def build_energy_field_pylon():
    clear_scene()
    M = make_materials()
    P = []
    add_deep_foundation(P, "FieldPylon", 6.0, 6.0, M, depth=7.0, cylindrical=True)
    add_cyl(P, "Base", 3.0, 2.4, 3.0, (0, 0, 1.5), segs=6, mat=M["slate"])
    add_cyl(P, "Shaft", 1.2, 0.7, 16.0, (0, 0, 11.0), segs=6, mat=M["iron"])
    for i in range(3):
        a = i * math.pi * 2 / 3
        add_box(P, f"Blade_{i}", (0.3, 1.6, 14.0), (math.cos(a) * 1.4, math.sin(a) * 1.4, 11.0), (0, 0, a), mat=M["copper"])
    for rz, rr in [(10.0, 2.2), (13.5, 1.9), (17.0, 1.5)]:
        add_torus(P, f"FieldCoil_{rz}", rr, 0.18, (0, 0, rz), mat=M["energy"])
    add_sphere(P, "EmitterOrb", 1.35, (0, 0, 20.5), mat=M["energy"])
    join_and_export(P, "EnergyFieldPylon", uv_scale=0.25)


# ==================== 30. CENTRAL PLAZA POWER FOUNTAIN (FUENTE DE PODER) ====================
def build_power_fountain():
    clear_scene()
    M = make_materials()
    P = []
    add_deep_foundation(P, "Fountain", 22.0, 22.0, M, depth=6.0, cylindrical=True)
    # Grand stepped circular stone & brass fountain basin
    add_cyl(P, "OuterStep", 11.4, 11.0, 0.9, (0, 0, 0.45), segs=24, mat=M["slate"])
    add_cyl(P, "BasinRim", 9.6, 9.4, 1.6, (0, 0, 1.5), segs=24, mat=M["stone"])
    add_cyl(P, "LiquidEnergyPool", 8.8, 8.8, 1.2, (0, 0, 1.6), segs=24, mat=M["energy"])
    # Second glowing tier basin
    add_cyl(P, "MidPedestal", 3.6, 3.0, 3.6, (0, 0, 3.6), segs=12, mat=M["slate"])
    add_cyl(P, "MidBasin", 5.2, 4.6, 1.2, (0, 0, 5.2), segs=20, mat=M["stone"])
    add_cyl(P, "MidPool", 4.4, 4.4, 0.9, (0, 0, 5.45), segs=20, mat=M["energy"])
    # 4 Ornate brass energy conduits arcing from outer rim into the central power core
    for i in range(4):
        a = i * math.pi * 0.5
        ca, sa = math.cos(a), math.sin(a)
        add_box(P, f"SpoutPillar_{i}", (1.3, 1.3, 4.8), (ca * 8.6, sa * 8.6, 3.6), (0, 0, a), mat=M["slate"])
        add_sphere(P, f"SpoutOrb_{i}", 0.72, (ca * 8.6, sa * 8.6, 6.4), mat=M["energy"])
        add_cyl(P, f"EnergyJet_{i}", 0.22, 0.18, 6.2, (ca * 5.2, sa * 5.2, 7.6), (0, 0, a), segs=8, mat=M["energy"])
    # Central levitating Storm Power Crystal Pillar
    add_cyl(P, "CorePedestal", 1.8, 1.2, 3.4, (0, 0, 7.2), segs=8, mat=M["iron"])
    add_cyl(P, "CrystalTop", 1.8, 0.1, 3.2, (0, 0, 12.6), segs=6, mat=M["energy"])
    add_cyl(P, "CrystalBot", 0.1, 1.8, 2.8, (0, 0, 9.6), segs=6, mat=M["energy"])
    join_and_export(P, "PowerFountain", uv_scale=0.22)


# ==================== 31. CITY ENTRANCE SIGN ARCH (LETRERO DE ENTRADA) ====================
def build_city_sign_arch():
    clear_scene()
    M = make_materials()
    P = []
    # Twin stone pillars + ornate brass-framed overhead sign board spanning 18m across the entrance
    for sx in [-9.5, 9.5]:
        add_box(P, f"SignSkirt_{sx}", (3.2, 3.2, 6.0), (sx, 0, -2.6), mat=M["slate"])
        add_box(P, f"SignPillar_{sx}", (2.6, 2.6, 13.0), (sx, 0, 6.5), mat=M["stone"])
        add_box(P, f"SignELine_{sx}", (0.28, 0.28, 12.5), (sx, -1.35, 6.5), mat=M["energy"])
        add_sphere(P, f"SignOrb_{sx}", 0.85, (sx, 0, 13.8), mat=M["energy"])
    # Main Signboard Plaque Frame
    add_box(P, "SignBack", (18.6, 1.2, 3.8), (0, 0, 11.4), mat=M["slate"])
    add_box(P, "SignTrimTop", (19.4, 1.5, 0.45), (0, 0, 13.4), mat=M["brass"])
    add_box(P, "SignTrimBot", (19.4, 1.5, 0.45), (0, 0, 9.4), mat=M["brass"])
    add_box(P, "SignGlowTop", (18.8, 1.6, 0.18), (0, 0, 13.75), mat=M["energy"])
    add_box(P, "SignGlowBot", (18.8, 1.6, 0.18), (0, 0, 9.05), mat=M["energy"])
    join_and_export(P, "CitySignArch", uv_scale=0.22)


# ==================== 32 & 33. REALISTIC STRATIFIED COASTAL SLATE ROCKS ====================
def build_storm_rock(name, seed, sx, sy, sz):
    clear_scene()
    M = make_materials()
    rng = random.Random(seed)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=3, radius=2.6, location=(0, 0, 0.6))
    o = bpy.context.active_object
    o.name = name
    me = o.data
    bm = bmesh.new()
    bm.from_mesh(me)
    # Sculpt stratified angular coastal slate crags
    for v in bm.verts:
        co = v.co
        # Flatten bottom slightly and push angular rock planes
        strata = 0.16 * math.sin(co.z * 2.8 + co.x * 0.9)
        crag = 0.22 * math.sin(co.x * 1.7 + seed) * math.cos(co.y * 1.5 - seed)
        jit = rng.uniform(-0.10, 0.10)
        scale_f = 1.0 + strata + crag + jit
        v.co = (co.x * sx * scale_f, co.y * sy * scale_f, max(-1.2, co.z * sz * scale_f))
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    o.data.materials.append(M["slate"])
    join_and_export([o], name, uv_scale=0.22)


def build_storm_rock_a():
    build_storm_rock("StormRockA", 4211, 1.35, 1.05, 0.95)


def build_storm_rock_b():
    build_storm_rock("StormRockB", 4229, 0.95, 1.40, 1.28)


if __name__ == "__main__":
    builders = [
        build_grand_lighthouse,
        build_lighthouse_beam,
        build_navigation_workshop,
        build_storm_observatory,
        build_storm_spire_peak,
        build_storm_pylon,
        build_lightning_coil,
        build_storm_bridge,
        build_storm_windmill,
        build_windmill_blades,
        build_storm_watchtower,
        build_storm_house_a,
        build_storm_house_b,
        build_townhouse_tall,
        build_storm_tavern,
        build_harbor_warehouse,
        build_harbor_gate,
        build_sea_wall,
        build_market_stall,
        build_compass_monument,
        build_compass_rings,
        build_storm_beacon,
        build_conduit_arch,
        build_harbor_crane,
        build_pirate_flagpole,
        build_storm_rock_arch,
        build_storm_vortex_ring,
        build_street_lamp,
        build_storm_laboratory,
        build_energy_reactor,
        build_energy_field_pylon,
        build_power_fountain,
        build_city_sign_arch,
        build_storm_rock_a,
        build_storm_rock_b,
    ]
    for fn in builders:
        fn()
    print(f"ALL {len(builders)} upgraded Tormentaria Blender FBX models built successfully!")
