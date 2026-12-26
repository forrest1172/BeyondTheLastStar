# Phase 1E | Kestrel 07

Open Assets/_Project/Scenes/VesselTest.unity and enter Play Mode. On Windows, run Builds/VesselTest/VesselTest.exe. Both peers must use the same scene and matching builds. The training deck uses a different protocol version. See [session setup](NetworkTest.md) for local and Relay connection steps.

Choose Host locally for a solo walk. Use WASD, mouse, Shift and Space. Escape opens session controls. The upper label identifies the compartment. The vessel follows a 96-second loop automatically.

| Direction from spawn | Destination | Check |
| --- | --- | --- |
| Ahead | Cockpit | Stand near the centre window and watch the planet move relative to the frame. Jump between the two seats. |
| Left at the junction | Engineering | Follow the amber pipes to the illuminated drive. |
| Right at the junction | Airlock | Look through the outer hatch window. The seal stays closed. |
| Behind | Cargo bay | Walk between the strapped crates and return to the junction. |

The seats and panels are scenery. The next flight milestone covers player control. There is no hull crossing, pressure simulation or EVA in this scene.

## Verification

Build only VesselTest as Windows x64 to the path above. Run `./Tools/Test-NetworkSpawn.ps1 -Vessel` from the repository root on a PowerShell installation that allows local scripts. The test drives two owners around the ship through normal command submission. Each process checks both authoritative routes, an airborne interval, the return to deck height and a change in the sampled ship pose. The test uses loopback. For visual testing, have one player watch the other traverse the ship while the exterior rolls past the windows.

Build NetworkTest separately and run the script without -Vessel to exercise the original movement, gravity and moving deck scenarios.
