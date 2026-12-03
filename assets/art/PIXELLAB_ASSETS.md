# PixelLab-generated assets

All files below were generated with **PixelLab** (pixellab.ai) on **2026-12-03** via the PixelLab MCP.
Licence: output owned by us (PixelLab ToS §3.3), commercial use allowed (§1.3). Not to be used to train other AI models.
Credit line for the in-game credits: *"Additional art generated with PixelLab (pixellab.ai)"*.

Settings used: side view (sidescroller), single-colour black outline, Resurrect 64 palette where the tool accepted one
(items, props, UI). Characters/backgrounds were not palette-locked: index them to Resurrect 64 in Aseprite if they clash.

Animation strips are **horizontal strips with equal frame sizes** (frame size = strip height). Frame 0 of character
strips is the base pose.

| ID (01 - Asset List) | Files | Notes |
|---|---|---|
| BOS-01 Boss "dark ruler" | `characters/boss/dark_ruler/` | 108×108 frames, facing east (flip_h for west). `idle_east` 7f, `walk_east` 9f, `attack_a_slam_east` 11f (wind-up = frames 0–5), `attack_b_cast_east` 11f (energy gathers = telegraph, frames 0–6), `hurt_east` 5f, `death_east` 11f. `rotation_*.png` = still poses |
| BOS-02 Boss effects | `vfx/boss/` | `boss_fireball_loop` 5×32, `boss_shockwave_loop` 6×64, `warning_glyph_blink` 5×32, plus stills (`boss_fireball`, `boss_dark_orb`, `boss_shockwave`, `boss_ground_eruption`, `boss_ground_spikes`, `warning_glyph*`) |
| BOS-03 Boss health bar | `ui/hud_kit_full.png` | Purple frame with skull end-cap; cut out in Aseprite / use as NinePatch |
| NPC-01 Guide | `characters/npcs/guide/` | `idle_east` 5×64 |
| NPC-02 Princess | `characters/npcs/princess/` | `idle_west` 5×64 (faces the player arriving from the left) |
| NPC-04 Portraits | `characters/portraits/` | 48×48: guide (+alt), princess (+confused) |
| WPN-01..06 | `items/weapons/game_weapons/` | 32×32, pointing up-right, handle bottom-left. wpn01 stick, wpn02 iron sword, wpn03 heavy axe, wpn04 crimson (lifesteal), wpn05 crystal wand-sword (projectile), wpn06 lightning hammer (stun); each has an `_alt` |
| ITM-01 Castle key | `items/quest/castle_key*.png` | `castle_key_bob` = 5-frame bob/glow strip |
| ITM-02/03 Side-quest objects | `items/quest/sq1_necklace*`, `sq2_satchel*` | |
| ITM-04 XP orb | `items/pickups/xp_orb*.png` | `xp_orb_pulse` = 5-frame strip |
| ITM-05 Health pickup | `items/pickups/health_apple.png`, `health_potion.png` | + coin, bread, mana/poison potions |
| ITM-06 Clue objects | `items/clues/` | alarm clocks, teddy bears, posters, "phone" stones |
| TIL-02 Dark Forest | `tilesets/dark_forest/dark_forest_ground*` | 16×16; `_godot` = Godot 3×3 terrain layout, `_wang` = Wang layout, `.json` = tile metadata |
| TIL-04 Bedroom floor | `tilesets/bedroom/bedroom_floor*` | 16×16, same layouts |
| PRP-01 Grasslands | `props/grasslands/` | flowers, rocks, bushes |
| PRP-02 Dark Forest | `props/dark_forest/` | twisted dead tree, lone door frame (strange object), glowing mushrooms, fog strip |
| PRP-03 Castle | `props/castle/` | broken pillar, banner, boss throne |
| PRP-04 Castle door | `props/castle/castle_door_closed.png`, `castle_door_open.png` | |
| PRP-05 Checkpoint | `props/common/checkpoint_statue_inactive/active.png`, `campfire_unlit.png`, `campfire_lit_loop.png` (3 lit frames) | `items/decorations/Campfire.png` (existing) also has lit/unlit 16 px |
| PRP-06 Signpost | `props/common/signpost*.png` | |
| PRP-07 Princess cage | `props/castle/princess_cage.png` | |
| PRP-08 Pedestal | `props/common/pedestal_runes*.png`, `chest_small.png` | |
| TIL-04 furniture | `props/bedroom/` | bed, desk with lamp, night window, bookshelf |
| BG-01 Grasslands | `backgrounds/grasslands/` | 1 sky (has hills, works alone / title screen), 2 far hills, 3 near hills |
| BG-02 Dark Forest | `backgrounds/dark_forest/` | 1 night sky, 2 far trees, 3 near trunks + fog |
| BG-03 Castle | `backgrounds/castle/` | 1 back wall with windows, 2 pillars + chains |
| BG-04 Bedroom | `backgrounds/bedroom/bg_bedroom.png` | |
| UI kits | `ui/hud_kit_full.png`, `ui/menu_kit_full.png` | Source sheets: boss bar, XP/health bar, slot; dialogue window, name plate, inner panel |
| UI-07 + icons | `ui/icons/` | E key (+pressed), hearts, quest scroll, skull, crown, spellbook |

Backgrounds are 344×192: scale ×2 (nearest) for 688×384, slightly larger than the 640×360 viewport, so they leave room for parallax.

## Wave 2: extra (post-scope) features, 2026-12-03

Design notes for these are in the Obsidian note `12 - Extra Features (Later)`.

| Feature | Files | Notes |
|---|---|---|
| Player combat moves | `characters/player/extra/` | 128×80 strips, frame 0 = base pose: `combo_3hit` 13f, `spin_slash` 9f, `rising_slash` 9f, `plunge_attack` 9f, `heavy_charged_slash` 9f, `dash` 7f (character travels across the frame), `throw` 7f, `bow_shot` 9f, `cast_spell` 9f, `mine_pickaxe` 9f. Made with animate_image from `Idle.png` frame 0; clean up in Aseprite |
| Combat VFX | `vfx/combat/` | `hit_spark`, `slash_frost`, `slash_fire`, `slash_arcane_big`, `death_poof`, `land_shockwave`, `pickup_sparkle`, `level_up_aura` (`.png` strip + `.gif`) |
| Spell VFX | `vfx/spells/` | `orb_fire/frost/lightning/arcane` (48px loops), `explosion`, `lightning_strike`, `ice_spike_line`, `heal_pillar`, `shield_bubble`, `magic_circle`, `portal`. Made with the PixelLab VFX editor (saved in *My effects* as "FQ …") |
| Mineable blocks | `tilesets/blocks/` | 16×16: soil, stone, 13 ore types, crystal, sand, ice, lava, obsidian, bedrock, etc. `_b` = variant. `crack_stage_1..3` overlays (drawn in code, transparent). Emerald/amethyst/life-crystal ores are composites (gem on stone) |
| Placeables | `tilesets/blocks/placeables/` | ladder, rope, wooden platform, rail, torch, support beam, iron bars |
| Cave tileset | `tilesets/cave/cave_ground*` | 16×16, Godot 3×3 / Wang layouts |
| Cave backgrounds | `backgrounds/cave/` | 3 layers, 344×192 |
| Cave props | `props/cave/` | minecart, supports, ladder, entrance, stalactites/stalagmites, crystal cluster (+ `_shimmer` 6f), glowing mushrooms, miner remains, ore boulder, lantern (+ `_flicker` 4f) |
| Crafting stations | `props/crafting/` | workbench, anvil, furnace (+ `furnace_burning` 6f), alchemy table, enchanting altar (+ `_glow` 6f) |
| Materials | `items/materials/` | 30 icons: coal, ores, ingots, gems, wood, string, leather, cloth, gel, bone, feather, fang, herbs, mushroom, magic dust, flask |
| Tools | `items/tools/mining/` | 5 pickaxe tiers, shovel, crafting hammer |
| Ranged | `items/ranged/` | bows, crossbow, arrows (normal/fire/ice), throwing knife, shuriken, bomb (+ `bomb_fuse` 4f), slingshot |
| Magic | `items/magic/` | 4 staffs, 4 tomes, mana crystal, fire scroll, rune stone |
| Armour | `items/armor/` | leather/iron armour, iron boots, ruby ring, sapphire amulet, backpack |
| Cave enemies | `characters/enemies/cave_enemy/rock_golem` (84px), `skeleton_miner` (68px) | idle, walk, attack, hurt, death, facing east |

PixelLab IDs (for regenerating or extra animations): rock golem `8fcfb975-9690-4165-8b62-8feec8e109f2`, skeleton miner `0b047b9f-f203-494f-a955-1d550d175c16`, boss `a0aa5981-a1df-4332-809a-c620748f2fa6`,
guide `badd8d64-3743-4b07-a255-13d886d15888`, princess `cfe86943-faf0-44e0-b19a-7fcba6e7cf2c`.

## Audio (PixelLab create_sound_effect / create_music), 2026-12-03

WAV 44.1 kHz 16-bit stereo for SFX; MP3 for music. Paths are relative to `assets/audio/`.

| ID | Files |
|---|---|
| MUS-03 Castle | `music/pixellab/mus-03-castle.mp3`, `mus-03-castle-take-2.mp3` (~2 min, 100 BPM) |
| MUS-06 Title | `music/pixellab/mus-06-title-menu.mp3`, `mus-06-title-menu-take-2.mp3` (~90 s) |
| EXT cave music | `music/pixellab/ext-cave-theme.mp3`, `ext-cave-theme-take-2.mp3` (~2 min) |
| SFX-01..17 | `sfx/pixellab/sfx-NN-*.wav`: jump, land, enemy defeated, item pickup, xp gain, level up, quest update/complete, door open/locked, boss roar/telegraph, dialogue blip, checkpoint, player death, world glitch, footsteps grass/stone |
| EXT SFX | `sfx/pixellab/extra/ext-*.wav`: pickaxe hit, block break, ore pickup, craft complete, bow release, arrow hit, spell fire/ice/lightning/heal, explosion, golem smash, skeleton rattle, dash whoosh, heavy slash, cave ambience (10 s) |

Music is not a seamless loop yet. To loop it in Godot, enable loop on the import, or make a loop take with PixelLab `make_music_loop`. Audio credit line: *"Additional music and sound effects generated with PixelLab (pixellab.ai)"*.
