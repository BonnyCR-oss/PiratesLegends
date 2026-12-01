import os
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

BASE_DIR = "/home/bonnycr/Proyectos/ProyectoGame/PiratesLegends"
OUT_DIR  = os.path.join(BASE_DIR, "Assets/_PirateLegends/Art/Characters/SharedCombat/Textures")
os.makedirs(OUT_DIR, exist_ok=True)
SIZE = 512


def fbm_noise(size, octaves=5, seed=42):
    rng = np.random.default_rng(seed)
    acc = np.zeros((size, size), dtype=np.float32)
    amp = 0.5
    freq = 4
    for _ in range(octaves):
        grid = rng.random((freq, freq), dtype=np.float32)
        im = Image.fromarray((grid * 255).astype(np.uint8), mode="L").resize((size, size), Image.BICUBIC)
        acc += (np.asarray(im, dtype=np.float32) / 255.0) * amp
        amp *= 0.5
        freq = min(size, freq * 2)
    acc = (acc - acc.min()) / max(1e-5, acc.max() - acc.min())
    return acc


def make_realistic_flame():
    y, x = np.mgrid[0:SIZE, 0:SIZE].astype(np.float32) / SIZE
    nx = (x - 0.5) * 2.0
    ny = (1.0 - y)  # 0 at bottom, 1 at top
    n1 = fbm_noise(SIZE, octaves=5, seed=11)
    n2 = fbm_noise(SIZE, octaves=4, seed=23)

    # Tapered flame teardrop warped by turbulence
    warp_x = nx + (n1 - 0.5) * (0.45 + 0.55 * ny)
    width = 0.62 * np.power(np.clip(1.0 - ny * 0.92, 0.0, 1.0), 0.72) * np.clip(ny * 4.5, 0.0, 1.0)
    dist = np.abs(warp_x) / np.maximum(width, 0.01)
    base = np.clip(1.0 - dist, 0.0, 1.0)
    wisps = np.clip(base * (0.65 + 0.75 * n2) - (1.0 - base) * 0.15, 0.0, 1.0)
    alpha = np.power(wisps, 1.35)
    # Soft circular fade at borders
    edge = np.clip(1.0 - np.hypot(nx, (y - 0.5) * 2.0), 0.0, 1.0)
    alpha = np.clip(alpha * np.power(edge, 0.45), 0.0, 1.0)

    # White-hot core -> bright orange -> deep ember
    r = np.clip(alpha * 2.2, 0.0, 1.0)
    g = np.clip(np.power(alpha, 1.35) * 1.9, 0.0, 1.0)
    b = np.clip(np.power(alpha, 2.6) * 1.6, 0.0, 1.0)
    rgba = np.stack([r, g, b, alpha], axis=-1)
    Image.fromarray((rgba * 255).astype(np.uint8), mode="RGBA").save(os.path.join(OUT_DIR, "T_VFX_RealisticFlame.png"))


def make_ice_crystal():
    im = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    draw = ImageDraw.Draw(im)
    cx, cy = SIZE * 0.5, SIZE * 0.5

    # Sharp 6-point faceted glacial ice star + inner crystalline diamond
    for layer, (rad, width, col) in enumerate([
        (215, 26, (120, 225, 255, 190)),
        (180, 18, (195, 245, 255, 235)),
        (135, 11, (255, 255, 255, 255)),
    ]):
        for i in range(6):
            ang = math.radians(i * 60.0 + 30.0)
            ca, sa = math.cos(ang), math.sin(ang)
            pa, pb = -sa, ca
            tip = (cx + ca * rad, cy + sa * rad)
            left = (cx + ca * (rad * 0.28) + pa * width, cy + sa * (rad * 0.28) + pb * width)
            right = (cx + ca * (rad * 0.28) - pa * width, cy + sa * (rad * 0.28) - pb * width)
            draw.polygon([(cx, cy), left, tip, right], fill=col)
            # Side crystal barbs
            if layer == 0:
                for b_ang in (ang + 0.55, ang - 0.55):
                    m0 = (cx + ca * (rad * 0.52), cy + sa * (rad * 0.52))
                    m1 = (m0[0] + math.cos(b_ang) * 58, m0[1] + math.sin(b_ang) * 58)
                    draw.line([m0, m1], fill=(150, 235, 255, 210), width=7)

    # Soft icy glow halo
    glow = im.filter(ImageFilter.GaussianBlur(radius=10))
    out = Image.alpha_composite(glow, im)
    out.save(os.path.join(OUT_DIR, "T_VFX_IceCrystalShard.png"))


def make_wind_vortex():
    y, x = np.mgrid[0:SIZE, 0:SIZE].astype(np.float32) / SIZE
    nx = (x - 0.5) * 2.0
    ny = (y - 0.5) * 2.0
    r = np.hypot(nx, ny)
    ang = np.arctan2(ny, nx)
    n = fbm_noise(SIZE, octaves=4, seed=77)

    # 3 sweeping logarithmic wind-gust spiral arms
    spiral = np.sin(ang * 3.0 + r * 9.5 + (n - 0.5) * 2.2)
    arms = np.clip((spiral + 0.35) / 1.35, 0.0, 1.0)
    arms = np.power(arms, 2.2)
    radial = np.clip(1.0 - r, 0.0, 1.0) * np.clip(r * 5.0, 0.0, 1.0)
    alpha = np.clip(arms * radial * (0.7 + 0.5 * n) * 1.4, 0.0, 1.0)

    rc = np.clip(alpha * 1.4, 0.0, 1.0)
    gc = np.clip(np.power(alpha, 0.72) * 1.6, 0.0, 1.0)
    bc = np.clip(alpha * 1.5, 0.0, 1.0)
    rgba = np.stack([rc, gc, bc, alpha], axis=-1)
    Image.fromarray((rgba * 255).astype(np.uint8), mode="RGBA").save(os.path.join(OUT_DIR, "T_VFX_WindVortexWisp.png"))


def make_lightning_sprite():
    im = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    draw = ImageDraw.Draw(im)
    rng = np.random.default_rng(99)

    def bolt(p0, p1, depth, width):
        pts = [p0]
        segs = 10 if depth == 0 else 6
        for i in range(1, segs):
            t = i / segs
            px = p0[0] + (p1[0] - p0[0]) * t + rng.uniform(-34, 34) * (0.6 ** depth)
            py = p0[1] + (p1[1] - p0[1]) * t + rng.uniform(-18, 18) * (0.6 ** depth)
            pts.append((px, py))
            if depth == 0 and 2 <= i <= segs - 2 and rng.random() < 0.55:
                ang = rng.uniform(-1.1, 1.1)
                blen = rng.uniform(70, 130)
                bx = px + math.cos(ang) * blen * (1 if rng.random() > 0.5 else -1)
                by = py + abs(math.sin(ang)) * blen + 25
                bolt((px, py), (bx, by), 1, max(2, width // 2))
        pts.append(p1)
        draw.line(pts, fill=(95, 220, 255, 230), width=width + 8, joint="curve")
        draw.line(pts, fill=(255, 255, 255, 255), width=width, joint="curve")

    bolt((SIZE * 0.5, 28), (SIZE * 0.5, SIZE - 28), 0, 7)
    glow = im.filter(ImageFilter.GaussianBlur(radius=14))
    out = Image.alpha_composite(glow, im)
    out.save(os.path.join(OUT_DIR, "T_VFX_LightningBoltSprite.png"))


def make_volumetric_mist():
    y, x = np.mgrid[0:SIZE, 0:SIZE].astype(np.float32) / SIZE
    r = np.hypot((x - 0.5) * 2.0, (y - 0.5) * 2.0)
    n = fbm_noise(SIZE, octaves=5, seed=131)
    mask = np.clip(1.0 - r, 0.0, 1.0)
    alpha = np.clip(np.power(mask, 1.45) * (0.45 + 0.85 * n), 0.0, 1.0)
    c = np.clip(0.75 + 0.25 * n, 0.0, 1.0)
    rgba = np.stack([c, c, c, alpha], axis=-1)
    Image.fromarray((rgba * 255).astype(np.uint8), mode="RGBA").save(os.path.join(OUT_DIR, "T_VFX_VolumetricMist.png"))


if __name__ == "__main__":
    make_realistic_flame()
    make_ice_crystal()
    make_wind_vortex()
    make_lightning_sprite()
    make_volumetric_mist()
    print("Generated 5 realistic 512x512 elemental VFX textures in:", OUT_DIR)
