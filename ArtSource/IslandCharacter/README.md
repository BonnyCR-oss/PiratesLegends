# Island character selection

Press Play in `SCN_Archipelago_Prototype`: the UI Toolkit selector opens before gameplay. Available characters are **Fuego**, **Aire** and **Hielo (Frostbound)**. **Rayo** has no prefab reference and its card is disabled. Choose a character and click **Explorar la isla**. Esc opens the selector again and returns the next selection to the arrival point.

The existing `TestCharacterSelector` is reused with optional island integration. The original scene player remains available in Edit mode and is disabled at runtime. Only the chosen prefab reads input. Camera, ship helm, water/swimming, rain follow, weather input and island guide are rebound to the selected character. The selector preview light is disabled during gameplay. The old Frostbound test HUD is suppressed for the island; its abilities and targeting remain enabled.

UI assets: `Assets/_PirateLegends/UI/IslandCharacter/`. Setup code: `IslandCharacterSelectionSetup.cs`. The setup refuses duplicate installation and saves a scene snapshot under `Scenes/Ocean/_Backups/SCN_Island_BeforeCharacterSelector_*.unity`.

Play validation: all three characters enter grounded gameplay with input enabled; ship and weather references match each selected character; lightning selection is rejected; ice rides the ship deck and swims; returning to the menu disables gameplay input and leaves exactly one active character. A screenshot tool produced an internal recursive-player-loop error; the final menu preview uses Unity's deferred screenshot capture instead. No gameplay script errors were observed.

Final preview: `island_character_selector_final.png`. Scene saved in Edit mode, ready to show the selector on the next Play.
