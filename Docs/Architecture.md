# Architecture

## Kestrel XVI production scene

Assets/_Project/Scenes/Kestrel.unity is the promoted XVI scene. Its original GUID is preserved. It is the sole Windows build scene, protocol 82. Earlier scene numbers in this document are historical. NetworkTest references the refit prefabs directly. The review controls are excluded from the scene. Keep historical scenes for regression checks.

Each carried record can include a magazine and reserve. The server bounds the session to twelve printed records and eight equipment sets (36 total). Equipment is excluded from mining saves. The server checks weapon ownership, selection, time and ammo, limits hits to walking crew and checks line of sight. Uniform choice is independent of captain authority. A connected host owns Pip and replicates its ship-local position. The bounded obstacle search is for Command only. Production vents use the authored graph and server-side Travel, replicate route endpoints and use existing player snapshots for motion. Check entry obstruction and validate both directions after any hull changes. Network test flags -testHost or -testClient with -batchmode -nographics -testKit exercise two local peers. Never mix protocol versions.

## Baseline

Unity 6000.4.6f1 with URP quality profiles, Input System and Unity Test Framework. Start with GameObjects and MonoBehaviours. Consider ECS/DOTS only when profiling demonstrates a specific performance need. These constraints guide future milestones.

## Simulation scale

Keep distant solar systems and celestial bodies as deterministic records. Evaluate orbital elements analytically at a shared server simulation time so inactive systems need no continuous integration or N-body simulation. Stream detailed terrain and gameplay objects only where needed.

Initially all 1-8 players share one active simulation area. Scope spatial interest to each observer using authoritative positions independent of local origin shifts. Keep area membership separate from session membership so multiple areas can be introduced later. Area boundaries, relevance distances and transfer rules remain open.

## Motion

The motor must work in moving frames with arbitrary gravity directions. A frame supplies motion. An independent field supplies directional artificial acceleration, radial planetary acceleration or zero acceleration. On frame changes preserve inertial momentum by accounting for frame translation and rotation at the point of transfer. A gravity change alone must never reset velocity.

Allow generators to lose power, take damage and change strength or direction later. Magnetic boots and grab handles may constrain motion independently of gravity. EVA thrusters may add acceleration in any frame.

## Code boundaries

Under Assets/_Project/Runtime, Core owns identifiers, coordinate math and seed derivation. Simulation depends on Core and owns rules and state transitions. Networking and Persistence adapt those contracts to external APIs. Presentation maps input actions to commands and renders snapshots. Keep adapters independent. Introduce assembly definitions as modules acquire code.

## Session authority

Phase 1B uses owner-only input RPCs. The server bounds input magnitude, queues at most ten commands and consumes at most one per physics step. Server snapshots carry a tick and acknowledged input sequence. The owning client replays outstanding inputs after correction. Observers interpolate toward the latest snapshot. Reliable input delivery simplifies this prototype but needs latency and packet-loss testing before wider use.

CrewMotor sweeps a capsule through static geometry. Position and velocity are vectors in the simulation frame. Ground contact supplies traction, air steering is bounded and collisions remove inward normal velocity. In free drift the motor integrates existing velocity without acceleration or walking input. A change of field does not rotate velocity. Only the camera eases through the roll.

Phase 1C uses a single shared server-controlled GravityChamber. The server checks ownership, bay membership and a 0.3 second switch cooldown. Snapshots carry the shared mode, the field applied to each player and full velocity for prediction replay. The training deck always pulls down. A player crossing the cyan line enters or leaves the field on the next physics step.

The bay uses fixed course coordinates. Its four flat surfaces constrain capsule clearance on reorientation. Update the limits in GravityChamber.Fit if the room changes. Players can pass through each other. Radial gravity and EVA propulsion remain future work.

## Phase 1D moving deck

The turntable is a flush circular support over the existing floor collider. Its centre travels sinusoidally along the deck and it turns at 30 degrees per second about its vertical axis. The server samples both from fixed simulation time. Each snapshot includes that time and accumulated rider yaw. Prediction advances the same clock while replaying commands. Remote clients map a supported target from its snapshot pose into the rendered platform pose.

Positions and velocities remain in the simulation frame across the boundary. For a supported step, subtract the velocity at the contact point (translation plus angular velocity crossed with the radius), move the contact through the change of pose, apply walking and restore point velocity. On jump, add the launch point velocity once and discontinue frame rotation. Ground traction resumes on landing. Gravity selection is independent.

This test uses a single horizontal support, with membership decided by the capsule centre, height and vertical speed. A ship interior will need explicit frame identity, local collision geometry, and tests for pitch, roll and overlapping supports. Verify network jitter and corrections before extending this test to flight.

Start with a player host running Netcode for GameObjects through Unity Relay. Relay provides connectivity. The server checks sender identity, permissions, range and resources before applying a command once. Replicate authoritative outcomes. Bootstrap late joiners from a snapshot followed by ordered changes. Keep local controls outside the server loop so a dedicated process can later load the same simulation.

## Phase 1E interior frame

Kestrel 07 uses one ship-local physics scene. All crew positions, motor velocities, view rotations and snapshot corrections are in metres and orientations relative to the hull. VesselTest and NetworkTest use distinct NGO protocol versions to prevent incompatible peers sharing a session. The ship scene excludes the training turntable and gravity bay.

VesselFlight.Sample evaluates a closed trajectory with translation, pitch, yaw and roll from Netcode server time. Applying the inverse pose to the exterior places scenery in the crew frame. This keeps interior colliders stationary, with constant deck gravity, while the windows show the vessel's motion. The player motor never inherits camera motion twice.

The original VesselTest assumes a single enclosed vessel. FourDeckTest also supports the bounded inspection described below. Multiple vessels and disembarkation will require explicit per-occupant frame IDs and velocity conversion.

## Phase 1F helm

The ship starts on its scripted path. Only a player within 1.85 m of the left chair can claim the empty helm. The server checks the player object's owner and authoritative position. It locks the pilot to the chair and returns them to the aisle on release. Other crew continue using ship-local movement.

The server accepts sequenced thrust, rotation and brake commands from the pilot. Fixed steps integrate local thrust into world velocity and rotate the ship about its local axes. Clients receive pilot identity, pose, velocity and mode via their own player object. Presentation smooths toward the authoritative pose. Flight inputs are not predicted. Evaluate steering latency over Relay.

The prototype limits are 12 m/s speed, 8 m/s² thrust, 14 m/s² braking and 65 degrees/s rotation. Leaving the seat, disconnecting or missing controls for 250 ms applies brakes. A fresh session restores the scripted path. These tuning values are provisional.

## Phase 1G precision

GalacticPose stores position in double-precision metres. The prototype starts at a fixed nonzero anchor roughly one astronomical unit along X. This exercises small displacements at large coordinates from the first frame. Velocity, rotation and the ship-local motor remain floats. Flight protocol 3 sends three absolute doubles per pose. Peers interpolate in double precision and never exchange their rendering origins.

ExteriorOrigin holds an absolute anchor per nearby exterior object. At a physics boundary, a peer that has travelled 32 m from its origin recentres the exterior around its displayed pose. It subtracts the new origin before casting each offset to float. The inverse ship pose and the local debris coordinates change together. The camera, crew, hull, gravity and velocity stay in the ship frame. The sky follows the observer and only its orientation changes.

On first sync or corrections over 256 m the receiving peer resets its presentation origin instead of interpolating across empty space. The prototype hides debris beyond 1,500 m from that origin and restores it on return. This is local visibility only. Future systems will need spatial interest management for network entities, precision budgets at interstellar distances and an exterior physics frame for EVA.

## Phase 1H seeded system

Vessel protocol 44 includes the host's seed in each flight snapshot so a joining client can regenerate the system. Generator version 1 mixes the seed, version, stable body slot and property ID independently. Slot 0 is the star, 1 through 4 are planets and 5 through 8 are their moons. A generator change requires versioning and compatible peers.

The ship starts near planet 2 at epoch zero. Circular orbits are evaluated from Netcode server time in seconds using double-precision metres. Moons add their parent offset at the same epoch. Restarting a host restarts the clock. Persistence is future work. Periods and sizes are prototype values.

OrbitalSky projects these records onto the sky using relative directions, angular size and stellar lighting. It sorts distant bodies first and uses a minimum visible disc size. Keep the shader array capacity aligned with StarSystem.Capacity and upload the active Count. The ship's local debris remains separate. Local inspection measures centre distance and camera angles. Shared courses use ship axes. There are no planetary colliders, terrain or landing mechanics.

## Spatial frames

Use double-precision metres in a galactic frame. Track a crew member aboard ship relative to a stable ship ID and its moving frame. Resolve position and velocity through that frame when entering EVA. Select artificial, planetary or free-flight gravity explicitly.

Subtract a local origin in double precision before conversion to Unity floats. Rebase local bodies, cameras and effects together at a physics boundary. Preserve velocities and relative offsets. Clients may have different origins. Exchange frame IDs and positions independent of each client's origin. Test distant crews before choosing the server physics partition strategy.

## Four-deck walkthrough

FourDeckTest uses the same local crew motor, flight and survey state as VesselTest. The serialized FourDeck flag selects protocol 43 to prevent mixing peers with different colliders. Deck surfaces are at 0, -4, -8 and -12 metres. The main corridor serves rooms from z = 5 to -18 m. The aft access group offsets the stair assembly by another 5 m relative to the original blockout. Visible treads use continuous ramp colliders. Keep the landings clear and verify walking up and down after stair changes.

## Tethered inspection

FourDeckTest, VesselTest and NetworkTest use protocols 43, 44 and 45 respectively because player snapshots now include the EVA phase. Only FourDeckTest accepts EVA. A permanent pressure barrier keeps the cabin motor inside. A server-controlled transfer moves attached players through the sliding hatch. The handhold and return winch constrain motion relative to the hull. The server checks ownership, proximity, phase and a finite unit aim before launch. A ship-local X component below -0.2 is rejected. For shallow angles X is raised to at least 0.12 before normalization so a parallel launch clears the hull.

Free drift starts with the velocity of the rotating attachment point plus 2.5 m/s along the player's view. Each step subtracts successive double-precision ship positions before resolving the inertial trajectory into local coordinates. A starboard plane blocks hull penetration and a 5.5 m tether removes outward radial speed at full extension. The loaded line also brakes residual swing at 2.2 m/s squared. Slack flight stays inertial. Hull contact automatically grips the plating. Approaching within 1.35 m of the service rail starts a controlled grab. The owner can reset the light only while latched within 15 cm of the service point. Flight snapshots carry the shared light state until session reset. The return winch captures and brakes the suit at the handhold. Clients render the authoritative phase and position without replaying cabin movement outside.

The view stays aligned to the ship's up axis. The tether is a straight visual line. No pressure simulation, exterior debris contact, free rotation, thrusters or general hull collision are modeled.

## Ship audio and repair drill

FourDeckTest uses protocol 43 and VesselTest uses 44. Both flight snapshots carry the regulator state. FourDeckTest and KestrelTest start the drill. The server starts one fault 25 seconds after hosting and validates the requesting player's authoritative position against a 1.85 m radius around the original regulator. Kestrel uses its own 1.8 m front-side and line-of-sight check. The fault clears once per session. A new session resets the timer.

Only server movement accumulates footstep distance. After 1.55 m of grounded horizontal travel a server RPC tells each client which impact to play at the crew avatar. Prediction and replay do not emit steps. Stair slopes use colliders named Ramp. Keep that name when editing the stairs. Emitters use local ship coordinates and distance attenuation without wall occlusion. Batch mode skips playback.

## Survey authority and console

Vessel protocol 44 also carries the survey operator, armed flag, progress and ore result. CrewPlayer routes station requests to the server. SurveyState checks proximity, occupancy and helm exclusion. Leaving or disconnecting releases the chair. Only the server advances the scan using ship orientation, speed and the double-precision offset to A-01 after manual takeover. Floating origin shifts leave the target's astronomical position unchanged.

Deposit stream v1 uses the host seed and a fixed A-01 identifier. Only the mineral varies in this prototype. The report lives for one session. SurveyConsole keeps typed input, buttons and lock tones local. Clients send predefined station commands. The console accepts no arbitrary code or administrative commands.

The server owns one 12-unit deposit and one shared bin. The snapshot carries cargo, buffer, heat, cutting and thermal trip state. Every peer derives remaining ore from the initial deposit minus buffer, cargo and ore consumed by fabrication. Cut enables extraction and Bank transfers the entire buffer once. Neither request accepts a client quantity. Losing lock suspends work and cools the cutter. Leaving stops work while preserving whole buffered units for the next operator. Fresh sessions reset the deposit.

## Phase 3A coolant repair

FourDeckTest checks the pump after a successful bank. Two or more units in cargo start a single leak. Only the owning crew member can request interaction. The server identifies the station from its own cabin position within 1.8 m and rejects seated and EVA requests. The client supplies neither quantities nor the destination.

The pump progresses from normal to leaking to seal ready to repaired. Each printed part counts toward spent ore. Installing the seal removes that part and adds its cost to the repaired pump instead, keeping the rock depleted. Keep two ore available until the seal has been printed.

## D03 printer and crew library

The server accepts stable Design IDs. It checks the caller's cabin position, machinery power, crew unlock, available feedstock, pack capacity and pump constraints. The A-01 scan grants the capsule design. The server's EVA navigation repair grants the mount. The library is per expedition. A restored beacon design remains available even when the new session starts with an offline beacon.

Blueprint.Library maps IDs to filenames, costs and acquisition hints. Add a unique ID, catalog entry, unlock rule, mesh and tests for each new file. The editor imports the project's binary STL files from Assets/_Project/Art/Resources/Prints as Y-up meshes in millimetres. Clients load those meshes for dropped parts and remote packs. Players do not send files or paths. Keep prototype mesh footprints within the 42 cm drop clearance and height below 26 cm.

PrinterSnapshot carries the recovered beacon flag and individual part records. The server stores a slot index on each carried record. Slots 0 through 8 form the hotbar and 9 through 35 hold reserve equipment. Stack counts derive from those records. New items join a matching stack or fill the first empty slot. Server checks both slots and expected designs on moves. The owner updates selection locally to accumulate wheel input while the server replicates the selected index. Pickup requires a clear path within two metres. Each player can carry one issued lamp. Despawning returns all carried prints to the locker. Flashlights are session equipment excluded from mining saves and recipes. Each new player receives one. At the eight-lamp limit, a joining player reclaims a loose lamp. Twelve ore plus eight lamps bound the snapshot to twenty records. Revisit that bound before expanding deposits. Changes to costs require a save migration because remaining ore is checked against the catalog.

## Mining checkpoints

Schema 2 records the recovered beacon flag and printed design IDs. Saved scans imply the capsule unlock. Loading returns every uninstalled print to the locker, without retaining player IDs or drop positions. Schema 1 still loads and reconstructs one stored seal if the pump was ready. Older builds cannot read schema 2.

FourDeckTest writes schema 2 JSON to `Application.persistentDataPath/FourDeck/mining-<seed>.json` on explicit host request. The slot is per host machine and seed. A completed scan, stopped cutter and empty buffer are required. Validate schema, seed, system and deposit versions, mineral, thermal state and ore accounting before use. Replace through a temporary sibling file and retain the prior version as .bak. Invalid or incompatible files block both loading and replacement.

Load before starting the requested local or Relay host. Apply the validated survey after flight reset and distribute it through existing server snapshots. Never restore an operator, pilot, unbanked material or queued command. The clock, pose, crew, EVA and unrelated ship drills start fresh. This is a local prototype without cross-machine sync or tamper protection.

## Engineering power

FourDeckTest mounts the console at the Engineering HMI transform in Monitoring. Move that marker with its desk during layout revisions. The host tests the owner's cabin position against the marker within 1.8 m. Each request includes the displayed switch state so a duplicate toggle against a changed board is rejected. The flight snapshot carries the bus flags and recovery time. The power console and emergency controls work on independent battery power.

Supply is 100 or 60 kW. Normal draw includes 10 kW base, 15 lighting, 35 machinery and 30 gravity. Overload opens the main breaker. A manual restart or twenty seconds without artificial gravity resets all loads to normal. A new session always starts with normal power.

Gravity loss removes acceleration from cabin movement without changing ship pose, EVA physics or crew velocity. There is no free thrust. A solid surface within 0.85 m of the crew capsule allows cabin pulls, aimed push-offs and braking. The server checks reach and applies bounded inputs using the same motor as client prediction. Letting go preserves drift. Training chamber and EVA rules are separate. Lighting uses local fixture and material changes with emergency markings left visible. Machinery isolates the cutter, survey, fabrication, drive and ventilation sounds. Cutting and scanning require a new command after restoration. The helm, winch, regulator reset and navigation remain available. Power is outside the mining save schema.

## Generation and persistence

Derive system, planet and terrain streams from the world seed, generator version, stable object ID and purpose using a specified stable algorithm. Avoid runtime hash codes, shared random state and traversal-order dependencies. Physics outcomes come from the authority.

Save the versioned seed and changes such as depleted deposits alongside ship, crew and Signal state. Key character records separately. Restore the matching baseline before applying changes. Reject unsupported versions without overwriting the save. Test reordered generation, save round trips and duplicate commands.

## Deck access and services

FourDeckTest builds 23 two-leaf doors at runtime from the lintels of the named rooms. The bridge approach, stairs, lift placeholder and exterior EVA hatch remain separate. The prototype expects corridor walls at x = +/-2 m, a 1.16 m lintel and 4 m deck spacing. Recheck these dimensions, door widths and the aft panels when replacing the blockout.

DeckSystems assigns six stable slots per deck, with the final D01 slot unused. Changing the slot order requires a protocol bump. The server steps HydraulicDoor from authoritative player positions, keeps moving doorways clear of crew and validates button range, console deck, command and displayed settings. Flight snapshots carry two bits per mode, eight local isolation flags and five bits per aperture including the direction. Late joiners can render current travel without replaying previous audio. The settings reset with the session. PowerGrid remains the global supply. Deck switches isolate local fixtures and ventilation audio downstream without changing the prototype load budget. A main breaker trip forces interior doors open regardless of lock mode. The airlock entrance retains normal controls on battery power and the outer hatch retains its separate EVA interlock. Restoring power resumes the selected modes with threshold protection. Local load switches do not trigger emergency opening.

The two mono clips under Audio/Resources/Hydraulics are faded extracts of the supplied hydro_door_open_close.mp3, cut at 0.24-1.84 s and 2.33 s to the end. Each doorway has a spatial emitter. No emitter is needed on a headless server.

## HMI input and illumination

Deck, power and printer panels share ConsoleLayout terminal input via SessionMenu. Survey retains its own command parser. UI actions use the same owner RPCs and authoritative station checks. Deck and main lighting commands send a change only when the requested state differs from the local switch. Ventilation remains downstream of machinery. Deck labels use the one-sided, depth-tested HullLettering material.

In FourDeckTest the main light uses the visible star direction relative to the displayed ship attitude and its procedural tint. Intensity follows a clamped inverse-square curve. URP main shadows let hull geometry occlude the star. Interior spotlights use short ranges and no individual shadows. The tripped bus recovery countdown drives a staggered sub-second lighting transient. A manual switch and a previously isolated circuit stay dark. This visual effect has no physics or load impact.

## Phase 3E shared course

Keep generator version 1 and its stable nine body IDs. The map projects current XZ orbital phases onto evenly spaced rings. Moon offsets are enlarged. The white ship marker is placed using its projected direction and interpolated orbit radius. Labels and range readings use the original system data.

The crew destination starts at planet 2 for each session. The owning player submits an ID and last displayed target. The server requires a free crew member on the bridge side of Navigation within 1.8 m, a matching current target and a planet or moon ID. The flight snapshot publishes the accepted ID, including to late arrivals. Browsing never changes the ship pose or crew course.

Course subtracts astronomical positions in doubles before projecting a normalized direction into ship coordinates. Angles are degrees relative to the bow. FourDeck retains an illustrative 100,000 km/s planning estimate.

### Phase 3F Kestrel drive

The pilot submits the expected published target. The server validates seat ownership, route, crew EVA state, airlock, survey vacancy and machinery power. It commits the full trip on launch. PlanetTransfer samples the network clock in doubles. Six-second departure and braking legs bracket an eased crossing below the orbital plane, timed at one second per 20 million km of initial range with an eight-second minimum and a 48-second maximum for the crossing. This is a prototype FTL timing rule. Approach tracks the selected planet or moon at 3.6 radii from its centre toward the illuminated hemisphere. After arrival the server adds the change in the approach point separately from manual velocity.

Flight snapshots include departure or current planet, destination, arrival time and authoritative pose. The hull stays in its local physics frame. Sampled clearance tests cover selected seeds and departure times only.

### Crew flashlight

The player owner requests a toggle over a reliable RPC. The server stores pitch in degrees (-85 to 85) or -128 for off. Late joiners receive that NetworkVariable. While lit, clients sample pitch at 10 Hz and retry lost changes until echoed. Remote beams use replicated body orientation. The owner follows the camera each frame. Batch servers create no lights. Rebuild all peers together.

### KestrelTest (protocol 46)

KestrelTest uses the existing network session, player motor, flight authority, exterior sky and survey system. VesselFlight selects seat and exit coordinates for the imported bridge. Both prompts and server validation use the same station ranges. Forward floor and window boxes supplement mesh collision. Rotate the prefab 180 degrees around Y to face the bridge along +Z. Temporary deck boxes smooth floor trim and imported mesh colliders provide walls and equipment. D01 is the roof EVA lock. D32 remains sealed for docking.

Kestrel door slots follow D02-D13, D33-D36, D14-D18, D19-D25 and D26-D31 in that order. Deck boundaries are 0, 16, 21, 28 and 34. KestrelDoorModes stores 34 base-three digits below the high byte of deck breakers. FourDeckTest retains its original two-bit layout. Three snapshot words carry five bits of travel and target per door. The server validates the crew position, panel deck and expected switch state.

The Kestrel lift accepts calls for the current landing and destination requests from inside the car. The server queues distinct stops, holds for an occupied threshold and completes an underway trip on emergency power. Power loss cancels waiting requests. Player snapshots include car height, docked deck, target and gate aperture. All builds using CrewPlayer must match the updated snapshot protocol.

The car moves in ship space. Before the motor casts, synchronize the floor collider after each vertical displacement. Apply that displacement once to each rider on the server. Keep the landing barrier solid until its gate is fully open at that deck. Car controls use F and the lift terminal. Loose part drops are disabled in the car because loose parts currently store ship-space locations.
 Ventilation remains a switch state. Kestrel uses the stellar light and shadows, per-deck emission and camera-deck local lighting. The ambient setting follows the current deck since the prototype has sealed floors.

Crew07 is a visual child of remote players on graphical peers. Root motion stays disabled. Planar displacement drives idle, walk and run. Pilot, survey and weightlessness select the corresponding clips. EVA phase selects the suit. Local first-person players and headless servers skip the visual child.

Kestrel station interactions share the original console UI and server rules. Each imported station has a panel facing the player along its local positive X axis. The server checks range, side and line of sight from the motor before accepting a command. Inventory, survey pump checks and course publication are available on both ships. A 25-second regulator drill leaves gravity intact. A local D22 reset clears the alarm and replicated HMI indicators. Each graphical peer plays the existing fan, drive, alarm and footstep clips in the Kestrel layout.

### D01 roof EVA

The server admits one transfer at a time and keeps a permanent collision boundary for bystanders. The carriage takes the crew member into the chamber, waits for venting and ascends. On return it lowers the crew member and waits for pressure before opening the inner door. Clients animate the two closures from replicated crew phases. Pressure is a timed sequence. The prototype models the roof as a contact plane and uses a 5.5 m tether. FourDeckTest retains its side-wall contact plane.

Automatic flight advances once per fixed physics step. Repeated network timestamps during catch-up would corrupt the surface velocity used for launch. Analytic planetary orbits continue using shared server time.

### Phase 3G orbital sites

AsteroidField v1 derives the planet 3 site, fragment positions and scales from independent keys in the system seed. The planet catalog and generator version stay unchanged. The field has a clear central lane. Fragments reuse the survey mesh and have no colliders or deposits. Only graphical peers instantiate them while at planet 3.

After transfer, each flight snapshot includes the exact approach sample time. Subtract the matching moving approach point from the ship in doubles, then rotate the difference into the site's fixed epoch-zero axes. This keeps the site stable during network delay and preserves manual thrust. Sky orientation continues to use the astronomical attitude. Returning home places the original A-01 and debris in this local frame with the existing survey inventory intact.

The server records identification within 150 m of the field centre. The session flag travels in flight snapshots, including late joins. No discovery save format yet.

### World appearance and galaxy chart

StarSystem.AppearanceVersion 1 uses separate keyed samples for surface classes, water threshold, axial angle and rings. Keep existing body IDs, orbital generator and mining save version stable. OrbitalSky sorts world attributes with the matching disc and lighting entries. TransitSky shades the bodies and equatorial ring plane analytically. No ring physics or additional network objects.

OrbitPlot draws a fixed spiral schematic. A hash of the shared seed places a marker on an arm. This location is illustrative and has no role in astronomical physics or persistence. Changing the view is local to the navigator.

### Phase 3I catalog expansion

CatalogVersion 2 keeps orbital v1, appearance v1 and the existing mining save key. IDs 0 through 8 retain their identities. Additional planets precede any extra moons in the appended entries. Use PlanetId for orbital order and Body.Parent for hierarchy. The server validates targets against the active count. The maximum is 29 records including the star. Match game builds across peers.

Spectral classes M, K, G, F, A and B select a prototype temperature range and tint both the stellar disc and window lighting. Existing orbital periods remain unchanged. A separate seeded draw selects an ion veil (6%), supernova remnant (4%) or quiet sky (90%). These are distant visual features with no ship effects.

Deck and stair steps sample pitch locally between 0.90 and 1.02. Audio variation uses a private random stream independent of world generation.

### Phase 3J planetary and lunar routes

The server rejects the star, current body, unknown IDs and stale targets. LocalBody uses the catalog ID, including for moons. The transfer uses a lower crossing plane for interplanetary trips based on the outermost orbital radius. For bodies sharing a planet slot, cross 12 parent radii below the moving parent instead. Tests sample clearance on representative seeds and epochs. They do not guarantee collision avoidance at every possible departure pose.

Reserve the mining and field reference frames for planets 2 and 3. Other destinations use the astronomical ship pose for exterior culling. The distant sky uses a narrower blue-gray stellar band with a dark dust lane and subdued rare effects. The navigation chart palette is independent.

Kestrel streams Atmos 4 Loop as cabin tone and Atmos 1 Loop as hull rumble on each graphical client. Rumble increases with deck depth and transit. Machinery shutdown leaves a quiet cabin tone and any ongoing transit rumble. Both layers fade away outside the cabin. Opening a station plays button_click01 locally. Existing spatial fans, alarms and footsteps remain separate.

### Kestrel interior pass

BusLighting keeps the dark ambient baseline fixed. Powered fixtures on every deck fade with distance from 20 to 26 metres. Paired strips and continuous rails share pools of light. The stairwell can reveal a powered landing while the observer's deck is dark. Profile large views on target hardware before increasing density.

ShipAudio scales the two cabin loops by 0.75 and uses 0.27 for a footstep. The drive loop follows the nearest point along the engine pair with an extra reduction away from the Systems deck.

KestrelFurniture temporarily adjusts merged furniture at FBX import. The source artwork is unchanged. Mesh selection checks palette, ship-space bounds, vertex counts and triangle boundaries before moving the kitchen island, galley table, Forum seating and cabinet backing. Replace these corrections when separate furniture objects are available in the Blender source. The open Security rack is a physical placeholder with no inventory.

### Kestrel passageway lighting

BusLighting centres emissive strips under measured ceiling panels and mounts the associated spotlights 0.19 m below the ceiling. Their range includes the floor between fixtures. They use the existing deck circuits and distance fade. See [Blender handoff](BlenderHandoff.md) before replacing authored positions or merging new fixtures into the hull.

Kestrel room downlights reach across the 7 by 6 m grid. Low landing lights retain a shorter range. Local point lights approximate reflected light around the Forum entrances, stairs and outer passages on the Command circuit. Check these positions against the revised Blender hull and profile the additional lights on target hardware.

### Crew authority and robot navigation

CrewPlayer exposes a server-written duty NetworkVariable per spawned player. Only the owning host can assign to a connected player object. There is no remote assignment RPC. Captain authority follows the host player independently of duty. Dedicated servers will need an explicit authority policy. All scenes using CrewPlayer require matching updated builds.

For Phase 3O, test a small waypoint graph in vessel-local coordinates with nodes at stations, turns and door thresholds on one deck. Use the revised hull to place nodes and check robot clearance. The server validates captain orders and chooses a reachable route. Respect door interlocks, stop before obstructions and replan or report blocked. Keep the airlock, lift and stairs outside the first route. Replicate local pose and current order to observers including late joiners. Use an NPC separate from the eight player slots.
