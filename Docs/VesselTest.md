# Phase 2B | Kestrel 07

Before hosting, click **Host seed**, erase the default with Backspace and type up to nine digits. A blank field uses 7307. Clients automatically use the host's seed. Restart with the same number to repeat the initial arrangement. Press **N** while walking or piloting to cycle targets. The bottom line shows distance to centre in kilometres, azimuth (positive right) and elevation (positive up) relative to the view. A bearing near zero on both axes means you are looking at the target.

Open Assets/_Project/Scenes/VesselTest.unity and enter Play Mode. On Windows, run Builds/VesselTest/VesselTest.exe. Both peers must use the same scene and matching builds. The training deck uses a different protocol version. See [session setup](NetworkTest.md) for local and Relay connection steps.

Choose Host locally for a solo walk. Use WASD, mouse, Shift and Space. Escape opens session controls. The upper label identifies the compartment. The vessel follows a 96-second loop automatically.

| Direction from spawn | Destination | Check |
| --- | --- | --- |
| Ahead | Cockpit | Stand near the centre window and watch the planet move relative to the frame. Jump between the two seats. |
| Left at the junction | Engineering | Follow the amber pipes to the illuminated drive. |
| Right at the junction | Airlock | Look through the outer hatch window. The seal stays closed. |
| Behind | Cargo bay | Walk between the strapped crates and return to the junction. |

## Manual flight

Approach the left cockpit chair from the centre aisle. Press F when the helm prompt appears. One pilot can control the ship while the rest of the crew walks freely.

| Input | Effect at the helm |
| --- | --- |
| F | Take the seat or return to the aisle |
| W / S | Forward / reverse thrust |
| A / D | Strafe left / right |
| Space / Left Ctrl | Rise / descend |
| Mouse | Pitch and yaw |
| Q / E | Roll left / right |
| X | Hold to brake |
| Escape | Open menu and brake while seated |

Thrust changes velocity. Release thrust to coast. Turning alone leaves the direction of travel unchanged. The HUD reports speed and HOME, the straight-line distance in metres from the centre of the original route. The 62 m boundary has been removed. The ship stops automatically after release or pilot disconnection. Another player can take over. Starting a new session restores the scripted route.

For a visual origin check, accelerate to 12 m/s, then coast past 150 m. Watch a nearby rock cross a cockpit window and have another player stand on a deck marking. Neither should jump when the local origin changes. The debris field is finite. The distant planet and stars remain visible beyond it. Brake with X.

## Survey A-01

1. Take the left seat with F to end automatic flight. Steer toward the orange A-01 marker. Use the ship's azimuth and elevation readings to line up on the rock. The N key still cycles celestial navigation targets separately.
2. Aim for 65 m and brake with X. Keep the target 35–95 m away, within 10° of straight ahead and ship speed at or below 2 m/s. Solo pilots can now press F to leave the helm.
3. Approach the right chair from the aisle and press F. Click **Scan** or type `scan` and press Enter. You can arm the scanner before the pilot has a lock. Accumulate five seconds of lock to share the ore report.
4. In co-op, turn away mid-scan and realign. Check the falling and rising tones, paused progress and automatic recovery. Repeat with sound muted to check the visual cues.

Use `help` for commands, `status` for telemetry and `report` for the result. Both `abort` and leaving the station with `exit` or Escape discard unfinished progress. A completed report lasts until the session ends.

## Cut and bank

After the scan, click **Cut** or type `cut`. Each second of lock moves one unit from the 12-unit deposit to the buffer and adds 22 percentage points of heat. At 66% listen for the pulsing warning and check the red heat bar. Click **Bank** or enter `bank` to stop and transfer the buffer to shared cargo. Stop after three units on the first attempt. Heat drops by ten points per second when stopped or out of lock.

Try a second run without banking. At 100% heat the cutter trips, buffered ore returns to the rock and banked cargo stays safe. Wait until 25% or lower and restart manually. Bank the final buffer even if the rock is empty. VesselTest cargo lasts for this session only. FourDeckTest also supports manual mining checkpoints.

For loopback checks run `./Tools/Test-NetworkSpawn.ps1 -Survey` and then `./Tools/Test-NetworkSpawn.ps1 -Survey -Solo`. Expect SURVEY PASS on both peers with matching ore and recovery in the paired run, then a solo pass after changing seats. Both tests require two units banked and ten remaining.

## Verification

Run the BeyondTheLastStar.Astronomy.Tests assembly in the Unity EditMode runner. In the vessel smoke test the host starts with seed 81421 and the client with 17. Both logs must report 81421 and matching coordinates for planet 2's moon at 120.25 seconds. This fixed-time comparison checks generation independently of network latency.

Build only VesselTest as Windows x64 to the path above. Run `./Tools/Test-NetworkSpawn.ps1 -Vessel` from the repository root on a PowerShell installation that allows local scripts. The test drives two owners around the ship through normal command submission. Each process checks both authoritative routes, an airborne interval, the return to deck height and a change in the sampled ship pose. The test uses loopback. For visual testing, have one player watch the other traverse the ship while the exterior rolls past the windows.

Build NetworkTest separately and run the script without -Vessel to exercise the original movement, gravity and moving deck scenarios.

After the traversal test, the remote player takes the helm, commands translation and rotation, coasts, brakes and leaves. The host attempts to claim the occupied seat and walks to cargo. Each peer must travel over 120 m from takeover, cross at least three origin shifts during manual flight, keep settled cabin positions within 5 mm and keep exterior shift error below 1 mm. Check for FLIGHT PASS and ORIGIN PASS for both owners on both processes. Local shift counts can differ.

## FourDeckTest walkthrough

Open Assets/_Project/Scenes/FourDeckTest.unity or launch Builds/FourDeckTest/FourDeckTest.exe. All peers need this layout. Choose Host locally and turn away from the bridge. Follow the corridor to the aft arrows, turn left at the first landing and follow DOWN. Use the adjacent flight on each intermediate landing. The HUD shows the nearest deck.

| Deck | Port rooms from bow to stern | Starboard rooms from bow to stern |
| --- | --- | --- |
| Command | Captain, briefing, chart room | Security with CCTV and weapons closet, lockers |
| Habitation | Bunks A, medbay, kitchen | Bunks B, mess hall, galley |
| Operations | Mining bay, processing, ore store | Lander bay, airlock, freight |
| Engineering | Monitoring, reactor, water | Oxygen, gravity, engine room |

The main passage now runs 23 m before the aft crossway. Use matching protocol 28 builds. Check the sightline from the security desk to the weapons closet and try passing a teammate at the wide bay entrances. The lift is a sealed placeholder. These rooms are for walking and scale checks. Use the existing bridge for flight and mining. To check the bridge with two local players run `./Tools/Test-NetworkSpawn.ps1 -Survey -Player ./Builds/FourDeckTest/FourDeckTest.exe`.

## Phase 2C repair drill

Host FourDeckTest. After 25 seconds, follow the paired alarm pulses or check the Monitoring console on D04. Take the aft stairs down three flights. Walk forward on Engineering and enter the second room on the right, GRAVITY. Approach the amber panel and press F. The indicator turns blue and the alarm clears for everyone. Restart to repeat muted.

Run `./Tools/Test-NetworkSpawn.ps1 -Drill` with a current FourDeckTest build. The host attempts a remote reset and a client walks to the panel. Both must see the fault persist before it clears. This headless test skips playback. In a listening test, walk together on flat metal and stairs, check remote footfalls for duplicates, and compare the vent near medbay with the drive in Engineering.

## Phase 2D airlock drill

Use matching FourDeckTest builds. On Operations walk forward from the stairs. Enter the second room on the right and follow the blue strips to the EVA door. Press F to transfer to the outside handhold. Wait for GRIPPED. Look outward and tap Space once. DRIFT shows ship-relative speed and line length. LINE TAUT means the tether is at its limit. Space needs a fresh grip. Press R to rewind to the launch rail while staying outside.

For the navigation light, face outward from the airlock and turn left toward the bow along the blue guides. Keep the view level. Tap Space when the HUD says Push toward NAV. The ship can move during the approach. The service rail grabs you automatically within reach. Press F when prompted to restore the light for everyone. Check that the light turns blue. If you miss, press R to retry. Turning your head changes your view while you coast. WASD provides no thrust. At the offline light, press F to repair first. Press F to reel back in, including from the handhold without launching.

Try this with a pilot coasting, then during a slow turn. Have a third player join during drift. Check that the tether stays attached and everyone sees the same return. Run `./Tools/Test-NetworkSpawn.ps1 -Eva` for a Windows loopback check with a moving pilot, an EVA client and a late observer. The test requires a second launch and shared light repair before return.

## Phase 3A coolant seal

1. Host FourDeckTest. Scan A-01, cut two units and bank them. The cutter now cools five percentage points per second instead of ten. The D04 gravity alarm is a separate drill.
2. Exit the survey chair. Walk down to D03 Operations. From the stairs head toward the bow and take the second room on the left, Processing. Press F at the 3D printer. Select **coolant_seal.stl** and confirm no ore was spent. Click **Print to pack** to spend two banked ore. Verify the recipe disables and the display shows the seal in your pack.
   - Click **Store in locker** and **Take from locker**. Close with Escape, the Close button or the exit command. Tab toggles the pack readout.
   - Select the seal and press G on a clear section of deck. Verify the orange case appears. Anyone on foot with a clear path within two metres can press F to collect it. Check that a wall blocks pickup. In co-op, have the other player collect it.
   - Try disconnecting the carrier or loading a ready checkpoint. Collect the part at the D03 press.
3. On D04 Engineering enter the first room on the right from the stairs, Engine Room. Press F at the coolant pump. Try first with an empty pack, then as the carrier. Only the carrier can install it. Verify cooling returns to normal and the rock still has ten units if you mined exactly two.

Run `./Tools/Test-NetworkSpawn.ps1 -Seal` and then `./Tools/Test-NetworkSpawn.ps1 -Seal -Solo` with a current FourDeckTest Windows build. Each run expects zero cargo and ten units left after the repair.

## Phase 3B save and load

In FourDeckTest, finish a scan, bank loose ore and leave the console. As host, press Escape and choose **Save mining progress**. Check the saved seed in the confirmation. The slot replaces the last save for that seed and retains one backup. Disconnecting does not autosave.

Enter the same host seed on the same machine. Choose **Load + local** or **Load + Relay**. Other crew join normally. The regular hosting buttons start fresh without erasing the checkpoint. Verify the ore report, cargo, remaining deposit, cutter heat and repair stage. Flight, crew locations, the regulator drill and the exterior light reset each session.

For a network readback, run the Windows build with `-batchmode -nographics -testClient -testLoaded` against the loaded local host and inspect the first LOADED log entry.

## Phase 3C power drill

In FourDeckTest go to D04 Engineering. From the aft stairs follow the main passage toward the bow. Enter the last room on the left, Monitoring. Face the desk and press F. Click controls on the local console. Escape or the exit command closes it.

1. Switch Machinery off to reduce demand from 90 to 55 kW. Select 60 kW output. The lighting and gravity should stay on. Check that machinery audio stops and the survey station reports isolation.
2. Switch Machinery on while still at 60 kW. The requested 90 kW trips the breaker. Check the battery display and emergency strips. With a crew, have someone jump just before the trip to check that they keep drifting.
3. Click Emergency Restart. Repeat and wait twenty seconds for automatic recovery. The timer also runs if you switch gravity off separately. Pilot motion is independent of cabin gravity.
4. Check the regulator warning at Monitoring and reset it in Gravity. The separate regulator drill does not cause a trip by itself.

Run `./Tools/Test-NetworkSpawn.ps1 -Power` to check remote switching, load shedding, overload and recovery with two Windows players.

## Deck controls and hydraulic doors

1. From the aft crossway walk toward the bow. Find the cyan DECK CONTROL screen on the left before the first room. Press F to use it and Escape to leave.
2. Approach a cyan door from either side. Check the opening sound, walk into the threshold, pause and then move clear. Check that both leaves retract and close with a separate sound. Repeat at the extra-wide D03 bays.
3. Choose Soft lock. Verify that approach alone leaves the door closed. Press F beside the amber switch on either side. Allow three seconds and clear the threshold to see it shut.
4. Choose Hard lock and verify that neither approach nor F opens it. Have a second player select Override. Confirm a six-second opening followed by automatic closure and a red switch. Return to Active before entering alone.
5. Type lights off and vent off independently. Use lights on and vent on to restore them. Check the fixtures on the adjacent deck and listen near the mid-deck fan. Turn off the main lighting or machinery bus in Engineering and verify the local panel cannot bypass it. Reconnect and verify the current door modes and local switch states.
6. Hard-lock a room and the airlock, then trip the main breaker. Verify all interior doors open except the airlock. Restart with someone in a doorway and verify the lock resumes after they clear it.
7. The Windows -Seal run routes the operator to the D03 panel to soft-lock Processing. Both peers must observe the mode before the crew enter with the button, exchange the seal and complete the repair.

## D03 printer checks

1. Before surveying, inspect the printer on D03. Only coolant_seal.stl should be available. The two other entries show how to recover them.
2. Scan A-01 and bank at least three ore. Select sample_capsule.stl and print one for one ore. Verify the remaining two ore are reserved for the leaking pump. Store the capsule and print the seal. Install it on D04.
3. Restore the EVA beacon. Have another player select beacon_mount.stl and print it for three banked ore. Select the mount and check G drop, F pickup and locker retrieval. Repeat prints should stack. Disabled machinery should prevent printing.
4. Save mining progress with the cutter stopped and buffer empty. Reload as host and join from another player. Check the crew files, locker counts and remaining ore. Confirm the mount file stays available even though the EVA drill resets.

## Station terminals and cabin lighting

Open a console with F. Type directly into its terminal and press Enter. Run help or status at each station. Verify that typing e, spaces and Enter does not close the panel or repeat a previous button click. Press Esc or type exit to leave.

| Station | Sample commands |
| --- | --- |
| Deck control | lights off, lights on, vent off, vent on, door 2 soft, door 2 override, door 2 active |
| Engineering | lights off, lights on, machinery off, economy on, machinery on, restart |
| D03 printer | select coolant_seal.stl, print, store, take |
| Survey | scan, abort, report, cut, bank |

Look from behind the deck terminal in Ore Store. Its lettering should be hidden. Approach from the corridor to see the screen. Check that the Engineering and printer controls only open from the front.

Switch lights off manually to check an immediate blackout. With lights restored, repeat the overload drill. Watch for a brief uneven fade before the cabin goes dark. Check the door indicators and control labels. On the bridge, turn toward the star with the main lights off. Look for light on the window frames and moving shadows as the vessel rotates.

## Phase 3E bridge navigation

1. Start FourDeckTest. Enter the bridge, turn left and look back at the port wall behind the pilot. Press F at Navigation.
2. Click a body on the schematic or select it in the catalog. Try inspect 7 to see the moon of planet 3. Check radius, orbital period, orbital speed, distance, azimuth, elevation and the direct travel estimate. Inspecting leaves the crew target unchanged.
3. Select planet 3 and click Set crew destination or type plot. Verify the crew target on both players. Use status, next, help and exit. N still cycles a personal inspection target. Selecting the star should only show reference data.
4. Run ./Tools/Test-NetworkSpawn.ps1 -Navigation with the FourDeckTest Windows build. Confirm the host, remote navigator and late joiner all see seed 81421 and target 3.

### Flashlight regression

Host FourDeckTest, cut the lighting bus and select slot 1 and left-click in a corridor. Check aiming, shadows and switch-off. Join while lit and compare the beam on both peers. Check independent toggles, vertical aim, disconnect cleanup and EVA. Repeat with eight lights to assess shadow cost.

### KestrelTest bridge

Host locally. Walk through D02 and between the circular stations. Approach the left chair from behind. Use F to take the helm, W to accelerate, X to brake and F to leave. Confirm a second player cannot claim an occupied seat. Walk across to the right chair and use F to open survey. Sprint toward the forward glass through the centre and both outer aisles. All three paths must stop inside the window with the player supported. Use matching Kestrel builds (protocol 77).

On KestrelTest use F at the panel beside D02 or the bridge-side panel. Set door 1 to soft, press F at a jamb and verify automatic closure after crossing. Set hard, confirm the button cannot open it, then override. Stand in the opening past the six-second timer and confirm closure waits for clearance. Check lights off/on in the CLI, join mid-cycle and compare panel status and door travel across peers.

Walk aft through D35, around the central Forum console and out D34. Turn toward the bow for the port lift. Press F in front of the gates or use CALL LIFT on the landing panel. Board, then press F and select a destination or use the CLI command lift 1 through lift 4. Check deck-specific lights, panel pagination and button reach from each side. Verify a second peer sees the same lock state across all pages and arrives at the same landing. Compare the corridor in normal light, with lights off and with the flashlight enabled.

### Kestrel station checks

Use F at the port bridge table. Inspect a different body, plot and confirm the destination on another crew member's display. Bank two mined units at survey. Inside D17 Workshop on D02, turn right after entering and face back toward the wall. At the printer select coolant_seal.stl and print. Store and retrieve it, then use G to drop and F to collect. On D03 install it with F at the coolant panel. Confirm the seal is consumed and cooling restored. Check that disabling machinery at the power panel inside D21 Reactor on D03 stops the printer and lift. Restore machinery before leaving. Try the same commands from behind the panels and from another deck to confirm rejection.

### Kestrel roof EVA regression

Build KestrelTest for Windows and run `Tools/Test-NetworkSpawn.ps1 -Eva -Player ./Builds/KestrelTest/KestrelTest.exe`. The host takes the helm, client 1 walks to D01 and a third observer joins during drift. Expect three EVA PASS lines after tether extension, rewind, repair and return. In the editor also try automatic flight, check that adjacent crew cannot walk through the cycling hatch, and verify the printer file unlock.

### Kestrel moving lift regression

Run `Tools/Test-NetworkSpawn.ps1 -Lift` after rebuilding KestrelTest. Both peers walk from Command spawn to the port lift. The client requests Flight from inside the car. Expect two LIFT PASS lines after disembarking. In Play Mode call the car back from an empty landing, check that waiting crew cannot enter the shaft, and stand across an open threshold during departure. Check that the doors stay open until clear. Repeat under Relay latency and join mid-trip.

### Kestrel engineering regression

Use a current KestrelTest Windows build. Supply `-Player ./Builds/KestrelTest/KestrelTest.exe` to `Tools/Test-NetworkSpawn.ps1` and run each scenario separately.

- `-Drill` checks that a host staying on Command cannot clear a regulator fault and a client can ride down to D03 and reset it beside D22.
- `-Power` checks the Systems panel, load shedding, overload and restart. Both peers must see 90 kW restored.
- `-Seal` starts with flight and survey, banks two ore, takes both players to Ore and exercises printing, locker storage and handoff. The host takes the seal to Systems and installs it. Both peers must see zero cargo and ten ore remaining.

In Play Mode check that the alarm and HMI warnings start after 25 seconds, normal gravity remains on and the D22 reset quiets the alarm. Check the fan at each lift landing with vent off/on. The drive is spatialized by the engine room.

## Phase 3F Kestrel round trip

Build KestrelTest and run `Tools/Test-NetworkSpawn.ps1 -Transit` in PowerShell. The host takes the helm, a remote navigator plots planet 3 and walks away from the console during transit, and a third peer joins en route. The current test adds a stop at moon 3a (catalog ID 7) before returning to planet 2. All three peers must see the moon with A-01 hidden and arrival ranges within 0.01 body radii of the expected 3.6.

For a manual check, use F at the navigation table, select planet 3 and set the crew destination. Take the left pilot seat with F and press J. Check window motion, countdown, braking and the final view toward the planet. Try leaving the helm during flight. Confirm EVA and course changes are blocked. Repeat with planet 2. Check with a Relay client before wider playtesting.

### Phase 3G field discovery

The same `-Transit` run now flies forward after arrival at planet 3. Check each FIELD log for matching designation and count. All three peers must identify the field before returning and see the original A-01 active about 119 m away after return. For a visual check, fly toward the cluster, brake with X after identification and compare the navigation scan with the pilot reading. Return to planet 2 and check the survey marker. Confirm no duplicate resources after revisiting.

### Kestrel cabin gravity outage

Use F on the power panel inside D21 Reactor, left of the entrance as you enter. Type `gravity off`, exit the panel and pull with WASD. Release to coast, hold X near a wall or floor to stop and tap Space to push along the view direction. Verify an unpowered midair drift cannot be steered without a surface. Check the return to walking after automatic recovery.

Run `Tools/Test-NetworkSpawn.ps1 -Power -Player ./Builds/KestrelTest/KestrelTest.exe` with matching builds. The remote operator walks into Reactor, trips the bus, moves from rest and checks server-confirmed displacement before requesting restart.

### Phase 3I catalog checks

On seed 7307 use `inspect 0` to verify an M star, six planets and fifteen moons. Use `inspect 21` for moon 6c on page three. Seed 1 shows a supernova remnant and seed 5 an ion veil. Check the cockpit and compare the star report. Listen for small pitch changes on the deck and stairs.

Run the Kestrel `-Transit` test and compare CATALOG lines across host, client and late joiner. The last body at the fixed epoch should have matching coordinates alongside the same stellar classification, temperature, sky event and body count.

### Phase 3J extended routes

Use seed 7307. Plot catalog ID 21 (moon 6c), take the helm and press J. Verify the countdown, braking, moon view and steady range after arrival. Inspect another moon of planet 6 and repeat for a local transfer. Confirm the survey station reports no mining signal. Verify the star cannot be plotted. Return to planet 2 for A-01.

### Kestrel cross-deck lighting and clearances

Leave D02 lit. Turn off D01 lights and look down each stairwell from Command. Verify the landing stays lit while descending. Reverse the breakers and confirm the upper landing remains visible from below. Check the engine bay from D23 to the aft end and listen for the drive along both sides. Turn machinery off and confirm the motor stops.

Check D09 from both directions and D33 into the galley with doors open. Walk into Security through D03 and turn left toward the open rack. Verify the front is clear of the desks and the bridge HUD is absent.

### Crew roster

Host KestrelTest and join with a matching client. Open Esc on both. Check that only the host has Captain and only their rows are clickable. Assign the remote Engineer, then assign the captain Engineer too. Verify both displays, continued helm access and a third late joiner seeing both assignments. Cycle back to Unassigned. Disconnect a crew member, confirm their row disappears and rejoin with a fresh duty. Repeat with eight crew and confirm Resume restores mouse look.

On Kestrel approach a door from both sides, ride the lift and cycle the roof airlock. Listen for one positional hydraulic cue per opening or closing, including the inner door and outer hatch. Verify EVA access as an unassigned crew member.

### Hotbar and item transfer

Join a host on matching builds. With only the starting lamp, scroll both ways through all nine slots and wrap around. Press Tab, move the lamp to storage and swap it back. Split a stack by right-clicking its destination. Merge it and drop one unit. Confirm Tab and Escape restore mouse look. Select 1 and left-click, switch to 2 and verify both peers see the beam shut off. Both players drop their lamps with G. Swap them with F. Try taking a second lamp, dropping in the lift and dropping during EVA. No extra items should appear. Verify that all three prints fit together, G drops only the selected item and F installs a carried seal at the pump. At the helm confirm Q/E roll and F exits. Check a late join and disconnect with prints carried.

## Kestrel XVI Windows rehearsal

Use [FriendsRun](FriendsRun.md) and the single Kestrel production scene. Protocol 82 requires matching builds. For a local smoke test launch two hidden Windows copies with separate log files. Both take -batchmode -nographics -testKit. Give the first -testHost and the second -testClient. Look for SPAWN PASS and KIT PASS in both logs. Check the editor host separately. In this rehearsal, a batch client connected to a rendered editor host caused receive queue warnings at 128 and 512. Two Windows players ran for 75 seconds without the warnings. Keep monitoring loss, stalls and late joins on Relay. Do not infer eight-player performance from loopback.

The local checks covered magazine replication, class selection, shield damage and recovery, Forge consumption with seeded test cargo, vent endpoint clearance and route completion from each port. Still walk all stairs, test lift and blackout sightlines across decks and compare timings on intended player hardware. Exercise simultaneous vent users and dropped weapons in a full crew.
