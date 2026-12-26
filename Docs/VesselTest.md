# Phase 1H | Kestrel 07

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

The right seat remains decorative. Hull crossing, pressure, exterior collisions and EVA are still future work.

## Verification

Run the BeyondTheLastStar.Astronomy.Tests assembly in the Unity EditMode runner. In the vessel smoke test the host starts with seed 81421 and the client with 17. Both logs must report 81421 and matching coordinates for planet 2's moon at 120.25 seconds. This fixed-time comparison checks generation independently of network latency.

Build only VesselTest as Windows x64 to the path above. Run `./Tools/Test-NetworkSpawn.ps1 -Vessel` from the repository root on a PowerShell installation that allows local scripts. The test drives two owners around the ship through normal command submission. Each process checks both authoritative routes, an airborne interval, the return to deck height and a change in the sampled ship pose. The test uses loopback. For visual testing, have one player watch the other traverse the ship while the exterior rolls past the windows.

Build NetworkTest separately and run the script without -Vessel to exercise the original movement, gravity and moving deck scenarios.

After the traversal test, the remote player takes the helm, commands translation and rotation, coasts, brakes and leaves. The host attempts to claim the occupied seat and walks to cargo. Each peer must travel over 120 m from takeover, cross at least three origin shifts during manual flight, keep settled cabin positions within 5 mm and keep exterior shift error below 1 mm. Check for FLIGHT PASS and ORIGIN PASS for both owners on both processes. Local shift counts can differ.
