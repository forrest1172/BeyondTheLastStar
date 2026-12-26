# Roadmap

Complete one measurable milestone at a time. Use placeholder geometry and defer speculative features and abstractions. Record decisions and open issues, verify compilation, run relevant tests and checkpoint each completed milestone locally.

| Stage | Exit check |
| --- | --- |
| 0. Project setup | MCP reaches the editor, the sample scene is clean, Unity compiles and a local checkpoint contains project sources and documentation. |
| 1A. Network foundation | Automated Windows loopback passed. Project owner confirmed local and Relay connections. |
| 1B. First-person controller | Two peers walk, sprint, jump and observe server-confirmed motion on the [training deck](NetworkTest.md). |
| 1C. Gravity transitions | Passed two-player Windows loopback. Both peers observed sideways acceleration, constant zero-gravity drift, ceiling and wall contact, and a return to the floor. |
| 1D. Moving frames | Passed Windows loopback on a translating, yawing turntable. Both peers confirmed boarding, steady riding, launch velocity, landing and walk-off. |
| 1E. Walkable ship | [Kestrel 07](VesselTest.md) passed two-player Windows loopback. Both observers confirmed both crew traversed the interior during scripted motion. |
| 1F. Flight | Passed Windows loopback. A remote pilot maneuvered while the host walked to cargo. The server rejected a competing seat request. |
| 1G. Spatial precision | Passed two-player origin shifts and a Play Mode 10,000 km snapshot round trip. Crew and camera retained their cabin positions. |
| 1H. Seeded system | EditMode tests reproduce systems in different load orders. |
| 2. Cooperative flight | Walk while another player pilots, transition to EVA and return. Verify late join and rejection of invalid control requests. |
| 3. Survival expedition | Mine an asteroid, craft a repair and survive a ship event solo and with a crew. Reload without duplicating cargo or restoring depleted ore. |
| 4. Planetfall and horror | Land on seeded terrain, transition to planetary gravity, encounter a hostile creature and bring back an Origin Signal clue. |
| 5. Persistent campaign | Resume individual and crew progress across systems. Exercise disconnects, save migration and eight-player sessions. |
| 6. Dedicated authority | Run the same expedition on a headless server. Verify persistence and client recovery without a player host. |

Before expanding content, measure frame time, network traffic and save size on the expedition prototype. Use those results to set streaming and replication budgets.
