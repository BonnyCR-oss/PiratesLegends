# Island day, night and weather

Scene: `Assets/_PirateLegends/Scenes/Ocean/SCN_Archipelago_Prototype.unity`. The scene starts in **clear night** so the lighting can be inspected immediately. In Play, **F6** cycles clear day → cloudy day → clear night → cloudy night → rainy day → rainy night. Manual selection sets a representative time; the normal clock then continues.

`OceanWeather` keeps its existing water-surface, swimming, tide and dock-ramp integration. It now controls a 30-minute full day cycle, smooth dawn/dusk, cloud transitions, moon/sun illumination, ambient light, fog and sky reflection refresh. Weather rolls occur every 5–10 minutes. Rain has a 6% chance per roll and lasts 65–100 seconds; this is not a 6% chance each frame. Visual rain and moderate sea motion use separate strengths, with matching wave evaluation on CPU and GPU.

`IslandLightRig` manages the existing lanterns, two path torches, camp fire and added ship-deck lanterns. Warm illumination includes a restrained flicker and bloom. Runtime enables at most eight environment lights within 75 metres and at most two shadow-casting local lights nearby. Player ability lights are independent. Small lantern meshes do not cast shadows onto their own bulbs. The porch lantern hangs near its beam; deck lantern positions were snapped to the existing deck colliders.

Rain is a local particle volume around the player: max 500 particles, normally about 220 before collisions. It follows the player, collides with static geometry, and emission stops under a shelter. Two roof colliders protect the cabin. Fire effects are capped at 32 particles each. No fullscreen rain pass or per-frame reflection captures are used.

Art assets: `Assets/_PirateLegends/Art/Environment/IslandWeather`. Sky uses a 512px cloud map and a sparse 2048px star map. Foliage/rock and water shaders now accept local lights and adapt to nighttime. Bloom is provided by the scene's own volume profile. The cloudy profiles reduce directional shadow strength.

Setup source: `Assets/_PirateLegends/Code/Editor/IslandWeatherSetup.cs`. Initial setup refuses duplicate installation. Before-weather scene snapshot is in `Assets/_PirateLegends/Scenes/Ocean/_Backups/SCN_Island_BeforeWeather_*.unity`; old controller source is `OceanWeather_before.cs.txt`.

Validated in Unity Play: all six profile settings, environment light/shadow budgets, rain resuming outdoors, zero rain emission/particles under the cabin roof, grounded character indoors, synchronized sea strengths and successful shader compilation. Existing unrelated API deprecation warnings remain in the project. No frame-rate guarantee is implied by the light and particle budgets.

Preview images: `night_refuge.png`, `night_harbor.png`, `night_cloudy.png`, `night_rain.png`, `day_clear.png`, `day_cloudy.png`, `day_rain.png`. The scene is saved in Edit mode with clear night selected and the player restored to the original arrival point.
