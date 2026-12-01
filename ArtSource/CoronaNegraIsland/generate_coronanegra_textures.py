import os
import math
import numpy as np
from PIL import Image

BASE_DIR = "/home/bonnycr/Proyectos/ProyectoGame/PiratesLegends"
OUT_DIR  = os.path.join(BASE_DIR, "Assets/_PirateLegends/Art/Environment/CoronaNegraIsland/Textures")
os.makedirs(OUT_DIR, exist_ok=True)
SIZE = 1024


def tileable_fbm(size, octaves=6, seed=55, freq0=4):
    rng = np.random.default_rng(seed)
    acc = np.zeros((size, size), dtype=np.float32)
    amp = 0.5
    freq = freq0
    for _ in range(octaves):
        g = rng.random((freq, freq), dtype=np.float32)
        gp = np.pad(g, 1, mode='wrap')
        pad = max(1, size // freq)
        im = Image.fromarray((gp * 255).astype(np.uint8), mode='L').resize((size + 2 * pad, size + 2 * pad), Image.BICUBIC)
        arr = np.asarray(im, dtype=np.float32) / 255.0
        acc += arr[pad:pad + size, pad:pad + size] * amp
        amp *= 0.5
        freq = min(size // 2, freq * 2)
    return (acc - acc.min()) / max(1e-5, acc.max() - acc.min())


def ridge_noise(size, seed=77, freq0=5):
    n = tileable_fbm(size, 5, seed=seed, freq0=freq0)
    return 1.0 - np.abs(n * 2.0 - 1.0)


def height_to_normal(h, strength=5.0):
    dx = (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * strength
    dy = (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * strength
    nx, ny, nz = -dx, -dy, np.ones_like(h)
    inv = 1.0 / np.sqrt(nx * nx + ny * ny + nz * nz)
    rgb = np.stack([(nx * inv) * 0.5 + 0.5, (ny * inv) * 0.5 + 0.5, (nz * inv) * 0.5 + 0.5], axis=-1)
    return (np.clip(rgb, 0.0, 1.0) * 255).astype(np.uint8)


def save_pbr(prefix, rgb, h, nstr=5.0):
    Image.fromarray((np.clip(rgb, 0.0, 1.0) * 255).astype(np.uint8), mode='RGB').save(os.path.join(OUT_DIR, f"T_CN_{prefix}_Albedo.png"))
    Image.fromarray(height_to_normal(h, nstr), mode='RGB').save(os.path.join(OUT_DIR, f"T_CN_{prefix}_Normal.png"))


def main():
    y, x = np.mgrid[0:SIZE, 0:SIZE].astype(np.float32) / SIZE

    # 1. Scorched Volcanic Ash & Cinder Ground (realistic dark charcoal, ash drifts, fine gravel)
    n1 = tileable_fbm(SIZE, 6, seed=901, freq0=6)
    n2 = tileable_fbm(SIZE, 5, seed=902, freq0=24)
    n3 = tileable_fbm(SIZE, 4, seed=903, freq0=64)
    h_ash = np.clip(n1 * 0.55 + n2 * 0.30 + n3 * 0.15, 0.0, 1.0)
    ash_drift = np.clip((n1 - 0.52) * 2.2, 0.0, 1.0) * 0.06
    rgb_ash = np.stack([
        0.045 + h_ash * 0.085 + ash_drift * 0.9,
        0.042 + h_ash * 0.075 + ash_drift * 0.85,
        0.048 + h_ash * 0.080 + ash_drift * 0.95,
    ], axis=-1)
    save_pbr("ObsidianAsh", rgb_ash, h_ash, 4.4)

    # 2. Cracked Volcanic Obsidian with Subtle Deep Magma-Blood Fissures (realistic, NOT neon!)
    nv1 = tileable_fbm(SIZE, 6, seed=911, freq0=4)
    nv2 = tileable_fbm(SIZE, 5, seed=912, freq0=16)
    crack_raw = 1.0 - np.abs(nv1 - 0.5) * 2.0
    crack_fine = np.power(crack_raw, 16.0) * (0.35 + 0.65 * nv2)
    crack_glow = np.power(crack_raw, 28.0) * np.clip((nv2 - 0.35) * 2.0, 0.0, 1.0)
    h_v = np.clip(nv1 * 0.55 + nv2 * 0.45 - crack_fine * 0.55, 0.0, 1.0)
    rgb_v = np.stack([
        0.04 + h_v * 0.075 + crack_fine * 0.18 + crack_glow * 0.68,
        0.038 + h_v * 0.065 + crack_fine * 0.03 + crack_glow * 0.12,
        0.045 + h_v * 0.072 + crack_fine * 0.02 + crack_glow * 0.04,
    ], axis=-1)
    save_pbr("CrimsonVeins", rgb_v, h_v, 6.2)

    # 3. Jagged Columnar Volcanic Basalt Cliff Rock (sharp fractured dark obsidian rock)
    nr1 = ridge_noise(SIZE, seed=921, freq0=5)
    nr2 = ridge_noise(SIZE, seed=922, freq0=14)
    nr3 = tileable_fbm(SIZE, 4, seed=923, freq0=40)
    h_rock = np.clip(nr1 * 0.55 + nr2 * 0.30 + nr3 * 0.15, 0.0, 1.0)
    rgb_rock = np.stack([
        0.055 + h_rock * 0.115,
        0.052 + h_rock * 0.105,
        0.062 + h_rock * 0.120,
    ], axis=-1)
    save_pbr("DarkBasalt", rgb_rock, h_rock, 7.2)

    # 4. Ruined Gothic Cathedral Flagstones (weathered dark slate-obsidian slabs with ash/soot crevices, NO red grid!)
    warp = (tileable_fbm(SIZE, 4, seed=930, freq0=8) - 0.5) * 0.018
    gx = ((x + warp) * 5.0) % 1.0
    gy = ((y + warp) * 5.0) % 1.0
    row_f = np.floor((y + warp) * 5.0)
    gx_stagger = ((x + warp) * 5.0 + (row_f % 2) * 0.5) % 1.0
    seam = ((gx_stagger < 0.032) | (gx_stagger > 0.968) | (gy < 0.032) | (gy > 0.968)).astype(np.float32)
    npv = tileable_fbm(SIZE, 6, seed=931, freq0=10)
    chip = tileable_fbm(SIZE, 4, seed=932, freq0=36)
    cracks = np.power(1.0 - np.abs(tileable_fbm(SIZE, 5, seed=933, freq0=7) - 0.5) * 2.0, 22.0)
    slab_var = ((np.floor((x + warp) * 5.0) * 13.0 + row_f * 7.0) % 5.0) / 5.0 * 0.035
    h_pav = np.clip((1.0 - seam * 0.72 - cracks * 0.45) * (0.42 + npv * 0.43 + chip * 0.15), 0.0, 1.0)
    rgb_pav = np.stack([
        0.065 + h_pav * 0.105 + slab_var + cracks * 0.04,
        0.062 + h_pav * 0.095 + slab_var * 0.9,
        0.072 + h_pav * 0.108 + slab_var * 1.05,
    ], axis=-1) * (1.0 - seam[..., None] * 0.45)
    save_pbr("FortressPaving", rgb_pav, h_pav, 5.8)

    # 5. Weathered Dark Gothic Masonry (chiseled ashlar stone blocks with soot streaks & grime)
    mw = (tileable_fbm(SIZE, 4, seed=940, freq0=10) - 0.5) * 0.012
    row = np.floor((y + mw) * 10.0)
    bx = ((x + mw) * 5.0 + (row % 2) * 0.5) % 1.0
    by = ((y + mw) * 10.0) % 1.0
    mortar = ((bx < 0.032) | (bx > 0.968) | (by < 0.048) | (by > 0.952)).astype(np.float32)
    nm = tileable_fbm(SIZE, 6, seed=941, freq0=10)
    grime = tileable_fbm(SIZE, 4, seed=942, freq0=4)
    block_shade = ((np.floor((x + mw) * 5.0) * 17.0 + row * 11.0) % 7.0) / 7.0 * 0.045
    h_mas = np.clip((1.0 - mortar * 0.70) * (0.40 + nm * 0.60), 0.0, 1.0)
    rgb_mas = np.stack([
        0.075 + h_mas * 0.115 + block_shade - grime * 0.03,
        0.070 + h_mas * 0.105 + block_shade * 0.95 - grime * 0.03,
        0.082 + h_mas * 0.118 + block_shade * 1.05 - grime * 0.025,
    ], axis=-1) * (1.0 - mortar[..., None] * 0.52)
    save_pbr("CursedStone", rgb_mas, h_mas, 6.0)

    # 6. Forged Blackened War-Iron with Rust & Hammered Pitting
    ni = tileable_fbm(SIZE, 6, seed=951, freq0=16)
    rust = np.clip((tileable_fbm(SIZE, 5, seed=952, freq0=8) - 0.58) * 3.0, 0.0, 1.0)
    rgb_iron = np.stack([
        0.08 + ni * 0.095 + rust * 0.16,
        0.075 + ni * 0.085 + rust * 0.055,
        0.088 + ni * 0.095 + rust * 0.025,
    ], axis=-1)
    save_pbr("BlackIron", rgb_iron, ni, 4.2)

    # 7. Aged Charred Bone / Relic Stone (for bone cages, altars, gothic ribs)
    nb = tileable_fbm(SIZE, 5, seed=955, freq0=10)
    rgb_bone = np.stack([
        0.30 + nb * 0.24,
        0.26 + nb * 0.21,
        0.22 + nb * 0.17,
    ], axis=-1)
    save_pbr("CharredBone", rgb_bone, nb, 4.0)

    # 8. Deep Molten Blood-Crimson Core (for subtle ritual fissures & braziers)
    nc = tileable_fbm(SIZE, 5, seed=961, freq0=6)
    rgb_core = np.stack([0.75 + 0.25 * nc, 0.05 + 0.18 * (nc ** 2.4), 0.04 + 0.08 * (nc ** 2.5)], axis=-1)
    Image.fromarray((np.clip(rgb_core, 0.0, 1.0) * 255).astype(np.uint8), mode='RGB').save(os.path.join(OUT_DIR, "T_CN_CrimsonCore.png"))

    # 9. 256x256 VFX Sprites
    s256 = 256
    yy, xx = np.mgrid[0:s256, 0:s256].astype(np.float32) / s256
    r = np.hypot((xx - 0.5) * 2.0, (yy - 0.5) * 2.0)
    mn = tileable_fbm(s256, 4, seed=971, freq0=4)

    # AshEmber
    ea = np.clip(np.power(np.clip(1.0 - r, 0.0, 1.0), 1.9), 0.0, 1.0)
    ember = np.stack([np.ones_like(ea), 0.24 + 0.55 * ea, 0.06 + 0.18 * ea, ea], axis=-1)
    Image.fromarray((ember * 255).astype(np.uint8), mode='RGBA').save(os.path.join(OUT_DIR, "T_CN_AshEmber.png"))

    # CrimsonMist / Dark Apocalyptic Smoke
    ma = np.clip(np.power(np.clip(1.0 - r, 0.0, 1.0), 1.55) * (0.40 + 0.85 * mn), 0.0, 1.0)
    mist = np.stack([0.28 + 0.22 * mn, 0.05 + 0.04 * mn, 0.07 + 0.05 * mn, ma], axis=-1)
    Image.fromarray((mist * 255).astype(np.uint8), mode='RGBA').save(os.path.join(OUT_DIR, "T_CN_CrimsonMist.png"))

    print("Generated realistic apocalyptic 1024px PBR textures for Isla Corona Negra in:", OUT_DIR)


if __name__ == "__main__":
    main()
