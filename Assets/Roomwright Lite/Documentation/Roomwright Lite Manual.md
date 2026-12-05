# Roomwright Lite – Procedural Office Interiors

Version 1.0 · Manual

Roomwright Lite builds a small, furnished office floor from a seed: walls, open doorways, windows, floors, ceilings, lamps and furniture, in the Modern Office look. The same seed always gives the same office, on every machine. It is the free version of **Roomwright – Procedural Interiors**, made so you can try the generator in your own project.

## 1. What is included

- **One office floor.** A fixed footprint of 20 x 13 m: a corridor along its length with an open entrance at the west end, and three or four rooms on each side (eight at most). Some neighbouring rooms get a connecting doorway.
- **Four room types.**
  - **Office**: workstations (desk, screen, keyboard and chair), filing cabinets, bookshelves, a sideboard, plants, pictures.
  - **Meeting Room**: a meeting table with six chairs, a whiteboard, a sideboard, plants, pictures.
  - **Lounge** (by the entrance): sofas, a coffee table, a water cooler, a bookshelf, plants, pictures.
  - **Archive**: rows of bookshelves and filing cabinets.
  - The corridor gets plants, a water cooler and pictures.
- **Real geometry.** Walls with thickness, open doorways with frames and architraves, windows with frames, mullions, glass and sills, skirting boards, a concrete facade with a plinth and window sills, a flat roof behind a parapet, a canopy over the entrance.
- **11 procedural furniture pieces**, made in code (no models to import), each in three variants: workstation, filing cabinet, bookshelf, sideboard, plant, sofa, coffee table, meeting table, whiteboard, water cooler, picture. Pieces are placed by rules: backs against walls, in corners, free-standing in rows, or on the wall above the furniture. Doorways, windows and the space in front of each piece stay clear, and a piece is left out if it would wall off part of a room.
- **Lamps.** Square ceiling panels on a 3.6 m grid with real point lights, spread so every room stays lit with forward rendering.
- **Colliders.** Mesh colliders on walls, floors and ceilings, box colliders on the furniture: you can walk around at once.
- **Editor tools.** A generator inspector with the seed, a Dice button, Generate, Clear, live preview and statistics.
- **Demo scene.** An orbit camera around the office, a first-person walk inside, a new office with Space.
- **Both render pipelines.** It works in URP and in the Built-in pipeline. Materials are made at run time for the pipeline in use.
- **Full C# source**, commented in plain English.

## 2. Requirements

- Unity 2022.3 LTS or Unity 6. Tested in a clean Built-in project on Unity 2022.3.62 and a clean URP 17.3 project on Unity 6000.3.
- URP or the Built-in render pipeline. No other packages are needed.
- The demo reads the keyboard and mouse through the Input System when your project uses it, and through the old Input Manager otherwise.

## 3. Quick start

1. **GameObject > Roomwright Lite > Office Generator.** A generator appears and builds a preview.
2. In the inspector, change the **Seed** or press **Dice**. With **Live preview** on, the office is rebuilt as you change values.
3. Press **Play**. The generator builds the same office from the seed when the scene starts (**Generate On Start**).

To look around, open **Roomwright Lite/Demo/Roomwright Lite Demo.unity** and press Play.

> Edit-mode offices are a preview and are not saved with the scene, only the seed is. At run time the generator builds the same office again from the seed.

## 4. The generator (RoomwrightLiteGenerator)

| Field | What it does |
|---|---|
| Seed | The same seed gives the same office. |
| Random Seed On Start | Picks a new seed every time the scene starts. |
| Generate On Start | Builds the office when the scene starts. |
| Lights | Ceiling lamps with real lights (off: the panels are still there, without lights). |
| Furniture | Furniture in every room. |
| Colliders | Colliders on walls, floors, ceilings and furniture. |
| On Generated | A UnityEvent raised with the new office. |

Inspector buttons: **Generate** builds a new preview from the seed, **Clear** removes it, **Dice** picks a random seed. The statistics show the rooms, doorways, windows, lights, vertices, draw calls, the time it took and the plan fingerprint.

## 5. Scripting

Everything is in the `Roomwright.Lite` namespace.

```csharp
using Roomwright.Lite;
using UnityEngine;

public class OfficeLevel : MonoBehaviour
{
    public RoomwrightLiteGenerator generator;     // with Generate On Start off

    void Start()
    {
        var office = generator.Generate(12345);       // the same seed, the same office
        Debug.Log($"{office.Rooms.Count} rooms in {generator.LastMilliseconds:F0} ms");

        foreach (var room in office.Rooms)
        {
            if (room.IsCorridor) continue;
            var size = room.WorldBounds.size;
            Debug.Log($"{room.Name}: {size.x:F0} x {size.z:F0} m, middle {room.Centre}");
        }
    }
}
```

| Member | What it is |
|---|---|
| `RoomwrightLiteGenerator.Generate(int seed)` | Removes the current office and builds a new one from the seed. Returns the `LiteBuilding`. |
| `RoomwrightLiteGenerator.Generate()` | The same with the current seed. |
| `RoomwrightLiteGenerator.Clear()` | Removes the office and its meshes. |
| `RoomwrightLiteGenerator.Building` | The current office (null until generated). |
| `RoomwrightLiteGenerator.LastMilliseconds` | How long the last generation took. |
| `LiteBuilding.Seed`, `PlanHash` | The seed, and a fingerprint of the plan: the same seed gives the same value on every machine. |
| `LiteBuilding.Rooms` | The rooms, the corridor first: `Name`, `IsCorridor`, `LocalBounds`, `WorldBounds`, `Centre`. |
| `LiteBuilding.lights`, `DoorwayCount`, `WindowCount` | The lamps' lights and the counts. |

**Multiplayer.** Generation uses `System.Random` with the seed only, so every client builds the same office from the same seed. Share the seed, not the geometry; compare `PlanHash` if you want to be sure.

**The office's layout.** The office's local origin is its south-west corner on the floor; x runs along the corridor (20 m), z across it (13 m). The entrance is at x = 0, in the middle of the corridor. Move or turn the generator to place the office.

## 6. Render pipelines and builds

- Materials are made at run time from two template materials in `Runtime/Resources/RoomwrightLite` (URP Lit and Standard). The materials in its `Variants` folder make sure builds keep the shader variants the office needs (normal maps, emission, transparency).
- The textures are in `Runtime/Resources/RoomwrightLite/Textures`, so builds always include them.
- In a player, bake your scene's lighting once (even with no lightmaps) so the sky's ambient light and reflections are there. The demo scene is set up this way.

## 7. Performance

Measured on a Core i5-10500 with an RTX 2060 Super, in the editor:

- About 35 ms to generate an office with its lamps and furniture (mean of 30 seeds; the plan itself takes about 0.2 ms, the shell without lamps, furniture and colliders about 9 ms).
- About 60k vertices, 78 renderers (about 440 submeshes) and 21 point lights per office. Geometry is merged per room in patches, one renderer per patch with a submesh per material, and materials are shared between equal surfaces (32 in all).
- Nothing piles up: rebuilding the office 20 times leaves the number of meshes and materials unchanged.

## 8. The demo scene

| Input | Overview | Walking |
|---|---|---|
| Mouse | Drag to turn, scroll to zoom, middle-drag to pan | Look around |
| WASD, Shift | | Walk, hurry |
| Space | A new office from a random seed | A new office |
| F | Walk inside from the entrance | Back to the overview (also Esc) |
| H | Hide or show the help | Hide or show the help |

## 9. Lite and the full Roomwright

| | Roomwright Lite | Roomwright |
|---|---|---|
| Themes | Modern Office | Modern Office, Hospital, Bunker, House, and your own themes |
| Layouts | One office floor, 20 x 13 m, up to 8 rooms | Buildings of any size with several floors and stairs, sprawling facilities, family houses |
| Roofs | Flat | Flat, gable and hip roofs with gutters and chimneys |
| Doors | Open doorways | Doors that swing open, close and lock, with events |
| Furniture | 11 office pieces | 66 pieces, plus your own prefabs |
| Abandoned mode | No | Grime, debris, fallen furniture, failing lamps, boarded windows |
| Gameplay API | Room names and bounds | A room graph: depth from the entrance, neighbours, room at a position, the deepest room, entrance pose, free spots |
| NavMesh | No | Baked at run time, no package needed |
| Views and tools | | Cut-away views, Bake to Prefab, theme editor, room-graph gizmos |

**Roomwright on the Asset Store: https://u3d.as/4gDa**

## 10. Support

Questions, problems or ideas: **primemodestudios@gmail.com**. Please say which Unity version and render pipeline you use.
