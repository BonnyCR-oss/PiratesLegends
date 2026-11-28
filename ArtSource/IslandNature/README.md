# Bahía del Alba — Blender nature upgrade

`Bahia_Alba_Nature.blend` contains the editable source meshes and vertex-colour palette. `build_nature.py` regenerates the kit with fixed random seeds and exports metre-scale FBX files. Unity creates normalized native mesh prefabs under `Assets/_PirateLegends/Art/Environment/IslandNature`.

The kit has three curved palm variants, four fractured rock variants, four understory types (fern, broadleaf rosette, grass and coastal leaves), plus one pebble cluster. Every large model and plant has two hand-authored LODs. Palm LODs use 3,379 / 591 triangles; rocks use 320 / 80. Source meshes total 14,478 unique triangles including both LOD levels.

The scene contains 30 palms, 49 rock/pebble instances and 773 small plants. The whole nature set would use 160,030 triangles with every object forced to LOD0, or 43,376 with every object on its last LOD. Runtime selects LODs by screen size and culls distant small vegetation. These are geometry budgets, not measured frame-rate guarantees.

Two shared materials use a 256px grain map, vertex colour, main-light shadows and shader wind. Wind weights are in vertex alpha; trunk and rock weights are zero. Leaves have geometric silhouettes, without transparent alpha cards. Small plants cast no shadows. No runtime C# scripts or realtime lights were added. Trunks use two simple capsule colliders following their curves; rocks collide using the coarse 80-triangle mesh.

Placement excludes the port approach, trails, camp and cabin footprint. Existing nature was disabled in place, and distant island silhouettes were retained. Scene backup: `Assets/_PirateLegends/Scenes/Ocean/_Backups/SCN_Island_BeforeNature_*.unity`. The generated set is under `08_Naturaleza_Blender`.

Editor tooling: `IslandNatureUpgrade.Apply` builds the initial set and refuses duplicate application. `RefreshAssets` updates meshes, materials and prefab colliders without changing placement. The earlier `StarterIslandUpgrade.RefreshDressing` recreates the older vegetation and should not be run over this upgraded scene.

Validation: Play mode startup, grounded player, all LOD renderer assignments, shader compilation and trunk collider alignment. No project errors were reported. The scene is saved in Edit mode. Views: `nature_refuge.png`, `nature_coast.png`, `nature_island.png`.
