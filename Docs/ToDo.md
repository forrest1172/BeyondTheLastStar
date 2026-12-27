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
