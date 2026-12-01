import os
import numpy as np
from PIL import Image

BASE_DIR = "/home/bonnycr/Proyectos/ProyectoGame/PiratesLegends"
OUT_DIR  = os.path.join(BASE_DIR, "Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Textures")
os.makedirs(OUT_DIR, exist_ok=True)
SIZE = 1024


def tileable_fbm(size, octaves=6, seed=101, freq0=4):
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


def ridge_noise(size, seed=202, freq0=5):
    n = tileable_fbm(size, 6, seed=seed, freq0=freq0)
    return 1.0 - np.abs(n * 2.0 - 1.0)


def height_to_normal(h, strength=6.5):
    dx = (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * strength
    dy = (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * strength
    nx, ny, nz = -dx, -dy, np.ones_like(h)
    inv = 1.0 / np.sqrt(nx * nx + ny * ny + nz * nz)
    rgb = np.stack([(nx * inv) * 0.5 + 0.5, (ny * inv) * 0.5 + 0.5, (nz * inv) * 0.5 + 0.5], axis=-1)
    return (np.clip(rgb, 0.0, 1.0) * 255).astype(np.uint8)


def main():
    # High-detail dark charred volcanic basalt cliff rock with striated lava strata & subtle glowing cracks
    r1 = ridge_noise(SIZE, seed=811, freq0=5)
    r2 = ridge_noise(SIZE, seed=812, freq0=14)
    n3 = tileable_fbm(SIZE, 5, seed=813, freq0=36)
    h = np.clip(r1 * 0.52 + r2 * 0.32 + n3 * 0.16, 0.0, 1.0)

    # Subtle glowing magma hairline fissures in the deepest crevices
    fissure = np.power(np.clip(1.0 - r1, 0.0, 1.0), 14.0) * np.clip((n3 - 0.32) * 2.2, 0.0, 1.0)
    ash = np.clip((n3 - 0.55) * 2.4, 0.0, 1.0) * 0.055

    rgb = np.stack([
        0.065 + h * 0.115 + ash * 1.1 + fissure * 0.78,
        0.052 + h * 0.088 + ash * 0.95 + fissure * 0.18,
        0.048 + h * 0.078 + ash * 0.90 + fissure * 0.03,
    ], axis=-1)

    Image.fromarray((np.clip(rgb, 0.0, 1.0) * 255).astype(np.uint8), mode='RGB').save(os.path.join(OUT_DIR, "T_FF_VolcanoBasalt_Albedo.png"))
    Image.fromarray(height_to_normal(h, 7.0), mode='RGB').save(os.path.join(OUT_DIR, "T_FF_VolcanoBasalt_Normal.png"))
    print("Generated realistic 1024px Volcano Basalt PBR textures in:", OUT_DIR)


if __name__ == "__main__":
    main()
