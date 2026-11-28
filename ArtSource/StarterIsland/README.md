# Bahía del Alba — starter island kit

Scene: `Assets/_PirateLegends/Scenes/Ocean/SCN_Archipelago_Prototype.unity`.

`Bahia_del_Alba_Kit.blend` and `build_kit.py` contain the editable Blender models and deterministic generation source. Exported FBX files are in `Assets/_PirateLegends/Art/Environment/StarterIsland/Models`. Unity uses normalized native mesh prefabs to bake FBX unit and axis conversion into geometry; scene transforms and collider measurements stay in metres.

The scene adds a captain's refuge with porch and interior furniture, camp, port lanterns and supplies, wayfinding, broad-leaf vegetation and ridge rocks. Land area increased approximately 25% at the existing 257×257 heightmap resolution. The ship's existing position, scale and gameplay components are preserved. The original terrain and ocean material remain available; the expanded scene uses separate copies. A scene snapshot before this change is under `Assets/_PirateLegends/Scenes/Ocean/_Backups`.

The nine Blender models total 9,964 unique triangles. Added scene geometry, including reused palms and rocks, totals 22,120 triangles. Palette materials are shared and support instancing; small vegetation casts no shadows. No realtime lights, particles or runtime scripts were added. These are geometry budgets, not a measured frame-rate guarantee.

Editor tooling: `Assets/_PirateLegends/Code/Editor/StarterIslandUpgrade.cs`. `Apply` checks the active scene and refuses duplicate upgrades. `RefreshDressing` rebuilds only the generated `07_Refugio_y_vida_isla` group and repaints trails; manual edits to that group will be replaced. It does not expand the terrain a second time.

Verified in Unity Play mode: character grounded at arrival and inside the refuge; floor raycast hits the cabin collider; no console errors or warnings. Scene saved back in Edit mode with the player at the arrival point. Views: `island_final.png`, `refuge_final.png`, `harbor_final.png`.
