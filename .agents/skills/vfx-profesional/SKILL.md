---
name: vfx-profesional
description: Estándar AAA de VFX en Unity 6 URP para PiratesLegends usando VFX Graph, HDR Bloom + ACES, Flipbooks animados 4x4, shaders de erosión Voronoi y distorsión de calor.
---

# Pipeline de VFX Profesionales (AAA) — PiratesLegends

Usa esta guía siempre que crees o mejores efectos visuales (habilidades, proyectiles, explosiones, clima, jefes):

## 1. Herramientas instaladas y activas
- **Unity VFX Graph** (`com.unity.visualeffectgraph`) para efectos GPU de alta densidad (chispas masivas, tornados, auras, ceniza, rayos).
- **Post-Processing URP HDR** (`GlobalVolume_VFX_HDR` + `VFX_Pro_GlobalVolumeProfile.asset`):
  - **Tonemapping:** ACES
  - **Bloom HDR:** threshold `0.95`, intensity `0.65`, scatter `0.68`, High Quality Filtering.
  - **URP Asset:** `supportsHDR = true`, `supportsCameraDepthTexture = true`, `supportsCameraOpaqueTexture = true`.

## 2. Shaders y Materiales VFX Pro listos para usar
Ubicación: `Assets/_PirateLegends/Art/VFX/ProPipeline/`
- **`PirateLegends/VFX_ProErosion`**: Shader URP con emisión HDR (activa Bloom real), erosión orgánica por ruido Voronoi/Perlin controlada por el alpha de la partícula, borde incandescente y *Soft Particles* por profundidad.
- **`PirateLegends/VFX_HeatDistortion`**: Shader URP de refracción en espacio de pantalla (`_CameraOpaqueTexture`) para ondas de choque y calor de explosiones.
- **Materiales listos (`Materials/`):**
  - `MAT_VFX_Pro_FireFlipbook` (usar con `Texture Sheet Animation` 4×4)
  - `MAT_VFX_Pro_SmokeFlipbook` (usar con `Texture Sheet Animation` 4×4)
  - `MAT_VFX_Pro_LightningFlipbook` (usar con `Texture Sheet Animation` 4×4)
  - `MAT_VFX_Pro_CrimsonLightningFlipbook` (usar con `Texture Sheet Animation` 4×4)
  - `MAT_VFX_Pro_ImpactRingFlipbook` (usar con `Texture Sheet Animation` 4×4)
  - `MAT_VFX_Pro_HeatDistortion` (esfera/quad expansivo de refracción en impactos)

## 3. Reglas obligatorias de calidad AAA
1. **Capas múltiples (Layered VFX):** Todo impacto o habilidad debe combinar al menos 3 capas: (a) Núcleo HDR brillante / flash con `Point Light` temporal, (b) Flipbook animado 4×4 con `VFX_ProErosion`, (c) Chispas con velocidad/gravedad + onda de choque con `MAT_VFX_Pro_HeatDistortion`.
2. **Emisión HDR real:** Usar colores > `1.0` (ej. `2.5–4.5`) en núcleos de fuego, rayo, hielo y energía para activar el HDR Bloom.
3. **Cero warnings en `ParticleSystem`:** Al activar `velocityOverLifetime`, configurar los 3 ejes (`x, y, z`) en el mismo modo (`MinMaxCurve(min, max)` = `TwoConstants`).
