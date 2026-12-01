import os
import math
import bpy
import bmesh

BASE_DIR = "/home/bonnycr/Proyectos/ProyectoGame/PiratesLegends"
OUT_DIR  = os.path.join(BASE_DIR, "Assets/_PirateLegends/Art/Environment/CoronaNegraIsland/Models")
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


def add_cyl(L, name, loc, rad, height, mat, verts=10, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=rad, depth=height, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.data.materials.append(mat)
    L.append(o)
    return o


def add_cone(L, name, loc, r1, r2, height, mat, verts=6, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r1, radius2=r2, depth=height, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.data.materials.append(mat)
    L.append(o)
    return o


def add_chain(L, name, p0, p1, mat, links=10, rad=0.22):
    dx, dy, dz = p1[0] - p0[0], p1[1] - p0[1], p1[2] - p0[2]
    dist = math.sqrt(dx * dx + dy * dy + dz * dz)
    if dist < 0.01:
        return
    seg_len = dist / links
    yaw = math.atan2(dy, dx)
    pitch = math.atan2(dz, math.hypot(dx, dy))
    for i in range(links):
        t = (i + 0.5) / links
        sag = -math.sin(t * math.pi) * dist * 0.08
        px = p0[0] + dx * t
        py = p0[1] + dy * t
        pz = p0[2] + dz * t + sag
        rot = (math.pi * 0.5 if i % 2 == 0 else 0.0, -pitch, yaw)
        add_box(L, f"{name}_{i}", (px, py, pz), (seg_len * 1.15, rad * 1.4, rad * 1.4), mat, rot)


def export_upright(name, objs, smooth_dome=False):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1:
        bpy.ops.object.join()
    joined = bpy.context.active_object
    joined.name = name
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    if not smooth_dome:
        bm = bmesh.new()
        bm.from_mesh(joined.data)
        uv_layer = bm.loops.layers.uv.verify()
        for f in bm.faces:
            n = f.normal
            ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
            for loop in f.loops:
                v = loop.vert.co
                if az >= ax and az >= ay:
                    loop[uv_layer].uv = (v.x * 0.16, v.y * 0.16)
                elif ax >= ay:
                    loop[uv_layer].uv = (v.y * 0.16, v.z * 0.16)
                else:
                    loop[uv_layer].uv = (v.x * 0.16, v.z * 0.16)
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
            get_mat("CN_CursedStone",  (0.11, 0.10, 0.13, 1)),
            get_mat("CN_BlackIron",    (0.13, 0.12, 0.15, 1)),
            get_mat("CN_CrimsonGlow",  (0.95, 0.08, 0.06, 1)),
            get_mat("CN_DarkBasalt",   (0.08, 0.07, 0.10, 1)),
            get_mat("CN_CharredBone",  (0.42, 0.37, 0.31, 1)),
        )

    # 1. CN_BlackCrownGate — Colossal 42m Horned Obsidian Portcullis Gate with buttresses & iron teeth!
    reset_scene(); stone, iron, glow, rock, bone = mats(); L = []
    for sx in (-10.0, 10.0):
        add_box(L, "Skirt", (sx, 0, -5.5), (6.6, 6.8, 11.0), stone)
        add_box(L, "Pylon", (sx, 0, 11.0), (5.4, 5.6, 22.0), stone, bevel=0.22)
        # Heavy angled Gothic buttresses on each pylon
        for by in (-3.2, 3.2):
            add_box(L, "Butt", (sx, by, 7.5), (2.2, 2.6, 15.0), stone, (0.14 if by < 0 else -0.14, 0, 0), bevel=0.12)
        add_box(L, "Band1", (sx, 0, 9.5),  (6.0, 6.2, 1.1), iron)
        add_box(L, "Band2", (sx, 0, 18.5), (6.2, 6.4, 1.4), iron)
        add_cone(L, "Spire", (sx, 0, 29.0), 3.1, 0.12, 15.0, iron, 6)
        add_box(L, "Rune",  (sx, -2.9, 12.0), (0.45, 0.2, 15.0), glow)
    # Pointed Gothic Arch & Jagged Portcullis Teeth
    add_box(L, "ArchL", (-4.8, 0, 17.6), (11.5, 4.4, 3.2), stone, (0, -0.34, 0), bevel=0.18)
    add_box(L, "ArchR", ( 4.8, 0, 17.6), (11.5, 4.4, 3.2), stone, (0,  0.34, 0), bevel=0.18)
    add_box(L, "IronCrownBar", (0, 0, 20.6), (22.5, 4.8, 1.6), iron)
    for tx in range(-6, 7, 2):
        add_cone(L, f"Tooth{tx}", (tx * 1.15, 0, 13.8), 0.36, 0.04, 4.2, iron, 5, (math.pi, 0, 0))
    for i, (cx, ch) in enumerate([(-7.2, 6.5), (-3.8, 8.8), (0.0, 12.5), (3.8, 8.8), (7.2, 6.5)]):
        add_cone(L, f"CrownSpike{i}", (cx, 0, 21.0 + ch * 0.5), 1.25, 0.07, ch, iron if i != 2 else glow, 5)
    export_upright("CN_BlackCrownGate", L)

    # 2. CN_FortressWall & CN_SpikedBastion (Weathered jagged dark ramparts + iron cheval-de-frise spikes)
    reset_scene(); stone, iron, glow, rock, bone = mats(); L = []
    add_box(L, "Skirt", (0, 0, -5.0), (19.0, 5.2, 10.0), stone)
    add_box(L, "Wall",  (0, 0, 6.5), (18.4, 4.2, 13.0), stone, bevel=0.16)
    for bx in (-7.2, 0.0, 7.2):
        add_box(L, "Buttress", (bx, -2.5, 5.5), (1.8, 2.2, 11.5), stone, (0.14, 0, 0), bevel=0.1)
    add_box(L, "Trim",  (0, 0, 13.2), (19.0, 4.8, 1.2), iron)
    for mx in (-7.2, -3.6, 0.0, 3.6, 7.2):
        add_cone(L, "SpikeTop", (mx, -1.2, 16.4), 0.95, 0.06, 5.6, iron, 5)
        add_cone(L, "SpikeLow", (mx, -3.4, 2.2), 0.38, 0.04, 5.2, iron, 5, (0.95, 0, 0))
    export_upright("CN_FortressWall", L)

    reset_scene(); stone, iron, glow, rock, bone = mats(); L = []
    add_cyl(L, "Skirt", (0, 0, -5.0), 7.8, 10.0, stone, 8)
    add_cyl(L, "Body",  (0, 0, 9.5), 6.8, 19.0, stone, 8)
    for i in range(8):
        a = i * math.pi * 0.25
        add_box(L, f"Rib{i}", (math.cos(a) * 6.9, math.sin(a) * 6.9, 9.0), (1.2, 1.6, 18.0), iron, (0, 0, a))
    add_cyl(L, "Crown", (0, 0, 19.8), 7.6, 2.0, iron, 8)
    add_cone(L, "Spire", (0, 0, 27.5), 3.8, 0.12, 14.0, iron, 6)
    for i in range(4):
        a = i * math.pi * 0.5 + math.pi * 0.25
        add_box(L, f"Slit{i}", (math.cos(a) * 6.75, math.sin(a) * 6.75, 11.0), (0.35, 0.35, 10.0), glow)
    export_upright("CN_SpikedBastion", L)

    # 3. CN_DreadWatchtower (Ominous Dark Gothic Spire with Iron Cage Balcony)
    reset_scene(); stone, iron, glow, rock, bone = mats(); L = []
    add_box(L, "Skirt", (0, 0, -5.0), (9.2, 9.2, 10.0), stone)
    add_cyl(L, "Shaft", (0, 0, 12.0), 3.8, 24.0, stone, 8)
    for i in range(4):
        a = i * math.pi * 0.5
        add_box(L, f"Butt{i}", (math.cos(a) * 4.2, math.sin(a) * 4.2, 8.0), (1.5, 2.6, 16.0), stone, (0, 0, a), bevel=0.1)
    add_cyl(L, "Deck",  (0, 0, 24.8), 5.6, 2.2, iron, 8)
    for i in range(8):
        a = i * math.pi * 0.25
        add_cone(L, f"Horn{i}", (math.cos(a) * 5.2, math.sin(a) * 5.2, 27.5), 0.45, 0.05, 4.2, iron, 5)
    add_cyl(L, "Core",  (0, 0, 27.8), 1.4, 4.4, glow, 6)
    add_cone(L, "Roof", (0, 0, 34.0), 5.8, 0.10, 10.5, iron, 8)
    export_upright("CN_DreadWatchtower", L)

    # 4. APOCALYPTIC RUINS (REPLACING ALL NORMAL HOUSES!):
    # 4a. CN_RuinedGothicCathedral — Shattered war-torn Gothic cathedral arches open to the black sky!
    reset_scene(); stone, iron, glow, rock, bone = mats(); L = []
    add_box(L, "Floor", (0, 0, -2.5), (17.0, 24.0, 5.5), stone, bevel=0.14)
    # 4 pairs of colossal Gothic buttressed columns + broken pointed rib arches
    for idx, py in enumerate((-9.5, -3.2, 3.2, 9.5)):
        hL = 14.5 if idx != 2 else 9.5   # asymmetric battle-damaged ruin heights!
        hR = 14.5 if idx != 1 else 10.5
        add_box(L, f"ColL{idx}", (-7.2, py, hL * 0.5), (2.4, 2.4, hL), stone, bevel=0.14)
        add_box(L, f"ColR{idx}", ( 7.2, py, hR * 0.5), (2.4, 2.4, hR), stone, bevel=0.14)
        add_box(L, f"ButtL{idx}", (-8.8, py, hL * 0.35), (2.2, 1.5, hL * 0.72), stone, (0, 0.18, 0), bevel=0.1)
        add_box(L, f"ButtR{idx}", ( 8.8, py, hR * 0.35), (2.2, 1.5, hR * 0.72), stone, (0, -0.18, 0), bevel=0.1)
        if idx in (0, 3):
            # Intact soaring pointed Gothic arch ribs!
            add_box(L, f"RibL{idx}", (-3.5, py, 16.5), (8.6, 1.5, 1.8), stone, (0, -0.58, 0), bevel=0.1)
            add_box(L, f"RibR{idx}", ( 3.5, py, 16.5), (8.6, 1.5, 1.8), stone, (0,  0.58, 0), bevel=0.1)
            add_cone(L, f"Finial{idx}", (0, py, 20.6), 0.75, 0.06, 4.5, iron, 5)
        else:
            # Jagged broken arch stubs!
            add_box(L, f"StubL{idx}", (-5.4, py, hL + 1.2), (4.2, 1.4, 1.6), stone, (0, -0.52, 0))
            add_box(L, f"StubR{idx}", ( 5.2, py, hR + 1.0), (3.8, 1.4, 1.6), stone, (0,  0.55, 0))
    # Jagged crumbled side walls + central burning blood-altar
    add_box(L, "WallL", (-7.4, -6.4, 3.2), (1.4, 6.2, 6.4), stone, bevel=0.1)
    add_box(L, "WallR", ( 7.4,  6.4, 3.8), (1.4, 6.2, 7.6), stone, bevel=0.1)
    add_box(L, "BackWall", (0, 10.6, 6.8), (14.5, 1.8, 13.6), stone, bevel=0.14)
    add_box(L, "Altar", (0, 5.5, 1.3), (4.2, 2.6, 2.2), iron, bevel=0.1)
    add_cone(L, "AltarFlame", (0, 5.5, 3.2), 0.7, 0.08, 2.2, glow, 6)
    export_upright("CN_RuinedGothicCathedral", L)

    # 4b. CN_ChainedObsidianMonolith — Terrifying floating fractured monolith bound by 4 heavy iron chains!
    reset_scene(); stone, iron, glow, rock, bone = mats(); L = []
    add_cyl(L, "CraterPlinth", (0, 0, -1.5), 8.2, 4.5, rock, 8)
    add_cone(L, "LowerShard", (0, 0, 3.8), 3.6, 1.4, 6.5, rock, 5)
    # Floating fractured upper monolith with glowing crimson core inside!
    add_cone(L, "FloatTop", (0, 0, 16.5), 3.2, 0.25, 16.0, rock, 5, (0.05, -0.04, 0.3))
    add_cone(L, "FloatBot", (0, 0, 7.8), 3.2, 0.35, 5.5, rock, 5, (math.pi + 0.05, -0.04, 0.3))
    add_cyl(L, "BloodCore", (0, 0, 11.8), 1.45, 7.5, glow, 6)
    # 4 heavy iron anchor pylons + 4 forged chains restraining the monolith!
    for i in range(4):
        a = i * math.pi * 0.5 + math.pi * 0.25
        px, py = math.cos(a) * 7.8, math.sin(a) * 7.8
        add_box(L, f"Pylon{i}", (px, py, 2.8), (1.8, 1.8, 6.5), iron, (0, 0, a), bevel=0.1)
        add_chain(L, f"Chain{i}", (px * 0.92, py * 0.92, 5.2), (math.cos(a) * 2.2, math.sin(a) * 2.2, 14.5), iron, links=9, rad=0.28)
    export_upright("CN_ChainedObsidianMonolith", L)

    # 4c. CN_SacrificialAltar — Tiered Obsidian Dais surrounded by colossal curving bone/iron rib-spikes!
    reset_scene(); stone, iron, glow, rock, bone = mats(); L = []
    add_cyl(L, "Base1", (0, 0, -1.5), 9.5, 4.2, stone, 8)
    add_cyl(L, "Base2", (0, 0, 1.2), 6.8, 1.6, stone, 8)
    add_box(L, "Slab",  (0, 0, 2.8), (4.6, 2.6, 1.6), iron, bevel=0.12)
    add_cyl(L, "Basin", (0, 0, 3.7), 1.15, 0.45, glow, 8)
    for i in range(6):
        a = i * (math.pi * 2.0 / 6.0)
        rx, ry = math.cos(a) * 6.4, math.sin(a) * 6.4
        # Curving rib-like bone/obsidian monoliths looming inward over the altar!
        add_cone(L, f"RibLow{i}", (rx, ry, 4.2), 1.15, 0.65, 7.5, bone, 5, (math.sin(a) * 0.28, -math.cos(a) * 0.28, a))
        add_cone(L, f"RibTop{i}", (rx * 0.78, ry * 0.78, 9.4), 0.68, 0.08, 6.2, bone, 5, (-math.sin(a) * 0.45, math.cos(a) * 0.45, a))
    export_upright("CN_SacrificialAltar", L)

    # 4d. CN_IronTortureCage — Sinister blackened-iron gallows with hanging spiked gibbet cages!
    reset_scene(); stone, iron, glow, rock, bone = mats(); L = []
    add_box(L, "Base", (0, 0, -2.0), (4.6, 4.6, 4.5), stone, bevel=0.12)
    add_box(L, "Post", (0, 0, 6.5), (1.1, 1.1, 13.5), iron)
    add_box(L, "Crossbar", (0, 0, 12.6), (8.2, 0.85, 0.85), iron)
    add_cone(L, "TopSpike", (0, 0, 14.8), 0.55, 0.05, 3.4, iron, 5)
    for sx in (-3.2, 3.2):
        add_chain(L, f"Hang{sx}", (sx, 0, 12.2), (sx, 0, 8.2), iron, links=6, rad=0.16)
        # Spiked iron gibbet cage
        add_cyl(L, f"CageTop{sx}", (sx, 0, 8.0), 1.25, 0.25, iron, 8)
        add_cyl(L, f"CageBot{sx}", (sx, 0, 4.6), 1.25, 0.25, iron, 8)
        for b in range(6):
            ba = b * (math.pi * 2.0 / 6.0)
            add_cyl(L, f"Bar{sx}_{b}", (sx + math.cos(ba) * 1.15, math.sin(ba) * 1.15, 6.3), 0.09, 3.4, iron, 5)
        add_box(L, f"Relic{sx}", (sx, 0, 5.4), (0.85, 0.85, 1.1), bone)
    export_upright("CN_IronTortureCage", L)

    # 4e. CN_ShatteredFortressKeep — War-torn obsidian warlord citadel bastion (NO normal house roof!)
    reset_scene(); stone, iron, glow, rock, bone = mats(); L = []
    add_box(L, "Skirt", (0, 0, -5.0), (17.5, 17.5, 10.0), stone)
    add_box(L, "Keep",  (0, 0, 7.5), (15.5, 15.5, 15.0), stone, bevel=0.18)
    for cx in (-7.6, 7.6):
        for cy in (-7.6, 7.6):
            add_cyl(L, "CornerTurret", (cx, cy, 10.5), 2.8, 21.0, stone, 8)
            add_cone(L, "TurretSpire", (cx, cy, 24.5), 2.9, 0.1, 8.5, iron, 6)
    add_box(L, "CrownBand", (0, 0, 15.4), (16.4, 16.4, 1.4), iron)
    for sx in (-4.5, 0.0, 4.5):
        add_box(L, "Slit", (sx, -7.8, 8.2), (0.55, 0.25, 6.5), glow)
    export_upright("CN_ShatteredFortressKeep", L)

    # 5. CN_SkullObelisk, CN_CrimsonBrazier, CN_WarshipWreck, CN_ObsidianBridgeArch, CN_BossThroneAltar
    reset_scene(); stone, iron, glow, rock, bone = mats(); L = []
    add_box(L, "Base", (0, 0, -3.0), (6.2, 6.2, 7.0), stone, bevel=0.16)
    add_cone(L, "Obelisk", (0, 0, 10.5), 2.5, 0.20, 20.0, stone, 4)
    add_cone(L, "Core",    (0, 0, 12.8), 1.2, 0.10, 12.5, glow, 6)
    add_cyl(L, "Ring1",    (0, 0, 15.2), 3.2, 0.42, iron, 12, (0.38, 0.25, 0))
    add_cyl(L, "Ring2",    (0, 0, 12.0), 3.6, 0.38, iron, 12, (-0.35, 0.42, 0))
    export_upright("CN_SkullObelisk", L)

    reset_scene(); stone, iron, glow, rock, bone = mats(); L = []
    add_box(L, "Base", (0, 0, -2.0), (2.6, 2.6, 4.5), stone, bevel=0.1)
    add_cyl(L, "Pillar", (0, 0, 2.8), 0.78, 5.4, iron, 6)
    add_cone(L, "Bowl", (0, 0, 6.0), 0.72, 1.85, 1.6, iron, 8)
    for i in range(6):
        a = i * (math.pi * 2.0 / 6.0)
        add_cone(L, f"Claw{i}", (math.cos(a) * 1.7, math.sin(a) * 1.7, 7.2), 0.28, 0.04, 2.2, iron, 5)
    add_cone(L, "FlameCore", (0, 0, 7.6), 1.15, 0.08, 3.0, glow, 6)
    export_upright("CN_CrimsonBrazier", L)

    reset_scene(); stone, iron, glow, rock, bone = mats(); L = []
    add_box(L, "Hull", (0, 0, 2.4), (8.8, 23.0, 5.6), iron, (0.22, -0.26, 0.12), bevel=0.35)
    add_cyl(L, "Mast", (0, -2.5, 10.5), 0.50, 17.5, iron, 8, (0.22, -0.26, 0.12))
    for i in range(6):
        add_cone(L, f"Spike{i}", (-4.2 + i * 1.8, -5.5 + i * 2.2, 4.8), 2.3, 0.08, 12.5, rock, 5, (0.26, -0.32, i))
    export_upright("CN_WarshipWreck", L)

    reset_scene(); stone, iron, glow, rock, bone = mats(); L = []
    add_cone(L, "LegL", (-13.0, 0, 7.5), 6.8, 3.0, 24.0, stone, 7, (0, 0.28, 0))
    add_cone(L, "LegR", ( 13.0, 0, 7.5), 6.8, 3.0, 24.0, stone, 7, (0, -0.28, 0))
    add_box(L, "Span",  (0, 0, 17.2), (24.5, 6.2, 4.4), stone, bevel=0.25)
    for tx in (-8.0, -4.0, 0.0, 4.0, 8.0):
        add_cone(L, f"Spine{tx}", (tx, 0, 21.8), 0.85, 0.06, 5.5, iron, 5)
    export_upright("CN_ObsidianBridgeArch", L)

    reset_scene(); stone, iron, glow, rock, bone = mats(); L = []
    add_cyl(L, "Dais", (0, 0, 0.8), 12.5, 2.8, stone, 8)
    add_cyl(L, "Step", (0, 0, 2.4), 8.2, 1.4, iron, 8)
    add_box(L, "Seat", (0, 2.2, 4.4), (5.0, 3.4, 2.6), iron, bevel=0.14)
    add_box(L, "Back", (0, 3.8, 10.2), (5.8, 1.5, 11.2), stone, bevel=0.16)
    for sx in (-2.8, -1.4, 0.0, 1.4, 2.8):
        h = 6.2 if sx == 0 else (4.4 if abs(sx) < 2.0 else 3.2)
        add_cone(L, "Crown", (sx, 3.8, 15.8 + h * 0.5), 0.72, 0.05, h, glow if sx == 0 else iron, 5)
    export_upright("CN_BossThroneAltar", L)

    # 6. CN_ThroneCitadel_DariusVhal — COLOSSAL 96m APOCALYPTIC BLACK-CROWN FORTRESS CATHEDRAL!
    reset_scene(); stone, iron, glow, rock, bone = mats(); L = []
    add_cyl(L, "Skirt",     (0, 0, -9.0), 33.0, 18.0, stone, 12)
    add_cyl(L, "MainKeep",  (0, 0, 15.0), 27.0, 30.0, stone, 12)
    add_cyl(L, "UpperKeep", (0, 0, 38.0), 18.5, 22.0, iron, 12)
    add_cone(L, "CentralSpire", (0, 0, 68.0), 13.5, 0.25, 42.0, iron, 8)
    add_cyl(L, "CrimsonCore",   (0, 0, 40.0), 4.2, 48.0, glow, 8)
    # 8 Ribbed Gothic Cathedral Buttress Towers + Flying Arches + Iron Crown Spires!
    for i in range(8):
        a = i * (math.pi * 2.0 / 8.0)
        tx, ty = math.cos(a) * 25.5, math.sin(a) * 25.5
        add_cyl(L, f"Tower{i}",    (tx, ty, 19.0), 5.0, 38.0, stone, 8)
        add_cone(L, f"Spire{i}",   (tx, ty, 47.0), 5.2, 0.12, 24.0, iron, 6)
        add_box(L, f"Buttress{i}", (tx * 0.74, ty * 0.74, 28.0), (2.4, 10.5, 2.8), iron, (0.48, 0, a + math.pi * 0.5))
        add_box(L, f"Slit{i}",     (tx * 1.18, ty * 1.18, 19.0), (0.65, 0.65, 24.0), glow)
    # Colossal Horned Front Portal Arch
    for sx in (-7.5, 7.5):
        add_box(L, f"GatePier{sx}", (sx, -27.5, 11.0), (4.0, 4.5, 22.0), iron, bevel=0.14)
        add_cone(L, f"GateHorn{sx}", (sx, -27.5, 26.5), 2.2, 0.08, 10.5, iron, 5)
    add_box(L, "GateLintel", (0, -27.5, 20.5), (18.5, 4.5, 3.2), iron, bevel=0.14)
    export_upright("CN_ThroneCitadel_DariusVhal", L)

    # 7. CN_FloatingBlackCrown — Colossal rotating obsidian crown ring above the Citadel!
    reset_scene(); stone, iron, glow, rock, bone = mats(); L = []
    segs = 16
    for i in range(segs):
        a = (i / segs) * math.pi * 2.0
        x, y = math.cos(a) * 20.0, math.sin(a) * 20.0
        add_box(L, f"Band{i}", (x, y, 0), (8.8, 2.4, 3.8), iron, (0, 0, a + math.pi * 0.5))
        if i % 2 == 0:
            add_cone(L, f"Prong{i}", (x, y, 6.8), 2.4, 0.10, 13.0, glow if i % 4 == 0 else iron, 5)
    export_upright("CN_FloatingBlackCrown", L)

    # 8. CN_DeadTwistedTree & CN_ObsidianSpireRockA/B
    reset_scene(); stone, iron, glow, rock, bone = mats(); L = []
    add_cyl(L, "Trunk", (0, 0, 3.8), 0.72, 9.2, rock, 7, (0.14, -0.09, 0))
    for b, (rx, ry, rz, h) in enumerate([(0.65, 0.42, 0, 6.2), (-0.75, 0.52, 1.5, 5.4), (0.55, -0.62, 3.1, 5.8), (-0.52, -0.55, 4.7, 4.6)]):
        add_cone(L, f"Branch{b}", (math.cos(rz) * 1.7, math.sin(rz) * 1.7, 7.8), 0.40, 0.04, h, rock, 5, (rx, ry, rz))
    export_upright("CN_DeadTwistedTree", L)

    for tag, h_mult, rad in (("CN_ObsidianSpireRockA", 3.1, 4.8), ("CN_ObsidianSpireRockB", 2.1, 6.5)):
        reset_scene(); stone, iron, glow, rock, bone = mats(); L = []
        add_cone(L, "Main", (0, 0, rad * h_mult * 0.42), rad, 0.22, rad * h_mult, rock, 6, (0.09, -0.07, 0))
        add_cone(L, "Sub",  (rad * 0.65, rad * 0.3, rad * h_mult * 0.28), rad * 0.58, 0.14, rad * h_mult * 0.68, rock, 5, (-0.16, 0.19, 0.5))
        add_cone(L, "Sub2", (-rad * 0.55, -rad * 0.35, rad * h_mult * 0.22), rad * 0.45, 0.12, rad * h_mult * 0.52, rock, 5, (0.14, -0.22, 1.2))
        export_upright(tag, L)

    # 9. CN_ApocalypticSkyDome — Localized Hemisphere Dome (radius 1320m, height 840m) ONLY over Corona Negra!
    reset_scene()
    sky_mat = get_mat("CN_BlackSkyMat", (0.02, 0.01, 0.03, 1))
    bpy.ops.mesh.primitive_uv_sphere_add(segments=48, ring_count=24, radius=1.0, location=(0, 0, 0))
    dome = bpy.context.active_object
    dome.name = "CN_ApocalypticSkyDome"
    bm = bmesh.new()
    bm.from_mesh(dome.data)
    # Keep upper hemisphere + slight dip below sea level (-0.06) so no horizon gap ever shows
    to_del = [v for v in bm.verts if v.co.z < -0.08]
    bmesh.ops.delete(bm, geom=to_del, context='VERTS')
    for v in bm.verts:
        v.co.x *= 1320.0
        v.co.y *= 1320.0
        v.co.z *= 840.0
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(dome.data)
    bm.free()
    for poly in dome.data.polygons:
        poly.use_smooth = True
    dome.data.materials.append(sky_mat)
    export_upright("CN_ApocalypticSkyDome", [dome], smooth_dome=True)

    print("ALL 19 APOCALYPTIC CORONA NEGRA 3D MODELS + LOCALIZED SKY DOME EXPORTED!")


if __name__ == "__main__":
    build_all()
