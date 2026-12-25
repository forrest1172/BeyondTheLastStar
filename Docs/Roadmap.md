# Roadmap

These are proposed milestones with exit checks. Only the project setup belongs to the initial checkpoint.

| Stage | Exit check |
| --- | --- |
| 0. Project setup | MCP reaches the editor, the sample scene is clean, Unity compiles and a local checkpoint contains project sources and documentation. |
| 1. Spatial prototype | EditMode tests reproduce seeded systems in different load orders. A PlayMode origin shift preserves relative distances aboard a moving ship. |
| 2. Cooperative flight | After package approval, connect a host and client through Relay. Walk while another player pilots, transition to EVA and return. Verify late join and rejection of invalid control requests. |
| 3. Survival expedition | Mine an asteroid, craft a repair and survive a ship event solo and with a crew. Reload without duplicating cargo or restoring depleted ore. |
| 4. Planetfall and horror | Land on seeded terrain, transition to planetary gravity, encounter a hostile creature and bring back an Origin Signal clue. |
| 5. Persistent campaign | Resume individual and crew progress across systems. Exercise disconnects, save migration and eight-player sessions. |
| 6. Dedicated authority | Run the same expedition on a headless server. Verify persistence and client recovery without a player host. |

Before expanding content, measure frame time, network traffic and save size on the expedition prototype. Use those results to set streaming and replication budgets.
