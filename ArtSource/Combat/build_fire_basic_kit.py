import bpy
import bmesh
import math
import os

OUT_DIR = "/home/bonnycr/Proyectos/ProyectoGame/PiratesLegends/Assets/_PirateLegends/Art/Characters/FirePirate/Combat/Models"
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


def export_obj(obj, filename):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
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


# ==================== 1. PIRATE MAGMA SABER (HELD IN HAND) ====================
def build_magma_saber():
    clear_scene()
    m_iron = get_mat("WP_FireIron", (0.14, 0.13, 0.15), 0.85, 0.32)
    m_brass = get_mat("WP_FireBrass", (0.78, 0.54, 0.18), 0.90, 0.25)
    m_leather = get_mat("WP_FireLeather", (0.24, 0.12, 0.08), 0.0, 0.78)
    m_magma = get_mat("WP_FireMagmaEdge", (1.0, 0.45, 0.05), 0.1, 0.15, (1.0, 0.42, 0.04), 6.0)

    P = []
    # Grip centered at origin (0,0,0), blade extending along +Z (becomes +Y in Unity!)
    add_cyl(P, "Pommel", 0.032, 0.024, 0.05, (0, 0, -0.10), segs=10, mat=m_brass)
    add_cyl(P, "Grip", 0.020, 0.022, 0.18, (0, 0, 0.0), segs=10, mat=m_leather)
    # Pirate cutlass basket guard & crossguard
    add_box(P, "CrossGuard", (0.04, 0.16, 0.028), (0, 0.01, 0.10), mat=m_brass)
    for i in range(6):
        t = i / 5.0
        ang = t * math.pi
        gy = 0.065 * math.sin(ang) + 0.02
        gz = 0.095 - t * 0.18
        add_box(P, f"KnuckleBow_{i}", (0.016, 0.022, 0.045), (0, gy, gz), (math.cos(ang) * 0.5, 0, 0), mat=m_brass)

    # Curved Pirate Cutlass Blade (sculpted in bmesh for sharp spine + glowing magma edge!)
    me_b = bpy.data.meshes.new("BladeBody")
    bm = bmesh.new()
    segs = 14
    rings = []
    for i in range(segs + 1):
        t = i / float(segs)
        z = 0.11 + t * 0.84
        curve_y = -0.11 * (t * t)
        width = 0.052 * (1.0 - 0.55 * (t ** 2.2)) + 0.012 * math.sin(t * math.pi)
        thick = 0.012 * (1.0 - 0.65 * t)
        if i == segs:
            # Sharp blade tip
            v_tip = bm.verts.new((0, curve_y - 0.01, z + 0.04))
            rings.append([v_tip])
        else:
            v_back = bm.verts.new((0, curve_y - width * 0.45, z))
            v_l = bm.verts.new((-thick, curve_y, z))
            v_edge = bm.verts.new((0, curve_y + width * 0.55, z))
            v_r = bm.verts.new((thick, curve_y, z))
            rings.append([v_back, v_l, v_edge, v_r])
    for i in range(segs - 1):
        r0, r1 = rings[i], rings[i + 1]
        for k in range(4):
            kn = (k + 1) % 4
            bm.faces.new((r0[k], r0[kn], r1[kn], r1[k]))
    tip = rings[-1][0]
    rl = rings[-2]
    for k in range(4):
        kn = (k + 1) % 4
        bm.faces.new((rl[k], rl[kn], tip))
    bm.normal_update()
    bm.to_mesh(me_b)
    bm.free()
    o_b = bpy.data.objects.new("BladeBody", me_b)
    bpy.context.collection.objects.link(o_b)
    o_b.data.materials.append(m_iron)
    P.append(o_b)

    # Glowing molten magma cutting edge strip along the front of the curved blade!
    me_e = bpy.data.meshes.new("MagmaEdge")
    bm = bmesh.new()
    e_rings = []
    for i in range(segs):
        t = i / float(segs)
        z = 0.12 + t * 0.83
        curve_y = -0.11 * (t * t)
        width = 0.052 * (1.0 - 0.55 * (t ** 2.2)) + 0.012 * math.sin(t * math.pi)
        thick = 0.007 * (1.0 - 0.6 * t)
        y_in = curve_y + width * 0.36
        y_out = curve_y + width * 0.64
        e_rings.append([
            bm.verts.new((-thick, y_in, z)),
            bm.verts.new((0, y_out, z)),
            bm.verts.new((thick, y_in, z)),
        ])
    for i in range(len(e_rings) - 1):
        r0, r1 = e_rings[i], e_rings[i + 1]
        bm.faces.new((r0[0], r0[1], r1[1], r1[0]))
        bm.faces.new((r0[1], r0[2], r1[2], r1[1]))
    bm.normal_update()
    bm.to_mesh(me_e)
    bm.free()
    o_e = bpy.data.objects.new("MagmaEdge", me_e)
    bpy.context.collection.objects.link(o_e)
    o_e.data.materials.append(m_magma)
    P.append(o_e)

    # Sculpted 3D Flame Sheath Aura enveloping the blade (mapped with smooth UVs for BladeFireVfx.shader!)
    m_sheath = get_mat("WP_BladeFireSheath", (1.0, 0.55, 0.08), 0.0, 0.1, (1.0, 0.48, 0.05), 8.0)
    me_s = bpy.data.meshes.new("FlameSheath")
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.verify()
    s_rings = []
    rad_segs = 8
    for i in range(segs + 1):
        t = i / float(segs)
        z = 0.12 + t * 0.87
        curve_y = -0.11 * (t * t)
        rx = 0.036 * (1.0 - 0.55 * (t ** 1.6)) + 0.010
        ry = 0.072 * (1.0 - 0.48 * (t ** 1.8)) + 0.014
        ring = []
        for k in range(rad_segs):
            a = k * math.pi * 2.0 / rad_segs
            ring.append(bm.verts.new((math.cos(a) * rx, curve_y + math.sin(a) * ry + 0.012, z)))
        s_rings.append(ring)
    for i in range(segs):
        v0, v1 = i / float(segs), (i + 1) / float(segs)
        for k in range(rad_segs):
            kn = (k + 1) % rad_segs
            u0, u1 = k / float(rad_segs), (k + 1) / float(rad_segs)
            f = bm.faces.new((s_rings[i][k], s_rings[i][kn], s_rings[i + 1][kn], s_rings[i + 1][k]))
            f.loops[0][uv_layer].uv = (u0, v0)
            f.loops[1][uv_layer].uv = (u1, v0)
            f.loops[2][uv_layer].uv = (u1, v1)
            f.loops[3][uv_layer].uv = (u0, v1)
    bm.normal_update()
    bm.to_mesh(me_s)
    bm.free()
    o_s = bpy.data.objects.new("FlameSheath", me_s)
    bpy.context.collection.objects.link(o_s)
    o_s.data.materials.append(m_sheath)
    P.append(o_s)

    bpy.ops.object.select_all(action="DESELECT")
    for p in P:
        p.select_set(True)
    bpy.context.view_layer.objects.active = P[0]
    bpy.ops.object.join()
    export_obj(bpy.context.active_object, "WP_FirePirate_MagmaSaber.fbx")


# ==================== 2. 3D FIRE SLASH ARC MESH (HIT 1 & HIT 2) ====================
def make_crescent_mesh(name, r_inner, r_outer, arc_deg, tilt_z=0.0, roll_y=0.0, mat=None):
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.verify()
    segs = 28
    half_rad = math.radians(arc_deg * 0.5)
    ring_in, ring_out = [], []
    for i in range(segs + 1):
        u = i / float(segs)
        ang = -half_rad + u * 2.0 * half_rad
        # Taper thickness cleanly at both tips of the slash arc
        taper = math.sin(u * math.pi) ** 0.65
        ri = r_inner + (r_outer - r_inner) * (1.0 - taper) * 0.65
        ro = r_outer
        ca, sa = math.cos(ang), math.sin(ang)
        z_wave = math.sin(u * math.pi) * 0.08
        ring_in.append(bm.verts.new((sa * ri, ca * ri, -z_wave)))
        ring_out.append(bm.verts.new((sa * ro, ca * ro, z_wave)))
    for i in range(segs):
        u0, u1 = i / float(segs), (i + 1) / float(segs)
        f = bm.faces.new((ring_in[i], ring_out[i], ring_out[i + 1], ring_in[i + 1]))
        f.loops[0][uv_layer].uv = (u0, 0.0)
        f.loops[1][uv_layer].uv = (u0, 1.0)
        f.loops[2][uv_layer].uv = (u1, 1.0)
        f.loops[3][uv_layer].uv = (u1, 0.0)
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    o.rotation_euler = (0.0, roll_y, tilt_z)
    if mat:
        o.data.materials.append(mat)
    return o


def build_fire_slash_arc():
    clear_scene()
    m = get_mat("VFX_FireSlashMat", (1.0, 0.48, 0.08), 0.0, 0.1, (1.0, 0.45, 0.05), 6.0)
    o = make_crescent_mesh("FireSlashArc", 0.95, 2.35, 165.0, mat=m)
    export_obj(o, "VFX_Fire_SlashArc.fbx")


# ==================== 3. 3D X-CROSS SLASH MESH (HIT 3 FINISHER) ====================
def build_fire_cross_slash():
    clear_scene()
    m = get_mat("VFX_FireSlashMat", (1.0, 0.48, 0.08), 0.0, 0.1, (1.0, 0.45, 0.05), 6.0)
    o1 = make_crescent_mesh("CrossA", 0.90, 2.65, 155.0, roll_y=math.radians(34.0), mat=m)
    o2 = make_crescent_mesh("CrossB", 0.90, 2.65, 155.0, roll_y=math.radians(-34.0), mat=m)
    bpy.ops.object.select_all(action="DESELECT")
    o1.select_set(True)
    o2.select_set(True)
    bpy.context.view_layer.objects.active = o1
    bpy.ops.object.join()
    export_obj(bpy.context.active_object, "VFX_Fire_CrossSlash.fbx")


# ==================== 4. 3D EMBER WAVE PROJECTILE (HIT 3 WAVE) ====================
def build_fire_ember_wave():
    clear_scene()
    m = get_mat("VFX_FireWaveMat", (1.0, 0.55, 0.08), 0.0, 0.1, (1.0, 0.50, 0.05), 7.0)
    # Sculpted vertical-crescent ground wave rushing forward along +Y (becomes -Z/forward)
    me = bpy.data.meshes.new("FireEmberWave")
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.verify()
    segs = 20
    half_rad = math.radians(62.0)
    bot_v, top_v = [], []
    for i in range(segs + 1):
        u = i / float(segs)
        ang = -half_rad + u * 2.0 * half_rad
        taper = math.sin(u * math.pi) ** 0.7
        r = 1.45
        h = 1.25 * taper + 0.08
        x = math.sin(ang) * r
        y = math.cos(ang) * r - r * 0.5
        bot_v.append(bm.verts.new((x, y - 0.35 * taper, 0.02)))
        top_v.append(bm.verts.new((x * 1.15, y + 0.25 * taper, h)))
    for i in range(segs):
        u0, u1 = i / float(segs), (i + 1) / float(segs)
        f = bm.faces.new((bot_v[i], bot_v[i + 1], top_v[i + 1], top_v[i]))
        f.loops[0][uv_layer].uv = (u0, 0.0)
        f.loops[1][uv_layer].uv = (u1, 0.0)
        f.loops[2][uv_layer].uv = (u1, 1.0)
        f.loops[3][uv_layer].uv = (u0, 1.0)
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new("FireEmberWave", me)
    bpy.context.collection.objects.link(o)
    o.data.materials.append(m)
    export_obj(o, "VFX_Fire_EmberWave.fbx")


if __name__ == "__main__":
    build_magma_saber()
    build_fire_slash_arc()
    build_fire_cross_slash()
    build_fire_ember_wave()
    print("ALL 4 Fire Pirate Blender basic attack models exported successfully!")
