import os
import math
import bpy
import bmesh

BASE_DIR = "/home/bonnycr/Proyectos/ProyectoGame/PiratesLegends"
OUT_DIR  = os.path.join(BASE_DIR, "Assets/_PirateLegends/Art/Characters/SharedCombat/Models")
os.makedirs(OUT_DIR, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def export_fbx(name):
    path = os.path.join(OUT_DIR, name + ".fbx")
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={'MESH'},
        apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z',
        axis_up='Y',
    )
    print("Exported:", path)


def add_ring_ribbon(bm, z_center, rad, width, tilt_x=0.0, tilt_y=0.0, segs=24):
    cx, sx = math.cos(tilt_x), math.sin(tilt_x)
    cy, sy = math.cos(tilt_y), math.sin(tilt_y)
    inner, outer = [], []
    for i in range(segs):
        a = (i / segs) * math.pi * 2.0
        for r, lst in ((rad - width * 0.5, inner), (rad + width * 0.5, outer)):
            x = math.cos(a) * r
            y = math.sin(a) * r
            z = 0.0
            # Tilt X then Y
            y1, z1 = y * cx - z * sx, y * sx + z * cx
            x2, z2 = x * cy + z1 * sy, -x * sy + z1 * cy
            lst.append(bm.verts.new((x2, y1, z2 + z_center)))
    for i in range(segs):
        ni = (i + 1) % segs
        bm.faces.new((inner[i], outer[i], outer[ni], inner[ni]))


def build_fireball_comet():
    clear_scene()
    # GOD-TIER 1.25m Solar Magma Comet: turbulent core + 6 swept roaring flame-fin tongues + outer heat ring!
    mesh = bpy.data.meshes.new("VFX_Bullet_Fireball")
    obj  = bpy.data.objects.new("VFX_Bullet_Fireball", mesh)
    bpy.context.collection.objects.link(obj)
    bm = bmesh.new()

    # 1. Turbulent magma comet core
    bmesh.ops.create_icosphere(bm, subdivisions=3, radius=0.26)
    for v in bm.verts:
        p = v.co
        if p.z > 0.0:
            t = p.z / 0.26
            v.co.z *= 3.2
            v.co.x *= max(0.18, 1.0 - t * 0.62)
            v.co.y *= max(0.18, 1.0 - t * 0.62)
        else:
            v.co.z *= 1.35
        ang = math.atan2(p.y, p.x)
        ridge = 1.0 + 0.22 * math.sin(ang * 6.0 + p.z * 9.0) * math.cos(p.z * 7.0)
        v.co.x *= ridge
        v.co.y *= ridge

    # 2. 6 swept roaring flame-fin tongues licking backward around the comet!
    for f in range(6):
        base_a = f * (math.pi * 2.0 / 6.0)
        prev = None
        for i in range(11):
            t = i / 10.0
            z = -0.22 + t * 1.15
            rad = 0.22 + math.sin(t * math.pi) * 0.22
            ang = base_a + t * 1.35
            w = 0.095 * math.sin(t * math.pi)
            c, s = math.cos(ang), math.sin(ang)
            v0 = bm.verts.new((c * (rad - w), s * (rad - w), z))
            v1 = bm.verts.new((c * (rad + w * 1.4), s * (rad + w * 1.4), z + 0.05))
            if prev:
                bm.faces.new((prev[0], prev[1], v1, v0))
            prev = (v0, v1)

    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()
    export_fbx("VFX_Bullet_Fireball")


def build_ice_spear():
    clear_scene()
    # GOD-TIER 1.45m Royal Glacial Crystal Lance: faceted hexagonal spear + 4 swept ice wings + 4 orbiting crystal shards!
    mesh = bpy.data.meshes.new("VFX_Bullet_IceSpear")
    obj  = bpy.data.objects.new("VFX_Bullet_IceSpear", mesh)
    bpy.context.collection.objects.link(obj)
    bm = bmesh.new()

    rings = [
        (-0.76, 0.005),
        (-0.40, 0.175),
        (-0.05, 0.215),
        ( 0.32, 0.135),
        ( 0.68, 0.005),
    ]
    ring_verts = []
    for z, r in rings:
        rv = []
        for i in range(6):
            a = i * (math.pi * 2.0 / 6.0)
            rv.append(bm.verts.new((math.cos(a) * r, math.sin(a) * r, z)))
        ring_verts.append(rv)
    for k in range(len(ring_verts) - 1):
        for i in range(6):
            ni = (i + 1) % 6
            bm.faces.new((ring_verts[k][i], ring_verts[k][ni], ring_verts[k+1][ni], ring_verts[k+1][i]))

    # 4 sharp swept crystal wing-fins along the spear shaft
    for w in range(4):
        wa = w * (math.pi * 0.5) + math.pi * 0.25
        ca, sa = math.cos(wa), math.sin(wa)
        px, py = -sa * 0.025, ca * 0.025
        v_front = bm.verts.new((ca * 0.14, sa * 0.14, -0.22))
        v_tip   = bm.verts.new((ca * 0.44, sa * 0.44,  0.22))
        v_backL = bm.verts.new((ca * 0.12 + px, sa * 0.12 + py, 0.34))
        v_backR = bm.verts.new((ca * 0.12 - px, sa * 0.12 - py, 0.34))
        bm.faces.new((v_front, v_tip, v_backL))
        bm.faces.new((v_front, v_backR, v_tip))
        bm.faces.new((v_tip, v_backR, v_backL))

    # 4 orbiting diamond ice shards trailing around the lance
    for s in range(4):
        sa = s * (math.pi * 0.5)
        cx, cy, cz = math.cos(sa) * 0.34, math.sin(sa) * 0.34, 0.18 + (s % 2) * 0.14
        tf = bm.verts.new((cx, cy, cz - 0.24))
        tb = bm.verts.new((cx, cy, cz + 0.22))
        mid = [bm.verts.new((cx + math.cos(sa + i * 1.57) * 0.065, cy + math.sin(sa + i * 1.57) * 0.065, cz)) for i in range(4)]
        for i in range(4):
            ni = (i + 1) % 4
            bm.faces.new((tf, mid[i], mid[ni]))
            bm.faces.new((tb, mid[ni], mid[i]))

    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()
    export_fbx("VFX_Bullet_IceSpear")


def build_wind_tornado():
    clear_scene()
    # GOD-TIER 1.35m 5-Blade Emerald Cyclone Drill + concentric swirling air-pressure rings!
    mesh = bpy.data.meshes.new("VFX_Bullet_WindTornado")
    obj  = bpy.data.objects.new("VFX_Bullet_WindTornado", mesh)
    bpy.context.collection.objects.link(obj)
    bm = bmesh.new()

    segs = 24
    for blade in range(5):
        base_ang = blade * (math.pi * 2.0 / 5.0)
        prev = None
        for i in range(segs + 1):
            t = i / segs
            z = -0.62 + t * 1.35
            rad = 0.05 + math.sin(t * math.pi) * 0.38
            ang = base_ang + t * math.pi * 3.4
            w = 0.115 * math.sin(t * math.pi)
            c, s = math.cos(ang), math.sin(ang)
            v0 = bm.verts.new((c * (rad - w), s * (rad - w), z))
            v1 = bm.verts.new((c * (rad + w), s * (rad + w), z + 0.05))
            if prev:
                bm.faces.new((prev[0], prev[1], v1, v0))
            prev = (v0, v1)

    add_ring_ribbon(bm, -0.10, 0.36, 0.09, tilt_x=0.25, tilt_y=0.15)
    add_ring_ribbon(bm,  0.22, 0.44, 0.08, tilt_x=-0.28, tilt_y=-0.20)

    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()
    export_fbx("VFX_Bullet_WindTornado")


def build_lightning_spear():
    clear_scene()
    # GOD-TIER 1.45m High-Voltage Forked Plasma Javelin + 2 outer crackling prongs + 2 ionized rings!
    mesh = bpy.data.meshes.new("VFX_Bullet_LightningSpear")
    obj  = bpy.data.objects.new("VFX_Bullet_LightningSpear", mesh)
    bpy.context.collection.objects.link(obj)
    bm = bmesh.new()

    def add_bolt_tube(pts, r_mid):
        rings = []
        for idx, (px, py, pz) in enumerate(pts):
            r = 0.015 if idx in (0, len(pts) - 1) else r_mid
            rings.append([bm.verts.new((px + math.cos(i * 1.2566) * r, py + math.sin(i * 1.2566) * r, pz)) for i in range(5)])
        for k in range(len(rings) - 1):
            for i in range(5):
                ni = (i + 1) % 5
                bm.faces.new((rings[k][i], rings[k][ni], rings[k+1][ni], rings[k+1][i]))

    # Central heavy zigzag spear
    add_bolt_tube([
        ( 0.00,  0.00, -0.74),
        ( 0.09,  0.06, -0.42),
        (-0.11, -0.05, -0.10),
        ( 0.12, -0.07,  0.22),
        (-0.08,  0.08,  0.48),
        ( 0.00,  0.00,  0.72),
    ], 0.105)

    # 2 outer forked plasma arcs curving around the core
    add_bolt_tube([
        ( 0.00,  0.00, -0.58),
        ( 0.28,  0.14, -0.22),
        ( 0.20, -0.18,  0.12),
        ( 0.30,  0.12,  0.46),
        ( 0.05,  0.00,  0.68),
    ], 0.052)
    add_bolt_tube([
        ( 0.00,  0.00, -0.58),
        (-0.28, -0.14, -0.22),
        (-0.20,  0.18,  0.12),
        (-0.30, -0.12,  0.46),
        (-0.05,  0.00,  0.68),
    ], 0.052)

    add_ring_ribbon(bm, -0.12, 0.34, 0.06, tilt_x=0.45, tilt_y=0.35)
    add_ring_ribbon(bm,  0.22, 0.40, 0.05, tilt_x=-0.42, tilt_y=-0.38)

    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()
    export_fbx("VFX_Bullet_LightningSpear")


def build_shock_ring():
    clear_scene()
    mesh = bpy.data.meshes.new("VFX_ShockRing_Elemental")
    obj  = bpy.data.objects.new("VFX_ShockRing_Elemental", mesh)
    bpy.context.collection.objects.link(obj)
    bm = bmesh.new()
    segs = 32
    uv_layer = bm.loops.layers.uv.new("UVMap")
    inner, outer = [], []
    for i in range(segs):
        a = (i / segs) * math.pi * 2.0
        spike = 1.0 + 0.22 * math.sin(a * 8.0)
        inner.append(bm.verts.new((math.cos(a) * 0.42, math.sin(a) * 0.42, 0.02)))
        outer.append(bm.verts.new((math.cos(a) * 1.15 * spike, math.sin(a) * 1.15 * spike, 0.18 * spike)))
    for i in range(segs):
        ni = (i + 1) % segs
        f = bm.faces.new((inner[i], outer[i], outer[ni], inner[ni]))
        u0, u1 = i / segs, (i + 1) / segs
        f.loops[0][uv_layer].uv = (u0 * 2.0, 0.0)
        f.loops[1][uv_layer].uv = (u0 * 2.0, 1.0)
        f.loops[2][uv_layer].uv = (u1 * 2.0, 1.0)
        f.loops[3][uv_layer].uv = (u1 * 2.0, 0.0)
    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()
    export_fbx("VFX_ShockRing_Elemental")


if __name__ == "__main__":
    build_fireball_comet()
    build_ice_spear()
    build_wind_tornado()
    build_lightning_spear()
    build_shock_ring()
    print("ALL 5 GOD-TIER 3D ELEMENTAL BULLET & SHOCK MESHES EXPORTED!")
