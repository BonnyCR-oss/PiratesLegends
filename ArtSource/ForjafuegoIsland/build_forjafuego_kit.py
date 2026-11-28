"""Run in headless Blender:
    blender -b --python ArtSource/ForjafuegoIsland/build_forjafuego_kit.py
Handmade low-poly stylized volcanic forge & artillery kit for Isla Forjafuego (GDD v6),
matching the shared metre scale and stylized low-poly look of StarterIsland.
"""
import bpy, math, random, os
from mathutils import Vector

random.seed(42)
ROOT = '/home/bonnycr/Proyectos/ProyectoGame/PiratesLegends'
OUT = ROOT + '/Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Models'
os.makedirs(OUT, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

palette = {
    'BasaltDark':  (0.11, 0.10, 0.11, 1.0),
    'BasaltMid':   (0.20, 0.18, 0.18, 1.0),
    'BasaltWarm':  (0.30, 0.23, 0.20, 1.0),
    'WoodCharred': (0.16, 0.10, 0.06, 1.0),
    'WoodTimber':  (0.36, 0.21, 0.11, 1.0),
    'WoodPlank':   (0.49, 0.31, 0.16, 1.0),
    'IronDark':    (0.08, 0.09, 0.11, 1.0),
    'Bronze':      (0.55, 0.36, 0.14, 1.0),
    'RoofSlate':   (0.22, 0.12, 0.10, 1.0),
    'BannerRed':   (0.62, 0.10, 0.08, 1.0),
    'KegRed':      (0.54, 0.12, 0.09, 1.0),
    'CanvasWarm':  (0.76, 0.65, 0.45, 1.0),
    'WindowGlow':  (1.00, 0.72, 0.28, 1.0),
    'EmberGlow':   (1.00, 0.34, 0.04, 1.0),
    'LavaCore':    (1.00, 0.56, 0.10, 1.0),
}

mats = {}
for name, col in palette.items():
    m = bpy.data.materials.new('FF_' + name)
    m.diffuse_color = col
    m.use_nodes = True
    bsdf = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    bsdf.inputs['Base Color'].default_value = col
    bsdf.inputs['Roughness'].default_value = 0.45 if 'Iron' in name or 'Bronze' in name else 0.85
    if 'Iron' in name or 'Bronze' in name:
        bsdf.inputs['Metallic'].default_value = 0.72
    if name in ('EmberGlow', 'LavaCore', 'WindowGlow'):
        if 'Emission Color' in bsdf.inputs:
            bsdf.inputs['Emission Color'].default_value = col
            bsdf.inputs['Emission Strength'].default_value = 3.5 if name == 'LavaCore' else (1.8 if name == 'WindowGlow' else 2.2)
    mats[name] = m

parts = []

def finish_part(o, name, mat):
    o.name = name
    o.data.materials.append(mats[mat])
    parts.append(o)
    return o

def box(name, p, s, mat='BasaltMid', rot=None, bevel=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=p)
    o = bpy.context.object
    o.scale = s
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if rot:
        o.rotation_euler = rot
    if bevel > 0:
        mod = o.modifiers.new('Bevel', 'BEVEL')
        mod.width = bevel
        mod.segments = 1
        bpy.ops.object.modifier_apply(modifier=mod.name)
    return finish_part(o, name, mat)

def cyl(name, p, r, d, mat='WoodCharred', vertices=10, rot=None):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=r, depth=d, location=p)
    o = bpy.context.object
    if rot:
        o.rotation_euler = rot
    return finish_part(o, name, mat)

def cone(name, p, r1, r2, d, mat='BasaltDark', vertices=8, rot=None):
    bpy.ops.mesh.primitive_cone_add(vertices=vertices, radius1=r1, radius2=r2, depth=d, location=p)
    o = bpy.context.object
    if rot:
        o.rotation_euler = rot
    return finish_part(o, name, mat)

def sphere(name, p, r, mat='IronDark', seg=10, ring=6):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=ring, radius=r, location=p)
    return finish_part(bpy.context.object, name, mat)

def beam(name, a, b, r=0.08, mat='WoodCharred', vertices=8):
    a, b = Vector(a), Vector(b)
    o = cyl(name, (a + b) / 2, r, (b - a).length, mat, vertices)
    o.rotation_euler = (b - a).to_track_quat('Z', 'Y').to_euler()
    return o

def rock_chunk(name, p, sx, sy, sz, mat='BasaltDark', seed=1):
    rng = random.Random(seed)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1.0, location=p)
    o = bpy.context.object
    for v in o.data.vertices:
        n = 0.78 + 0.42 * rng.random()
        v.co.x *= sx * n
        v.co.y *= sy * n
        v.co.z *= sz * (0.7 + 0.45 * rng.random())
        if v.co.z < -sz * 0.45:
            v.co.z = -sz * 0.45
    o.data.update()
    return finish_part(o, name, mat)

def export(name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts:
        o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    o = bpy.context.object
    o.name = name
    scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    # Assign clean world-scale box UVs (0.35 repeats per metre) so PBR stone/wood/roof textures never stretch
    me = o.data
    uv_layer = me.uv_layers.active or me.uv_layers.new(name='UVMap')
    uv_scale = 0.35
    for poly in me.polygons:
        n = poly.normal
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        for li in poly.loop_indices:
            v = me.vertices[me.loops[li].vertex_index].co
            if az >= ax and az >= ay:
                uv_layer.data[li].uv = (v.x * uv_scale, v.y * uv_scale)
            elif ax >= ay:
                uv_layer.data[li].uv = (v.y * uv_scale, v.z * uv_scale)
            else:
                uv_layer.data[li].uv = (v.x * uv_scale, v.z * uv_scale)
    # Deduplicate materials
    old = list(o.data.materials)
    uniq = []
    remap = {}
    for i, m in enumerate(old):
        if m not in uniq:
            uniq.append(m)
        remap[i] = uniq.index(m)
    ids = [remap[p.material_index] for p in o.data.polygons]
    o.data.materials.clear()
    for m in uniq:
        o.data.materials.append(m)
    for p, idx in zip(o.data.polygons, ids):
        p.material_index = idx
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(OUT, name + '.fbx'),
        use_selection=True,
        object_types={'MESH'},
        add_leaf_bones=False,
        bake_anim=False,
        axis_forward='-Z',
        axis_up='Y',
        use_space_transform=True,
        bake_space_transform=True,
        apply_scale_options='FBX_SCALE_ALL',
        use_mesh_modifiers=True,
    )
    tris = sum(len(p.vertices) - 2 for p in o.data.polygons)
    print(f'EXPORTED {name}.fbx ({tris} tris, {len(uniq)} mats)')
    bpy.data.objects.remove(o, do_unlink=True)
    parts.clear()

# ==============================================================================
# 1. FF_ArtilleryWorkshop — Monumental Taller de Artillería (GDD Shop)
# ==============================================================================
# Heavy basalt stone foundation & front steps
box('BaseStone', (0, 0.2, 0.55), (12.4, 10.6, 1.1), 'BasaltDark', bevel=0.06)
box('PorchDeck', (0, -5.8, 0.65), (11.6, 2.8, 0.26), 'WoodPlank', bevel=0.02)
for i in range(4):
    box('Step', (0, -7.45 - i * 0.42, 0.55 - i * 0.16), (3.6, 0.46, 0.22), 'BasaltWarm', bevel=0.02)
# Stone corner piers & timber pillars
for x in (-5.7, -2.0, 2.0, 5.7):
    for y in (-4.6, 4.9):
        if abs(x) < 3 and y < 0:
            continue
        box('PierBase', (x, y, 1.8), (0.85, 0.85, 1.5), 'BasaltMid', bevel=0.04)
        box('Post', (x, y, 3.85), (0.42, 0.42, 3.0), 'WoodCharred', bevel=0.02)
# Back and side masonry/timber walls
box('BackWallLower', (0, 4.9, 2.35), (11.6, 0.55, 2.6), 'BasaltMid', bevel=0.03)
box('BackWallUpper', (0, 4.9, 4.35), (11.4, 0.35, 1.6), 'WoodTimber')
for side in (-1, 1):
    box('SideWallLower', (side * 5.75, 0.2, 2.2), (0.55, 9.4, 2.3), 'BasaltMid', bevel=0.03)
    box('SideWallUpper', (side * 5.75, 0.2, 4.2), (0.32, 9.2, 1.7), 'WoodTimber')
# Front archway timber lintel & iron brackets
box('FrontHeader', (0, -4.6, 4.85), (12.0, 0.48, 0.55), 'WoodCharred', bevel=0.03)
box('SignBoard', (0, -5.0, 5.05), (4.6, 0.16, 0.95), 'WoodPlank', bevel=0.03)
for sx in (-2.1, 2.1):
    box('SignStrap', (sx, -5.04, 5.05), (0.18, 0.22, 1.02), 'IronDark')
# Steep forge gable roof with volcanic slate tiles
for side in (-1, 1):
    for row in range(6):
        rx = side * (0.65 + row * 1.15)
        rz = 7.65 - abs(rx) * 0.44
        box('RoofPanel', (rx, 0.0, rz), (1.32, 11.4, 0.16), 'RoofSlate', rot=(0, side * 0.41, 0), bevel=0.02)
box('RoofRidge', (0, 0.0, 7.75), (0.45, 11.7, 0.35), 'IronDark', bevel=0.03)
# Massive volcanic smelter chimney on right side
box('ChimneyBase', (4.4, 2.8, 3.2), (2.5, 2.5, 4.4), 'BasaltDark', bevel=0.05)
cone('ChimneyStack', (4.4, 2.8, 7.6), 1.25, 0.78, 4.8, 'BasaltMid', vertices=8)
box('ChimneyCap', (4.4, 2.8, 10.1), (1.8, 1.8, 0.26), 'IronDark')
box('FurnaceHearth', (3.25, 2.8, 1.75), (0.9, 1.45, 0.95), 'EmberGlow')
box('FurnaceCore', (3.15, 2.8, 1.65), (0.5, 0.95, 0.55), 'LavaCore')
# Interior artillery workbench, anvil, and cannonball racks
box('WorkBench', (-3.2, 2.6, 1.55), (3.4, 1.15, 0.92), 'WoodTimber', bevel=0.02)
cyl('AnvilStump', (-0.6, 0.8, 1.38), 0.42, 0.65, 'WoodCharred', vertices=10)
box('AnvilBody', (-0.6, 0.8, 1.85), (0.95, 0.42, 0.38), 'IronDark', bevel=0.03)
cone('AnvilHorn', (0.05, 0.8, 1.88), 0.18, 0.04, 0.52, 'IronDark', vertices=6, rot=(0, math.pi / 2, 0))
# Cannonball pyramid on porch
for ix in range(3):
    for iy in range(3):
        sphere('Ball0', (-4.2 + ix * 0.34, -5.6 + iy * 0.34, 0.94), 0.17, 'IronDark', seg=8, ring=5)
for ix in range(2):
    for iy in range(2):
        sphere('Ball1', (-4.03 + ix * 0.34, -5.43 + iy * 0.34, 1.20), 0.17, 'IronDark', seg=8, ring=5)
sphere('BallTop', (-3.86, -5.26, 1.44), 0.17, 'IronDark', seg=8, ring=5)
export('FF_ArtilleryWorkshop')

# ==============================================================================
# 2. FF_BlacksmithForge — Outdoor Volcanic Forge & Furnace
# ==============================================================================
box('ForgePlinth', (0, 0, 0.35), (4.6, 3.8, 0.7), 'BasaltDark', bevel=0.04)
box('ForgeOven', (0, 0.9, 1.45), (2.4, 1.7, 1.6), 'BasaltMid', bevel=0.05)
cone('ForgeChimney', (0, 1.0, 3.55), 0.95, 0.52, 2.8, 'BasaltDark', vertices=8)
box('ForgeCoals', (0, 0.2, 1.25), (1.4, 0.75, 0.45), 'EmberGlow')
box('ForgeCore', (0, 0.15, 1.32), (0.9, 0.45, 0.25), 'LavaCore')
cyl('QuenchTub', (-1.55, -0.75, 1.05), 0.48, 0.82, 'WoodTimber', vertices=10)
cyl('AnvilLog', (1.25, -0.75, 1.0), 0.35, 0.68, 'WoodCharred', vertices=8)
box('AnvilTop', (1.25, -0.75, 1.46), (0.82, 0.36, 0.32), 'IronDark', bevel=0.03)
export('FF_BlacksmithForge')

# ==============================================================================
# 3. FF_WatchtowerBastion — Fortified Artillery Watchtower
# ==============================================================================
cone('TowerBase', (0, 0, 2.8), 3.7, 3.0, 5.6, 'BasaltDark', vertices=8)
box('UpperDeck', (0, 0, 5.75), (6.6, 6.6, 0.38), 'WoodTimber', bevel=0.03)
# Corner posts & battlements
for sx in (-3.05, 3.05):
    for sy in (-3.05, 3.05):
        box('CornerMerlon', (sx, sy, 6.55), (0.75, 0.75, 1.25), 'BasaltMid', bevel=0.03)
        box('RoofPost', (sx * 0.88, sy * 0.88, 7.65), (0.28, 0.28, 2.8), 'WoodCharred')
for side in (-1, 1):
    box('WallX', (0, side * 3.05, 6.38), (4.6, 0.48, 0.95), 'BasaltWarm', bevel=0.02)
    box('WallY', (side * 3.05, 0, 6.38), (0.48, 4.6, 0.95), 'BasaltWarm', bevel=0.02)
cone('TowerRoof', (0, 0, 9.75), 4.4, 0.2, 2.0, 'RoofSlate', vertices=4, rot=(0, 0, math.pi / 4))
# Hanging crimson banner
box('Banner', (0, -3.38, 4.3), (1.6, 0.08, 2.6), 'BannerRed')
box('BannerRod', (0, -3.38, 5.6), (1.9, 0.12, 0.12), 'IronDark')
export('FF_WatchtowerBastion')

# ==============================================================================
# 4. FF_VolcanicBridge — Walkable Arched Basalt & Timber Bridge (18 m long)
# ==============================================================================
# Stone abutments at both ends
for sy in (-8.2, 8.2):
    box('Abutment', (0, sy, 0.3), (5.4, 2.8, 3.2), 'BasaltDark', bevel=0.06)
# Arched timber deck (gentle walkable arch)
segs = 14
for i in range(segs):
    t = (i + 0.5) / segs * 2.0 - 1.0  # -1..1
    y = t * 8.4
    z = 1.65 + (1.0 - t * t) * 1.15
    pitch = math.atan(-2.0 * t * 1.15 / 8.4)
    box('DeckPlank', (0, y, z), (4.4, 1.18, 0.26), 'WoodPlank' if i % 2 == 0 else 'WoodTimber', rot=(pitch, 0, 0), bevel=0.02)
    if i % 2 == 0:
        for sx in (-2.05, 2.05):
            box('RailPost', (sx, y, z + 0.68), (0.22, 0.22, 1.15), 'WoodCharred')
# Side stone arch ribs & handrails
for sx in (-2.05, 2.05):
    for i in range(segs - 1):
        t0 = (i + 0.5) / segs * 2.0 - 1.0
        t1 = (i + 1.5) / segs * 2.0 - 1.0
        p0 = (sx, t0 * 8.4, 1.65 + (1.0 - t0 * t0) * 1.15 + 1.12)
        p1 = (sx, t1 * 8.4, 1.65 + (1.0 - t1 * t1) * 1.15 + 1.12)
        beam('HandRail', p0, p1, r=0.08, mat='IronDark')
        b0 = (sx * 0.92, t0 * 8.4, 1.30 + (1.0 - t0 * t0) * 1.15)
        b1 = (sx * 0.92, t1 * 8.4, 1.30 + (1.0 - t1 * t1) * 1.15)
        beam('ArchRib', b0, b1, r=0.26, mat='BasaltMid', vertices=6)
export('FF_VolcanicBridge')

# ==============================================================================
# 5. FF_LavaVent — Glowing Volcanic Fissure / Crater Vent
# ==============================================================================
cyl('LavaPool', (0, 0, 0.14), 2.35, 0.28, 'EmberGlow', vertices=12)
cyl('LavaCenter', (0, 0, 0.20), 1.45, 0.24, 'LavaCore', vertices=10)
for i in range(10):
    ang = i * (2 * math.pi / 10)
    rad = 2.15 + 0.35 * ((i % 3) - 1)
    rock_chunk('VentRock', (math.cos(ang) * rad, math.sin(ang) * rad, 0.45),
               0.85, 0.72, 0.68 + (i % 3) * 0.28, 'BasaltDark' if i % 2 == 0 else 'BasaltMid', seed=100 + i)
export('FF_LavaVent')

# ==============================================================================
# 6. FF_PowderKegStack — Artillery Powder Kegs & Cannonball Pyramid
# ==============================================================================
box('Pallet', (0, 0, 0.08), (2.4, 1.9, 0.16), 'WoodCharred')
for px, py, pz in [(-0.55, -0.35, 0.62), (0.35, -0.35, 0.62), (-0.1, 0.42, 0.62)]:
    cyl('Keg', (px, py, pz), 0.36, 0.92, 'KegRed', vertices=10)
    cyl('BandTop', (px, py, pz + 0.30), 0.38, 0.09, 'IronDark', vertices=10)
    cyl('BandBot', (px, py, pz - 0.30), 0.38, 0.09, 'IronDark', vertices=10)
cyl('KegTop', (-0.1, -0.1, 1.48), 0.34, 0.86, 'KegRed', vertices=10)
cyl('BandTop2', (-0.1, -0.1, 1.75), 0.36, 0.08, 'IronDark', vertices=10)
for bx in (0.72, 1.06):
    for by in (0.18, 0.52):
        sphere('Ammo', (bx, by, 0.34), 0.17, 'IronDark', seg=8, ring=5)
sphere('AmmoTop', (0.89, 0.35, 0.58), 0.17, 'IronDark', seg=8, ring=5)
export('FF_PowderKegStack')

# ==============================================================================
# 7. FF_PirateFlagpole — Liberation Flagpole
# ==============================================================================
box('FlagBase', (0, 0, 0.35), (1.35, 1.35, 0.7), 'BasaltDark', bevel=0.04)
cyl('Mast', (0, 0, 4.4), 0.11, 8.2, 'WoodCharred', vertices=8)
cyl('Crossbar', (0, 0, 7.6), 0.06, 2.2, 'IronDark', vertices=6, rot=(0, math.pi / 2, 0))
box('FlagCloth', (1.25, 0, 7.35), (2.4, 0.06, 1.45), 'BannerRed')
sphere('Finial', (0, 0, 8.6), 0.18, 'Bronze', seg=8, ring=6)
export('FF_PirateFlagpole')

# ==============================================================================
# 8. FF_BasaltArch — Dramatic Natural Volcanic Archway (12 m span)
# ==============================================================================
for i in range(13):
    t = i / 12.0  # 0..1
    ang = math.pi * t
    x = math.cos(ang) * 6.2
    z = math.sin(ang) * 6.8 + 0.5
    sx = 1.65 - 0.35 * math.sin(ang)
    sy = 1.85 - 0.45 * math.sin(ang)
    sz = 1.65
    rock_chunk('ArchStone', (x, 0, z), sx, sy, sz, 'BasaltDark' if i % 2 == 0 else 'BasaltMid', seed=200 + i)
export('FF_BasaltArch')

# ==============================================================================
# 9. FF_HarborCrane — Dockside Artillery Loading Crane
# ==============================================================================
box('CraneBase', (0, 0, 0.45), (2.2, 2.2, 0.9), 'BasaltDark', bevel=0.04)
cyl('CraneMast', (0, 0, 3.2), 0.22, 5.6, 'WoodCharred', vertices=8)
beam('CraneBoom', (0, 0, 5.4), (0, -4.4, 7.2), r=0.14, mat='WoodTimber')
beam('CraneBrace', (0, 0, 3.2), (0, -2.6, 6.45), r=0.10, mat='WoodCharred')
beam('CraneCable', (0, -4.2, 7.1), (0, -4.2, 3.5), r=0.035, mat='IronDark', vertices=6)
box('HoistedCrate', (0, -4.2, 2.85), (1.3, 1.3, 1.25), 'WoodPlank', bevel=0.03)
box('CrateStrap', (0, -4.2, 2.85), (1.36, 0.16, 1.30), 'IronDark')
export('FF_HarborCrane')

# ==============================================================================
# 10. FF_VolcanicHouseA — Stylized Basalt & Timber Pirate House
# ==============================================================================
box('Foundation', (0, 0, 0.45), (6.6, 5.8, 0.9), 'BasaltDark', bevel=0.05)
box('WallsLower', (0, 0, 1.65), (6.1, 5.3, 1.6), 'BasaltMid', bevel=0.03)
box('WallsUpper', (0, 0, 3.15), (6.2, 5.4, 1.5), 'WoodTimber', bevel=0.02)
# Corner beams & horizontal timber band
for sx in (-3.1, 3.1):
    for sy in (-2.7, 2.7):
        box('CornerBeam', (sx, sy, 2.35), (0.30, 0.30, 3.3), 'WoodCharred')
box('MidTrim', (0, 0, 2.42), (6.45, 5.65, 0.18), 'WoodCharred')
# Front porch, door & steps
box('Porch', (0, -3.35, 0.55), (3.4, 1.4, 0.24), 'WoodPlank', bevel=0.02)
for sx in (-1.5, 1.5):
    box('PorchPost', (sx, -3.9, 1.75), (0.20, 0.20, 2.2), 'WoodCharred')
box('PorchRoof', (0, -3.45, 2.92), (3.6, 1.7, 0.14), 'RoofSlate', rot=(0.22, 0, 0), bevel=0.02)
box('Door', (0, -2.72, 1.72), (1.25, 0.14, 2.15), 'WoodCharred', bevel=0.02)
box('DoorFrame', (0, -2.74, 1.76), (1.48, 0.10, 2.28), 'WoodPlank')
for i in range(3):
    box('Step', (0, -4.25 - i * 0.36, 0.42 - i * 0.15), (2.2, 0.38, 0.18), 'BasaltWarm')
# Warm glowing windows on front & sides
for sx in (-1.95, 1.95):
    box('FrontWinGlow', (sx, -2.72, 3.15), (0.95, 0.10, 0.85), 'WindowGlow')
    box('FrontWinFrame', (sx, -2.74, 3.15), (1.12, 0.08, 1.02), 'WoodCharred')
for side in (-1, 1):
    for sy in (-1.1, 1.1):
        box('SideWinGlow', (side * 3.12, sy, 3.10), (0.10, 0.92, 0.82), 'WindowGlow')
        box('SideWinFrame', (side * 3.14, sy, 3.10), (0.08, 1.08, 0.98), 'WoodCharred')
# Steep pitched volcanic slate roof & chimney
for side in (-1, 1):
    box('RoofSlope', (side * 1.95, 0, 4.95), (4.35, 6.4, 0.22), 'RoofSlate', rot=(0, side * 0.56, 0), bevel=0.03)
box('RoofRidge', (0, 0, 6.08), (0.34, 6.55, 0.28), 'WoodCharred')
box('Chimney', (1.9, 1.4, 5.2), (0.95, 0.95, 2.8), 'BasaltDark', bevel=0.03)
box('ChimneyCap', (1.9, 1.4, 6.65), (1.18, 1.18, 0.18), 'IronDark')
export('FF_VolcanicHouseA')

# ==============================================================================
# 11. FF_VolcanicHouseB — L-Shaped Craftsman House with Side Awning
# ==============================================================================
box('MainBase', (0, 0, 0.45), (7.6, 5.4, 0.9), 'BasaltDark', bevel=0.05)
box('MainWalls', (0, 0, 2.45), (7.1, 4.9, 3.1), 'WoodTimber', bevel=0.02)
box('StonePlinth', (0, 0, 1.35), (7.25, 5.05, 1.0), 'BasaltMid', bevel=0.03)
box('WingBase', (-2.4, -3.5, 0.45), (3.4, 2.4, 0.9), 'BasaltDark', bevel=0.04)
box('WingWalls', (-2.4, -3.5, 2.25), (3.1, 2.1, 2.7), 'BasaltWarm', bevel=0.02)
for sx in (-3.6, 3.6):
    for sy in (-2.5, 2.5):
        box('TimberPost', (sx, sy, 2.45), (0.28, 0.28, 3.2), 'WoodCharred')
# Main roof & wing roof
for side in (-1, 1):
    box('MainRoof', (0, side * 1.75, 4.95), (8.2, 3.9, 0.22), 'RoofSlate', rot=(-side * 0.52, 0, 0), bevel=0.03)
box('MainRidge', (0, 0, 5.88), (8.35, 0.30, 0.26), 'WoodCharred')
box('WingRoof', (-2.4, -3.65, 3.85), (3.6, 2.6, 0.18), 'RoofSlate', rot=(0.24, 0, 0), bevel=0.02)
# Side canvas awning & crates
box('Awning', (1.5, -3.55, 2.85), (3.8, 2.1, 0.12), 'CanvasWarm', rot=(0.25, 0, 0))
for sx in (-0.2, 3.2):
    box('AwningPost', (sx, -4.45, 1.65), (0.16, 0.16, 2.2), 'WoodCharred')
box('DoorB', (1.5, -2.52, 1.75), (1.2, 0.14, 2.1), 'WoodCharred')
for sx in (-2.4, 2.9):
    box('WinB', (sx, -2.52 if sx > 0 else -4.60, 2.65), (0.95, 0.10, 0.85), 'WindowGlow')
box('ChimneyB', (-2.4, 1.2, 5.1), (0.9, 0.9, 2.6), 'BasaltDark', bevel=0.03)
export('FF_VolcanicHouseB')

# ==============================================================================
# 12. FF_ForgeTavern — Grand 2-Story Volcanic Pirate Tavern / Inn
# ==============================================================================
box('TavernBase', (0, 0, 0.55), (10.6, 8.6, 1.1), 'BasaltDark', bevel=0.06)
box('GroundFloor', (0, 0, 2.55), (10.0, 8.0, 2.9), 'BasaltMid', bevel=0.04)
# Overhanging timber second story
box('UpperFloor', (0, 0, 5.45), (10.8, 8.8, 3.0), 'WoodTimber', bevel=0.03)
for sx in (-5.35, -1.8, 1.8, 5.35):
    for sy in (-4.35, 4.35):
        box('UpperBeam', (sx, sy, 5.45), (0.30, 0.30, 3.1), 'WoodCharred')
box('FloorBand', (0, 0, 3.98), (11.1, 9.1, 0.24), 'WoodCharred')
# Front wooden balcony & steps
box('BalconyDeck', (0, -5.25, 3.95), (9.6, 1.9, 0.24), 'WoodPlank', bevel=0.02)
box('BalconyRail', (0, -6.12, 4.82), (9.6, 0.16, 0.16), 'WoodCharred')
for sx in (-4.6, -2.3, 0.0, 2.3, 4.6):
    box('BalcPost', (sx, -6.12, 4.45), (0.18, 0.18, 0.95), 'WoodCharred')
    box('PorchPillar', (sx, -5.85, 2.35), (0.26, 0.26, 3.2), 'WoodCharred')
for i in range(4):
    box('TavernStep', (0, -4.65 - i * 0.42, 0.85 - i * 0.18), (3.4, 0.46, 0.20), 'BasaltWarm')
box('TavernDoor', (0, -4.05, 2.15), (1.8, 0.16, 2.45), 'WoodCharred', bevel=0.02)
# Hanging tavern sign & warm windows
beam('SignArm', (3.2, -4.2, 3.55), (3.2, -5.8, 3.55), r=0.07, mat='IronDark')
box('TavernSign', (3.2, -5.4, 2.95), (0.12, 1.35, 0.85), 'BannerRed', bevel=0.02)
for sx in (-3.2, 3.2):
    box('GWin', (sx, -4.06, 2.55), (1.35, 0.10, 1.05), 'WindowGlow')
for sx in (-3.4, 0.0, 3.4):
    box('UWin', (sx, -4.45, 5.55), (1.25, 0.10, 1.05), 'WindowGlow')
# Steep grand pitched roof & twin chimneys
for side in (-1, 1):
    box('TavernRoof', (0, side * 2.85, 8.45), (11.8, 6.2, 0.26), 'RoofSlate', rot=(-side * 0.50, 0, 0), bevel=0.03)
box('TavernRidge', (0, 0, 9.95), (12.0, 0.38, 0.32), 'IronDark')
for sx in (-3.8, 3.8):
    box('TavernChimney', (sx, 2.2, 8.8), (1.15, 1.15, 3.4), 'BasaltDark', bevel=0.04)
    box('TavernChimCap', (sx, 2.2, 10.55), (1.42, 1.42, 0.20), 'IronDark')
export('FF_ForgeTavern')

# ==============================================================================
# 13. FF_MarketStall — Village Market Stall (GDD "puestos del pueblo")
# ==============================================================================
box('Counter', (0, 0, 0.55), (3.4, 1.25, 1.05), 'WoodTimber', bevel=0.02)
box('CounterTop', (0, 0, 1.12), (3.6, 1.45, 0.12), 'WoodPlank', bevel=0.02)
for sx in (-1.65, 1.65):
    for sy in (-0.55, 0.55):
        box('StallPost', (sx, sy, 1.55), (0.14, 0.14, 3.1), 'WoodCharred')
# Striped red/canvas slanted awning
for i in range(5):
    box('AwningStrip', (-1.44 + i * 0.72, 0, 3.05), (0.72, 2.2, 0.09), 'BannerRed' if i % 2 == 0 else 'CanvasWarm', rot=(0.20, 0, 0))
box('CrateOnStall', (-0.95, 0, 1.45), (0.65, 0.65, 0.55), 'WoodPlank', bevel=0.02)
cyl('BarrelSide', (1.1, 0.15, 1.48), 0.28, 0.62, 'KegRed', vertices=10)
export('FF_MarketStall')

# ==============================================================================
# 14. FF_HarborWarehouse — Dockside Artillery & Cargo Warehouse
# ==============================================================================
box('WHBase', (0, 0, 0.45), (9.4, 6.8, 0.9), 'BasaltDark', bevel=0.05)
box('WHWalls', (0, 0, 2.55), (8.9, 6.3, 3.3), 'WoodTimber', bevel=0.02)
box('WHStoneLower', (0, 0, 1.45), (9.05, 6.45, 1.2), 'BasaltMid', bevel=0.03)
box('CargoDoor', (0, -3.20, 2.05), (3.2, 0.18, 2.65), 'WoodCharred', bevel=0.03)
box('CargoCross', (0, -3.28, 2.05), (3.25, 0.10, 0.22), 'IronDark')
for side in (-1, 1):
    box('WHRoof', (0, side * 2.15, 5.15), (10.0, 4.6, 0.22), 'RoofSlate', rot=(-side * 0.45, 0, 0), bevel=0.03)
box('WHRidge', (0, 0, 6.18), (10.15, 0.34, 0.28), 'IronDark')
box('WHCrate1', (-3.2, -3.95, 0.65), (1.15, 1.15, 1.15), 'WoodPlank', bevel=0.02)
box('WHCrate2', (3.1, -3.85, 0.65), (1.05, 1.05, 1.05), 'WoodTimber', bevel=0.02)
export('FF_HarborWarehouse')

# ==============================================================================
# 15. FF_TownGate — Fortified Basalt Village Entrance Gate
# ==============================================================================
for sx in (-4.4, 4.4):
    box('GatePillar', (sx, 0, 3.2), (2.2, 2.2, 6.4), 'BasaltDark', bevel=0.06)
    box('GateCap', (sx, 0, 6.55), (2.55, 2.55, 0.38), 'BasaltWarm', bevel=0.04)
    box('GateBanner', (sx, -1.18, 4.3), (1.15, 0.08, 2.4), 'BannerRed')
box('GateLintel', (0, 0, 5.65), (9.4, 1.35, 1.15), 'WoodCharred', bevel=0.04)
box('GateWalkway', (0, 0, 6.32), (10.2, 1.8, 0.22), 'WoodPlank')
for sx in (-3.0, -1.5, 0.0, 1.5, 3.0):
    box('GateMerlon', (sx, -0.82, 6.75), (0.85, 0.28, 0.72), 'BasaltMid')
export('FF_TownGate')

# ==============================================================================
# 16. FF_GreatFoundry — Monumental Volcanic Blast-Furnace & Ironworks Hall
# ==============================================================================
box('FoundryBase', (0, 0, 0.75), (18.5, 13.5, 1.5), 'BasaltDark', bevel=0.08)
box('FoundryHall', (0, 0.5, 4.2), (16.8, 11.4, 5.6), 'BasaltMid', bevel=0.05)
box('FoundryUpper', (0, 0.5, 8.2), (15.6, 10.2, 2.6), 'WoodCharred', bevel=0.03)
for side in (-1, 1):
    box('FoundryRoof', (0, 0.5 + side * 3.1, 11.1), (17.8, 7.2, 0.32), 'RoofSlate', rot=(-side * 0.44, 0, 0), bevel=0.04)
box('FoundryRidge', (0, 0.5, 12.65), (18.0, 0.55, 0.45), 'IronDark')
# 3 towering blast-furnace smokestacks
for sx in (-5.6, 0.0, 5.6):
    box('StackBase', (sx, 5.2, 5.5), (3.1, 3.1, 8.0), 'BasaltDark', bevel=0.06)
    cone('StackShaft', (sx, 5.2, 13.8), 1.45, 0.92, 9.2, 'BasaltMid', vertices=8)
    cyl('StackRing', (sx, 5.2, 18.4), 1.15, 0.35, 'IronDark', vertices=8)
    cyl('StackGlow', (sx, 5.2, 18.55), 0.72, 0.14, 'EmberGlow', vertices=8)
# Front furnace glowing arches & slag trough
for sx in (-4.8, 0.0, 4.8):
    box('ArchFrame', (sx, -5.25, 3.2), (3.4, 0.55, 3.8), 'BasaltDark', bevel=0.04)
    box('ArchGlow', (sx, -5.18, 2.85), (2.4, 0.30, 2.9), 'EmberGlow')
    box('ArchCore', (sx, -5.26, 2.55), (1.5, 0.18, 1.9), 'LavaCore')
box('SlagChannel', (0, -6.5, 0.95), (15.4, 1.35, 0.32), 'EmberGlow')
box('SlagRimF', (0, -7.25, 1.15), (16.0, 0.35, 0.58), 'BasaltDark')
for i in range(4):
    box('FoundryStep', (0, -7.8 - i * 0.45, 0.95 - i * 0.22), (5.2, 0.5, 0.24), 'BasaltWarm')
export('FF_GreatFoundry')

# ==============================================================================
# 17. FF_TownhouseTall — 2-Story Narrow City Townhouse (Varied Skyline)
# ==============================================================================
box('THBase', (0, 0, 0.45), (5.6, 6.2, 0.9), 'BasaltDark', bevel=0.04)
box('THGround', (0, 0, 2.25), (5.2, 5.8, 2.8), 'BasaltMid', bevel=0.03)
box('THUpper', (0, -0.25, 5.05), (5.8, 6.4, 2.9), 'WoodTimber', bevel=0.02)
for sx in (-2.85, 2.85):
    for sy in (-3.4, 2.9):
        box('THBeam', (sx, sy, 5.05), (0.26, 0.26, 3.0), 'WoodCharred')
box('THDoor', (0, -2.95, 1.85), (1.3, 0.14, 2.2), 'WoodCharred')
for sx in (-1.5, 1.5):
    box('THWinU', (sx, -3.48, 5.15), (1.05, 0.10, 1.05), 'WindowGlow')
    box('THWinFrame', (sx, -3.50, 5.15), (1.22, 0.08, 1.22), 'WoodCharred')
for side in (-1, 1):
    box('THRoof', (side * 1.75, -0.25, 7.65), (3.9, 7.1, 0.22), 'RoofSlate', rot=(0, side * 0.62, 0), bevel=0.03)
box('THRidge', (0, -0.25, 8.85), (0.34, 7.25, 0.28), 'WoodCharred')
box('THChimney', (1.4, 1.6, 8.2), (0.9, 0.9, 2.8), 'BasaltDark', bevel=0.03)
export('FF_TownhouseTall')

# ==============================================================================
# 18. FF_FortressWall — 12m Modular Basalt City / Battery Wall with Battlements
# ==============================================================================
box('WallBody', (0, 0, 2.1), (12.0, 2.1, 4.2), 'BasaltDark', bevel=0.06)
box('WallWalk', (0, 0.25, 4.25), (12.0, 2.5, 0.22), 'WoodPlank')
for i in range(6):
    box('Merlon', (-5.0 + i * 2.0, -0.82, 4.85), (1.15, 0.45, 1.05), 'BasaltMid', bevel=0.03)
for sx in (-5.8, 0.0, 5.8):
    box('Buttress', (sx, -1.18, 1.85), (0.95, 0.65, 3.7), 'BasaltMid', bevel=0.04)
export('FF_FortressWall')

# ==============================================================================
# 19. FF_BrazierPillar — Volcanic City Street Fire Brazier
# ==============================================================================
box('BrazBase', (0, 0, 0.35), (1.3, 1.3, 0.7), 'BasaltDark', bevel=0.04)
cone('BrazShaft', (0, 0, 1.75), 0.48, 0.36, 2.2, 'BasaltMid', vertices=8)
cone('BrazBowl', (0, 0, 3.05), 0.42, 0.82, 0.55, 'IronDark', vertices=8)
cyl('BrazEmbers', (0, 0, 3.25), 0.65, 0.22, 'EmberGlow', vertices=8)
cyl('BrazCore', (0, 0, 3.34), 0.38, 0.16, 'LavaCore', vertices=8)
export('FF_BrazierPillar')

# ==============================================================================
# 20. FF_LighthouseForge — 16m Coastal Volcanic Fire-Beacon Lighthouse
# ==============================================================================
cone('LHBase', (0, 0, 1.6), 4.6, 3.9, 3.2, 'BasaltDark', vertices=10)
cone('LHShaft', (0, 0, 7.6), 3.6, 2.35, 9.2, 'BasaltMid', vertices=10)
cyl('LHDeck', (0, 0, 12.4), 3.2, 0.45, 'WoodTimber', vertices=10)
for i in range(8):
    ang = i * (2 * math.pi / 8)
    box('LHPillar', (math.cos(ang) * 2.55, math.sin(ang) * 2.55, 14.1), (0.34, 0.34, 3.1), 'IronDark')
cone('LHFireBowl', (0, 0, 13.2), 1.25, 1.85, 0.95, 'IronDark', vertices=10)
sphere('LHFireCore', (0, 0, 14.15), 1.35, 'LavaCore', seg=10, ring=6)
cone('LHRoof', (0, 0, 16.5), 3.3, 0.25, 2.1, 'RoofSlate', vertices=10)
export('FF_LighthouseForge')

# ==============================================================================
# 21. FF_VolcanoPeak — Towering Sculpted Basalt Volcano Cone with Magma Crater & Lava Rivers
# ==============================================================================
# Build a dramatic jagged 110m-wide, 82m-tall volcanic cone with an open glowing crater
rng_v = random.Random(999)
rings = 14
segs = 28
v_verts = []
v_faces = []
for ri in range(rings + 1):
    t = ri / rings  # 0 (base) -> 1 (crater rim)
    z = t * 76.0
    base_rad = 68.0 * ((1.0 - t) ** 0.78) + 18.0 * t
    for si in range(segs):
        ang = si * (2.0 * math.pi / segs)
        ridge = 1.0 + 0.14 * math.sin(ang * 5.0 + t * 2.2) + 0.08 * math.cos(ang * 9.0 - t * 3.1)
        jitter = 0.94 + 0.12 * rng_v.random()
        rad = base_rad * ridge * jitter
        zz = z + (4.5 * math.sin(ang * 3.0 + 0.4) if ri == rings else 0.0)
        v_verts.append((math.cos(ang) * rad, math.sin(ang) * rad, zz))
# Inner crater funnel down to glowing magma pool
for ri_in in range(1, 5):
    t = ri_in / 4.0
    z = 76.0 - t * 18.0
    rad = 18.0 * (1.0 - 0.35 * t)
    for si in range(segs):
        ang = si * (2.0 * math.pi / segs)
        v_verts.append((math.cos(ang) * rad, math.sin(ang) * rad, z))

total_rings = rings + 4
for ri in range(total_rings):
    for si in range(segs):
        n_si = (si + 1) % segs
        a = ri * segs + si
        b = ri * segs + n_si
        c = (ri + 1) * segs + n_si
        d = (ri + 1) * segs + si
        v_faces.append((a, b, c, d))

v_mesh = bpy.data.meshes.new('VolcanoConeMesh')
v_mesh.from_pydata(v_verts, [], v_faces)
v_mesh.update()
v_obj = bpy.data.objects.new('VolcanoCone', v_mesh)
scene.collection.objects.link(v_obj)
finish_part(v_obj, 'VolcanoCone', 'BasaltDark')

# Glowing caldera magma lake inside the crater
cyl('CraterMagmaLake', (0, 0, 62.5), 14.5, 2.2, 'LavaCore', vertices=16)
cyl('CraterMagmaRim', (0, 0, 63.2), 16.2, 1.0, 'EmberGlow', vertices=16)

# 3 dramatic glowing lava streams flowing down the volcano flanks!
for stream_idx, base_ang in enumerate([-1.45, -1.95, -0.95]):
    for step in range(11):
        t = step / 10.0  # 0 (rim) -> 1 (lower slope)
        ang = base_ang + 0.16 * math.sin(t * 4.5 + stream_idx)
        rad = (18.0 * (1.0 - t) + 64.0 * t) * 0.99
        z = 73.0 * (1.0 - t) + 5.0 * t
        sx = 3.4 + t * 2.2
        sy = 7.8
        box('LavaStream', (math.cos(ang) * rad, math.sin(ang) * rad, z), (sx, sy, 1.4),
            'LavaCore' if step % 2 == 0 else 'EmberGlow',
            rot=(0.82, 0, ang - math.pi / 2))
# Jagged obsidian spires around the crater rim
for i in range(10):
    ang = i * (2.0 * math.pi / 10)
    rock_chunk('CraterSpire', (math.cos(ang) * 20.5, math.sin(ang) * 20.5, 76.0),
               3.8, 3.8, 7.5 + (i % 3) * 3.5, 'BasaltDark', seed=700 + i)
export('FF_VolcanoPeak')

# ==============================================================================
# 22. FF_LavaCascade — Glowing Molten Lava River Segment (30m long)
# ==============================================================================
for i in range(8):
    y = -14.0 + i * 4.0
    x = math.sin(i * 0.65) * 1.8
    box('LavaStrip', (x, y, 0.25), (4.6, 4.4, 0.42), 'LavaCore' if i % 2 == 0 else 'EmberGlow')
    for side in (-1, 1):
        rock_chunk('BankRock', (x + side * 3.1, y, 0.85), 1.45, 1.9, 1.35 + (i % 2) * 0.45, 'BasaltDark', seed=800 + i * 3 + side)
export('FF_LavaCascade')

# ==============================================================================
# 23. FF_GrandCathedralForge — Colossal 3-Tier Volcanic Forge Citadel & Bell Tower
# ==============================================================================
box('CitBase', (0, 0, 1.0), (22.0, 18.0, 2.0), 'BasaltDark', bevel=0.10)
box('CitNave', (0, 1.0, 6.2), (18.4, 14.4, 8.8), 'BasaltMid', bevel=0.06)
# Flying basalt buttresses along sides
for side in (-1, 1):
    for sy in (-4.8, 0.0, 4.8):
        box('Buttress', (side * 10.2, sy + 1.0, 5.2), (2.4, 1.6, 7.8), 'BasaltDark', bevel=0.05)
        beam('FlyingArch', (side * 10.2, sy + 1.0, 8.2), (side * 8.6, sy + 1.0, 10.4), r=0.45, mat='BasaltWarm', vertices=6)
# Steep grand nave roof
for side in (-1, 1):
    box('CitRoof', (side * 5.2, 1.0, 13.6), (11.8, 15.8, 0.42), 'RoofSlate', rot=(0, side * 0.52, 0), bevel=0.04)
box('CitRidge', (0, 1.0, 16.5), (0.65, 16.2, 0.55), 'IronDark')
# Towering central Forge Bell/Clock Tower (28m tall!)
box('TowerShaft', (0, -4.8, 13.5), (7.6, 7.2, 18.0), 'BasaltDark', bevel=0.08)
box('TowerBelfry', (0, -4.8, 24.0), (6.4, 6.0, 4.2), 'BasaltMid', bevel=0.05)
box('BelfryGlow', (0, -4.8, 24.0), (4.6, 6.2, 2.6), 'EmberGlow')
cone('TowerSpire', (0, -4.8, 29.2), 4.8, 0.3, 6.6, 'RoofSlate', vertices=4, rot=(0, 0, math.pi / 4))
# Giant glowing furnace rose-window & grand entrance portal
cyl('RoseWindow', (0, -8.52, 15.2), 2.35, 0.25, 'LavaCore', vertices=12, rot=(math.pi / 2, 0, 0))
box('PortalFrame', (0, -8.45, 5.2), (5.8, 1.2, 6.6), 'BasaltDark', bevel=0.06)
box('PortalGlow', (0, -8.35, 4.6), (3.8, 0.6, 5.2), 'EmberGlow')
for i in range(5):
    box('GrandStep', (0, -9.6 - i * 0.55, 1.5 - i * 0.28), (7.8 + i * 0.5, 0.6, 0.28), 'BasaltWarm')
# Twin rear blast chimneys
for sx in (-6.8, 6.8):
    cone('RearChimney', (sx, 7.6, 15.0), 1.8, 1.05, 18.0, 'BasaltDark', vertices=8)
    cyl('RearChimCap', (sx, 7.6, 24.1), 1.35, 0.45, 'Bronze', vertices=8)
export('FF_GrandCathedralForge')

# ==============================================================================
# 24. FF_CitySquareMonument — Colossal Flaming Iron Anvil Plaza Monument
# ==============================================================================
cyl('PlazaDais1', (0, 0, 0.35), 6.2, 0.7, 'BasaltDark', vertices=12)
cyl('PlazaDais2', (0, 0, 0.95), 4.8, 0.55, 'BasaltMid', vertices=12)
box('AnvilPedestal', (0, 0, 2.35), (3.4, 2.4, 2.4), 'BasaltDark', bevel=0.06)
box('GiantAnvilBase', (0, 0, 4.05), (4.8, 2.0, 1.3), 'IronDark', bevel=0.05)
cone('GiantAnvilHorn', (3.1, 0, 4.25), 0.85, 0.15, 2.4, 'IronDark', vertices=8, rot=(0, math.pi / 2, 0))
box('AnvilFireBed', (0, 0, 4.85), (3.8, 1.4, 0.45), 'LavaCore')
for ang_deg in (45, 135, 225, 315):
    a = math.radians(ang_deg)
    cone('CornerBraz', (math.cos(a) * 5.0, math.sin(a) * 5.0, 1.45), 0.55, 0.85, 1.8, 'IronDark', vertices=8)
    cyl('CornerFire', (math.cos(a) * 5.0, math.sin(a) * 5.0, 2.42), 0.65, 0.25, 'EmberGlow', vertices=8)
export('FF_CitySquareMonument')

# ==============================================================================
# 25. FF_StoneAqueduct — 28m Multi-Arch Volcanic Stone Magma Aqueduct
# ==============================================================================
for i in range(4):
    y = -10.5 + i * 7.0
    box('AqPier', (0, y, 5.2), (3.2, 2.2, 10.4), 'BasaltDark', bevel=0.06)
box('AqDeck', (0, 0, 10.9), (3.8, 28.0, 1.4), 'BasaltMid', bevel=0.05)
for side in (-1, 1):
    box('AqSideWall', (side * 1.55, 0, 12.1), (0.65, 28.0, 1.2), 'BasaltDark', bevel=0.03)
box('AqLavaChannel', (0, 0, 11.95), (2.4, 27.8, 0.42), 'LavaCore')
export('FF_StoneAqueduct')

# ==============================================================================
# 26. FF_HarborFortWall — Twin Fortified Harbor Defense Towers & Seawall
# ==============================================================================
for side in (-1, 1):
    cone('HarborTower', (side * 11.5, 0, 4.8), 4.2, 3.4, 9.6, 'BasaltDark', vertices=8)
    cyl('HarborDeck', (side * 11.5, 0, 9.8), 3.9, 0.42, 'WoodTimber', vertices=8)
    cone('HarborRoof', (side * 11.5, 0, 12.6), 4.2, 0.25, 2.6, 'RoofSlate', vertices=8)
    box('HarborBanner', (side * 11.5, -3.7, 7.2), (1.8, 0.1, 3.2), 'BannerRed')
    box('SeawallWing', (side * 20.5, 0, 2.6), (12.0, 2.8, 5.2), 'BasaltMid', bevel=0.06)
export('FF_HarborFortWall')

# ==============================================================================
# 27. FF_GroundLavaChannel — Organic Embedded Volcanic Basalt Lava Fissure (16m long)
# ==============================================================================
# Natural meandering sunken molten fissure framed by irregular jagged basalt rocks & forged iron footbridges
rng_ch = random.Random(314)
segs_ch = 10
for i in range(segs_ch):
    t = (i + 0.5) / segs_ch * 2.0 - 1.0  # -1..1
    y = t * 7.8
    x = math.sin(t * 2.4) * 0.65
    w = 1.65 + 0.35 * math.cos(t * 3.8)
    # Recessed glowing magma bed flush with ground (z = 0.06)
    box('MagmaStream', (x, y, 0.06), (w, 1.95, 0.14), 'LavaCore' if i % 2 == 0 else 'EmberGlow', rot=(0, 0, math.cos(t * 2.4) * 0.14))
    # Natural jagged volcanic basalt rocks embedded deep into the terrain along both banks
    for side in (-1, 1):
        rx = x + side * (w * 0.5 + 0.55 + rng_ch.uniform(-0.12, 0.18))
        rz = rng_ch.uniform(-0.08, 0.14)
        rock_chunk('FissureRock', (rx, y + rng_ch.uniform(-0.25, 0.25), rz),
                   rng_ch.uniform(0.65, 1.05), rng_ch.uniform(0.85, 1.35), rng_ch.uniform(0.32, 0.58),
                   'BasaltDark' if (i + int(side > 0)) % 2 == 0 else 'BasaltMid', seed=900 + i * 7 + int(side > 0))
    # Occasional cooled dark obsidian crust island inside the lava
    if i in (2, 7):
        rock_chunk('SlagIsland', (x + (0.22 if i == 2 else -0.22), y, 0.09), 0.42, 0.62, 0.14, 'BasaltDark', seed=980 + i)
# Two weathered forged-iron arched footbridges across the fissure
for by in (-3.6, 3.6):
    bx = math.sin((by / 7.8) * 2.4) * 0.65
    box('BridgeDeck', (bx, by, 0.28), (2.8, 1.75, 0.12), 'IronDark', bevel=0.02)
    for sx in (-1.35, 1.35):
        box('BridgeCurb', (bx + sx, by, 0.22), (0.35, 1.95, 0.34), 'BasaltDark', bevel=0.03)
    for py in (-0.75, 0.75):
        box('BridgeRail', (bx, by + py, 0.40), (2.7, 0.10, 0.12), 'IronDark')
export('FF_GroundLavaChannel')

# ==============================================================================
# 28. FF_GrandEntrancePylon — 14m Monumental Harbor Entrance Fire Obelisk
# ==============================================================================
box('PylonBase', (0, 0, 0.9), (4.4, 4.4, 1.8), 'BasaltDark', bevel=0.08)
cone('PylonShaft', (0, 0, 6.2), 2.1, 1.35, 9.0, 'BasaltMid', vertices=8)
# Glowing magma veins running up all 4 sides of the pylon
for sx, sy in [(0, -1.65), (0, 1.65), (-1.65, 0), (1.65, 0)]:
    box('PylonVein', (sx, sy, 5.4), (0.32 if sx == 0 else 0.18, 0.18 if sx == 0 else 0.32, 7.6), 'EmberGlow')
# Iron fire-cage crown holding blazing magma coals
cyl('PylonCollar', (0, 0, 10.9), 1.95, 0.45, 'IronDark', vertices=8)
cone('FireCageBowl', (0, 0, 11.75), 1.45, 2.35, 1.35, 'IronDark', vertices=8)
for i in range(8):
    a = i * (2.0 * math.pi / 8)
    box('CageRib', (math.cos(a) * 2.15, math.sin(a) * 2.15, 12.6), (0.18, 0.18, 2.1), 'IronDark')
cyl('PylonFireCore', (0, 0, 12.25), 1.85, 0.85, 'LavaCore', vertices=10)
box('PylonBanner', (0, -2.05, 6.8), (1.65, 0.10, 4.2), 'BannerRed')
export('FF_GrandEntrancePylon')

print('FORJAFUEGO_KIT_COMPLETE')
