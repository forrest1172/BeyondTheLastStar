# Beyond the Last Star

Rocky is the lead development engineer.

## Milestone discipline
- Deliver one measurable milestone at a time. Prototype with placeholder assets and geometry. Defer future gameplay and speculative abstractions.
- Document significant decisions and open issues. Verify Unity compilation and run relevant tests before advancing. Review changes and create a local Git checkpoint at each completed milestone.

## Approved simulation constraints
- Generate the universe deterministically from seeds. Keep distant systems and bodies as data. Evaluate analytic orbits from a shared simulation clock. Exclude N-body orbit simulation.
- Stream detailed terrain and gameplay objects on demand. Start with GameObjects and MonoBehaviours. Require profiling evidence before adopting ECS/DOTS.
- Use multiplayer-safe origin shifts and spatial interest management. Start with one shared active simulation area and allow later partitioning into multiple areas.
- Separate gravity from moving frames. Design the motor for arbitrary directions, directional artificial gravity, radial planetary gravity and zero gravity. Preserve momentum across both kinds of transition.
- Allow future generator power loss, damage, strength and direction changes, magnetic boots, grab handles and EVA thrusters. Defer their implementation until scheduled.
- Use host/client sessions with server authority, selective client prediction and interpolation. Preserve a migration path to dedicated servers.

Read Docs/GameDesign.md, Docs/Architecture.md and Docs/Roadmap.md before feature work. Keep these aligned when scope, boundaries or milestones change. Implement only the requested slice.

## Unity workflow
- Match ProjectSettings/ProjectVersion.txt (Unity 6.4). Use URP and Unity Input System actions. Preserve existing quality profiles and bindings.
- Put game assets in Assets/_Project. Move assets with their .meta files and preserve GUIDs. Keep editor utilities under Editor and tests under Tests. Never patch Library/PackageCache or generated project files.
- Check the active MCP instance and scene before editor changes. Preserve unrelated edits. Inspect Git status and staged paths before committing.
- Obtain explicit approval before installing packages, publishing or pushing. Keep credentials and generated outputs out of Git.

## Engineering constraints
- Use modular C# under BeyondTheLastStar namespaces. Keep rules testable without scenes. Pass dependencies explicitly and isolate Unity, storage and transport APIs.
- Design for 1-8 players. Use Netcode for GameObjects with Relay initially. Validate commands on the server even for solo and host players. Support headless authority without local input or cameras.
- Keep astronomical positions in doubles. Use local float coordinates with a floating origin. Never persist scene transforms as galactic positions.
- Version seeds, generation algorithms and save schemas. Derive independent random streams from stable identifiers.
- Add EditMode coverage for rules and PlayMode checks for Unity interactions where practical. Verify compilation and report checks, failures and untested scenarios.
