# Beyond the Last Star

## Crew playtest

Launch Kestrel XVI. See [FriendsRun](FriendsRun.md) for controls and the first cooperative route. Each player gets Beacon, Sable and Vesper. Nonlethal shield damage provides feedback for training while the broader combat direction remains open. Uniform selection provides passive bonuses and does not transfer captain permissions. The host retains Pip control. F selects a nearby vent when in reach. Vent routes connect a port to a reachable neighbor. The crew can reverse along the route.

A first-person survival RPG for one to eight explorers. The crew lives aboard a pilotable ship and follows the Origin Signal across a persistent, procedurally generated galaxy.

## An expedition

1. Compare signal leads with fuel, supplies and the condition of the ship. Choose a destination in a seeded solar system.
2. Pilot while crewmates walk the interior, prepare equipment or respond to ship events. A solo explorer must be able to perform essential jobs in sequence.
3. Leave artificial gravity for zero-gravity EVA to mine an asteroid, or descend to explore generated terrain under planetary gravity.
4. Decide how long to stay. A failing ship system, an unexpected transmission or a hostile creature can force a choice between salvage and a safe return.
5. Craft from recovered materials, repair the ship and interpret evidence. Carry the consequences and the next lead into the following session.

## What belongs to whom

Track three kinds of progression. Character skills, equipment, abilities and reputation belong to the individual. Engines, reactors, cargo capacity, weapons and rooms belong to the vessel. Discoveries, story milestones, faction relationships and routes belong to the crew. Keep ship upgrades distinct from crew knowledge when changing ships. Rules for transferring items and reputation between crews remain open.

Planned interior expansion for Kestrel 07 includes a medbay for treatment, an antigravity generator for the ship's gravity system, a kitchen for preparation and a galley for shared meals. Layout and interactions remain open.

The crew shares stores and evidence about the Origin Signal. Joining an established crew should make its current objective understandable.

## Atmosphere

A ship can keep moving while its gravity fails. Future generator damage or power loss can weaken, redirect or disable artificial gravity. Crew retain momentum through transitions. Magnetic boots, grab handles and EVA thrusters are future traversal options.

Future traversal experiment: let a drifting player push off a surface within reach, aiming with the first-person view. Decide how surface angle limits the impulse and how to communicate reach. Keep unassisted drift free of continuous propulsion.

Build dread through isolation and inconsistencies the crew can investigate. For example, a distress call might repeat the crew's own recent conversation. Give players a chance to recognize danger and retreat. Keep the source of the Signal unresolved during early prototypes.

## Station feedback and crew responsibilities

From Phase 3C onward, the responsible console shows equipment errors, warnings and corrective actions. For example, Engineering shows which loads lost power and what can be restored. Reserve the personal HUD for suit status and immediate actions. Use equipment lights alongside audible alarms so crew can locate a problem with sound muted.

F is the primary interaction key. Nearby pickups take priority over stations. At the helm, F returns to the aisle and Q/E control roll. Each crew member has nine general hotbar slots and 27 storage slots. Use 1 through 9 or scroll through all slots including empty ones. Matching prints stack. Tab releases the cursor. Click a stack then a destination to move, merge or swap. Right-click an empty or matching destination to place one. Tab or Escape closes the pack. Selecting another slot switches off the lamp. Use the printer (Kestrel D02 or FourDeckTest D03) to choose a crew file, print into the pack or access the locker. G places one selected item on deck for anyone nearby to collect with F. The bridge navigation station lets the crew compare planets and moons and publish one destination. On Kestrel the pilot engages the plotted route with J at the helm. The drive can reach any other planet or moon in the current system. Bring everyone aboard, release the survey station and power machinery before launch. No fuel is spent in the prototype. Crew can leave their seats and walk during transit. Automatic braking continues even if the pilot leaves or power trips. The airlock and course stay locked until arrival.

## Power loss aboard the ship

Monitoring on Deck 4 provides local control over lighting, machinery and gravity. The crew can run at reduced output by shedding a load first. Demand above available supply causes a blackout. The battery-backed console retains the restart control and shows a countdown. A twenty-second safety restart prevents a stranded solo player. Hull motion, helm control and the EVA winch remain available. Power loss is a player-triggered drill in this prototype.

## First survey aboard Kestrel 07

The pilot holds position on asteroid A-01 while a prospector at the right bridge chair watches signal quality and calls out corrections. Losing lock pauses the scan. Regaining it preserves the crew's work. A solo player can stop the ship and switch chairs. Anyone can operate an available station.

The prototype HMI opens as a local screen overlay at the chair. Buttons and short typed commands perform the same tasks. The crew shares a mineral identification. After identification the operator can cut continuously, banking small loads safely or holding out for another unit. The pilot sees the same heat and cargo totals and can call for a stop. A thermal trip releases unsecured ore back to the rock. This costs time while preserving the ability to finish the deposit.

## Four-deck layout trial

The crew enters on Command facing the bridge. The forward hull tapers to the bridge. The wider midsection accommodates the craft bays and the twin drive housings project aft. Security combines the watch desk, CCTV wall and weapons closet behind one entrance. An aft stairwell connects Habitation, Operations and Engineering. Each landing identifies the deck and direction of travel. The lift is offline for the first emergency route trial. Room labels indicate intended functions. The working helm and survey station remain on Command.

## Hear the ship

A warning from the gravity regulator gives the crew a reason to leave the bridge. Follow the alarm or use deck, room, range and panel cues to find the local reset. The first drill leaves gravity intact so we can evaluate navigation and communication independently of movement changes.

## Tethered inspection

The Operations airlock takes a crewmate to a fixed handhold. Aim away from the ship to choose a single push, then coast while looking around. The suit has no continuous thrust. A short tether and powered return let a solo player recover even if the ship turns. The first exterior job is restoring the starboard navigation light. Blue guides lead to its service rail. The suit grips the rail or hull on contact. Each grip permits one new push. A loaded tether damps swinging. Rewind to the launch rail to try another approach without cycling the hatch.

## First field repair

Banking the first two units of ore in FourDeckTest reveals a leaking cutter coolant pump. The crew can keep cutting with slower cooldowns or spend two ore of the surveyed type on a replacement seal. Processing fabricates it and Engineering fits it. Only the carrier can fit the part. The pump fails once per fresh expedition. A host can checkpoint banked mining progress and the current repair stage to resume on the same seed.

## Hydraulic doors

Room entrances default to active proximity operation. Cyan buttons indicate automatic mode, amber indicates a soft lock requiring F and red indicates hard lock. Both sides have a button. A door stays clear while a crew member crosses. A hard lock blocks both local buttons. A crewmate at the aft console can pulse the door open for six seconds or change its mode. A solo player can become isolated by entering a hard-locked room during a temporary override. Switch the room back to Active before entering alone. Main power loss opens all interior doors except the airlock. Once power returns, the previous access modes resume.

Each deck has independent lighting and ventilation fan controls near the aft stairs. Main power still comes from Engineering. Ventilation currently affects sound only. Atmosphere and pressure simulation are deferred.

## Crew print library

The Processing machine prints one design at a time using banked raw ore. The operator selects a .stl on the station screen. The coolant seal comes with the ship. Scanning A-01 recovers a sample capsule file, and servicing the exterior navigation light recovers a beacon mount. A find by any crew member belongs to the shared expedition library. The ship reserves two ore for the first pump repair. Utility prints currently support carrying, storage and exchange. Their eventual functions remain open.

## Console and lighting feedback

Every interactive HMI accepts typed commands. F opens a station, Enter executes, help lists local actions and Escape leaves. Deck lighting and ventilation and the main lighting switch are command-only controls. Emergency restart and door override remain visible. During a main breaker trip the ceiling strips briefly flicker out. Dark corridors retain door indicators and signage. Sunlit windows can illuminate the bridge independently of ship power.

## Bridge navigation

The navigator can inspect the system map and compare direct travel times. The gold ring marks local focus and the green route leads to the crew destination. The star provides a reference. Planets and moons are valid destinations. Plotting gives the pilot a shared bearing while leaving manual flight under their control.

### Personal lighting

Select the flashlight (initially slot 1) and left-click aboard ship or during EVA to toggle your flashlight. Aim with mouse look. It works during grid failure. The prototype has no battery cost. Close station menus before toggling.

### Crew appearance

Other players see Crew07 in uniform aboard ship and suited during EVA. The first-person view remains unobstructed. The Kestrel Command prototype supports flight and survey. Approach the forward left seat and press F to pilot or the right seat to operate survey. D02 opens automatically by default. In soft lock use F at either jamb button. In hard lock use Override from either D01 deck console. The corridor console is on the wall immediately left of D02. Turn away from the bridge, pass through the Forum and take the port exit to the lift. Press F facing the lift landing to call the car. Walk fully inside and press F again to select Command, Ore, Systems or Flight. Keep the doorway clear. Door numbers in the CLI are the row numbers across all pages of the selected deck. Use the port bridge table to plot a course. On D02 Ore, follow the forward cross passage to D17 Workshop for the printer and locker. D03 Systems has power inside D21 Reactor and a coolant panel on the right wall behind the landing controls. From Command spawn, approach the bridge door, turn right before entering and follow the passage back to D01. Press F to cycle to the roof. Aim along the blue rail and press Space to push toward the red beacon. F restores it and unlocks beacon_mount.stl. R reels you to the rail. F away from the damaged beacon returns you inside. For a regulator warning, take the lift to D03 Systems. Walk aft past the coolant panel to the cross passage, then head starboard to D22 Gravity. Use F at the reset panel beside the door.

## Orbital exploration

Inspect planet 3 on the bridge and use `scan` in the navigation terminal. After the automatic transfer, select planet 3 with N if needed. Follow the cluster bearing with manual thrust. Inside 150 m the crew learns its designation and fragment count for the session. X brakes. This first field is for reconnaissance. A-01 at planet 2 remains the mining target.

## World variety and galactic chart

Use Show galaxy on the navigation display or type `galaxy`. The green ring marks the crew's system. Use `system` or select a catalog entry to return to local orbits. This chart provides orientation only.

The first four planets comprise one rocky world, one global ocean, one mixed land and water world and one gas giant. Home is the giant and may have rings. Up to three outer planets can join them. Each planet has one to three moons and home has at least two. Inspect the star with `inspect 0` to see its spectral class, temperature, planet and moon counts and any rare sky phenomena. Use the page button below the catalog to cycle through all entries. Moon surfaces range from exposed rock to fractured ice. Select a catalog row or use `inspect` with its numeric ID and then `plot`. The star is reference only. The ship brakes at 3.6 body radii from the centre and follows the moving target. A-01 remains at planet 2 and the asteroid field at planet 3. Other stops currently support orbital sightseeing and local readings. Planetfall, mining ring particles and interstellar routes remain outside this milestone.

### Kestrel cabin controls

D03 Systems houses the power console inside D21 Reactor. The printer and locker are inside D17 Workshop on D02 Ore. Press F in front of either screen. During gravity loss use nearby surfaces to pull with WASD, push in the direction of view with Space or grip with X. Release to drift. The suit tether controls remain specific to EVA.

### Crew assignments

Press Esc aboard ship to see the roster. The host is Captain and can select a crew member repeatedly to cycle Unassigned, Pilot, Engineer, Navigator, Miner, Medic and Security. Every crew member can perform EVA regardless of duty. Captain authority is separate from duty. Multiple players can share a duty. Duties confer no stat bonuses or station restrictions and reset on a fresh connection.

Plan one shipboard helper for Phase 3. Give the captain simple Go to station, Hold and Recall orders. Show the crew its current task and any obstruction. Leave scripting and inventory handling for later.
