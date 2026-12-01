import os
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

BASE_DIR = "/home/bonnycr/Proyectos/ProyectoGame/PiratesLegends"
OUT_DIR  = os.path.join(BASE_DIR, "Assets/_PirateLegends/Art/VFX/ProPipeline/Textures")
os.makedirs(OUT_DIR, exist_ok=True)


def tileable_fbm(size, octaves=5, seed=101, freq0=4):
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


def tileable_voronoi(size, cells=8, seed=202):
    rng = np.random.default_rng(seed)
    pts = rng.random((cells, cells, 2)).astype(np.float32)
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32) / size * cells
    gx = np.floor(xx).astype(np.int32)
    gy = np.floor(yy).astype(np.int32)
    min_d = np.full((size, size), 99.0, dtype=np.float32)
    for ox in (-1, 0, 1):
        for oy in (-1, 0, 1):
            nx = (gx + ox) % cells
            ny = (gy + oy) % cells
            px = gx + ox + pts[ny, nx, 0]
            py = gy + oy + pts[ny, nx, 1]
            d = np.hypot(xx - px, yy - py)
            min_d = np.minimum(min_d, d)
    return np.clip(min_d / 1.15, 0.0, 1.0)


def make_fire_flipbook(out_path, grid=4, cell=256):
    """4x4 animated turbulent fire/explosion flipbook (1024x1024 RGBA)."""
    sheet = np.zeros((grid * cell, grid * cell, 4), dtype=np.float32)
    base_n1 = tileable_fbm(cell, 5, seed=301, freq0=4)
    base_n2 = tileable_fbm(cell, 4, seed=302, freq0=8)
    yy, xx = np.mgrid[0:cell, 0:cell].astype(np.float32) / cell

    for idx in range(grid * grid):
        t = idx / float(grid * grid - 1)
        row, col = divmod(idx, grid)
        # Scroll noise upward and morph across frames
        sy1 = int(t * cell * 0.85)
        sy2 = int(t * cell * 1.45)
        sx2 = int(math.sin(t * math.pi * 2.0) * cell * 0.12)
        n1 = np.roll(base_n1, -sy1, axis=0)
        n2 = np.roll(np.roll(base_n2, -sy2, axis=0), sx2, axis=1)
        turb = n1 * 0.62 + n2 * 0.38

        # Expanding then rising & eroding flame silhouette
        cx = 0.5 + math.sin(t * 5.0) * 0.03
        cy = 0.62 - t * 0.24
        rx = (xx - cx) / (0.28 + t * 0.22)
        ry = (yy - cy) / (0.34 + t * 0.28)
        dist = np.hypot(rx, ry)

        # Smooth fade-in then organic erosion at end of lifecycle
        life_env = math.sin(min(1.0, t * 1.15) * math.pi)
        erode_thresh = 0.22 + t * 0.52
        raw = np.clip((1.0 - dist * 0.92) * 0.72 + turb * 0.55 - erode_thresh * 0.55, 0.0, 1.0)
        alpha = np.clip(np.power(raw, 1.35) * (0.45 + 1.15 * life_env), 0.0, 1.0)
        # Blackbody heat gradient (white-yellow core -> bright orange -> deep crimson edge)
        heat = np.clip(raw * 1.45, 0.0, 1.0)
        r = np.clip(heat * 2.4, 0.0, 1.0)
        g = np.clip(np.power(heat, 1.7) * 1.65, 0.0, 1.0)
        b = np.clip(np.power(heat, 3.2) * 1.25, 0.0, 1.0)

        sheet[row * cell:(row + 1) * cell, col * cell:(col + 1) * cell] = np.stack([r, g, b, alpha], axis=-1)

    Image.fromarray((np.clip(sheet, 0.0, 1.0) * 255).astype(np.uint8), mode='RGBA').save(out_path)


def make_smoke_flipbook(out_path, grid=4, cell=256):
    """4x4 animated billowing volumetric smoke/ash flipbook (1024x1024 RGBA)."""
    sheet = np.zeros((grid * cell, grid * cell, 4), dtype=np.float32)
    base_n1 = tileable_fbm(cell, 5, seed=401, freq0=4)
    base_n2 = tileable_fbm(cell, 4, seed=402, freq0=10)
    yy, xx = np.mgrid[0:cell, 0:cell].astype(np.float32) / cell

    for idx in range(grid * grid):
        t = idx / float(grid * grid - 1)
        row, col = divmod(idx, grid)
        n1 = np.roll(base_n1, -int(t * cell * 0.5), axis=0)
        n2 = np.roll(base_n2, int(t * cell * 0.35), axis=1)
        puff = n1 * 0.65 + n2 * 0.35

        rad = 0.24 + t * 0.24
        dist = np.hypot(xx - 0.5, yy - (0.56 - t * 0.12)) / rad
        soft = np.clip(1.0 - dist * 0.85, 0.0, 1.0)
        erode = 0.12 + t * 0.48
        alpha = np.clip((soft * (0.45 + 0.85 * puff) - erode * 0.45) * 1.7, 0.0, 1.0)
        alpha *= math.sin(min(1.0, (t + 0.08) * 0.92) * math.pi)
        # Fake top-left rim lighting for volumetric 3D cloud depth
        lit = np.clip(0.42 + 0.48 * puff + (0.5 - yy) * 0.28 + (0.5 - xx) * 0.18, 0.18, 0.96)
        sheet[row * cell:(row + 1) * cell, col * cell:(col + 1) * cell] = np.stack([lit, lit, lit, alpha], axis=-1)

    Image.fromarray((np.clip(sheet, 0.0, 1.0) * 255).astype(np.uint8), mode='RGBA').save(out_path)


def make_lightning_flipbook(out_path, grid=4, cell=256):
    """4x4 animated crackling branching electric bolt flipbook (1024x1024 RGBA)."""
    img = Image.new("RGBA", (grid * cell, grid * cell), (0, 0, 0, 0))
    rng = np.random.default_rng(505)

    for idx in range(grid * grid):
        row, col = divmod(idx, grid)
        ox, oy = col * cell, row * cell
        # Draw on high-contrast glow layer + sharp core layer
        layer_glow = Image.new("RGBA", (cell, cell), (0, 0, 0, 0))
        layer_core = Image.new("RGBA", (cell, cell), (0, 0, 0, 0))
        dg = ImageDraw.Draw(layer_glow)
        dc = ImageDraw.Draw(layer_core)

        def draw_bolt(p0, p1, depth, width):
            pts = [p0]
            steps = 9 if depth == 0 else 5
            for s in range(1, steps):
                f = s / float(steps)
                jx = float(rng.uniform(-22, 22)) / (depth + 1)
                jy = float(rng.uniform(-10, 10)) / (depth + 1)
                px = p0[0] + (p1[0] - p0[0]) * f + jx
                py = p0[1] + (p1[1] - p0[1]) * f + jy
                pts.append((px, py))
                if depth == 0 and rng.random() < 0.42:
                    ang = rng.uniform(-1.1, 1.1)
                    blen = rng.uniform(35, 78)
                    bp = (px + math.sin(ang) * blen, py + math.cos(ang) * blen)
                    draw_bolt((px, py), bp, 1, max(1, width // 2))
            pts.append(p1)
            dg.line(pts, fill=(180, 225, 255, 210), width=width * 4)
            dc.line(pts, fill=(255, 255, 255, 255), width=width)

        x0 = cell * 0.5 + float(rng.uniform(-28, 28))
        x1 = cell * 0.5 + float(rng.uniform(-28, 28))
        draw_bolt((x0, 14), (x1, cell - 14), 0, 4)

        layer_glow = layer_glow.filter(ImageFilter.GaussianBlur(radius=6.5))
        combined = Image.alpha_composite(layer_glow, layer_core)
        img.paste(combined, (ox, oy))

    img.save(out_path)


def make_impact_ring_flipbook(out_path, grid=4, cell=256):
    """4x4 expanding shockwave & jagged energy ring flipbook (1024x1024 RGBA)."""
    sheet = np.zeros((grid * cell, grid * cell, 4), dtype=np.float32)
    noise = tileable_fbm(cell, 4, seed=606, freq0=6)
    yy, xx = np.mgrid[0:cell, 0:cell].astype(np.float32) / cell
    r = np.hypot((xx - 0.5) * 2.0, (yy - 0.5) * 2.0)

    for idx in range(grid * grid):
        t = idx / float(grid * grid - 1)
        row, col = divmod(idx, grid)
        target_r = 0.14 + t * 0.78
        thick = 0.22 * (1.0 - t * 0.65)
        distorted_r = r + (noise - 0.5) * 0.14
        ring = np.exp(-np.power((distorted_r - target_r) / max(0.03, thick), 2.0))
        fade = (1.0 - t * 0.85) * np.clip(1.0 - r, 0.0, 1.0) * 1.4
        alpha = np.clip(ring * fade * (0.65 + 0.65 * noise), 0.0, 1.0)
        sheet[row * cell:(row + 1) * cell, col * cell:(col + 1) * cell] = np.stack([alpha, alpha, alpha, alpha], axis=-1)

    Image.fromarray((np.clip(sheet, 0.0, 1.0) * 255).astype(np.uint8), mode='RGBA').save(out_path)


def main():
    make_fire_flipbook(os.path.join(OUT_DIR, "T_VFX_Flipbook_Fire.png"))
    make_smoke_flipbook(os.path.join(OUT_DIR, "T_VFX_Flipbook_Smoke.png"))
    make_lightning_flipbook(os.path.join(OUT_DIR, "T_VFX_Flipbook_Lightning.png"))
    make_impact_ring_flipbook(os.path.join(OUT_DIR, "T_VFX_Flipbook_ImpactRing.png"))

    # Dual-channel tileable erosion/distortion noise (R=Perlin fBM, G=Voronoi cells, B=Ridge)
    s = 512
    p = tileable_fbm(s, 5, seed=701, freq0=5)
    v = tileable_voronoi(s, cells=7, seed=702)
    ridge = 1.0 - np.abs(tileable_fbm(s, 4, seed=703, freq0=6) * 2.0 - 1.0)
    rgb = np.stack([p, v, ridge], axis=-1)
    Image.fromarray((np.clip(rgb, 0.0, 1.0) * 255).astype(np.uint8), mode='RGB').save(os.path.join(OUT_DIR, "T_VFX_Noise_VoronoiPerlin.png"))
    print("Generated all AAA 4x4 VFX Flipbooks + Voronoi/Perlin erosion noise in:", OUT_DIR)


if __name__ == "__main__":
    main()
