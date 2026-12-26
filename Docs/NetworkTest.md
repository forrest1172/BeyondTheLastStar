# Phase 1B first-person network test

Open Assets/_Project/Scenes/NetworkTest.unity. Both peers must start in this scene because scene synchronization is disabled. The server assigns up to eight slots. Only the owner controls the camera. Other players appear as orange capsules.

Focus the Game view in Play Mode. Use WASD to move, mouse to look, left Shift to sprint and Space to jump. Escape releases the pointer and shows session controls. Select Resume to recapture it. Walk up the cyan ramp, jump onto an orange step and check that walls stop movement.

## Local verification on Windows

1. Build just NetworkTest for Windows x64 to Builds/NetworkTest/NetworkTest.exe. Use a separate build profile or a scene list override to keep the normal build unchanged.
2. In PowerShell at the repository root run `./Tools/Test-NetworkSpawn.ps1`. It starts two local players using loopback UDP port 7777, checks both logs and closes only those processes. Logs remain in the user temp folder.
3. The script enables -testMovement, which drives both owners forward through a jump and sprint. Both peers must confirm distinct ownership and observe both authoritative positions rise, land and travel at least six metres.
4. For a manual check open the player and press Host locally. Enter Play Mode in the editor and press Join locally. Turn toward the other player and check movement from each view. Disconnect the client and verify its capsule disappears.

## Relay verification

The project owner confirmed local and Relay sessions in Phase 1A. To repeat with this build, press Escape on the host after connecting to read the join code.

Use the same linked Unity Cloud project with Authentication and Relay access. Start two instances with separate authentication profiles (for example on separate machines). Select Host via Relay, then enter the displayed code on the second instance and select Join via Relay. Confirm the same ownership checks. Relay uses anonymous sign-in and DTLS. Join codes are temporary. Do not commit them.

Loopback tests exercise Netcode and Unity Transport without making a Relay allocation. They cannot establish cloud permissions or internet connectivity. Eight-player capacity and reconnect behavior require separate validation.
