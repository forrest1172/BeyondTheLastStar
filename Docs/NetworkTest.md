# Phase 1D moving deck test

Open Assets/_Project/Scenes/NetworkTest.unity. Both peers must start in this scene because scene synchronization is disabled. The server assigns up to eight slots. Only the owner controls the camera. Other players appear as orange capsules.

Focus the Game view in Play Mode. Use WASD to move, mouse to look, left Shift to sprint and Space to jump. Escape releases the pointer and shows session controls. Select Resume to recapture it. Walk up the cyan ramp, jump onto an orange step and check that walls stop movement.

## Turntable

From spawn, go left of the cyan ramp and around the tall cover. Step onto the orange-rimmed disc. The HUD identifies the moving deck. Stand off centre near a radial mark and release movement controls. The mark should stay underfoot while the surrounding room moves. Walk across the disc and press Space while stationary relative to it. The jump carries the velocity of that point on the disc. A small change of landing spot is expected as the disc accelerates underneath you. Step off to stop turning with it.

## Gravity bay

Back up from spawn across the cyan floor stripe. The HUD shows the active field. G cycles floor, right wall, drift, ceiling, left wall and floor. R restores the floor. Each switch affects everyone inside the bay. The right wall is on the right when looking toward the original training ramp. Leave at least 0.3 seconds between changes.

To try zero gravity, press G once and again about half a second later, before reaching the wall. Release movement controls and watch the floor markings pass at a constant speed. Drift disables walking and jumping. If stationary, cycle gravity or press R. Walk toward the ramp to exit. With two players, leave one outside to check that the deck stays upright.

## Local verification on Windows

1. Build just NetworkTest for Windows x64 to Builds/NetworkTest/NetworkTest.exe. Use a separate build profile or a scene list override to keep the normal build unchanged.
2. In PowerShell at the repository root run `./Tools/Test-NetworkSpawn.ps1`. It starts two local players using loopback UDP port 7777, checks both logs and closes only those processes. Logs remain in the user temp folder.
3. The script enables -testMovement, which drives both owners forward through a jump and sprint. Both peers must confirm distinct ownership and observe both authoritative positions rise, land and travel at least six metres.
4. Both scripted players then back into the bay. The client requests each field. Both peers must observe each player accelerate sideways, coast at constant velocity, reach the ceiling and left wall, and return to the floor.
5. Both players then board the moving deck. The logs must confirm stable relative position over a second of rotation, horizontal launch velocity, landing and exit for both owners on each peer.
6. For a manual check open the player and press Host locally. Enter Play Mode in the editor and press Join locally. Watch one rider from the stationary floor, then board together. Disconnect the client and verify its capsule disappears.

## Relay verification

The project owner confirmed local and Relay sessions in Phase 1A. To repeat with this build, press Escape on the host after connecting to read the join code.

Use the same linked Unity Cloud project with Authentication and Relay access. Start two instances with separate authentication profiles (for example on separate machines). Select Host via Relay, then enter the displayed code on the second instance and select Join via Relay. Confirm the same ownership checks. Relay uses anonymous sign-in and DTLS. Join codes are temporary. Do not commit them.

Loopback tests exercise Netcode and Unity Transport without making a Relay allocation. They cannot establish cloud permissions or internet connectivity. Eight-player capacity and reconnect behavior require separate validation.
