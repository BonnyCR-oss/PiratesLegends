import os
import numpy as np
from PIL import Image

BASE_DIR = "/home/bonnycr/Proyectos/ProyectoGame/PiratesLegends"
SRC_TEX  = os.path.join(BASE_DIR, "Assets/_PirateLegends/Art/Characters/FirePirate/Textures/T_FirePirate_BaseColor.png")
OUT_DIR  = os.path.join(BASE_DIR, "Assets/_PirateLegends/Art/Characters/LightningPirate/Textures")
os.makedirs(OUT_DIR, exist_ok=True)


def rgb_to_hsv(arr):
    # arr: (H, W, 3) float32 in [0, 1]
    r, g, b = arr[..., 0], arr[..., 1], arr[..., 2]
    maxc = np.maximum(np.maximum(r, g), b)
    minc = np.minimum(np.minimum(r, g), b)
    v = maxc
    delta = maxc - minc
    s = np.where(maxc > 1e-6, delta / np.maximum(maxc, 1e-6), 0.0)
    h = np.zeros_like(maxc)
    mask = delta > 1e-6
    rm = mask & (maxc == r)
    gm = mask & (maxc == g) & ~rm
    bm = mask & ~rm & ~gm
    h[rm] = ((g[rm] - b[rm]) / delta[rm]) % 6.0
    h[gm] = ((b[gm] - r[gm]) / delta[gm]) + 2.0
    h[bm] = ((r[bm] - g[bm]) / delta[bm]) + 4.0
    h = (h / 6.0) % 1.0
    return h, s, v


def hsv_to_rgb(h, s, v):
    h6 = (h % 1.0) * 6.0
    i = np.floor(h6).astype(np.int32)
    f = h6 - i
    p = v * (1.0 - s)
    q = v * (1.0 - s * f)
    t = v * (1.0 - s * (1.0 - f))
    i = i % 6
    out = np.zeros(h.shape + (3,), dtype=np.float32)
    for k, (c0, c1, c2) in enumerate([
        (v, t, p), (q, v, p), (p, v, t), (p, q, v), (t, p, v), (v, p, q)
    ]):
        m = (i == k)
        out[m, 0] = c0[m]
        out[m, 1] = c1[m]
        out[m, 2] = c2[m]
    return out


def main():
    im = Image.open(SRC_TEX).convert("RGB")
    arr = np.asarray(im, dtype=np.float32) / 255.0
    h, s, v = rgb_to_hsv(arr)

    # Identify warm fiery reds/oranges/magentas (coat, bandana, flames) vs natural skin tones
    # Natural skin: hue ~0.04..0.11, medium-low saturation (0.18..0.52), medium-high value (0.45..0.95)
    is_skin = (h >= 0.035) & (h <= 0.115) & (s >= 0.15) & (s <= 0.50) & (v >= 0.45)

    # Fiery reds & deep oranges -> Storm Electric Blue / Deep Navy
    is_fire_red = ((h < 0.065) | (h > 0.90)) & (s > 0.22) & ~is_skin
    # Fiery bright orange/yellow flame accents -> Electric Cyan-White
    is_fire_bright = (h >= 0.045) & (h <= 0.16) & (s > 0.50) & (v > 0.42) & ~is_skin
    # Dark warm browns/leathers -> Cool Storm-Slate / Charcoal-Navy
    is_warm_dark = (h < 0.14) & (v < 0.45) & ~is_skin & ~is_fire_red

    new_h = h.copy()
    new_s = s.copy()
    new_v = v.copy()

    # Transform red coat/bandana into Storm Cobalt / Electric Indigo-Blue (hue ~0.60 = 216 deg)
    new_h[is_fire_red] = 0.59 + (h[is_fire_red] % 0.06) * 0.65
    new_s[is_fire_red] = np.clip(s[is_fire_red] * 0.95 + 0.08, 0.0, 1.0)
    new_v[is_fire_red] = np.clip(v[is_fire_red] * 0.92, 0.0, 1.0)

    # Transform bright flame trims into High-Voltage Electric Cyan (hue ~0.53 = 191 deg)
    new_h[is_fire_bright] = 0.525
    new_s[is_fire_bright] = np.clip(s[is_fire_bright] * 0.85, 0.35, 0.95)
    new_v[is_fire_bright] = np.clip(v[is_fire_bright] * 1.15, 0.0, 1.0)

    # Cool down dark leathers/boots toward storm slate-indigo
    new_h[is_warm_dark] = 0.61
    new_s[is_warm_dark] = np.clip(s[is_warm_dark] * 0.55 + 0.12, 0.0, 0.65)
    new_v[is_warm_dark] = np.clip(v[is_warm_dark] * 0.88, 0.0, 1.0)

    rgb = np.clip(hsv_to_rgb(new_h, new_s, new_v), 0.0, 1.0)
    out_base = os.path.join(OUT_DIR, "T_LightningPirate_BaseColor.png")
    Image.fromarray((rgb * 255.0).astype(np.uint8), mode="RGB").save(out_base)

    # Build crisp Electric Cyan Emission mask on the brightest lightning trim areas
    em_mask = (is_fire_bright | (is_fire_red & (v > 0.68) & (s > 0.55))).astype(np.float32)
    em_rgb = np.zeros_like(rgb)
    em_rgb[..., 0] = em_mask * 0.25
    em_rgb[..., 1] = em_mask * 0.85
    em_rgb[..., 2] = em_mask * 1.00
    out_em = os.path.join(OUT_DIR, "T_LightningPirate_Emission.png")
    Image.fromarray((em_rgb * 255.0).astype(np.uint8), mode="RGB").save(out_em)

    print("Saved Lightning Pirate skin:", out_base)
    print("Saved Lightning Pirate emission:", out_em)
    print(f"Stats: fire_red={int(is_fire_red.sum())}, fire_bright={int(is_fire_bright.sum())}, skin_preserved={int(is_skin.sum())}")


if __name__ == "__main__":
    main()
