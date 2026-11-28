import os
import math
import numpy as np
from PIL import Image

OUT_DIR = "/home/bonnycr/Proyectos/ProyectoGame/PiratesLegends/Assets/_PirateLegends/Art/Environment/TormentariaIsland/Textures"
os.makedirs(OUT_DIR, exist_ok=True)


def tileable_noise(size, freq, seed=0):
    rng = np.random.default_rng(seed)
    grid = rng.random((freq, freq)).astype(np.float32)
    y = np.linspace(0, freq, size, endpoint=False)
    x = np.linspace(0, freq, size, endpoint=False)
    xi = np.floor(x).astype(int)
    yi = np.floor(y).astype(int)
    xf = x - xi
    yf = y - yi
    u = xf * xf * (3.0 - 2.0 * xf)
    v = yf * yf * (3.0 - 2.0 * yf)
    x0 = xi % freq
    x1 = (xi + 1) % freq
    y0 = yi % freq
    y1 = (yi + 1) % freq
    c00 = grid[y0[:, None], x0[None, :]]
    c10 = grid[y0[:, None], x1[None, :]]
    c01 = grid[y1[:, None], x0[None, :]]
    c11 = grid[y1[:, None], x1[None, :]]
    nx0 = c00 * (1.0 - u[None, :]) + c10 * u[None, :]
    nx1 = c01 * (1.0 - u[None, :]) + c11 * u[None, :]
    return nx0 * (1.0 - v[:, None]) + nx1 * v[:, None]


def fbm(size, octaves, seed=0):
    acc = np.zeros((size, size), dtype=np.float32)
    tot = 0.0
    for idx, (freq, amp) in enumerate(octaves):
        acc += tileable_noise(size, freq, seed + idx * 131) * amp
        tot += amp
    return np.clip(acc / max(tot, 1e-6), 0.0, 1.0)


def height_to_normal(h, strength=4.2):
    # Sobel-style multi-tap normal map for crisp bevels & micro-detail
    tl = np.roll(np.roll(h, 1, axis=0), 1, axis=1)
    t  = np.roll(h, 1, axis=0)
    tr = np.roll(np.roll(h, 1, axis=0), -1, axis=1)
    l  = np.roll(h, 1, axis=1)
    r  = np.roll(h, -1, axis=1)
    bl = np.roll(np.roll(h, -1, axis=0), 1, axis=1)
    b  = np.roll(h, -1, axis=0)
    br = np.roll(np.roll(h, -1, axis=0), -1, axis=1)
    dx = ((tr + 2.0 * r + br) - (tl + 2.0 * l + bl)) * 0.25 * strength
    dy = ((bl + 2.0 * b + br) - (tl + 2.0 * t + tr)) * 0.25 * strength
    nz = np.ones_like(h)
    length = np.sqrt(dx * dx + dy * dy + nz * nz)
    nx = (-dx / length) * 0.5 + 0.5
    ny = (-dy / length) * 0.5 + 0.5
    nz = (nz / length) * 0.5 + 0.5
    rgb = np.stack([nx, ny, nz], axis=-1)
    return (np.clip(rgb, 0.0, 1.0) * 255).astype(np.uint8)


def save_pbr(name, albedo_rgb, height_map, normal_strength=4.2):
    alb = (np.clip(albedo_rgb, 0.0, 1.0) * 255).astype(np.uint8)
    nrm = height_to_normal(height_map, normal_strength)
    Image.fromarray(alb, mode="RGB").save(os.path.join(OUT_DIR, f"{name}_Albedo.png"))
    Image.fromarray(nrm, mode="RGB").save(os.path.join(OUT_DIR, f"{name}_Normal.png"))
    print(f"Saved 1024px {name}_Albedo.png & _Normal.png")


def lerp_color(c0, c1, t):
    t = np.clip(t, 0.0, 1.0)[..., None]
    return c0 * (1.0 - t) + c1 * t


SIZE = 1024
yy, xx = np.mgrid[0:SIZE, 0:SIZE] / float(SIZE)

# 1. Realistic Wet Coastal Gravel, Dark Sand & Sea-Pebbles (1024px)
macro = fbm(SIZE, ((4, 0.45), (10, 0.28), (24, 0.17), (64, 0.10)), seed=101)
micro = fbm(SIZE, ((48, 0.5), (128, 0.5)), seed=113)
ripples = 0.5 + 0.5 * np.sin((yy * 28.0 + macro * 3.5) * math.pi * 2.0)
pebbles = np.clip((fbm(SIZE, ((32, 0.55), (80, 0.45)), seed=127) - 0.56) * 4.2, 0.0, 1.0)
h_sand = np.clip(macro * 0.45 + ripples * 0.20 + pebbles * 0.25 + micro * 0.10, 0.0, 1.0)
alb_sand = lerp_color(np.array([0.11, 0.13, 0.15]), np.array([0.29, 0.31, 0.33]), h_sand)
alb_sand = lerp_color(alb_sand, np.array([0.40, 0.41, 0.42]), pebbles * 0.55)
# Wet dark tide streaks
wet = np.clip((macro - 0.52) * 2.6, 0.0, 1.0)
alb_sand *= (1.0 - wet[..., None] * 0.28)
save_pbr("T_TM_WetSand", alb_sand, h_sand, 3.8)

# 2. Windswept Storm Highland Grass, Mud & Moss (1024px)
g_macro = fbm(SIZE, ((4, 0.40), (12, 0.28), (32, 0.20), (96, 0.12)), seed=202)
blades = fbm(SIZE, ((64, 0.5), (160, 0.5)), seed=219)
soil_patch = np.clip((fbm(SIZE, ((6, 0.65), (18, 0.35)), seed=233) - 0.58) * 3.0, 0.0, 1.0)
h_grass = np.clip(g_macro * 0.50 + blades * 0.38 - soil_patch * 0.22, 0.0, 1.0)
alb_grass = lerp_color(np.array([0.07, 0.14, 0.11]), np.array([0.20, 0.32, 0.21]), g_macro * 0.65 + blades * 0.35)
alb_grass = lerp_color(alb_grass, np.array([0.16, 0.14, 0.11]), soil_patch * 0.72)
alb_grass = lerp_color(alb_grass, np.array([0.24, 0.30, 0.18]), np.clip((blades - 0.65) * 3.0, 0.0, 1.0) * 0.4)
save_pbr("T_TM_StormGrass", alb_grass, h_grass, 4.0)

# 3. Realistic Stratified Wet Coastal Slate Cliff Rock (1024px)
warp = fbm(SIZE, ((4, 0.6), (12, 0.4)), seed=303)
strata = 0.5 + 0.5 * np.sin((yy * 18.0 + warp * 2.4) * math.pi * 2.0)
fractures = np.abs(fbm(SIZE, ((8, 0.45), (24, 0.30), (64, 0.15), (128, 0.10)), seed=317) - 0.5) * 2.0
fine_grit = fbm(SIZE, ((64, 0.55), (160, 0.45)), seed=331)
h_rock = np.clip(strata * 0.38 + fractures * 0.48 + fine_grit * 0.14, 0.0, 1.0)
alb_rock = lerp_color(np.array([0.08, 0.10, 0.13]), np.array([0.28, 0.33, 0.39]), h_rock)
# Mineral quartz veins + damp coastal moss in horizontal crevices
vein = np.exp(-np.abs(fractures - 0.12) * 28.0)
alb_rock = lerp_color(alb_rock, np.array([0.46, 0.50, 0.54]), vein * 0.32)
rock_moss = np.clip((fbm(SIZE, ((8, 0.6), (24, 0.4)), seed=347) - 0.55) * 3.0, 0.0, 1.0) * (1.0 - strata)
alb_rock = lerp_color(alb_rock, np.array([0.09, 0.19, 0.14]), rock_moss * 0.55)
save_pbr("T_TM_SlateRock", alb_rock, h_rock, 5.8)

# 4. Realistic Weathered Coastal Ashlar Stone Masonry (1024px)
rows, cols = 10, 5
gy = yy * rows
row_idx = np.floor(gy).astype(int)
# Slight jitter per row for hand-laid medieval masonry
row_offsets = (row_idx % 2) * 0.5 + ((row_idx * 37) % 7) * 0.03
gx = xx * cols + row_offsets
fy = gy - np.floor(gy)
fx = gx - np.floor(gx)
# Beveled mortar joints
edge_y = np.minimum(fy, 1.0 - fy)
edge_x = np.minimum(fx, 1.0 - fx)
bevel = np.clip(np.minimum(edge_y / 0.11, edge_x / 0.07), 0.0, 1.0)
mortar_mask = (bevel < 0.35).astype(np.float32)

block_id_noise = tileable_noise(SIZE, 10, seed=409)
stone_grain = fbm(SIZE, ((12, 0.38), (36, 0.32), (96, 0.20), (192, 0.10)), seed=421)
rain_streaks = fbm(SIZE, ((32, 0.5), (64, 0.5)), seed=433)
rain_drip = np.clip(fbm(SIZE, ((16, 0.6), (48, 0.4)), seed=449) * (1.0 - yy * 0.3), 0.0, 1.0)

h_masonry = np.clip(bevel * (0.64 + 0.36 * stone_grain) + (1.0 - bevel) * 0.12 * stone_grain, 0.0, 1.0)
# Rich per-block color variation (cool grey-blue, slate, warm coastal limestone)
alb_masonry = lerp_color(np.array([0.16, 0.19, 0.23]), np.array([0.39, 0.43, 0.47]), stone_grain * 0.55 + block_id_noise * 0.45)
alb_masonry = lerp_color(alb_masonry, np.array([0.28, 0.30, 0.29]), np.clip((block_id_noise - 0.5) * 2.0, 0.0, 1.0) * 0.35)
# Darken mortar crevices (baked AO)
alb_masonry = lerp_color(alb_masonry, np.array([0.07, 0.09, 0.11]), (1.0 - bevel) * 0.88)
# Damp coastal moss & rain grime
moss = np.clip((fbm(SIZE, ((8, 0.6), (24, 0.4)), seed=461) - 0.50) * 2.8, 0.0, 1.0) * (mortar_mask * 0.75 + 0.25)
alb_masonry = lerp_color(alb_masonry, np.array([0.09, 0.22, 0.15]), moss * 0.55)
alb_masonry *= (0.86 + 0.14 * rain_drip[..., None])
save_pbr("T_TM_StoneMasonry", alb_masonry, h_masonry, 5.5)

# 5. Realistic Rain-Soaked Storm Oak Timber Planks with Wood Grain & Nail Heads (1024px)
planks = 12
py = yy * planks
p_idx = np.floor(py).astype(int)
pfy = py - np.floor(py)
plank_bevel = np.clip(np.minimum(pfy, 1.0 - pfy) / 0.08, 0.0, 1.0)
# Cross joints staggered per plank
px = xx * 2.0 + (p_idx % 2) * 0.5 + ((p_idx * 19) % 5) * 0.07
pfx = px - np.floor(px)
cross_bevel = np.clip(np.minimum(pfx, 1.0 - pfx) / 0.015, 0.0, 1.0)
board_bevel = np.minimum(plank_bevel, cross_bevel)

wood_warp = fbm(SIZE, ((6, 0.5), (18, 0.5)), seed=505)
grain_fine = fbm(SIZE, ((24, 0.4), (72, 0.35), (192, 0.25)), seed=517)
rings = 0.5 + 0.5 * np.sin((yy * 140.0 + wood_warp * 16.0) * math.pi)
plank_tint = tileable_noise(SIZE, 12, seed=529)
h_wood = np.clip(board_bevel * (0.52 + 0.26 * grain_fine + 0.22 * rings), 0.0, 1.0)
alb_wood = lerp_color(np.array([0.11, 0.08, 0.06]), np.array([0.27, 0.20, 0.14]), grain_fine * 0.5 + rings * 0.3 + plank_tint * 0.2)
alb_wood = lerp_color(alb_wood, np.array([0.04, 0.03, 0.03]), (1.0 - board_bevel) * 0.92)
# Subtle damp greenish salt-weathering
salt_weather = np.clip((wood_warp - 0.62) * 3.0, 0.0, 1.0)
alb_wood = lerp_color(alb_wood, np.array([0.16, 0.18, 0.17]), salt_weather * 0.35)
save_pbr("T_TM_DarkTimber", alb_wood, h_wood, 4.4)

# 6. Realistic Patinated Verdigris Copper & Storm Slate Shingles (1024px)
srows, scols = 16, 10
sy = yy * srows
srow_i = np.floor(sy).astype(int)
sx = xx * scols + (srow_i % 2) * 0.5
sfy = sy - np.floor(sy)
sfx = sx - np.floor(sx)
# Scalloped overlapping shingle profile
scallop = 0.12 * np.sin(sfx * math.pi)
shingle_lip = np.clip((sfy - scallop) / 0.14, 0.0, 1.0)
shingle_side = np.clip(np.minimum(sfx, 1.0 - sfx) / 0.06, 0.0, 1.0)
shingle_mask = np.minimum(shingle_lip, shingle_side)

patina = fbm(SIZE, ((6, 0.45), (18, 0.30), (48, 0.15), (128, 0.10)), seed=606)
tile_var = tileable_noise(SIZE, 16, seed=619)
h_copper = np.clip(shingle_mask * (0.35 + 0.50 * sfy + 0.15 * patina), 0.0, 1.0)
copper_raw = np.array([0.48, 0.28, 0.17])
verdigris_mid = np.array([0.14, 0.42, 0.39])
verdigris_bright = np.array([0.24, 0.58, 0.52])
alb_copper = lerp_color(copper_raw, verdigris_mid, np.clip(patina * 1.35 - 0.12 + (tile_var - 0.5) * 0.25, 0.0, 1.0))
alb_copper = lerp_color(alb_copper, verdigris_bright, np.clip((patina - 0.62) * 3.0, 0.0, 1.0) * 0.55)
alb_copper = lerp_color(alb_copper, np.array([0.05, 0.12, 0.13]), (1.0 - shingle_mask) * 0.85)
save_pbr("T_TM_CopperRoof", alb_copper, h_copper, 4.8)

# 7. Electric Storm Plasma Texture (1024px)
e1 = fbm(SIZE, ((6, 0.4), (16, 0.35), (40, 0.25)), seed=707)
e2 = fbm(SIZE, ((8, 0.4), (24, 0.35), (64, 0.25)), seed=719)
veins = np.exp(-np.abs(e1 - 0.5) * 20.0) + np.exp(-np.abs(e2 - 0.5) * 24.0) * 0.75
veins = np.clip(veins, 0.0, 1.0)
alb_elec = lerp_color(np.array([0.03, 0.12, 0.32]), np.array([0.64, 0.96, 1.0]), veins)
Image.fromarray((np.clip(alb_elec, 0.0, 1.0) * 255).astype(np.uint8), mode="RGB").save(
    os.path.join(OUT_DIR, "T_TM_StormEnergy.png")
)
print("Saved 1024px T_TM_StormEnergy.png")

# 7B. Realistic Carved Basalt-Slate City Flagstone & Cobble Paving with Sleek Energy Channels (1024px)
# Crisp monumental wet dark basalt flagstones + micro-grain + subtle glowing cyan conduit grid
p_rows, p_cols = 8, 4
gy_p = yy * p_rows
r_idx_p = np.floor(gy_p).astype(int)
gx_p = xx * p_cols + (r_idx_p % 2) * 0.5
pfy_p = gy_p - np.floor(gy_p)
pfx_p = gx_p - np.floor(gx_p)

edge_py = np.minimum(pfy_p, 1.0 - pfy_p)
edge_px = np.minimum(pfx_p, 1.0 - pfx_p)
stone_bevel = np.clip(np.minimum(edge_py / 0.08, edge_px / 0.05), 0.0, 1.0)

# Realistic fine wet basalt grain & subtle rain puddle sheen
fine_grain = fbm(SIZE, ((16, 0.35), (48, 0.35), (128, 0.20), (256, 0.10)), seed=771)
puddle_mask = np.clip((fbm(SIZE, ((4, 0.6), (12, 0.4)), seed=775) - 0.54) * 3.0, 0.0, 1.0)
slab_var = tileable_noise(SIZE, 8, seed=789)

# Clean architectural energy conduit channels along the main 2x2 grid lines
ch_y = np.exp(-np.minimum(yy * 2.0 % 1.0, 1.0 - (yy * 2.0 % 1.0)) * 95.0)
ch_x = np.exp(-np.minimum(xx * 2.0 % 1.0, 1.0 - (xx * 2.0 % 1.0)) * 95.0)
energy_line = np.clip(np.maximum(ch_x, ch_y), 0.0, 1.0)
# Subtle metallic recessed housing around the energy channel
ch_trim = np.clip(np.maximum(
    np.exp(-np.minimum(yy * 2.0 % 1.0, 1.0 - (yy * 2.0 % 1.0)) * 42.0),
    np.exp(-np.minimum(xx * 2.0 % 1.0, 1.0 - (xx * 2.0 % 1.0)) * 42.0)
) - energy_line, 0.0, 1.0)

h_paving = np.clip(stone_bevel * (0.65 + 0.35 * fine_grain) - energy_line * 0.35, 0.0, 1.0)

# Deep realistic wet charcoal-slate basalt color (high contrast, clean & readable)
alb_paving = lerp_color(np.array([0.11, 0.13, 0.16]), np.array([0.24, 0.27, 0.31]), fine_grain * 0.60 + slab_var * 0.40)
# Darken wet puddles slightly
alb_paving *= (1.0 - puddle_mask[..., None] * 0.22)
# Deep dark mortar crevices
alb_paving = lerp_color(alb_paving, np.array([0.04, 0.05, 0.07]), (1.0 - stone_bevel) * 0.90)
# Metallic bronze/iron channel trim
alb_paving = lerp_color(alb_paving, np.array([0.18, 0.24, 0.29]), ch_trim * 0.70)
# Crisp glowing cyan energy lines inlaid into the basalt rock
alb_paving = lerp_color(alb_paving, np.array([0.15, 0.82, 1.0]), energy_line * 0.95)
alb_paving = lerp_color(alb_paving, np.array([0.82, 0.98, 1.0]), (energy_line ** 3.0) * 0.90)
save_pbr("T_TM_CityPaving", alb_paving, h_paving, 5.4)

# 8-10. Keep crisp 256px VFX sprites (Mist, Spark, RainStreak)
V = 256
vy, vx = np.mgrid[0:V, 0:V] / float(V) * 2.0 - 1.0
rad = np.sqrt(vx * vx + vy * vy)
puff_noise = fbm(V, ((4, 0.5), (8, 0.3), (16, 0.2)), seed=808)
alpha_mist = np.clip((1.0 - rad) * 1.35 * (0.60 + 0.55 * puff_noise), 0.0, 1.0) ** 1.6
mist_rgba = np.zeros((V, V, 4), dtype=np.uint8)
mist_rgba[..., :3] = [220, 236, 255]
mist_rgba[..., 3] = (alpha_mist * 255).astype(np.uint8)
Image.fromarray(mist_rgba, mode="RGBA").save(os.path.join(OUT_DIR, "T_TM_StormMist.png"))

spark_core = np.exp(-(rad * rad) * 16.0)
cross = np.exp(-np.abs(vx) * 22.0) * np.exp(-np.abs(vy) * 3.5) + np.exp(-np.abs(vy) * 22.0) * np.exp(-np.abs(vx) * 3.5)
alpha_spark = np.clip(spark_core + cross * 0.65, 0.0, 1.0) * np.clip(1.0 - rad, 0.0, 1.0)
spark_rgba = np.zeros((V, V, 4), dtype=np.uint8)
spark_rgba[..., :3] = [185, 242, 255]
spark_rgba[..., 3] = (alpha_spark * 255).astype(np.uint8)
Image.fromarray(spark_rgba, mode="RGBA").save(os.path.join(OUT_DIR, "T_TM_ElectricSpark.png"))

W_R, H_R = 64, 256
ry, rx = np.mgrid[0:H_R, 0:W_R]
u_r = (rx / float(W_R - 1)) * 2.0 - 1.0
v_r = ry / float(H_R - 1)
width_r = np.where(v_r < 0.2, 0.15 + 0.45 * (v_r / 0.2), 0.60 * np.maximum(0.0, 1.0 - (v_r - 0.2) / 0.8) ** 0.7)
radial_r = np.clip(1.0 - np.abs(u_r) / np.maximum(width_r, 0.05), 0.0, 1.0) ** 1.5
long_r = np.where(v_r < 0.18, v_r / 0.18, np.maximum(0.0, 1.0 - (v_r - 0.18) / 0.82) ** 1.2)
alpha_rain = np.clip(radial_r * long_r, 0.0, 1.0)
rain_rgba = np.zeros((H_R, W_R, 4), dtype=np.uint8)
rain_rgba[..., :3] = [205, 232, 255]
rain_rgba[..., 3] = (alpha_rain * 255).astype(np.uint8)
Image.fromarray(rain_rgba, mode="RGBA").save(os.path.join(OUT_DIR, "T_TM_RainStreak.png"))
print("All 1024px realistic Tormentaria PBR textures generated cleanly!")
