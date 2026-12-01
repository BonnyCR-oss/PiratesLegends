import os
import math
import bpy
import bmesh

BASE_DIR = "/home/bonnycr/Proyectos/ProyectoGame/PiratesLegends"
OUT_DIR  = os.path.join(BASE_DIR, "Assets/_PirateLegends/Art/Environment/EscarchaIsland/Models")
os.makedirs(OUT_DIR, exist_ok=True)


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def get_mat(name, col):
    m = bpy.data.materials.get(name)
    if not m:
        m = bpy.data.materials.new(name=name)
        m.diffuse_color = col
    return m


def add_box(L, name, loc, size, mat, rot=(0, 0, 0), bevel=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.scale = size
    bpy.ops.object.transform_apply(scale=True)
    if bevel > 0.0:
        bm = bmesh.new()
        bm.from_mesh(o.data)
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=2, affect='EDGES')
        bm.to_mesh(o.data)
        bm.free()
    o.data.materials.append(mat)
    L.append(o)
    return o


def add_cyl(L, name, loc, rad, height, mat, verts=12, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=rad, depth=height, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.data.materials.append(mat)
    L.append(o)
    return o


def add_cone(L, name, loc, r1, r2, height, mat, verts=8, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r1, radius2=r2, depth=height, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.data.materials.append(mat)
    L.append(o)
    return o


def add_icicles(L, x0, x1, y, z, count, ice_mat):
    for i in range(count):
        t = (i + 0.5) / count
        ix = x0 + (x1 - x0) * t
        h = 0.65 + 0.55 * abs(math.sin(i * 2.7))
        add_cone(L, f"Icicle_{i}", (ix, y, z - h * 0.5), 0.14, 0.01, h, ice_mat, 5, (math.pi, 0, 0))


def add_framed_window(L, loc, w, h, rot_z, wood_mat, win_mat):
    # Timber frame + recessed warm amber glass + cross mullions!
    ca, sa = math.cos(rot_z), math.sin(rot_z)
    add_box(L, "WFrame", loc, (w + 0.35, 0.32, h + 0.35), wood_mat, (0, 0, rot_z))
    add_box(L, "WGlass", (loc[0] - sa * 0.06, loc[1] + ca * 0.06, loc[2]), (w, 0.28, h), win_mat, (0, 0, rot_z))
    add_box(L, "WMulV",  (loc[0] - sa * 0.10, loc[1] + ca * 0.10, loc[2]), (0.12, 0.30, h), wood_mat, (0, 0, rot_z))
    add_box(L, "WMulH",  (loc[0] - sa * 0.10, loc[1] + ca * 0.10, loc[2]), (w, 0.30, 0.12), wood_mat, (0, 0, rot_z))


def export_kit(name, objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1:
        bpy.ops.object.join()
    joined = bpy.context.active_object
    joined.name = name
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    # Box-project UVs cleanly so every PBR albedo & normal map tiles crisply without stretching!
    bm = bmesh.new()
    bm.from_mesh(joined.data)
    uv_layer = bm.loops.layers.uv.verify()
    for f in bm.faces:
        n = f.normal
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        for loop in f.loops:
            v = loop.vert.co
            if az >= ax and az >= ay:
                loop[uv_layer].uv = (v.x * 0.22, v.y * 0.22)
            elif ax >= ay:
                loop[uv_layer].uv = (v.y * 0.22, v.z * 0.22)
            else:
                loop[uv_layer].uv = (v.x * 0.22, v.z * 0.22)
    bm.to_mesh(joined.data)
    bm.free()

    path = os.path.join(OUT_DIR, name + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={'MESH'},
        apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_ALL',
        use_space_transform=True,
        bake_space_transform=True,
        axis_forward='-Z',
        axis_up='Y',
        mesh_smooth_type='FACE',
        add_leaf_bones=False,
    )
    print("Exported upright:", name)


def build_all():
    def mats():
        return (
            get_mat("ES_FrostMasonry", (0.35, 0.45, 0.56, 1)),
            get_mat("ES_NordicTimber", (0.24, 0.18, 0.15, 1)),
            get_mat("ES_SnowRoof",     (0.88, 0.94, 0.99, 1)),
            get_mat("ES_GlacialIce",   (0.32, 0.78, 0.96, 1)),
            get_mat("ES_AuroraGlow",   (0.30, 0.95, 1.00, 1)),
            get_mat("ES_WarmWindow",   (1.00, 0.72, 0.25, 1)),
            get_mat("ES_FrostRock",    (0.24, 0.30, 0.38, 1)),
            get_mat("ES_PineFoliage",  (0.12, 0.28, 0.22, 1)),
        )

    # 1. ES_NordicArchGate — Grand fortified Nordic Glacial City Gate with buttresses, carved beams, icicles & crystal spires!
    reset_scene(); stone, wood, snow, ice, glow, win, rock, pine = mats(); L = []
    for sx in (-7.2, 7.2):
        add_box(L, "Skirt", (sx, 0, -4.5), (4.6, 4.6, 9.0), stone)
        add_box(L, "Tower", (sx, 0, 6.0), (4.0, 4.0, 12.0), stone, bevel=0.14)
        add_box(L, "Trim1", (sx, 0, 2.5), (4.5, 4.5, 0.65), stone)
        add_box(L, "Trim2", (sx, 0, 11.6), (4.6, 4.6, 0.85), snow)
        add_cone(L, "IceCrown", (sx, 0, 15.2), 2.3, 0.12, 6.2, ice, 6)
        add_box(L, "Rune", (sx, -2.05, 6.4), (0.55, 0.18, 8.8), glow)
    add_box(L, "SpanStone", (0, 0, 10.2), (16.5, 3.2, 2.4), stone, bevel=0.10)
    add_box(L, "SpanTimber", (0, 0, 11.8), (18.4, 3.8, 1.4), wood)
    add_box(L, "SnowArch", (0, 0, 13.0), (19.0, 4.2, 1.1), snow)
    add_icicles(L, -6.0, 6.0, -1.7, 9.0, 10, ice)
    add_cone(L, "CenterCrystal", (0, 0, 16.5), 1.6, 0.1, 5.8, glow, 6)
    export_kit("ES_NordicArchGate", L)

    # 2. ES_NordicLonghouse — Detailed Viking-Arctic Great Hall with half-timbered beams, carved gables, icicles & warm mullions!
    reset_scene(); stone, wood, snow, ice, glow, win, rock, pine = mats(); L = []
    add_box(L, "Skirt", (0, 0, -4.5), (15.6, 24.0, 9.0), stone)
    add_box(L, "StonePlinth", (0, 0, 1.2), (15.0, 23.2, 2.4), stone, bevel=0.10)
    add_box(L, "TimberHall", (0, 0, 4.8), (13.8, 22.0, 5.2), wood)
    # Vertical timber buttress posts along walls
    for py in (-9.5, -4.8, 0.0, 4.8, 9.5):
        for sx in (-7.0, 7.0):
            add_box(L, "Post", (sx, py, 4.8), (0.65, 0.65, 6.2), stone)
    # Steep double-layered snowy roof + carved dragon ridge beam
    add_box(L, "RoofL", (-4.1, 0, 10.6), (10.4, 24.8, 0.75), wood, (0, -0.66, 0))
    add_box(L, "RoofR", ( 4.1, 0, 10.6), (10.4, 24.8, 0.75), wood, (0,  0.66, 0))
    add_box(L, "SnowL", (-4.1, 0, 11.2), (10.6, 25.0, 0.75), snow, (0, -0.66, 0))
    add_box(L, "SnowR", ( 4.1, 0, 11.2), (10.6, 25.0, 0.75), snow, (0,  0.66, 0))
    add_box(L, "Ridge", (0, 0, 14.2), (1.1, 26.4, 1.2), wood)
    # Carved crossed Nordic roof horns at both ends!
    for ey in (-12.8, 12.8):
        add_box(L, "HornL", (-1.1, ey, 15.6), (0.45, 0.45, 3.6), wood, (0,  0.48, 0))
        add_box(L, "HornR", ( 1.1, ey, 15.6), (0.45, 0.45, 3.6), wood, (0, -0.48, 0))
    add_box(L, "Chimney", (3.8, 6.2, 13.5), (2.4, 2.4, 7.5), stone, bevel=0.10)
    add_box(L, "ChimCap", (3.8, 6.2, 17.4), (2.9, 2.9, 0.6), snow)
    # Framed warm windows along both sides + grand arched doorway
    for wy in (-7.2, -2.4, 2.4, 7.2):
        add_framed_window(L, (-7.0, wy, 4.8), 1.9, 2.1, math.pi * 0.5, wood, win)
        add_framed_window(L, ( 7.0, wy, 4.8), 1.9, 2.1, -math.pi * 0.5, wood, win)
    add_box(L, "PorchRoof", (0, -12.6, 5.4), (5.8, 3.4, 0.7), snow, (0.25, 0, 0))
    add_box(L, "Door", (0, -11.1, 2.6), (3.4, 0.45, 4.8), stone)
    add_box(L, "DoorGlow", (0, -11.3, 5.5), (4.6, 0.3, 0.4), glow)
    add_icicles(L, -8.5, 8.5, -12.2, 7.6, 10, ice)
    export_kit("ES_NordicLonghouse", L)

    # 3. ES_FrostHouseA & B — Detailed 2-Story Arctic Townhouses with stone ground floor, overhanging timber upper floor, snow eaves & icicles!
    for tag, w, d, h1, h2 in (("ES_FrostHouseA", 8.8, 10.6, 3.6, 3.2), ("ES_FrostHouseB", 10.6, 9.2, 3.8, 3.4)):
        reset_scene(); stone, wood, snow, ice, glow, win, rock, pine = mats(); L = []
        add_box(L, "Skirt", (0, 0, -4.5), (w + 1.0, d + 1.0, 9.0), stone)
        add_box(L, "Ground", (0, 0, h1 * 0.5), (w, d, h1), stone, bevel=0.08)
        add_box(L, "Upper",  (0, 0, h1 + h2 * 0.5), (w + 0.7, d + 0.7, h2), wood, bevel=0.06)
        # Corner timber beams
        for sx in (-1, 1):
            for sy in (-1, 1):
                add_box(L, "Beam", (sx * (w * 0.5 + 0.35), sy * (d * 0.5 + 0.35), h1 + h2 * 0.5), (0.45, 0.45, h2 + 0.2), stone)
        tot_h = h1 + h2
        add_box(L, "RoofL", (-w * 0.30, 0, tot_h + 2.4), (w * 0.78, d + 2.2, 0.65), wood, (0, -0.68, 0))
        add_box(L, "RoofR", ( w * 0.30, 0, tot_h + 2.4), (w * 0.78, d + 2.2, 0.65), wood, (0,  0.68, 0))
        add_box(L, "SnowL", (-w * 0.30, 0, tot_h + 2.95), (w * 0.80, d + 2.3, 0.65), snow, (0, -0.68, 0))
        add_box(L, "SnowR", ( w * 0.30, 0, tot_h + 2.95), (w * 0.80, d + 2.3, 0.65), snow, (0,  0.68, 0))
        add_box(L, "Ridge", (0, 0, tot_h + 5.1), (0.8, d + 2.8, 0.85), wood)
        add_box(L, "Chimney", (w * 0.28, d * 0.24, tot_h + 4.2), (1.6, 1.6, 5.2), stone)
        add_framed_window(L, (-w * 0.24, -d * 0.5 - 0.05, h1 * 0.55), 1.5, 1.6, 0.0, wood, win)
        add_framed_window(L, ( w * 0.24, -d * 0.5 - 0.05, h1 * 0.55), 1.5, 1.6, 0.0, wood, win)
        add_framed_window(L, (0.0, -d * 0.5 - 0.38, h1 + h2 * 0.52), 2.1, 1.6, 0.0, wood, win)
        add_framed_window(L, (w * 0.5 + 0.38, 0.0, h1 + h2 * 0.52), 2.0, 1.6, -math.pi * 0.5, wood, win)
        add_icicles(L, -w * 0.5, w * 0.5, -d * 0.5 - 0.8, tot_h + 0.2, 6, ice)
        export_kit(tag, L)

    # 4. ES_IceTavern — Grand 2-Story Glacial Guildhall & Tavern with turret spire!
    reset_scene(); stone, wood, snow, ice, glow, win, rock, pine = mats(); L = []
    add_box(L, "Skirt", (0, 0, -4.5), (17.5, 17.5, 9.0), stone)
    add_box(L, "Floor1", (0, 0, 3.4), (16.4, 16.4, 6.8), stone, bevel=0.12)
    add_box(L, "Floor2", (0, 0, 9.2), (15.4, 15.4, 5.0), wood, bevel=0.08)
    add_cone(L, "Roof", (0, 0, 15.8), 12.6, 0.5, 8.6, snow, 4, (0, 0, math.pi * 0.25))
    add_cone(L, "CrystalSpire", (0, 0, 21.8), 1.6, 0.08, 4.8, glow, 6)
    add_cyl(L, "CornerTurret", (7.2, -7.2, 9.5), 2.8, 19.0, stone, 8)
    add_cone(L, "TurretCap", (7.2, -7.2, 21.5), 3.3, 0.1, 5.5, snow, 8)
    for sx in (-4.4, 0.0, 4.4):
        add_framed_window(L, (sx, -8.25, 3.4), 2.0, 2.2, 0.0, wood, win)
        add_framed_window(L, (sx, -7.75, 9.2), 1.9, 1.9, 0.0, wood, win)
    export_kit("ES_IceTavern", L)

    # 5. ES_FrostWatchtower, ES_IceWallSegment, ES_IceBastion, ES_FrostLampPost, ES_FrozenShipwreck, ES_NordicMarketStall
    reset_scene(); stone, wood, snow, ice, glow, win, rock, pine = mats(); L = []
    add_box(L, "Skirt", (0, 0, -4.5), (7.6, 7.6, 9.0), stone)
    add_cyl(L, "Shaft", (0, 0, 9.0), 3.3, 18.0, stone, 8)
    add_cyl(L, "Ring", (0, 0, 17.5), 4.5, 1.6, stone, 8)
    add_cyl(L, "Deck", (0, 0, 19.0), 4.2, 1.8, wood, 8)
    add_cone(L, "Roof", (0, 0, 24.5), 4.9, 0.15, 6.2, snow, 8)
    add_cyl(L, "Beacon", (0, 0, 20.6), 1.35, 3.2, glow, 6)
    export_kit("ES_FrostWatchtower", L)

    reset_scene(); stone, wood, snow, ice, glow, win, rock, pine = mats(); L = []
    add_box(L, "Skirt", (0, 0, -4.5), (16.4, 3.8, 9.0), stone)
    add_box(L, "Wall", (0, 0, 4.8), (16.0, 3.2, 9.6), stone, bevel=0.10)
    add_box(L, "Walkway", (0, 0.4, 9.8), (16.2, 3.8, 0.8), wood)
    add_box(L, "SnowTop", (0, 0, 10.4), (16.4, 3.6, 0.9), snow)
    add_box(L, "RuneLine", (0, -1.65, 5.4), (15.6, 0.22, 0.55), glow)
    for mx in (-6.0, -2.0, 2.0, 6.0):
        add_cone(L, "IceTooth", (mx, -0.6, 12.2), 1.05, 0.08, 3.4, ice, 5)
    export_kit("ES_IceWallSegment", L)

    reset_scene(); stone, wood, snow, ice, glow, win, rock, pine = mats(); L = []
    add_cyl(L, "Skirt", (0, 0, -4.5), 6.2, 9.0, stone, 8)
    add_cyl(L, "Body", (0, 0, 6.5), 5.6, 13.0, stone, 8)
    add_cyl(L, "Cap", (0, 0, 13.5), 6.2, 1.5, snow, 8)
    add_cone(L, "Spire", (0, 0, 18.0), 2.8, 0.12, 8.2, ice, 6)
    export_kit("ES_IceBastion", L)

    reset_scene(); stone, wood, snow, ice, glow, win, rock, pine = mats(); L = []
    add_box(L, "Base", (0, 0, -1.0), (1.0, 1.0, 3.2), stone)
    add_cyl(L, "Pole", (0, 0, 3.4), 0.16, 6.4, wood, 8)
    add_box(L, "Arm", (0.75, 0, 6.2), (1.7, 0.18, 0.18), wood)
    add_box(L, "Lantern", (1.42, 0, 5.45), (0.62, 0.62, 0.95), win)
    export_kit("ES_FrostLampPost", L)

    reset_scene(); stone, wood, snow, ice, glow, win, rock, pine = mats(); L = []
    add_box(L, "IceBase", (0, 0, -3.5), (14.0, 24.0, 8.0), ice)
    add_box(L, "Hull", (0, 0, 2.6), (7.6, 19.0, 4.8), wood, (0.18, 0.24, 0.12), bevel=0.35)
    add_cyl(L, "Mast", (0, -2.0, 9.5), 0.45, 15.0, wood, 8, (0.18, 0.24, 0.12))
    add_box(L, "Yard", (0, -2.0, 12.0), (9.6, 0.35, 0.35), wood, (0.18, 0.24, 0.12))
    for i in range(6):
        add_cone(L, f"Shard{i}", (-4.2 + i * 1.7, -5.0 + i * 2.2, 3.8), 2.0, 0.08, 8.8, ice, 6, (0.25, -0.35, i))
    export_kit("ES_FrozenShipwreck", L)

    reset_scene(); stone, wood, snow, ice, glow, win, rock, pine = mats(); L = []
    add_box(L, "Base", (0, 0, -2.0), (5.8, 4.2, 4.2), stone)
    add_box(L, "Counter", (0, -1.0, 0.9), (5.2, 1.4, 1.4), wood)
    for sx in (-2.3, 2.3):
        for sy in (-1.6, 1.6):
            add_cyl(L, "Post", (sx, sy, 2.1), 0.15, 4.2, wood, 6)
    add_box(L, "Awning", (0, 0, 4.3), (6.2, 4.8, 0.55), snow, (0.16, 0, 0))
    add_box(L, "Lantern", (0, -1.8, 3.6), (0.5, 0.5, 0.7), win)
    export_kit("ES_NordicMarketStall", L)

    # 6. ES_GlacialCitadel — COLOSSAL 62m Gothic-Glacial Ice Cathedral with flying buttresses, crystal spires & aurora core!
    reset_scene(); stone, wood, snow, ice, glow, win, rock, pine = mats(); L = []
    add_cyl(L, "Skirt", (0, 0, -7.0), 25.0, 14.0, stone, 12)
    add_cyl(L, "MainKeep", (0, 0, 11.0), 20.5, 22.0, stone, 12)
    add_cyl(L, "UpperKeep", (0, 0, 27.0), 14.5, 16.0, ice, 12)
    add_cone(L, "CentralSpire", (0, 0, 48.0), 11.2, 0.25, 28.0, ice, 8)
    add_cyl(L, "AuroraCore", (0, 0, 30.0), 4.2, 34.0, glow, 8)
    for i in range(8):
        a = i * (math.pi * 2.0 / 8.0)
        tx, ty = math.cos(a) * 19.0, math.sin(a) * 19.0
        add_cyl(L, f"Tower{i}", (tx, ty, 14.0), 4.2, 28.0, stone, 8)
        add_cone(L, f"Spire{i}", (tx, ty, 34.0), 4.4, 0.12, 16.0, ice, 6)
        add_box(L, f"Buttress{i}", (tx * 0.72, ty * 0.72, 22.0), (1.8, 7.5, 2.2), ice, (0.45, 0, a + math.pi * 0.5))
        add_box(L, f"Glow{i}", (tx * 1.18, ty * 1.18, 14.0), (0.85, 0.85, 20.0), glow)
    export_kit("ES_GlacialCitadel", L)

    # 7. ES_FrozenCrystalObelisk & ES_CrystalCluster
    reset_scene(); stone, wood, snow, ice, glow, win, rock, pine = mats(); L = []
    add_box(L, "Pedestal", (0, 0, -2.5), (5.2, 5.2, 6.2), stone, bevel=0.12)
    add_cone(L, "Obelisk", (0, 0, 8.2), 2.1, 0.20, 15.5, glow, 6)
    for i in range(4):
        a = i * math.pi * 0.5 + 0.4
        add_cone(L, f"Shard{i}", (math.cos(a) * 1.9, math.sin(a) * 1.9, 4.2), 1.2, 0.08, 8.4, ice, 5, (math.sin(a) * 0.25, -math.cos(a) * 0.25, 0))
    export_kit("ES_FrozenCrystalObelisk", L)

    reset_scene(); stone, wood, snow, ice, glow, win, rock, pine = mats(); L = []
    for i, (ox, oy, h, r, rx, ry) in enumerate([
        (0, 0, 7.8, 1.5, 0.05, 0.05), (1.6, 0.9, 5.4, 1.1, 0.24, -0.26),
        (-1.5, 0.7, 5.8, 1.15, -0.25, -0.18), (0.4, -1.6, 4.6, 0.95, 0.28, 0.22),
        (-0.9, -1.2, 4.0, 0.85, -0.22, 0.28)
    ]):
        add_cone(L, f"C{i}", (ox, oy, h * 0.42), r, 0.06, h, ice if i % 2 == 0 else glow, 6, (rx, ry, 0))
    export_kit("ES_CrystalCluster", L)

    # 8. ES_FrostPineTreeA & B — Realistic multi-branch drooping snowy Nordic pines (NOT flat cones!)
    for tag, h_trunk, tiers in (("ES_FrostPineTreeA", 4.6, 5), ("ES_FrostPineTreeB", 5.8, 6)):
        reset_scene(); stone, wood, snow, ice, glow, win, rock, pine = mats(); L = []
        add_cyl(L, "Trunk", (0, 0, h_trunk * 0.45), 0.45, h_trunk + 3.0, wood, 8)
        for t in range(tiers):
            z = h_trunk * 0.55 + t * 2.15
            rad = (tiers - t) * 0.85 + 0.75
            # 6 drooping bough clusters per tier for organic realistic pine silhouette!
            boughs = 6 if t < tiers - 1 else 4
            for b in range(boughs):
                a = b * (math.pi * 2.0 / boughs) + t * 0.55
                bx, by = math.cos(a) * rad * 0.55, math.sin(a) * rad * 0.55
                add_cone(L, f"Bough{t}_{b}", (bx, by, z), rad * 0.58, 0.08, 2.2, pine, 5, (math.sin(a) * 0.55, -math.cos(a) * 0.55, a))
                add_cone(L, f"Snow{t}_{b}",  (bx, by, z + 0.28), rad * 0.52, 0.06, 1.7, snow, 5, (math.sin(a) * 0.52, -math.cos(a) * 0.52, a))
        add_cone(L, "Crown", (0, 0, h_trunk * 0.55 + tiers * 2.15), 1.1, 0.05, 3.0, snow, 6)
        export_kit(tag, L)

    # 9. ES_GlacierArch & ES_IcebergRockA
    reset_scene(); stone, wood, snow, ice, glow, win, rock, pine = mats(); L = []
    add_cone(L, "LegL", (-11.0, 0, 5.5), 5.8, 2.6, 20.0, ice, 8, (0, 0.30, 0))
    add_cone(L, "LegR", ( 11.0, 0, 5.5), 5.8, 2.6, 20.0, ice, 8, (0, -0.30, 0))
    add_box(L, "Span", (0, 0, 14.2), (21.5, 5.4, 3.8), ice, bevel=0.35)
    add_box(L, "SnowSpan", (0, 0, 16.4), (22.0, 5.8, 1.3), snow)
    add_icicles(L, -8.5, 8.5, 0, 12.3, 12, ice)
    export_kit("ES_GlacierArch", L)

    reset_scene(); stone, wood, snow, ice, glow, win, rock, pine = mats(); L = []
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=3, radius=5.2, location=(0, 0, 1.4))
    o = bpy.context.active_object
    o.name = "Iceberg"
    for v in o.data.vertices:
        v.co.x *= 1.40 + 0.32 * math.sin(v.co.y * 1.4 + v.co.z)
        v.co.y *= 1.18 + 0.28 * math.cos(v.co.x * 1.2)
        v.co.z *= 1.65 if v.co.z > 0 else 0.9
    o.data.materials.append(ice)
    L.append(o)
    export_kit("ES_IcebergRockA", L)

    # 10. ES_AuroraSkyCurtain — Real Curved 3D Wave-Ribbon Mesh for the Aurora Borealis (NO flat quads!)
    reset_scene(); stone, wood, snow, ice, glow, win, rock, pine = mats(); L = []
    mesh = bpy.data.meshes.new("ES_AuroraSkyCurtain")
    obj = bpy.data.objects.new("ES_AuroraSkyCurtain", mesh)
    bpy.context.collection.objects.link(obj)
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    segs_x, segs_y = 48, 8
    grid = []
    for iy in range(segs_y + 1):
        row = []
        v = iy / segs_y
        for ix in range(segs_x + 1):
            u = ix / segs_x
            x = (u - 0.5) * 620.0
            y = math.sin(u * math.pi * 2.4) * 68.0 + math.cos(u * math.pi * 4.5) * 26.0
            z = v * 115.0
            row.append(bm.verts.new((x, y, z)))
        grid.append(row)
    for iy in range(segs_y):
        for ix in range(segs_x):
            f = bm.faces.new((grid[iy][ix], grid[iy][ix + 1], grid[iy + 1][ix + 1], grid[iy + 1][ix]))
            u0, u1 = ix / segs_x, (ix + 1) / segs_x
            v0, v1 = iy / segs_y, (iy + 1) / segs_y
            f.loops[0][uv_layer].uv = (u0, v0)
            f.loops[1][uv_layer].uv = (u1, v0)
            f.loops[2][uv_layer].uv = (u1, v1)
            f.loops[3][uv_layer].uv = (u0, v1)
    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()
    obj.data.materials.append(glow)
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    path = os.path.join(OUT_DIR, "ES_AuroraSkyCurtain.fbx")
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={'MESH'},
        apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
        use_space_transform=True, bake_space_transform=True,
        axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', add_leaf_bones=False
    )
    print("Exported curved 3D Aurora Curtain:", path)

    print("ALL 19 ULTRA-DETAILED ISLA ESCARCHA MODELS EXPORTED!")


if __name__ == "__main__":
    build_all()
