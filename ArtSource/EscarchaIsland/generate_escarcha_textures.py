import os
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

BASE_DIR = "/home/bonnycr/Proyectos/ProyectoGame/PiratesLegends"
OUT_DIR  = os.path.join(BASE_DIR, "Assets/_PirateLegends/Art/Environment/EscarchaIsland/Textures")
os.makedirs(OUT_DIR, exist_ok=True)
SIZE = 1024


def tileable_fbm(size, octaves=5, seed=10, freq0=4):
    rng = np.random.default_rng(seed)
    acc = np.zeros((size, size), dtype=np.float32)
    amp = 0.5
    freq = freq0
    for _ in range(octaves):
        g = rng.random((freq, freq), dtype=np.float32)
        # Pad wrap for seamless tiling
        gp = np.pad(g, 1, mode='wrap')
        im = Image.fromarray((gp * 255).astype(np.uint8), mode='L').resize((size + 2 * (size // freq), size + 2 * (size // freq)), Image.BICUBIC)
        arr = np.asarray(im, dtype=np.float32) / 255.0
        pad = size // freq
        acc += arr[pad:pad + size, pad:pad + size] * amp
        amp *= 0.5
        freq = min(size // 2, freq * 2)
    acc = (acc - acc.min()) / max(1e-5, acc.max() - acc.min())
    return acc


def height_to_normal(h, strength=3.0):
    dx = (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * strength
    dy = (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * strength
    nx, ny, nz = -dx, -dy, np.ones_like(h)
    inv = 1.0 / np.sqrt(nx * nx + ny * ny + nz * nz)
    rgb = np.stack([(nx * inv) * 0.5 + 0.5, (ny * inv) * 0.5 + 0.5, (nz * inv) * 0.5 + 0.5], axis=-1)
    return (np.clip(rgb, 0.0, 1.0) * 255).astype(np.uint8)


def save_pbr(prefix, rgb, h, norm_str=3.0):
    Image.fromarray((np.clip(rgb, 0.0, 1.0) * 255).astype(np.uint8), mode='RGB').save(os.path.join(OUT_DIR, f"T_ES_{prefix}_Albedo.png"))
    Image.fromarray(height_to_normal(h, norm_str), mode='RGB').save(os.path.join(OUT_DIR, f"T_ES_{prefix}_Normal.png"))


def gen_all():
    y, x = np.mgrid[0:SIZE, 0:SIZE].astype(np.float32) / SIZE

    # 1. Wind-sculpted Arctic SnowDrift
    n1 = tileable_fbm(SIZE, 5, seed=101, freq0=4)
    n2 = tileable_fbm(SIZE, 4, seed=102, freq0=12)
    drift = 0.5 + 0.5 * np.sin((x * 6.0 + n1 * 1.4) * math.pi * 2.0)
    h_snow = np.clip(drift * 0.45 + n1 * 0.35 + n2 * 0.20, 0.0, 1.0)
    rgb_snow = np.stack([
        0.78 + h_snow * 0.20,
        0.86 + h_snow * 0.13,
        0.93 + h_snow * 0.07,
    ], axis=-1)
    save_pbr("SnowDrift", rgb_snow, h_snow, 2.2)

    # 2. Fractured Translucent Glacial Ice
    ni1 = tileable_fbm(SIZE, 5, seed=201, freq0=6)
    ni2 = tileable_fbm(SIZE, 5, seed=202, freq0=16)
    veins = np.power(1.0 - np.abs(ni1 - 0.5) * 2.0, 4.0)
    h_ice = np.clip(ni1 * 0.55 + ni2 * 0.25 + veins * 0.35, 0.0, 1.0)
    rgb_ice = np.stack([
        0.26 + h_ice * 0.32 + veins * 0.35,
        0.62 + h_ice * 0.25 + veins * 0.25,
        0.84 + h_ice * 0.14 + veins * 0.10,
    ], axis=-1)
    save_pbr("GlacialIce", rgb_ice, h_ice, 3.8)

    # 3. Frost-crusted Arctic Slate Cliff Rock
    nr1 = tileable_fbm(SIZE, 5, seed=301, freq0=5)
    nr2 = tileable_fbm(SIZE, 5, seed=302, freq0=18)
    h_rock = np.clip(nr1 * 0.65 + nr2 * 0.35, 0.0, 1.0)
    frost = np.clip((h_rock - 0.58) * 3.2, 0.0, 1.0)
    rgb_rock = np.stack([
        0.16 + h_rock * 0.18 + frost * 0.52,
        0.21 + h_rock * 0.22 + frost * 0.54,
        0.28 + h_rock * 0.25 + frost * 0.52,
    ], axis=-1)
    save_pbr("FrostRock", rgb_rock, h_rock, 5.2)

    # 4. Nordic Ice-Stone Town Paving with Cyan Frost Rune Seams!
    gx = (x * 8.0) % 1.0
    gy = (y * 8.0) % 1.0
    seam = ((gx < 0.06) | (gx > 0.94) | (gy < 0.06) | (gy > 0.94)).astype(np.float32)
    nc = tileable_fbm(SIZE, 4, seed=401, freq0=10)
    h_cob = np.clip((1.0 - seam * 0.65) * (0.55 + nc * 0.45), 0.0, 1.0)
    rgb_cob = np.stack([
        0.22 + h_cob * 0.24 - seam * 0.05,
        0.28 + h_cob * 0.28 + seam * 0.32,
        0.36 + h_cob * 0.32 + seam * 0.46,
    ], axis=-1)
    save_pbr("IceCobble", rgb_cob, h_cob, 4.2)

    # 5. Weathered Nordic Timber with Snow Dusting
    plank = ((y * 10.0) % 1.0 < 0.06).astype(np.float32)
    grain = tileable_fbm(SIZE, 4, seed=501, freq0=16)
    h_wood = np.clip((1.0 - plank * 0.7) * (0.4 + grain * 0.6), 0.0, 1.0)
    rgb_wood = np.stack([
        0.18 + h_wood * 0.16,
        0.15 + h_wood * 0.14,
        0.14 + h_wood * 0.15,
    ], axis=-1)
    save_pbr("NordicTimber", rgb_wood, h_wood, 3.6)

    # 6. Carved Frost Fortress Stone Masonry
    row = np.floor(y * 8.0)
    bx = (x * 4.0 + (row % 2) * 0.5) % 1.0
    by = (y * 8.0) % 1.0
    mortar = ((bx < 0.04) | (bx > 0.96) | (by < 0.06) | (by > 0.94)).astype(np.float32)
    nm = tileable_fbm(SIZE, 4, seed=601, freq0=10)
    h_mas = np.clip((1.0 - mortar * 0.6) * (0.5 + nm * 0.5), 0.0, 1.0)
    rgb_mas = np.stack([
        0.28 + h_mas * 0.24,
        0.36 + h_mas * 0.28,
        0.46 + h_mas * 0.30,
    ], axis=-1)
    save_pbr("FrostMasonry", rgb_mas, h_mas, 4.4)

    # 7. Luminous Aurora Crystal Core
    na = tileable_fbm(SIZE, 4, seed=701, freq0=6)
    rgb_aur = np.stack([
        0.22 + 0.35 * np.sin(y * math.pi * 4.0 + na * 3.0) ** 2,
        0.78 + 0.22 * na,
        0.92 + 0.08 * na,
    ], axis=-1)
    Image.fromarray((np.clip(rgb_aur, 0.0, 1.0) * 255).astype(np.uint8), mode='RGB').save(os.path.join(OUT_DIR, "T_ES_AuroraCrystal.png"))

    # 8. 256x256 VFX Sprites: Snowflake, FrostMist, AuroraRibbon
    s256 = 256
    sf = Image.new("RGBA", (s256, s256), (0, 0, 0, 0))
    d = ImageDraw.Draw(sf)
    c = s256 * 0.5
    for i in range(6):
        a = math.radians(i * 60)
        d.line([(c, c), (c + math.cos(a) * 100, c + math.sin(a) * 100)], fill=(235, 250, 255, 255), width=6)
        for t in (0.45, 0.72):
            mx, my = c + math.cos(a) * 100 * t, c + math.sin(a) * 100 * t
            for da in (-0.65, 0.65):
                d.line([(mx, my), (mx + math.cos(a + da) * 28, my + math.sin(a + da) * 28)], fill=(200, 240, 255, 230), width=4)
    sf = Image.alpha_composite(sf.filter(ImageFilter.GaussianBlur(3)), sf)
    sf.save(os.path.join(OUT_DIR, "T_ES_Snowflake.png"))

    yy, xx = np.mgrid[0:s256, 0:s256].astype(np.float32) / s256
    r = np.hypot((xx - 0.5) * 2.0, (yy - 0.5) * 2.0)
    mn = tileable_fbm(s256, 4, seed=801, freq0=4)
    ma = np.clip(np.power(np.clip(1.0 - r, 0.0, 1.0), 1.5) * (0.45 + 0.75 * mn), 0.0, 1.0)
    mist = np.stack([np.full_like(ma, 0.78), np.full_like(ma, 0.94), np.ones_like(ma), ma], axis=-1)
    Image.fromarray((mist * 255).astype(np.uint8), mode='RGBA').save(os.path.join(OUT_DIR, "T_ES_FrostMist.png"))

    ar_a = np.clip(np.sin(yy * math.pi) ** 1.6 * (0.5 + 0.5 * np.sin(xx * math.pi * 6.0 + mn * 3.0)), 0.0, 1.0)
    ar_r = np.clip(0.15 + 0.45 * np.sin(xx * math.pi * 2.0) ** 2, 0.0, 1.0)
    ar_g = np.clip(0.85 * np.sin(yy * math.pi) + 0.15, 0.0, 1.0)
    ar_b = np.clip(0.95, 0.0, 1.0)
    aurora = np.stack([ar_r, ar_g, np.full_like(ar_r, ar_b), ar_a], axis=-1)
    Image.fromarray((aurora * 255).astype(np.uint8), mode='RGBA').save(os.path.join(OUT_DIR, "T_ES_AuroraRibbon.png"))

    print("Generated all 1024px PBR textures + 256px VFX sprites for Isla Escarcha in:", OUT_DIR)


if __name__ == "__main__":
    gen_all()
