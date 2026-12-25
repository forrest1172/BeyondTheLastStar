# Beyond the Last Star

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
