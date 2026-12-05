# Roomwright Lite – Procedural Office Interiors

A free, small version of **Roomwright**: furnished, lit office floors generated from a seed, with no art to import. Press Generate and you get one office floor with a corridor and up to eight rooms (offices, meeting rooms, a lounge, an archive) with walls, open doorways, windows, ceiling lamps and furniture. The same seed gives the same office on every machine.

## Start in a minute

1. **GameObject > Roomwright Lite > Office Generator**. A generator appears and builds a preview.
2. Change the **Seed** in the inspector (or press **Dice**). With **Live preview** on, the office is rebuilt at once.
3. Press **Play**. The generator builds the same office from the seed when the scene starts.

Open **Demo/Roomwright Lite Demo.unity** and press Play to look around: drag to orbit, **Space** for a new office, **F** to walk inside.

```csharp
using Roomwright.Lite;

var office = generator.Generate(seed);          // the same seed, the same office
foreach (var room in office.Rooms)
    Debug.Log($"{room.Name} at {room.Centre}");
```

## What is in Lite

- One theme: **Modern Office** (carpet, parquet, plaster, concrete, ceiling tiles, wood grain).
- One floor with a fixed 20 x 13 m footprint: a corridor with an open entrance and up to eight rooms.
- Room types: Office, Meeting Room, Lounge, Archive.
- 11 procedural pieces: workstations with chairs and screens, filing cabinets, bookshelves, sideboards, plants, sofas, coffee tables, meeting tables with chairs, whiteboards, water coolers, pictures.
- Walls with real thickness, open doorways with frames, windows with sills, skirting, a facade, ceiling lamps with real lights, colliders.
- Seeded generation at run time (`Generate(seed)`) and in the editor (Generate button, live preview).
- URP and the Built-in render pipeline; Unity 2022.3 LTS and Unity 6. Full C# source.

## What the full Roomwright adds

Four themes (Modern Office, Hospital, Bunker, House) and your own themes; houses with pitched roofs; buildings with several floors and stairs; facility layouts; abandoned mode (grime, debris, fallen furniture, failing lamps); doors that open, close and lock; NavMesh baked at run time; a room graph for game code (depth from the entrance, neighbours, room at a position, the deepest room, spawn spots); cut-away views; Bake to Prefab; 66 furniture pieces and your own prefabs.

**Roomwright on the Asset Store: https://u3d.as/4gDa**

## Folders

| Folder | Contents |
|---|---|
| Runtime | The generator and the office it builds (no dependencies). Resources holds the textures and the material templates. |
| Editor | The generator's inspector and the menus. |
| Demo | The demo scene and its scripts (Input System or the old Input Manager). |
| Documentation | The manual (PDF and Markdown). |

The manual is **Documentation/Roomwright Lite Manual**, or **Tools > Roomwright Lite > Manual**.

## Support

primemodestudios@gmail.com
