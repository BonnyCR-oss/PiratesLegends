import os
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

BASE_DIR = "/home/bonnycr/Proyectos/ProyectoGame/PiratesLegends"
OUT_DIR  = os.path.join(BASE_DIR, "Assets/_PirateLegends/Art/VFX/ProPipeline/Textures")
os.makedirs(OUT_DIR, exist_ok=True)


def make_ice_crystal_flake(out_path, size=512):
    """Crisp, realistic 6-pointed translucent ice crystal / diamond-dust star with soft halo (RGBA)."""
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    glow = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    dg = ImageDraw.Draw(glow)
    dc = ImageDraw.Draw(img)
    cx, cy = size * 0.5, size * 0.5

    # Soft crystalline aura glow behind the crystal
    for r, a in [(size * 0.36, 38), (size * 0.24, 72), (size * 0.14, 135)]:
        dg.ellipse((cx - r, cy - r, cx + r, cy + r), fill=(150, 230, 255, a))

    # 6 primary dendritic crystal arms + secondary angled ice needles
    for i in range(6):
        ang = i * (math.pi / 3.0)
        ca, sa = math.cos(ang), math.sin(ang)
        tip = (cx + ca * size * 0.42, cy + sa * size * 0.42)
        dg.line([(cx, cy), tip], fill=(190, 240, 255, 220), width=12)
        dc.line([(cx, cy), tip], fill=(255, 255, 255, 255), width=5)

        # Dendritic branches along each crystal arm
        for frac, blen in [(0.42, 0.14), (0.68, 0.11), (0.85, 0.06)]:
            bx = cx + ca * size * 0.42 * frac
            by = cy + sa * size * 0.42 * frac
            for side in (-1, 1):
                bang = ang + side * 0.62
                btip = (bx + math.cos(bang) * size * blen, by + math.sin(bang) * size * blen)
                dg.line([(bx, by), btip], fill=(170, 235, 255, 190), width=7)
                dc.line([(bx, by), btip], fill=(240, 252, 255, 245), width=3)

    # Faceted hexagonal crystal core
    hex_pts = [(cx + math.cos(i * math.pi / 3.0) * size * 0.11, cy + math.sin(i * math.pi / 3.0) * size * 0.11) for i in range(6)]
    dc.polygon(hex_pts, fill=(230, 248, 255, 255))

    glow = glow.filter(ImageFilter.GaussianBlur(radius=14))
    out = Image.alpha_composite(glow, img)
    out.save(out_path)


def make_frost_wisp(out_path, size=512):
    """Feathered, delicate cryo-wind / freezing vapor ribbon texture (RGBA) — ZERO hard edges."""
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32) / size
    rng = np.random.default_rng(777)

    # Smooth tileable multi-octave noise
    acc = np.zeros((size, size), dtype=np.float32)
    amp = 0.5
    freq = 4
    for _ in range(5):
        g = rng.random((freq, freq), dtype=np.float32)
        gp = np.pad(g, 1, mode='wrap')
        pad = max(1, size // freq)
        im = Image.fromarray((gp * 255).astype(np.uint8), mode='L').resize((size + 2 * pad, size + 2 * pad), Image.BICUBIC)
        acc += (np.asarray(im, dtype=np.float32) / 255.0)[pad:pad + size, pad:pad + size] * amp
        amp *= 0.5
        freq = min(size // 2, freq * 2)
    n = (acc - acc.min()) / max(1e-5, acc.max() - acc.min())

    # Soft elongated teardrop / ribbon envelope
    dx = (xx - 0.5) * 2.0
    dy = (yy - 0.5) * 2.0
    radial = np.hypot(dx * 1.15, dy * 0.85)
    soft = np.clip(1.0 - radial, 0.0, 1.0)
    alpha = np.clip(np.power(soft, 1.9) * (0.35 + 0.95 * n), 0.0, 1.0)

    r = np.clip(0.75 + 0.25 * n, 0.0, 1.0)
    g = np.clip(0.92 + 0.08 * n, 0.0, 1.0)
    b = np.ones_like(n)
    rgba = np.stack([r, g, b, alpha], axis=-1)
    Image.fromarray((rgba * 255).astype(np.uint8), mode='RGBA').save(out_path)


def main():
    make_ice_crystal_flake(os.path.join(OUT_DIR, "T_VFX_IceCrystalFlake.png"))
    make_frost_wisp(os.path.join(OUT_DIR, "T_VFX_FrostWisps.png"))
    print("Generated realistic RGBA Ice Crystal & Frost Wisp VFX textures in:", OUT_DIR)


if __name__ == "__main__":
    main()
