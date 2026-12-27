# To do 
## Planned features and brainstorming

Keep adding rough ideas here. The [roadmap](Roadmap.md) holds milestone checks, [game design](GameDesign.md) describes the player experience, and [architecture](Architecture.md) records engineering decisions.

### Event idea | Alien boarding

An alien boards during an ordinary task and tries to split the crew. Test a single separation before committing to a wider horror loop. Could a false fault call draw one player to Engineering while another loses contact at the bridge? Give both players clues and a way to regroup. How should a solo player recognize the trap?

Keep the layout provisional until the next ship mockup. Repeated room shapes make orientation difficult. Explore distinctive equipment, sightlines, light and sound for each compartment. The core loop is still open.

### Proposed first playtest

Can two friends finish a mining run, swap jobs and want to go again? Start on Kestrel 07 with one deposit and two stations. One player lines up the ship. The other watches the cutter and calls out when to adjust or stop. The crew chooses whether to bank the ore or risk another cut. A solo player must be able to hold position and use both stations in sequence.

### Decisions to revisit after the playtest

- **Ship size.** The notes below mention four to six decks and a three-level elevator. Try a four-deck blockout with stairs and a lift reaching every deck. Time the trip from bunks to an emergency station with the lift offline.
- **Crew size.** Test whether two AI berths are extra seats or replacements for absent players. Keep the human limit at eight. Decide whether the captain's cabin counts toward the ten bunks.
- **Command votes.** Decide how a solo player or two friends can change roles when one of the three command posts is vacant. Try informal jobs before enforcing permissions.
- **Progression.** Keep personal skills, ship upgrades and shared crew discoveries separate. Decide what travels with a character who joins another ship.

### Proposed mining ship layout

| Deck | Spaces | Question for a walkthrough |
| --- | --- | --- |
| 1 · Command | Bridge, captain's quarters, security, CCTV and locked weapons storage | Can someone respond to a bridge incident without crossing the entire ship? |
| 2 · Habitation | Bunks, medbay, kitchen, adjoining galley and meeting space | Can an injured crewmate reach treatment by stairs? |
| 3 · Operations | Mining craft bay beside ore processing, storage, airlock and atmospheric landing craft bay | Can ore move from craft to storage without passing through living quarters? |
| 4 · Engineering | Monitoring, engine room, reactor, gravity generator, water and oxygen production, future shield generator | Can the crew reach local controls after losing power? |

The layout is a discussion draft. Preserve the original priority list and feature notes below as the design evolves.

### Priority
1. Game loop-needs to be fun with friends.
2. sound fxs and general audio system for footsteps and materials.
3. basic mining ship layout and rooms. 4-6 levels tall. Bridge, engineering room monitoring, storage, airlock, crew bunks(10 (up to 8 real players and 2 ai crewmates) and a captains quarters), medbay,
kitchen connected to galley/meeting area, gravity gen, power reactor, engine room, water maker, oxygen gen, elevator for all three levels and a stair access, mining sub-ship with its own bay next to
it is a ore processing room, security room with a sealed weapons closet and a ship wide CCTV system, and a landing craft sub ship and bay that can survive atmospheres and visit planets.
5. continue making the procedural solar system adding more variables.
6. add crew roles: pilot, engineer, captain, security, prospector, medic, crewmate(generalist/no role). captain can remove/assign roles in a diplomatic way having to vote with the top three in command.(Captain>Pilot>Security)
7. Weapons(pneumatic, conventional, electromagnetic, other?) different ammo types like
8. There would be three independent character progression systems:
- Character progression: Skills, equipment, abilities and reputation.
- Ship progression: Engines, reactors, cargo holds, weapons and additional rooms.
- Crew progression: Galactic discoveries, story milestones, faction relationships and unlocked travel routes.
8. Asteroid mining and gas giant skimming for resources. 
### Feature ideas
- console computer stations (HMIs) placed around important parts of the ship that can have direct control over the immediate or local area. i.e gravity generator, engines, 02 generater controls, advanced door controls and
other subsystems of the ship. logins with higher privilege access like the captain could give expanded control to the whole ship from any console on the ship. the console should work like a even simpler unix cli commands.
- ai crew mates that fill empty roles.
- ship defense system. rapid fire gatling style guns around the ship that shoots missiles and other hazards to the ship
- plasma shield that can protect certain parts of the ship at once but has to be regened to get back to strength and can be controlled- full frontal or starboard, port, and rear. shield gen room. 

## Kestrel passage review

Mark dead-end openings during a walkthrough. Consider removable vent grilles with matching collision so future maintenance or boarding routes can reuse them. Keep the Blender source, export axes, scale, mesh names and door anchors stable across revisions.

## TODE and GreenText

Backlog proposal for programmable ship HMIs. **TODE** stands for **Totally Original Development Environment**. Open it from the station CLI with `tode`. Write **GreenText** scripts in `.gt` files. Reading a program should feel like reading a story that happens to execute. Choose keywords people would actually type in a greentext post.

### Language rules

- Every source line starts with `>`. TODE can insert it automatically. Indent after the marker.
- `be` declares a variable. `set` changes its value.
- `while` repeats a block and `if` runs a block conditionally.
- `cooked` and `end` both close the innermost block.
- `say` prints to the station log.

Proposed first script, `bad_vibes.gt`. Start with the deck lights on. Change `pause` to adjust the interval in seconds.

```gt
>be pause 1
>be flashes 3
>while flashes > 0
>  lights off
>  wait pause
>  lights on
>  wait pause
>  set flashes flashes - 1
>cooked
>say "act normal"
```

Later example, `night_shift.gt`. The sensor names and machine commands are proposed vocabulary. Each machine action waits for completion or reports why it stopped.

```gt
>while ore > 0
>  if storage_full
>    say "nowhere to put this"
>    stop
>  end
>  process ore
>  store output
>cooked
```

### First playable milestone

- [ ] Open TODE at one deck HMI. Edit, check, run and stop a short script. Keep drafts in memory for the first test. Show line numbers, the current line, errors and a bounded output log.
- [ ] Support the core grammar, numeric comparisons, subtraction, `wait` and local `lights on/off`. Reject invalid programs before changing ship state.
- [ ] Run `bad_vibes.gt` once on the server. The author can walk away. A second player can inspect and stop it at the same station. Confirm three cycles on both peers, correct current state for a late joiner and no extra toggles from joining.
- [ ] Test malformed blocks, an infinite loop without a wait, simultaneous starts, manual override and power loss. Manual control cancels the script and wins. A stopped script must never override a later crew command.

### Implementation notes from the existing project

- `ConsoleLayout.Type` lowercases input, caps it at 40 characters and excludes the source marker. Keep the quick CLI intact. Route keyboard focus through `SessionMenu` to a separate multiline editor that preserves strings and punctuation. Survey has its own parser.
- Build a small C# line parser and interpreter with no Unity dependencies. Match block boundaries when checking the source. Resume at the next instruction after a wait on the shared simulation clock. Test the grammar and timing with a simulated clock.
- Validate script submission on the server at the physical HMI. Bind a running job to that station and deck. `CrewPlayer.DeckRpc` and `DeckSystems.Command` currently check the player's position and expected settings. Preserve manual checks. Share the underlying device rules with a narrowly scoped station action that checks permission and power on every write. Read current state before toggling so `lights on` is safe to repeat.
- Allow only explicit game commands. Bound source size, nesting, variables, instructions per tick, output and device writes. Start with one job per station. Yield on waits and stop runaway scripts with a line error. No arbitrary C#, file access, network calls or direct scene access.
- Replicate visible device state and job status. Keep execution on the server. Decide later whether saved scripts belong to a station, player or ship and who can edit another crew member's work.

### Follow-up gameplay ideas

- [ ] Crew pranks and sabotage. Trigger a timed room lockdown when someone enters. Show the active job and provide a physical or bridge override. Preserve emergency releases, power-loss rules and airlock interlocks.
- [ ] Automated ore processing and storage. Check available ore, machinery power and locker capacity. Test interruptions so ore and items cannot duplicate or disappear.
- [ ] Phase 3O robot. Accept captain orders and demonstrate ship-local pathfinding before scripting.
- [ ] Later programmable robot crew assistant. Start with a simple fetch-and-store job using the same language. Give the robot limited permissions, a visible task and a recall command. Handle blocked paths and full lockers.
