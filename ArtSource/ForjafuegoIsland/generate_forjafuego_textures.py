"""Generate seamless PBR Albedo + Normal + Emissive textures for Isla Forjafuego.
Run: python3 ArtSource/ForjafuegoIsland/generate_forjafuego_textures.py
"""
import os, math
import numpy as np
from PIL import Image

OUT = '/home/bonnycr/Proyectos/ProyectoGame/PiratesLegends/Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Textures'
os.makedirs(OUT, exist_ok=True)


def tileable_value_noise(size, freq, seed):
    rng = np.random.default_rng(seed)
    grid = rng.random((freq, freq), dtype=np.float32)
    y = np.linspace(0, freq, size, endpoint=False, dtype=np.float32)
    x = np.linspace(0, freq, size, endpoint=False, dtype=np.float32)
    x0 = np.floor(x).astype(np.int32) % freq
    y0 = np.floor(y).astype(np.int32) % freq
    x1 = (x0 + 1) % freq
    y1 = (y0 + 1) % freq
    fx = x - np.floor(x)
    fy = y - np.floor(y)
    u = fx * fx * (3 - 2 * fx)
    v = fy * fy * (3 - 2 * fy)
    g00 = grid[np.ix_(y0, x0)]
    g10 = grid[np.ix_(y0, x1)]
    g01 = grid[np.ix_(y1, x0)]
    g11 = grid[np.ix_(y1, x1)]
    return (g00 * (1 - u) + g10 * u) * (1 - v[:, None]) + (g01 * (1 - u) + g11 * u) * v[:, None]


def fbm(size, freqs=(4, 8, 16, 32, 64), weights=(0.40, 0.28, 0.16, 0.10, 0.06), seed=1):
    acc = np.zeros((size, size), dtype=np.float32)
    for i, (f, w) in enumerate(zip(freqs, weights)):
        acc += tileable_value_noise(size, f, seed + i * 37) * w
    acc = (acc - acc.min()) / max(acc.max() - acc.min(), 1e-6)
    return acc


def height_to_normal(h, strength=2.6):
    dx = (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * strength
    dy = (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * strength
    nx = -dx
    ny = -dy
    nz = np.ones_like(h)
    inv = 1.0 / np.sqrt(nx * nx + ny * ny + nz * nz)
    rgb = np.stack([(nx * inv * 0.5 + 0.5), (ny * inv * 0.5 + 0.5), (nz * inv * 0.5 + 0.5)], axis=-1)
    return (np.clip(rgb, 0, 1) * 255).astype(np.uint8)


def save_rgb(arr, name):
    Image.fromarray(np.clip(arr * 255, 0, 255).astype(np.uint8), 'RGB').save(os.path.join(OUT, name))


def save_u8(arr, name):
    Image.fromarray(arr, 'RGB').save(os.path.join(OUT, name))


# 1. Terrain: Volcanic Sand & Packed Ash-Cobble Road (1024x1024)
S = 1024
n1 = fbm(S, (6, 14, 32, 64, 128), (0.35, 0.25, 0.20, 0.12, 0.08), seed=101)
ripples = 0.5 + 0.5 * np.sin(np.linspace(0, 18 * math.pi, S, endpoint=False)[:, None] + n1 * 4.5)
pebbles = (fbm(S, (32, 64, 128), (0.4, 0.35, 0.25), seed=109) > 0.68).astype(np.float32)
sand_h = 0.55 * n1 + 0.25 * ripples + 0.20 * pebbles
sand_col = np.zeros((S, S, 3), dtype=np.float32)
sand_col[..., 0] = 0.44 + 0.22 * n1 - 0.14 * pebbles
sand_col[..., 1] = 0.34 + 0.18 * n1 - 0.12 * pebbles
sand_col[..., 2] = 0.22 + 0.12 * n1 - 0.08 * pebbles
save_rgb(sand_col, 'T_FF_VolcanicSand_Albedo.png')
save_u8(height_to_normal(sand_h, 2.2), 'T_FF_VolcanicSand_Normal.png')

# 2. Terrain: Scorched Volcanic Earth & Cracked Ash (1024x1024)
e1 = fbm(S, (4, 10, 24, 56, 112), (0.36, 0.26, 0.18, 0.12, 0.08), seed=202)
e2 = fbm(S, (8, 20, 48, 96), (0.4, 0.3, 0.2, 0.1), seed=219)
cracks = np.clip(1.0 - np.abs(e2 - 0.5) * 14.0, 0.0, 1.0)
earth_h = e1 * 0.78 - cracks * 0.28
earth_col = np.zeros((S, S, 3), dtype=np.float32)
earth_col[..., 0] = 0.19 + 0.18 * e1 - 0.08 * cracks
earth_col[..., 1] = 0.13 + 0.11 * e1 - 0.06 * cracks
earth_col[..., 2] = 0.10 + 0.07 * e1 - 0.04 * cracks
# Warm ochre-terracotta mineral veins
ochre = np.clip((e1 - 0.60) * 2.5, 0.0, 1.0)
earth_col[..., 0] += ochre * 0.14
earth_col[..., 1] += ochre * 0.06
save_rgb(earth_col, 'T_FF_VolcanicEarth_Albedo.png')
save_u8(height_to_normal(earth_h, 3.2), 'T_FF_VolcanicEarth_Normal.png')

# 3. Terrain: Fractured Basalt Rock with Subtle Volcanic Veins (1024x1024)
r1 = fbm(S, (6, 12, 28, 64, 128), (0.38, 0.26, 0.18, 0.12, 0.06), seed=303)
strata = 0.5 + 0.5 * np.sin(np.linspace(0, 14 * math.pi, S, endpoint=False)[:, None] + r1 * 6.0)
ridge = 1.0 - np.abs(r1 * 2.0 - 1.0)
rock_h = 0.55 * ridge + 0.30 * strata + 0.15 * r1
rock_col = np.zeros((S, S, 3), dtype=np.float32)
rock_col[..., 0] = 0.10 + 0.14 * rock_h
rock_col[..., 1] = 0.09 + 0.12 * rock_h
rock_col[..., 2] = 0.10 + 0.12 * rock_h
# Subtle warm volcanic rust in crevices
rust = np.clip((0.36 - ridge) * 3.0, 0.0, 1.0)
rock_col[..., 0] += rust * 0.12
rock_col[..., 1] += rust * 0.04
save_rgb(rock_col, 'T_FF_BasaltRock_Albedo.png')
save_u8(height_to_normal(rock_h, 4.5), 'T_FF_BasaltRock_Normal.png')

# 4. Architecture: Hand-laid Basalt Stone Masonry (512x512)
A = 512
yy, xx = np.mgrid[0:A, 0:A]
rows = 10
cols = 5
row_h = A / rows
col_w = A / cols
row_idx = np.floor(yy / row_h).astype(np.int32)
x_shift = (xx + (row_idx % 2) * (col_w * 0.5)) % A
col_idx = np.floor(x_shift / col_w).astype(np.int32)
ly = (yy % row_h) / row_h
lx = (x_shift % col_w) / col_w
mortar = ((ly < 0.08) | (ly > 0.92) | (lx < 0.05) | (lx > 0.95)).astype(np.float32)
mn = fbm(A, (8, 16, 32, 64), (0.35, 0.30, 0.20, 0.15), seed=404)
block_var = ((row_idx * 73 + col_idx * 151) % 19) / 19.0
mas_h = (1.0 - mortar) * (0.65 + 0.25 * mn + 0.10 * block_var)
mas_col = np.zeros((A, A, 3), dtype=np.float32)
base = 0.22 + 0.14 * mn + 0.08 * (block_var - 0.5)
mas_col[..., 0] = np.where(mortar > 0.5, 0.09, base * 1.04)
mas_col[..., 1] = np.where(mortar > 0.5, 0.08, base * 0.98)
mas_col[..., 2] = np.where(mortar > 0.5, 0.08, base * 0.96)
save_rgb(mas_col, 'T_FF_Masonry_Albedo.png')
save_u8(height_to_normal(mas_h, 4.0), 'T_FF_Masonry_Normal.png')

# 5. Architecture: Weathered Timber Planks (512x512)
planks = 8
pw = A / planks
p_idx = np.floor(xx / pw).astype(np.int32)
px = (xx % pw) / pw
seam = ((px < 0.04) | (px > 0.96)).astype(np.float32)
grain_x = tileable_value_noise(A, 64, 505)
grain_y = tileable_value_noise(A, 8, 515)
grain = 0.5 + 0.5 * np.sin(xx * 0.28 + grain_y * 7.0 + grain_x * 2.2)
p_var = ((p_idx * 37) % 11) / 11.0
wood_h = (1.0 - seam) * (0.65 + 0.25 * grain + 0.10 * grain_x)
wood_col = np.zeros((A, A, 3), dtype=np.float32)
wv = 0.65 + 0.22 * grain + 0.14 * (p_var - 0.5)
wood_col[..., 0] = np.where(seam > 0.5, 0.12, 0.52 * wv)
wood_col[..., 1] = np.where(seam > 0.5, 0.08, 0.34 * wv)
wood_col[..., 2] = np.where(seam > 0.5, 0.05, 0.19 * wv)
save_rgb(wood_col, 'T_FF_WoodPlanks_Albedo.png')
save_u8(height_to_normal(wood_h, 3.0), 'T_FF_WoodPlanks_Normal.png')

# 6. Architecture: Volcanic Slate/Terracotta Roof Shingles (512x512)
s_rows = 12
s_cols = 8
sr_h = A / s_rows
sc_w = A / s_cols
sri = np.floor(yy / sr_h).astype(np.int32)
sx_s = (xx + (sri % 2) * (sc_w * 0.5)) % A
sci = np.floor(sx_s / sc_w).astype(np.int32)
sly = (yy % sr_h) / sr_h
slx = (sx_s % sc_w) / sc_w
s_gap = ((sly < 0.07) | (slx < 0.04) | (slx > 0.96)).astype(np.float32)
sn = fbm(A, (8, 24, 64), (0.4, 0.35, 0.25), seed=606)
s_var = ((sri * 53 + sci * 97) % 17) / 17.0
roof_h = (1.0 - s_gap) * (0.45 + 0.45 * sly + 0.10 * sn)
roof_col = np.zeros((A, A, 3), dtype=np.float32)
rv = 0.72 + 0.22 * sn + 0.16 * (s_var - 0.5)
roof_col[..., 0] = np.where(s_gap > 0.5, 0.08, 0.34 * rv)
roof_col[..., 1] = np.where(s_gap > 0.5, 0.06, 0.19 * rv)
roof_col[..., 2] = np.where(s_gap > 0.5, 0.06, 0.16 * rv)
save_rgb(roof_col, 'T_FF_RoofTiles_Albedo.png')
save_u8(height_to_normal(roof_h, 3.8), 'T_FF_RoofTiles_Normal.png')

# 7. Lava: Molten Magma with Cracked Cooling Obsidian Crust (512x512)
ln1 = fbm(A, (4, 8, 16, 32, 64), (0.35, 0.30, 0.18, 0.10, 0.07), seed=707)
ln2 = fbm(A, (6, 14, 28, 56), (0.4, 0.3, 0.2, 0.1), seed=733)
molten = np.clip((1.0 - np.abs(ln1 - 0.5) * 4.2) + (ln2 - 0.55) * 1.4, 0.0, 1.0)
lava_col = np.zeros((A, A, 3), dtype=np.float32)
lava_col[..., 0] = 0.08 + 0.92 * np.power(molten, 0.65)
lava_col[..., 1] = 0.04 + 0.72 * np.power(molten, 1.45)
lava_col[..., 2] = 0.04 + 0.22 * np.power(molten, 2.8)
save_rgb(lava_col, 'T_FF_MoltenLava_Albedo.png')
save_u8(height_to_normal(1.0 - molten, 3.5), 'T_FF_MoltenLava_Normal.png')

print('FORJAFUEGO_TEXTURES_READY: 14 PBR maps generated in', OUT)
