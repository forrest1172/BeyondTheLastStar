# Roadmap

## First crew build

Use [the friends run](FriendsRun.md) on Kestrel XVI before continuing Phase 3 survival. The production scene supersedes the older FourDeckTest and KestrelTest launch instructions below. Keep both as regression fixtures. Verify remote joins, class and equipment state, door and lift use, vents, Forge, Pip and blackout performance. Phase 3O now has a limited Command deck follow/hold prototype. Station dispatch, lift use and remote orders remain open.

Complete one measurable milestone at a time. Use placeholder geometry and defer speculative features and abstractions. Record decisions and open issues, verify compilation, run relevant tests and checkpoint each completed milestone locally.

| Stage | Exit check |
| --- | --- |
| 0. Project setup | MCP reaches the editor, the sample scene is clean, Unity compiles and a local checkpoint contains project sources and documentation. |
| 1A. Network foundation | Automated Windows loopback passed. Project owner confirmed local and Relay connections. |
| 1B. First-person controller | Two peers walk, sprint, jump and observe server-confirmed motion on the [training deck](NetworkTest.md). |
| 1C. Gravity transitions | Passed two-player Windows loopback. Both peers observed sideways acceleration, constant zero-gravity drift, ceiling and wall contact, and a return to the floor. |
| 1D. Moving frames | Passed Windows loopback on a translating, yawing turntable. Both peers confirmed boarding, steady riding, launch velocity, landing and walk-off. |
| 1E. Walkable ship | [Kestrel 07](VesselTest.md) passed two-player Windows loopback. Both observers confirmed both crew traversed the interior during scripted motion. |
| 1F. Flight | Passed Windows loopback. A remote pilot maneuvered while the host walked to cargo. The server rejected a competing seat request. |
| 1G. Spatial precision | Passed two-player origin shifts and a Play Mode 10,000 km snapshot round trip. Crew and camera retained their cabin positions. |
| 1H. Seeded system | Passed six EditMode tests and two-player Windows loopback. Different starting seeds converged on the host seed and matching moon coordinates. |
| 2. Cooperative flight | Walk while another player pilots, transition to EVA and return. Verify late join and rejection of invalid control requests. |
| 3. Survival expedition | Mine an asteroid, craft a repair and survive a ship event solo and with a crew. Reload without duplicating cargo or restoring depleted ore. |
| 4. Planetfall and horror | Land on seeded terrain, transition to planetary gravity, encounter a hostile creature and bring back an Origin Signal clue. |
| 5. Persistent campaign | Resume individual and crew progress across systems. Exercise disconnects, save migration and eight-player sessions. |
| 6. Dedicated authority | Run the same expedition on a headless server. Verify persistence and client recovery without a player host. |

Before expanding content, measure frame time, network traffic and save size on the expedition prototype. Use those results to set streaming and replication budgets.

## Current milestone list

The playable prototype runs through 3J. Kestrel completed the planet 2 to 3 round trip with a host, remote navigator and late joiner on seed 81421. The numbered stages above remain the long-term plan.

| Phase | Scope | Exit check |
| --- | --- | --- |
| 0-1H - Complete | Project setup, multiplayer, crew movement, gravity, moving frames, flight, floating origin and seeded astronomy | See the foundation checks above. |
| 2A-2D - Complete | Survey, extraction, four-deck layout, audio, repair drill, tethered EVA and navigation light | A moving crew can mine, repair and recover an EVA player with a late observer. |
| 3A-3B - Complete | Coolant seal fabrication and host mining checkpoints | Solo and co-op crews can restore cooling. Reload preserves cargo, depleted ore and seal state. |
| 3C - Complete | Ship power and Engineering HMI | Solo Play Mode verified lights, audio, gravity and manual recovery. Two Windows players confirmed load shedding, overload and restart. |
| 3D - Complete | Personal inventory and shared storage | Solo and two-player Windows runs verified storage and repair. The remote player dropped the seal for the host. Despawn and schema 1 reload return it to Processing. |
| 3E - Complete | Expanded seeded system and bridge navigation | Explore the system map, inspect planet and moon data, select a shared destination and see distance, bearing and estimated travel time. |
| 3F - Complete | Interplanetary travel | Fly from the starting planet to a second moving planet, brake into a safe approach and return. Both peers and a late joiner agree on destination and location. Crew can walk during transit. |
| 3G - Complete | First orbital discovery | Identify the seeded planet 3 asteroid field at close range, share its designation with the crew and return to A-01. |
| 3H - Complete | Seeded worlds and galactic chart | Inspect world types, see the galaxy and locate the current system. Rings and the galaxy are visual only. |
| 3I - Complete | Variable systems | Browse a seed-specific catalog, inspect star classes and multiple moons, and see rare ion veils and supernova remnants. |
| 3J - Complete | Planetary and lunar transfers | Plot and visit any planet or moon, brake automatically, and return to the home mining site. |

### Phase 3 crew operations

The host is Captain. The Esc roster supports session duties. Local host cycling and reset passed. Verify replication and read-only behavior with a second player and a late joiner.

### Proposed next work before Phase 4 | Ship survival

Defer planetfall while we deepen onboard operations. These are proposed drills, not implemented features. Keep station placement independent of the upcoming hull revision.

| Stage | Playable exit check |
| --- | --- |
| 3K | **Life support outage.** Trip power, watch the shared breathable air reserve fall on the battery-backed Engineering HMI, restore power and see production recover. A late joiner sees the same reserve and fault. |
| 3L | **Generator repair.** A damaged oxygen generator stays offline after a restart. Print a replacement part, carry it to the generator and install it with F. Check solo recovery with the printer offline and prevent duplicate repairs. |
| 3M | **Suit survival.** Switch to finite personal air during EVA or cabin depletion. Refill aboard from available ship supply. Verify warnings, crew rescue and solo recovery before enabling lethal consequences. |
| 3N | **EVA thrusters.** Use short aimed burns, coast and counterthrust with limited propellant. Keep the tether and winch usable when empty. Verify remote motion and recovery on a moving ship. |
| 3O | **One crew robot.** The captain orders a placeholder robot to a station, holds it and recalls it. Verify one deck under way, a blocked route, a non-captain request and a late joiner. No GreenText dependency. |

Start 3K with one server-owned reserve measured in crew-minutes. Only crew breathing cabin air consume it. A working generator supports eight and replenishes the reserve. Report production, demand and time to depletion during a deficit. Keep station faults on HMIs with visible warnings and a distinct alarm. Test one and eight occupants, empty and full limits, power cycling and late join. Tune capacity against the time a solo player needs to reach Engineering during a blackout.

Keep ventilation audio-only until there is a reason to model separate air zones. Revisit water feedstock, emergency bottles, leaks and pressure isolation after the first drills. Decide how reserves and faults persist before allowing save/reload to bypass survival costs.

Starting in 3C, show equipment warnings and rejected commands at the relevant station HMI. Migrate existing HUD warnings as each station is revised. Pair sound cues with visible indicators so faults can be located with audio muted. Emergency controls must remain discoverable during a blackout.

The [bridge navigation test](VesselTest.md) confirmed matching seed and destination for the host, navigator and late joiner. Each system has one star, four to seven planets and one to three moons per planet. N cycles local targets. Kestrel supports powered, fuel-free prototype travel among all generated planets and moons with automatic braking to 2.6 body radii above the surface. Surface descent and landing remain in Stage 4.

## First ore run

Phases 2A and 2B are playable in [VesselTest](VesselTest.md). For the first ore run, try a Relay session, swap seats and check whether the pilot can recover lock from the operator's callouts. Check keyboard and mouse use at the console and listen for both lock cues. FourDeckTest provides a separate larger layout for comparison.

The [brainstorming list](ToDo.md) keeps the full vision. The immediate question is whether piloting and working a station are both enjoyable. Use Kestrel 07 and the existing flight range for a short test. Give the crew a reason to talk before building a larger ship.

| Order | Playable change | Exit check |
| --- | --- | --- |
| 2A · Find and hold | Mark one nearby rock as a survey target. Give the pilot range and alignment cues. Give the prospector a local console that reports scan quality and the ore result. Add distinct acquisition and loss sounds. | A pair can find the target, hold a scan, recover after drifting off target and share a result. A solo pilot can brake, leave the seat and scan. Both peers see the same result. |
| 2B · Cut and bank | Let the pilot hold the approach while the operator balances extraction and heat. Bank ore in one cargo bin. Use clear visual warnings and matching audio. | Stop safely with partial ore or risk one more cut. Both players agree on remaining ore and cargo. Repeated requests cannot duplicate ore. |
| 2C · Hear the ship | Extend the sound system to material-based footsteps, machinery and directional alarms. Give one fault a local repair station. | A crewmate can find the fault by sound, and can also find it with audio muted. Remote footsteps play once per step. |
| 2D · Leave and return | Open the airlock for a tethered inspection. Test the proposed look-directed push-off, inertial handoff and re-entry. | A second player can leave and return while the pilot moves. Late joiners see correct positions. The server rejects unauthorized controls. |

### Phase 3D | Carried coolant seal

Use the [FourDeckTest repair route](VesselTest.md). In solo play, store and retrieve the seal before installation. In co-op, the remote operator fabricates and retrieves the part, then drops it for the host to finish the repair. Check duplicate requests, carrier despawn and schema 1 reload. The D03 printer now handles multiple designs and duplicate utility parts in the locker. Each pack has a nine-slot hotbar and 27 storage slots. Test splitting, swapping and dropping stacks on two peers.

### Phase 3C | Ship power

[Run the power drill](VesselTest.md) in Monitoring. Compare a reduced load with a main breaker trip. Check that faults are visible at the console and that restart works alone and with another crew member. The ship mockup and boarding event remain design explorations in [ToDo](ToDo.md).

### Phase 3A | First field repair

[Mine and fabricate a coolant seal](VesselTest.md) solo and with a crew. Check that installation restores cooling and neither duplicate requests nor spending cargo refill A-01. Use a fresh session to exercise the whole route.

### Phase 3B | Mining checkpoints

Save a banked haul in FourDeckTest, then load it as host and have another player join. Verify unchanged cargo, remaining ore and seal stage across repeated loads. Reject incompatible slots without overwriting them. This milestone covers mining only. Full campaign persistence remains in stage 5.

### Phase 2D walkthrough

Use the [airlock drill](VesselTest.md) to check handoff, winch return and crew visibility during flight. Repeat over Relay with a turning pilot. Check whether the inspection distance and push direction are easy to judge on the way to the navigation light. Verify that R permits another push and F repairs the offline light at the service rail and otherwise reels the player inside during EVA.

### Four-deck blockout

[FourDeckTest](VesselTest.md) is available for a layout trial alongside the original mining scene. The second blockout extends the main passage by 5 m and consolidates security. Check that the wider bays leave enough clearance for future equipment. Time the route from Bunks A to Gravity without sprinting or using a lift. Repeat with a second player approaching from the opposite direction. Record missed turns and places where crew obstruct each other before refining the layout or adding directional machinery audio.

### Audio collection for playtesting

The [Phase 2C drill](VesselTest.md) uses four mono WAV edits of project recordings. DeckStep and StairStep use single impacts from metal_footsteps and Metal_stairway_footsteps. DriveLoop and VentLoop use crossfaded sections of Low_motor_hum and ventilation. The project owner confirmed game use and repository storage. Original source links and credit details were not supplied. Verify any credit requirements before release.

The prototype generates its own lock and warning tones. Priority recordings are a seamless cutter loop with start and stop sounds, a cargo latch, a thermal trip and a quiet ventilation loop. Prefer 48 kHz WAV, mono for positioned sources. Keep source URL, author, license and required credit with each recording. Confirm game redistribution rights before importing. Compare warnings with the cutter running and repeat muted.

### Playtest after 2B

Aim for a ten-minute trip with two friends. Swap roles for a second run. Observe who waits, what information they call out, and whether they choose a second cut. Ask each player which decision they would change. Repeat solo. If the pilot simply waits, revise positioning or scanning before adding more jobs. If both roles are engaging, time a repair drill in the revised four-deck layout.

Later experiments can vary deposits and hazards by seed, then expand the available recipes. Revisit formal roles, AI substitutes, ship defence and three progression tracks after the basic trip works. These are proposals, not scheduled releases.

### Phase 3D follow-up | Deck access

Verify the [deck control route](VesselTest.md) on all four levels. The current blockout supports automatic, soft-locked and hard-locked entrances, temporary overrides, local lighting and ventilation audio. Plan walkie-talkie VOIP so isolated crew can call the bridge. Add a bridge HMI with remote door status and a server-validated timed override. Preserve airlock interlocks. Revisit solo lockout recovery and permanent panel positions with the next ship layout.

### Phase 3D follow-up | Crew print library

Verify the [D03 printer checks](VesselTest.md). Three authored STL designs cover starter, survey and EVA rewards. Later decisions include new sources of files, feedstock types, utility part functions and print duration.

### Phase 3D follow-up | Station CLI and lighting

Check [terminal input, blackout and window illumination](VesselTest.md) in FourDeckTest. Profile the additional downlights on target hardware when replacing the blockout. Recheck main shadow coverage and station sightlines with the new hull.

### Kestrel integration assessment

Keep FourDeckTest as the playable baseline. The imported prefab spans approximately 60 by 28 by 120 metres with the bow toward local -Z. Command, Ore, Systems and Flight have separate mesh groups. Door leaves and paired button names provide useful anchors. There are no authored Unity colliders or Light components.

1. Build a separate Command deck test with simplified static collision. In a temporary Play Mode instance the motor settled at local (0, 1.14, -35). A radius 0.45 capsule swept from (-6.3, 0.6, -18) toward -Z for 3 m hit Command_Bow between D01 leaves. Inspect the roof lock geometry before deciding what should open. Verify a traversable interior doorway with the motor.
2. Bind one interior door, both buttons, a deck HMI and one bank of lights. Verify server reach, automatic and locked states, blackout, flicker, window shadows and panel occlusion on two peers.
3. Map remaining decks, lift, spawns, seats, service points and EVA anchors. Replace fixed station coordinates and six-slot deck assumptions before switching the baseline. Preserve independent airlock safety.

#### First playable Kestrel route

KestrelTest covers Command spawn through automatic D02 to piloting and survey with overhead lights and a selectable flashlight. All 34 interior doors are bound. The moving lift serves four decks with synchronized gates and passenger movement. Deck switches control lights and surface emission. FourDeckTest remains the gameplay baseline.

Next verify remote door and lift behavior under latency, check mid-trip joins and refine collision around individual machines. Navigation, power, printing, locker access and pump repair are connected. Two local players verified the mined-ore seal repair, D22 regulator drill, overload recovery and lift travel. Check these scenarios over Relay with a crew. D01 now supports roof EVA and beacon repair. Keep D32 sealed for docking. Check simultaneous crew returns and visual clearance around rooftop equipment.
