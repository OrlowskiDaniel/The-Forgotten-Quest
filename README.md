# The Forgotten Quest

2D side-scrolling pixel-art action-adventure with light RPG elements.
Exam project for **Agile Game Production** by Daniel Orlowski & Mikolaj Danicki.

| | |
|---|---|
| Engine | **Godot 4.5.1 .NET** (C#), both devs on the exact same version |
| Runtime | .NET SDK 8 or newer |
| Platform | Windows PC, keyboard + mouse |
| Resolution | 640 × 360 viewport, integer-scaled (1280 × 720 window) |
| Renderer | Compatibility |

## Getting started

1. Install **Godot 4.5.1 .NET** ("Godot Engine - .NET" download, not the standard build) and the **.NET 8 SDK** or newer.
2. Clone the repo:
   ```bash
   git clone https://github.com/OrlowskiDaniel/The-Forgotten-Quest.git
   ```
3. Open Godot → **Import** → select `project.godot`.
4. Press **Build** (hammer icon, `Alt+B`) once, then **F5** to run.
5. Set your IDE in *Editor → Editor Settings → Dotnet → Editor → External Editor* (Rider or VS Code).

## Project layout

```text
assets/      raw imported files only (png, ogg, wav, ttf, gdshader)
resources/   .tres game data (weapons, enemies, quests, dialogue, tilesets)
scenes/      .tscn + their own .cs script side by side
scripts/     C# not tied to one scene: autoloads, state machine, data classes, utils
docs/        CREDITS.md (asset licences), build notes
builds/      exported game (git-ignored)
```

Full explanation per folder lives in the design docs (Obsidian vault, `04 - Folder Structure`).

## What is already set up

- **Pixel-art settings:** nearest filtering, pixel snapping, viewport stretch, integer scale.
- **Input map:** `move_left`, `move_right`, `jump`, `attack`, `use` (right mouse / K), `dash` (Shift / L), `interact`, `inventory` (Tab / I), `quest_log` (Q), `pause`, `weapon_1`–`weapon_9`, `weapon_next`, `weapon_prev` (+ E on `ui_accept`). Names in `scripts/utils/InputActions.cs`.
- **Collision layers:** `world`, `player`, `enemies`, `player_hitbox`, `enemy_hitbox`, `player_hurtbox`, `enemy_hurtbox`, `interactables`. Bits in `scripts/utils/CollisionLayers.cs`.
- **Autoloads:** `EventBus`, `GameState`, `QuestManager`, `AudioManager`, `SceneManager`, `DayNight` (access via `X.Instance`).
- **Audio buses:** `Master` → `Music`, `SFX`.
- **Components** (`scenes/components/`): `HealthComponent`, `Hitbox`, `Hurtbox`, `Interactable`. All are `[GlobalClass]`, so they appear in *Add Node*.
- **State machine** (`scripts/state_machine/`): `StateMachine` + `State` base class.
- **Data resources** (`scripts/data/`): `WeaponData`, `EnemyData`, `QuestData`, `DialogueData`. Create them via *New Resource…*.
- **Main scene** `scenes/main/main.tscn`: `LevelContainer` + `UI`. Set `Main.FirstLevel` to load a level on start.

## What is playable

**Main menu** (Continue, New Game, Options, Controls, Quit) → **Grasslands**: wake-up monologue, tutorial signs, wooden stick pickup,
the Mysterious Guide (gives the main quest *Rescue the Princess*), Blacksmith Bram, Sister Mira, a locked cottage,
well/mailbox clues, stepping platforms, a campfire checkpoint, then the chapel, the lantern-lit village square with the inn (safe at night), the wild fields and old Tobias' abandoned house (walk inside), and the path into the Dark Forest at the end. Four side quests: Farmer Hugo (slimes → Iron Sword), Widow Elsa (necklace → Heavy Axe), Peddler Finn (satchel → backpack), Old Tobias (clear the house → Ember Staff).

**Dark Forest** (second biome, `scenes/levels/dark_forest/dark_forest.tscn`, 7296 px): Forest Entrance → Forgotten Path (ravine with falling platforms, archer ledge, barricade, a chest hidden behind a tree) → Abandoned Camp (Ranger Ida, campfire) → Spider Cavern (pitch dark, torches, a secret pocket behind a cracked wall you dash through, Hunter Bran) → Ancient Ruins (rune vault + locked key vault, high rune on a moving platform) → Cursed Swamp (poison pools, moving and falling platforms) → Boss Arena (the **Forest Guardian**, 3 phases) → castle gate with Merchant Orrin. New enemies: Dark Slime, Forest Spider (leaps, poisons), Shadow Wolf, Corrupted Archer (shoots), Corrupted Treant; all stronger at night. Five side quests: The Missing Hunter (→ Hunter's Bow), Into the Web (→ Shadow Dagger), The Forgotten Ruins (→ rune vault), A Light in the Darkness (→ Poison Staff), The Corrupted Guardian (boss → Guardian Blade).

**Merchant gear & extra quests**: Merchant Orrin also sells six special pieces for Gold Coins: **Ember Blade** (40, sets enemies on fire), **Frostbite Axe** (45, chills enemies to 40 % speed), **Stormcaller** (55, lightning jumps to two nearby enemies), **Windrunner Boots** (30, +30 % run speed), **Cloudstep Boots** (35, double jump) and **Warden's Aegis** (60, blocks the first hit, then recharges for 20 s). Three more side quests: Bad for Business (Orrin: 5 Shadow Wolves → 25 coins), Light for the Sick (Sister Mira: 5 Glow Mushrooms → 3 Health Potions), Corrupted Heartwood (Bram: 2 Corrupted Treants → 20 coins).

| Piece | Where |
|---|---|
| Menus | `scenes/ui/menus/` (main, options, controls with key rebinding), `scenes/ui/pause_menu/` |
| Save game / Continue | `scripts/autoload/SaveManager.cs` → `user://savegame.json`. Autosaves every 60 s, on level change, checkpoint, sleeping, quest completion, returning to the menu and closing the window. Items and quests are saved by resource path |
| Settings (volume, fullscreen, keys) | `scripts/autoload/Settings.cs` → saved to `user://settings.cfg` |
| Player + states | `scenes/actors/player/` (Idle, Run, Jump, Fall, Attack, Dash, Hurt, Dead; coyote time, jump buffer, variable jump, 3-hit sword combo, air attack). 64 px PixelLab hero, 15 animations |
| Held items | `scenes/actors/player/visuals/`: `HeldItem` draws the selected weapon/tool in the fist from `resources/player/hand_poses.json`; `ArmorLayers` draws worn armour |
| Inventory / hotbar | `scripts/inventory/` (36 slots, 9 on the hotbar, keys 1–9 / mouse wheel) + `scenes/ui/hotbar/`. Items are `.tres` in `resources/weapons`, `tools`, `armor`; generic pickup `scenes/objects/pickup/item_pickup.tscn` |
| NPCs | `scenes/actors/npcs/` (`Npc.cs`: first dialogue + repeat dialogue, counts for Talk quests) |
| Dialogue | `scenes/ui/dialogue_box/` + `resources/dialogue/*.tres`. `{jump}`, `{interact}`… in a line become the player's bound key |
| Signs / doors / clues | `scenes/objects/dialogue_trigger/DialogueTrigger.cs` (an `Interactable` with a `DialogueData`) |
| Level | `scenes/levels/grasslands/grasslands.tscn` (`Level.cs`: music, camera bounds, intro dialogue, day/night tint, placed chests). Paint ground with the **Grass Ground** terrain in the TileMap panel |
| Tools | Hold **right mouse** with a tool: `PlayerToolUse` loops the chop swing (speed from `ToolData.UseSpeed`). Woodcutter's Axe: `resources/tools/axe_wood.tres` |
| Trees | `scenes/objects/tree/` (`ChoppableTree`): chop with an axe, drops planks (apple trees also apples), leaves a stump, grows back next morning |
| Pickups | `scenes/objects/pickup/Pickup.cs`: stackable materials (bars, planks, hides, food) are taken by walking over them; weapons, tools, armour and quest items need **interact** (E). Override with `Pickup.Mode` |
| Items | `resources/items/`: planks, apple (`ConsumableData`: right mouse eats, heals 3), chest (`PlaceableData`: right mouse places it) |
| Chests | `scenes/objects/chest/`: 27 slots, contents saved in `GameState.Chests`, can be picked up again when empty. With a chest open, **right click** moves a whole stack between chest and inventory |
| Inventory screen | `scenes/ui/inventory/` (Tab / I): Minecraft-style click / right-click / shift-click, armour slots, stats, drop by clicking outside |
| Quest journal | `scenes/ui/quest_log/` (Q): active + completed quests, objective progress, rewards |
| HUD | `scenes/ui/hud/`: health bar + XP bar (`StatBar`), level, day counter, tracked quest progress |
| Levelling | `GameState.AddXp`: XP from quests and felled trees; each level +2 max health, every 3 levels +1 damage |
| Day / night | `scripts/autoload/DayNight.cs` (10 min per day). `NightLight` lamps glow at night; `EnemySpawner` spawns 2.5× as often at night |
| Enemies | `scenes/actors/enemies/` – generic `Enemy.cs` (patrol / chase / attack / hurt / death, drops loot, never enters a `SafeZone`) + `slime`, `dograt`, `mushroom` scenes; stats in `resources/enemies/*.tres`. `EnemySpawner` places them, `Persistent` enemies stay dead |
| Side quests | `resources/quests/sq_*.tres` + `resources/dialogue/<npc>_offer/active/turnin/done.tres`. An `Npc` with a `Quest` shows a ! / ? marker; quests with a `TurnInNpc` are handed in by talking to that NPC |
| Armour crafting | Bram's Forge: 12 armour recipes (leather set from dog-rat hide, bark/planked armour, iron set from iron ingots found in Tobias' house). Recipes in `resources/recipes/`, armour in `resources/armor/` |
| NPC services | `Npc.OffersHealing` (Sister Mira: Talk / Ask for healing / Leave) and `Npc.OffersCrafting` + `Recipes` (Blacksmith Bram → `scenes/ui/crafting/`, recipes in `resources/recipes/`) via `scenes/ui/choice_menu/` |
| Ranged weapon | `StaffData` (`resources/weapons/fire_staff.tres`): attacking casts one spell towards the **mouse cursor**; the bolt arcs down (`ProjectileGravity`). `scenes/weapons/projectile/Projectile.cs`; the dotted aim line (`scenes/actors/player/visuals/AimGuide.cs`) is off unless the staff sets `ShowAimGuide`. Hurtboxes with `IgnoresProjectiles` (trees) let bolts fly through |
| Backpack | Only the 9 hotbar slots work until the story flag `has_backpack` is set (Finn's quest); nothing is drawn on the character |
| Doors / rest | `scenes/objects/door/LevelDoor.cs` (level change, can require a quest), `scenes/objects/rest_spot/RestSpot.cs` (inn: sleep until morning at night), `scenes/objects/safe_zone/` |
| Music | `scenes/levels/music/MusicDirector.cs`: random day playlist, night track, fight track (`MusicDirector.ReportCombatIfAny()`), `MusicZone` areas (house, campfire) |
| Dark Forest objects | `scenes/objects/`: `dark_zone` (limited visibility), `light_switch` (torches / spirit lanterns, `Activate` quests), `poison_water` (shader, damage + poison), `platforms` (moving / falling), `breakable` (barricades, dash-only cracked walls), `fade_foliage` (hidden spots behind trees), `loot_chest`, `locked_gate` (key or story flag) |
| Boss | `scenes/actors/boss/forest_guardian/`: `ForestGuardian` (branch sweep, root spikes, summons, armoured phase 3 with a weak spot), `BossArena` (thorn walls, health bar, boss music) |
| Merchant | `Npc.OffersShop` (buy with Gold Coins: shop recipes in `resources/recipes/shop/`) and `Npc.OffersSelling` (sells every item with a `SellValue`) |
| Elemental weapons | `WeaponData.Element` (Fire / Frost / Lightning) + `ElementPower`, `ElementDuration`, `ChainCount/Range`, hit and status strips. Applied in `Player.Gear.cs` on a landed hit; `Enemy.ApplyBurn / ApplyFreeze / TakeElementDamage` |
| Special armour | `ArmorData.MoveSpeedMultiplier`, `ExtraJumps`, `BlockCooldown` (summed by `PlayerEquipment`). `Player.Gear.cs`: wind steps + afterimages, air jump (`TryAirJump` from Jump / Fall), ward via `Hurtbox.BlockHit` |
| Poison | `Player.ApplyPoison` / `CurePoison`; Antidote (`ConsumableData.CuresPoison`); enemies, arrows and the Poison Staff can poison |

## Conventions

- Folders & files `snake_case` (`dark_forest.tscn`). **C# files `PascalCase` and equal to the class name** (`HealthComponent.cs`).
- Every class that extends a Godot type is `partial`. Rebuild after adding `[Export]` / `[Signal]` / new classes.
- No magic numbers: use `[Export]` or a resource field. Starting values come from the balance sheet.
- Private fields `_camelCase`, everything public `PascalCase`.

## Git workflow

- `main` must always open and run. Work on `feature/<name>` or `fix/<name>` branches, one Trello card = one branch.
- Open a Pull Request; the other dev **runs the game** before approving.
- **One person per scene file at a time.** Announce changes to `project.godot` and commit them on their own.
- Don't hand-merge `.tscn` files: keep one side (`git checkout --ours/--theirs`) and redo the smaller change.
- Always commit the `.uid` and `.import` files that belong to new files.
- Tag each sprint review: `git tag sprint-1`, `sprint-2`, …
- Log every asset in `docs/CREDITS.md` the moment you add it.

## Building the .exe

*Project → Export → Windows Desktop* → export to `builds/windows/TheForgottenQuest.exe`.
A .NET export produces the `.exe` **plus** a `data_…` folder: zip the whole folder, and test it on a PC without Godot.
