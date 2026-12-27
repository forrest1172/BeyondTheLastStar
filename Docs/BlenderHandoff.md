# Kestrel Blender handoff for Unity

## Assignment for the modeling agent

Prepare a modular revision of Kestrel for Beyond the Last Star in Unity 6.4 URP. Start with one representative section containing a corridor, a working door and an adjacent room. Prove the round trip in a duplicate test scene before rebuilding the rest of the vessel. Deliver the editable Blender source, a candidate FBX and a short change list with before and after views from crew eye height.

### Protect the working ship

- Use the original .blend when available. If working from the exported FBX, keep an untouched reference collection. Place the editable master outside Unity's Assets tree. Export a candidate under `Assets/_Project/Art/Ships/Kestrel/Models` with a distinct filename.
- Compare the candidate with the current Kestrel prefab in the same ship frame. Preserve the production FBX, prefab, GUIDs and .meta files during review. A matching filename alone does not preserve internal mesh references.
- Record intentional changes to names, pivot positions, local axes, material slots, mesh boundaries and interaction points. Provide a mapping from old objects to new ones. Coordinate prefab and script changes before replacing any runtime dependency.

### Scale and orientation

- Model in metres at unit scale. Include a removable 1 m scale reference and arrows for bow, up and starboard in the validation export. Verify the imported Unity dimensions before proceeding.
- Match the existing ship origin. In Unity +Z is bow, +Y is up and +X is starboard. The deck planes are Y = 0, -5, -10 and -15 m. D01 Command, D02 Ore, D03 Systems and D04 Flight use these planes respectively. Leave the existing alignment between the FBX and prefab intact.
- Apply scale to new meshes, remove negative scales and check normals and winding. Keep moving parts in the expected rest pose. Check the opening direction after import before applying rotations to an existing part.

### Separate objects by function

- Organize Blender collections by deck and room. Export actual named objects or empties for hierarchy that must exist in Unity. Use the deck prefix on each interior renderer, including furniture, so BusLighting can identify its circuit.
- Split static structure at useful room and passage boundaries. Keep desks, chairs, bunks, machines, gun racks, lockers and removable vent covers independently movable. Share mesh data for repeated props. Put furniture origins at floor contact, hinges at their pins, and sliding pieces on their travel axes.
- Preserve the Kestrel root and existing names used by KestrelBridge, KestrelLift and KestrelAirlock. Keep each door leaf and each button separate. For example, preserve `Command_D03_L`, `Command_D03_R` and both `Command_D03_BUTTON_A_SECURITY_CCTV` and `Command_D03_BUTTON_B_SECURITY_CCTV`. Room number and door number are separate identifiers.
- Preserve `Kestrel_Car`, `Car_Shaft`, the paired landing gates such as `Command_Landing_gate_01_1_L`, the D01 lock leaves and `Hull_Roof_closed_outer_hatch`. Compare all remaining names against the working prefab. Avoid automatic .001 suffixes on named gameplay objects.
- Allow a clear approach to the helm, survey seat, lift, airlock, D17 Workshop printer and D21 Reactor panel. Keep furniture outside the full sweep of doors. Leave usable space in front of the Security rack and on both sides of the kitchen doorway.

### Light fixtures and controls

- Model a recessed housing and a distinct diffuser. Put the diffuser on the centreline of the walking path, flush with the ceiling underside. Align cross-passage fixtures with that passage. Use the actual local ceiling plane, including changes in height at junctions.
- As a reference, most existing inset panels are 4.18 m above their deck. The D03 aft cross passage is 4.64 m high. Aim for roughly 3.4 to 4 m between fixtures, adjusting at door heads and intersections. Check the floor halfway between fixtures.
- Proposed new convention for review: place a uniquely named empty under each fixture, e.g. `Command_Light_Forward_01`, with Unity local +Z pointing into the room and +Y along the strip. Put the empty at the emitting face. For an HMI use a separate mount with +Z facing the operator. Provide a table of names, deck, position and orientation.
- These new empties are handoff markers. Current Unity code uses authored coordinates and existing HMI roots expose their front through Transform.right. Map and verify these conventions in Unity before removing any existing placements. Keep runtime lights, power, flicker, screens and interaction logic in Unity. Avoid baking illumination into the hull or exporting duplicate lights.

### Materials and collision

- Preserve Palette.json and the current KestrelSurface palette UVs on reused geometry. Keep glass, opaque hull and emissive faces separable. Avoid rebaking or repacking existing palette UVs. Check the dark side of every wall and screen from the next room.
- Provide simple collision proxy meshes in a separate collection and list the intended collider types. Unity owns collider setup. Use boxes for walls and furniture where practical. Keep stair openings and lift shafts clear of floor slabs. Provide a continuous ramp per stair flight, with clear headroom at both landings.
- Test clearance with the actual crew capsule, 0.9 m wide and 2 m tall. Allow extra turning space. Walk through every doorway from both sides. Test both stairwells in both directions and check for invisible lips after furniture moves.
- The current KestrelFurniture editor importer modifies selected vertices of the merged production mesh. Build the intended furniture changes into the new source and retire the corresponding corrections on migration. Also reconcile the Unity SecurityRack and generated passage strips to avoid duplicates.

### Export and acceptance

Export selected meshes and required empties to FBX. Exclude cameras, lights, helper references and unused animation. Start with -Z Forward and Y Up, then verify the candidate against the prefab's existing orientation and scale. Check the bow and handedness with the reference arrows. Keep the ship static in its local physics frame.

In a separate Unity test scene, compare bounds, material assignments, marker axes and colliders. Verify both door leaves, buttons, lift stops, roof lock, pilot sightline and HMI reach. Walk the ship with all lights on, then darken only one deck and look through a stairwell. Confirm emergency controls remain readable. Test with a host and client before replacing production assets. Report any blocked route or mismatched transform with its object name and Unity coordinates.
