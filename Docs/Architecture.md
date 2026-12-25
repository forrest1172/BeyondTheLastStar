# Architecture

## Baseline

Unity 6000.4.6f1 with URP quality profiles, Input System and Unity Test Framework. Existing scene, settings and input assets stay in place. The following boundaries are planned. No game assemblies or multiplayer services are configured yet.

## Code boundaries

Under Assets/_Project/Runtime, Core owns identifiers, coordinate math and seed derivation. Simulation depends on Core and owns rules and state transitions. Networking and Persistence adapt those contracts to external APIs. Presentation maps input actions to commands and renders snapshots. Keep adapters independent. Introduce assembly definitions as modules acquire code.

## Session authority

Start with a player host running Netcode for GameObjects through Unity Relay. Relay provides connectivity. The server checks sender identity, permissions, range and resources before applying a command once. Replicate authoritative outcomes. Bootstrap late joiners from a snapshot followed by ordered changes. Keep local controls outside the server loop so a dedicated process can later load the same simulation.

## Spatial frames

Use double-precision metres in a galactic frame. Track a crew member aboard ship relative to a stable ship ID and its moving frame. Resolve position and velocity through that frame when entering EVA. Select artificial, planetary or free-flight gravity explicitly.

Subtract a local origin in double precision before conversion to Unity floats. Rebase local bodies, cameras and effects together at a physics boundary. Preserve velocities and relative offsets. Clients may have different origins. Exchange frame IDs and positions independent of each client's origin. Test distant crews before choosing the server physics partition strategy.

## Generation and persistence

Derive system, planet and terrain streams from the world seed, generator version, stable object ID and purpose using a specified stable algorithm. Avoid runtime hash codes, shared random state and traversal-order dependencies. Physics outcomes come from the authority.

Save the versioned seed and changes such as depleted deposits alongside ship, crew and Signal state. Key character records separately. Restore the matching baseline before applying changes. Reject unsupported versions without overwriting the save. Test reordered generation, save round trips and duplicate commands.
