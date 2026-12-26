# Phase 1A network test

Open Assets/_Project/Scenes/NetworkTest.unity. The scene creates a Netcode host or client at runtime. Both peers must start in this scene because scene synchronization is disabled for the test. The server assigns up to eight slots and approves one Crew capsule per connection. Each view labels its owned capsule with (you). There is no movement.

## Local verification on Windows

1. Build just NetworkTest for Windows x64 to Builds/NetworkTest/NetworkTest.exe. Use a separate build profile or a scene list override to keep the normal build unchanged.
2. In PowerShell at the repository root run `./Tools/Test-NetworkSpawn.ps1`. It starts two local players using loopback UDP port 7777, checks both logs and closes only those processes. Logs remain in the user temp folder.
3. Alternatively open the player and press Host locally. Enter Play Mode in the editor and press Join locally. Expect two capsules at different positions with owner IDs 0 and 1 and opposite local labels. Disconnect the client and verify one capsule remains.

## Relay verification

Use the same linked Unity Cloud project with Authentication and Relay access. Start two instances with separate authentication profiles (for example on separate machines). Select Host via Relay, then enter the displayed code on the second instance and select Join via Relay. Confirm the same ownership checks. Relay uses anonymous sign-in and DTLS. Join codes are temporary. Do not commit them.

Loopback tests exercise Netcode and Unity Transport without making a Relay allocation. They cannot establish cloud permissions or internet connectivity. Eight-player capacity and reconnect behavior require separate validation.
