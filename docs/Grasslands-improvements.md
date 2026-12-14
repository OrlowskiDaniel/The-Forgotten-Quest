# Grasslands improvements - User Stories 10 and 13

## Improvements list

| Issue identified in source | Implementation | Verification |
|---|---|---|
| Tutorial not covered by its own safe zone | Added a safe zone overlapping the village boundary and an entry message | Test enemy behaviour |
| Only one campfire | Added tutorial and exit campfires with night lights | Test healing, save and respawn at each |
| Two fixed slimes and frequent spawns | Six fixed slimes; two meadow spawners limited to one each with 18-second intervals | Test combat balance and Hugo quest |
| Missing bedroom clue | Added Familiar Alarm Clock (ITM-06) and A Familiar Sound quest (10 XP) | Read sign, collect clock, check journal |
| Unclear combat and route instructions | Updated welcome, weapon, wild fields and forest signs | Read each sign |
| No dedicated recovery supplies at key transitions | Added two health potions before meadow and one before forest exit | Collect and use |
| Existing weapons and exit must remain usable | Preserved Hugo Iron Sword and Tobias Ember Staff quests and existing Dark Forest gateway | Complete both quests and cross gateway |

## Playtest checklist

- [ ] Start a new game; move, jump, pick up stick and attack.
- [ ] Read welcome sign; collect clock and verify quest completes.
- [ ] Verify tutorial safety, including at night.
- [ ] Activate three campfires; verify healing and respawn.
- [ ] Accept Hugo quest before combat; defeat five slimes and return for sword.
- [ ] Collect supplies and use a potion.
- [ ] Complete Tobias house quest and equip Ember Staff.
- [ ] Enter Dark Forest and verify spawn location.
- [ ] Time the main route (target about five minutes); record optional quests separately.
- [ ] Verify no compilation errors or blocked paths.

Static checks passed: modified resource paths, scene resource IDs, duplicate node names and destination spawn marker. Godot gameplay/build not run. Separate bedroom intro not implemented. Existing terrain and Dark Forest preserved.
