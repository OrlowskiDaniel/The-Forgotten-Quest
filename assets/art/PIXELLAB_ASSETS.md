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
| PRP-06 Tree stump (2026-12-04) | `props/grasslands/trees/tree_stump.png` (48×32) | left behind by a felled ChoppableTree |
| PRP-07 Village buildings (2026-12-05) | `props/grasslands/village/church.png` (160², feet row 133), `inn.png` (160², row 126), `abandoned_cottage.png` (128², row 113), `lantern_string.png` (128×48) | Chapel of Sister Mira, the Sleeping Fox inn in the village square, Tobias' house; styled from the existing cottage |
| BG-05 Abandoned house interior (2026-12-05) | `backgrounds/abandoned_house/bg_abandoned_house.png` (344×192, drawn at 2×) | Inside level of the "Empty House" quest. Floor `tilesets/abandoned_house/floor_planks.png` is a darkened crop of the oak planks |
| NPC-05 Side-quest villagers (2026-12-05) | `characters/npcs/farmer_hugo/`, `widow_elsa/`, `peddler_finn/`, `old_tobias/` | `idle_east` 5×64 (feet row 53) + `rotation_east` still |
| ENM-01 Dog-rat v2 (2026-12-05) | `characters/enemies/grasslands_enemy/dograt/` | PixelLab quadruped `48f1c448-3cc7-4ddf-ba94-e5127bb1f253`, facing east. `idle_east` 8×64, `run_east` 6×64, `attack_east` 7×88, `hurt_east` 5×88, `death_east` 9×88. Replaces the deleted "Small Dograt" pack |
| ITM-07 Armour icons (2026-12-05) | `items/armor/cap_leather`, `gloves_leather`, `boots_leather`, `trousers_leather`, `pauldrons_bark`, `armor_planked`, `gauntlets_iron`, `greaves_iron` | 32×32, styled from `armor_leather.png` |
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
| ~~Player combat moves~~ | ~~`characters/player/extra/`~~ | Removed 2026-12-03 together with the old Hero Knight art; replaced by the new hero below |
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
| Night theme (2026-12-04) | `music/pixellab/mus-night.mp3` (~90 s, 72 BPM): MusicDirector night track |
| Fight theme (2026-12-04) | `music/pixellab/mus-fight.mp3` (~75 s, 150 BPM): MusicDirector combat track |
| Campfire theme (2026-12-04) | `music/pixellab/mus-campfire.mp3` (~90 s, 80 BPM): campfire MusicZone |
| SFX-01..17 | `sfx/pixellab/sfx-NN-*.wav`: jump, land, enemy defeated, item pickup, xp gain, level up, quest update/complete, door open/locked, boss roar/telegraph, dialogue blip, checkpoint, player death, world glitch, footsteps grass/stone |
| EXT SFX | `sfx/pixellab/extra/ext-*.wav`: pickaxe hit, block break, ore pickup, craft complete, bow release, arrow hit, spell fire/ice/lightning/heal, explosion, golem smash, skeleton rattle, dash whoosh, heavy slash, cave ambience (10 s) |

Music is not a seamless loop yet. To loop it in Godot, enable loop on the import, or make a loop take with PixelLab `make_music_loop`. Audio credit line: *"Additional music and sound effects generated with PixelLab (pixellab.ai)"*.

## Wave 3: Grasslands level kit + fonts, 2026-12-03

| Use | Files | Notes |
|---|---|---|
| TIL-01 Grasslands ground | `tilesets/grasslands_ground/` | 16 corner (Wang) tiles, 16×16, `"lower"` corners = ground. Set up as terrain "Grass Ground" (Match Corners) in `resources/tilesets/grasslands_ground.tres` |
| Village | `props/grasslands/village/` | `cottage_0..3` (128 px, `cottage_1` used), fence, well, barrel, crates, hay bale, hand cart, lamp post, bench, firewood, mailbox, flower pots, tall grass, direction sign, chicken coop, laundry line, vegetable patch |
| Trees | `props/grasslands/trees/` | oak, birch, apple, pine (128 px) |
| UI frames | `ui/generated/` | `panel_frame` (9-slice), `name_plate`, `inset_panel`, cut from `ui/menu_kit_full.png` |
| Fonts | `assets/fonts/pixellab/` | `forgotten_quest_body.ttf` (12 px), `forgotten_quest_title.ttf` (32 px). Missing glyphs: `& # @ [ ] < > { } \|`, accents, `…` (use `...`) |

## Wave 4: new hero (PLR-01..07), redone 2026-12-03

The Hero Knight pack (sword baked into the frames) is removed, and so is the first PixelLab hero (chibi, brown hair, red scarf).
The current hero follows the reference in Obsidian `01.1 - Main character`: slim young adventurer, spiky silver-white hair,
navy t-shirt, leather wristbands, black trousers, boots, **empty fists** (weapons, tools and armour are separate layers).
PixelLab character `ce98f588-320a-4a96-bdd7-7846ec006594` ("FQ Hero v3", sidescroller, east/west). v3 has a smaller head and
realistic proportions (~56 px tall, head ~13 px) so he matches the NPCs; v2 (`3306fba5…`, big chibi head) is retired.

| Files | Notes |
|---|---|
| `characters/player/hero_*.png` | Horizontal strips, **96×96** frames, facing east, feet on row 77, body centred on x = 48: `idle` 6, `run` 8, `jump` 4, `fall` 4, `land` 3, `attack_1` 6 (diagonal slash), `attack_2` 6 (rising cut), `attack_3` 8 (overhead chop), `attack_thrust` 6, `air_attack` 6 (sweep), `hurt` 4, `death` 8 (falls face down), `dash` 7 (2026-12-05: wind dash, pixminimax, leaning flat with arms swept back; frame 0 has speed lines, frame 6 recovers), `interact` 6, `cast` 6 (free hand). `hero_rotation_east.png` = 64×64 base pose |

How it was made: the reference sheet's front pose was cut out and converted with `image_to_pixelart` (faithful) at 64×64,
cleaned of background bleed, its head shrunk with `edit_image_pro_flash` (v3), then turned into a sidescroller character with `create_character_pro_flash` (first frame
reused). Animations: `animate_character` mode `skeleton-v3` with library moves (slash, rising_cut, chop, stab, run, idle,
hit, fall_forward, pick_up, cast) plus hand-written poses (jump, fall, land, dash, air_attack), east only (the game flips
for west). The near fist of every frame and the item angle are in `resources/player/hand_poses.json` (read off the frames,
checked with a sword-in-hand preview). Design notes: Obsidian `13 - Player, Inventory & Equipment`.

### Attack effects (2026-12-03)

Every weapon and tool has its own folder with a `swing.wav` and a `hit.wav`, set as `SwingSound` / `HitSound` in its `.tres`:

| Folder | Sound |
|---|---|
| `audio/sfx/weapons/wooden_stick/` | Soft airy swish, dull wooden thwack |
| `audio/sfx/weapons/iron_sword/` | Crisp natural blade swish, meaty slice (also the Player's default sword sounds) |
| `audio/sfx/weapons/heavy_axe/` | Thick low whoosh, woody thud (also the Player's default heavy swing) |
| `audio/sfx/weapons/crimson_blade/` | Swish with a dark whisper, slice + life-drain suck |
| `audio/sfx/weapons/crystal_sword/` | Glassy shimmer swish, crystal chime hit |
| `audio/sfx/weapons/lightning_hammer/` | Crackling static swing, electric zap hit |
| `audio/sfx/weapons/fire_staff/` | Ember Staff `cast.wav` / `impact.wav` (2026-12-05): made from `ext-spell-fire` / `ext-explosion` with ffmpeg: pitched up, bass cut (high-pass 450/600 Hz), shortened to ~0.5 s and quieter, so a small fireball sounds light rather than like a bomb |
| `audio/sfx/tools/pickaxe_wood/` … `pickaxe_crystal/`, `shovel_iron/`, `crafting_hammer/` | **Chill mining**: quiet soft swishes, mellow tok / clink / tink / chime taps. Low-passed (3.8 kHz) and levelled to ~-31 dB RMS, peaks under -6 dB, so mining stays relaxing |

Generated with PixelLab `create_sound_effect` (prompts ask for natural, acoustic swings: no hum / lightsaber).
Fallbacks on the Player (for an item without its own sounds): `swing_thrust.wav`, `swing_fist.wav` in `audio/sfx/pixellab/combat/`.
Weapon trails are drawn in code (`WeaponTrail.cs`), the hit spark is `vfx/combat/hit_spark.png`; heavy and fist hits use
the Kenney `impactPunch_*` sounds. Tool hits get a smaller spark, half the shake and half the hit-stop.

### Dark Forest (2026-12-08)

All generated with PixelLab for the second biome. Style anchors kept the set consistent: the hero's east rotation for
characters, `props/dark_forest/twisted_dead_tree.png` / the warning sign for props, `wpn02_iron_sword.png` for item icons.
Props were cropped to their visible pixels so the bottom edge sits on the ground.

| Asset | Path | How |
|---|---|---|
| Shadow Wolf, Forest Spider, Corrupted Archer, Corrupted Treant | `characters/enemies/forest_enemy/<name>/` (`idle/move/attack/death_east.png`) | `create_character_pro_flash` (side view, 2 directions) + `animate_character` (pixminimax, 8 frames + reference frame). Strips built by the vault tool `import_characters.py` |
| Forest Guardian (mini-boss) | `characters/boss/forest_guardian/` | Same, 160 px frames, drawn at 1.5× in game |
| Ranger Ida, Hunter Bran, Merchant Orrin | `characters/npcs/<name>/idle_east.png` | Same, `idle breathing` template |
| Dark trees, hollow tree, swamp tree, fallen log, tent, warning sign, ruin pillar / arch, rune door, stone tablet, spirit lantern (unlit/lit), torch (unlit/lit), barricade, cracked wall, chest (closed/open), root spike, thorn wall, swamp reeds, purple crystals, merchant stall, castle gate, wood / stone platforms | `props/dark_forest/` | `create_image_pro_flash` (64–128 px) |
| Steel Sword, Shadow Dagger, Poison Staff, Guardian Blade, Antidote, Mysterious Amulet, Rusty Key, Golden Idol, Silver Chalice, poison bolt | `items/dark_forest/` | `create_image_pro_flash` 32×32 |
| Forest gateway (two twisted trees grown into an arch, purple lantern): the entrance at the east end of the Grasslands | `props/dark_forest/forest_gateway.png` | `create_image_pro_flash` 192×192, cropped to 179×146 |
| Forest ambience (wind, owls, creaking branches) | `audio/sfx/pixellab/ambience/dark_forest_ambience.wav` | `create_sound_effect`, 20 s loop |

Reused: `tilesets/dark_forest/dark_forest_ground.png` (new `resources/tilesets/dark_forest_ground.tres`, same corner layout as
the grasslands set), the dark forest backgrounds, fog strip, glow mushrooms, checkpoint statue, coin, fang, rune stone, bow and arrow.
The level file is generated by `build_level.py` (Obsidian: Projects / The Forgotten Quest - Dark Forest / tools).

### Merchant gear (2026-12-12)

Six shop items for Merchant Orrin plus their effects and sounds. Icons use the existing icons as style anchors
(`steel_sword.png`, `wpn03_heavy_axe.png`, `boots_iron.png`, `armor_iron.png`). Effects were built in the PixelLab VFX
editor (saved in *My effects* as "FQ …") and converted from the exported grid sheet to horizontal strips (frames are
**not** square: pass the frame count to `OneShotEffect`).

| Asset | Path | How |
|---|---|---|
| Ember Blade, Frostbite Axe, Stormcaller, Windrunner Boots, Cloudstep Boots, Warden's Aegis | `items/shop/*.png` | `create_image_pro_flash` 32×32 |
| Burning (loop, 12×54×57), ignite burst (12×60×56) | `vfx/gear/burn_status.png`, `ignite_burst.png` | VFX parts `burn_status`; `fire_blast` + `cooling_sparks` |
| Frost hit (10×64×78), frozen status (loop, 12×36×43) | `vfx/gear/frost_hit.png`, `frozen_status.png` | `ice_shatter`; `freeze_status` |
| Storm zap (10×57×43) | `vfx/gear/storm_zap.png` | `zap_hit`, recoloured gold. The bolt between enemies is drawn in code |
| Cloudstep puff (12×53×45), Windrunner step (12×59×32) | `vfx/gear/cloudstep_puff.png`, `windrunner_step.png` | `landing_dust` + `twinkles`; `dust_kick` + `wind_gusts` |
| Aegis block (12×69×94), ready glints (loop, 24×47×25), recharge (12×59×66) | `vfx/gear/aegis_*.png` | `shield_break`; `orbit_motes`; `collect_pop` + `twinkles` |
| Weapon sounds | `audio/sfx/weapons/ember_blade/`, `frostbite_axe/`, `stormcaller/` (`swing.wav`, `hit.wav`) | `create_sound_effect` |
| Gear sounds | `audio/sfx/gear/`: `burn_tick` (+14 dB), `windrunner_gust` (-5 dB, fade), `cloudstep_jump`, `aegis_block`, `aegis_recharge` (-5 dB), `shop_buy` | `create_sound_effect`, levelled with ffmpeg |
