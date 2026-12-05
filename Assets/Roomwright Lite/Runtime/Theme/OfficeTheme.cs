using System.Collections.Generic;
using UnityEngine;

namespace Roomwright.Lite
{
    /// <summary>
    /// How a surface looks: colour, texture, smoothness. Roomwright Lite makes a material from it at run time for the
    /// render pipeline in use (Built-in or URP).
    /// </summary>
    internal sealed class SurfaceStyle
    {
        public Color colour = Color.white;
        public Texture2D texture;
        public Texture2D normalMap;
        public float normalStrength = 1f;
        /// <summary>Metres covered by one repeat of the texture.</summary>
        public float tileMetres = 1f;
        public float smoothness = 0.2f;
        public float metallic;
        /// <summary>Glow (lamp panels, screens). Black = none.</summary>
        public Color emission = Color.black;
        /// <summary>See-through (glass, water): the colour's alpha sets the opacity.</summary>
        public bool transparent;

        public SurfaceStyle() { }
        public SurfaceStyle(Color c, float smooth = 0.2f, float tile = 1f) { colour = c; smoothness = smooth; tileMetres = tile; }
    }

    /// <summary>Where a piece of furniture goes in a room.</summary>
    internal enum PropPlacement
    {
        /// <summary>Back against a wall, facing into the room.</summary>
        AgainstWall,
        /// <summary>In a corner.</summary>
        Corner,
        /// <summary>Free-standing, away from the walls.</summary>
        Centre,
        /// <summary>Fixed on a wall above the furniture (pictures): only where nothing tall stands below.</summary>
        WallMounted,
    }

    /// <summary>One kind of furniture in a room type: how many and where.</summary>
    internal sealed class PropRule
    {
        public OfficeProp kind;
        public PropPlacement placement;
        /// <summary>Pieces per square metre of floor (then clamped to min..max). 0 = a random count between min and max.</summary>
        public float perSquareMetre;
        public int min, max;
        /// <summary>Chance that the rule is used at all in a given room.</summary>
        public float chance = 1f;
        /// <summary>Gap kept from the wall (metres).</summary>
        public float wallGap = 0.02f;

        public PropRule(OfficeProp k, PropPlacement p, float density, int mn, int mx, float ch = 1f) { kind = k; placement = p; perSquareMetre = density; min = mn; max = mx; chance = ch; }
    }

    /// <summary>A kind of room: sizes, how often it appears, its finishes and its furniture.</summary>
    internal sealed class RoomType
    {
        public string name = "Room";
        public bool corridor;
        /// <summary>Smallest and largest size in cells (width x depth, either way round).</summary>
        public Vector2Int minSize = new Vector2Int(3, 3), maxSize = new Vector2Int(6, 6);
        public float weight = 1f;
        public int minCount, maxCount;
        /// <summary>Placed next to the entrance.</summary>
        public bool atEntrance;
        public SurfaceStyle floor, wall;
        public readonly List<PropRule> props = new List<PropRule>();
    }

    /// <summary>
    /// The Modern Office look of Roomwright Lite: measures, finishes, lamps, room types and furniture rules, made in code
    /// from the textures in Resources/RoomwrightLite/Textures.
    /// </summary>
    internal sealed class OfficeTheme
    {
        // measures (metres)
        public readonly float cellSize = 1f;
        public readonly float wallHeight = 3.0f;
        public readonly float slabThickness = 0.35f;
        public readonly float wallThickness = 0.14f;
        public readonly float exteriorThickness = 0.32f;
        public readonly float doorHeight = 2.15f;
        public readonly float windowSill = 0.85f;
        public readonly float windowTop = 2.55f;
        public readonly float skirtingHeight = 0.09f;
        public readonly float plinthHeight = 0.5f;
        public readonly bool windows = true;
        public readonly int windowSpacing = 2, windowWidth = 2;

        // lamps
        public readonly float lampSpacing = 3.6f;
        public readonly Color lightColour = C(255, 244, 228);
        public readonly float lightIntensity = 1.6f;
        public readonly float lightRange = 6f;
        /// <summary>Real lights per 6 m patch of a room (other fittings glow without a light): forward rendering lights each object with a few lights only.</summary>
        public readonly int lightsPerPatch = 3;

        // surfaces
        public SurfaceStyle facade, roof, wallTop, ceiling, trim, skirting, metal, glass, plinth, facadeTrim, lampGlow;
        public SurfaceStyle furnitureWood, furnitureFabric, furniturePlastic, furnitureAccent;
        public readonly List<RoomType> roomTypes = new List<RoomType>();

        /// <summary>Index of the corridor room type.</summary>
        public const int CorridorType = 0;

        /// <summary>Goes up whenever the theme is made again (cached furniture and materials then follow).</summary>
        public static int Version { get; private set; }

        static OfficeTheme current;
        readonly Texture2D[] textures;

        /// <summary>
        /// The theme, made once. Loading a new scene can unload textures nothing in the scene uses yet; the theme is then
        /// made again from Resources.
        /// </summary>
        public static OfficeTheme Get()
        {
            if (current != null && current.Valid()) return current;
            current = new OfficeTheme();
            Version++;
            return current;
        }

        bool Valid()
        {
            foreach (var t in textures) if (t == null) return false;
            return true;
        }

        static Color C(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);

        static (Texture2D a, Texture2D n) Load(string name, List<Texture2D> into)
        {
            var a = Resources.Load<Texture2D>("RoomwrightLite/Textures/" + name);
            var n = Resources.Load<Texture2D>("RoomwrightLite/Textures/" + name + " Normal");
            if (a == null || n == null) Debug.LogWarning($"[Roomwright Lite] Texture '{name}' is missing from Resources/RoomwrightLite/Textures.");
            if (a != null) into.Add(a);
            if (n != null) into.Add(n);
            return (a, n);
        }

        static SurfaceStyle S(Color c, float smooth, float tile, (Texture2D a, Texture2D n) t, float normal)
            => new SurfaceStyle(c, smooth, tile) { texture = t.a, normalMap = t.n, normalStrength = normal };
        static SurfaceStyle S(Color c, float smooth) => new SurfaceStyle(c, smooth);
        static PropRule R(OfficeProp k, PropPlacement p, float density, int min, int max, float chance = 1f) => new PropRule(k, p, density, min, max, chance);

        OfficeTheme()
        {
            var loaded = new List<Texture2D>();
            var concrete = Load("Concrete", loaded);
            var ceilingTiles = Load("Ceiling Tiles", loaded);
            var grain = Load("Wood Grain", loaded);
            var carpet = Load("Carpet", loaded);
            var wood = Load("Wood Floor", loaded);
            var plaster = Load("Plaster", loaded);
            textures = loaded.ToArray();

            facade = S(C(206, 204, 198), 0.15f, 2f, concrete, 0.6f);
            roof = S(C(168, 168, 163), 0.1f, 3f, concrete, 0.5f);
            wallTop = S(C(38, 41, 46), 0.2f);
            ceiling = S(C(240, 240, 237), 0.05f, 1.2f, ceilingTiles, 0.6f);
            trim = S(C(236, 236, 232), 0.4f);
            skirting = S(C(70, 72, 76), 0.35f);
            metal = new SurfaceStyle(C(178, 180, 184), 0.7f) { metallic = 0.85f };
            glass = new SurfaceStyle(new Color(0.72f, 0.82f, 0.88f, 0.2f), 0.95f) { transparent = true };
            plinth = new SurfaceStyle(new Color(0.42f, 0.42f, 0.41f), 0.15f, 2f);
            facadeTrim = new SurfaceStyle(new Color(0.88f, 0.87f, 0.84f), 0.3f, 2f);
            lampGlow = new SurfaceStyle(new Color(1f, 0.97f, 0.9f), 0.5f) { emission = new Color(2.4f, 2.3f, 2.1f) };
            furnitureWood = S(C(255, 236, 214), 0.4f, 1f, grain, 0.2f);
            furnitureFabric = S(C(66, 72, 82), 0.05f, 1f, carpet, 0.6f);
            furniturePlastic = S(C(232, 232, 228), 0.5f);
            furnitureAccent = S(C(62, 132, 140), 0.35f);

            var plasterWall = S(C(236, 235, 230), 0.08f, 2f, plaster, 0.5f);
            var warmWall = S(C(210, 202, 190), 0.08f, 2f, plaster, 0.5f);
            var greenWall = S(C(186, 198, 186), 0.08f, 2f, plaster, 0.5f);
            var corridorFloor = S(C(214, 212, 206), 0.45f, 3f, concrete, 0.5f);
            var carpetFloor = S(C(150, 158, 170), 0.05f, 1f, carpet, 0.8f);
            var woodFloor = S(C(255, 255, 255), 0.45f, 2f, wood, 0.7f);

            var corridor = new RoomType { name = "Corridor", corridor = true, minSize = new Vector2Int(2, 6), maxSize = new Vector2Int(3, 40), floor = corridorFloor, wall = plasterWall };
            corridor.props.Add(R(OfficeProp.Plant, PropPlacement.AgainstWall, 0.02f, 0, 3, 0.8f));
            corridor.props.Add(R(OfficeProp.WaterCooler, PropPlacement.AgainstWall, 0f, 0, 1, 0.5f));
            corridor.props.Add(R(OfficeProp.Picture, PropPlacement.WallMounted, 0.04f, 0, 5, 0.9f));
            roomTypes.Add(corridor);

            var lounge = new RoomType { name = "Lounge", atEntrance = true, minSize = new Vector2Int(4, 4), maxSize = new Vector2Int(8, 8), maxCount = 1, floor = woodFloor, wall = warmWall };
            lounge.props.Add(R(OfficeProp.Sofa, PropPlacement.AgainstWall, 0f, 2, 2));
            lounge.props.Add(R(OfficeProp.CoffeeTable, PropPlacement.Centre, 0f, 1, 1));
            lounge.props.Add(R(OfficeProp.WaterCooler, PropPlacement.AgainstWall, 0f, 1, 1));
            lounge.props.Add(R(OfficeProp.Bookshelf, PropPlacement.AgainstWall, 0f, 1, 1, 0.8f));
            lounge.props.Add(R(OfficeProp.Plant, PropPlacement.Corner, 0f, 1, 3));
            lounge.props.Add(R(OfficeProp.Picture, PropPlacement.WallMounted, 0f, 1, 3));
            roomTypes.Add(lounge);

            var office = new RoomType { name = "Office", minSize = new Vector2Int(3, 3), maxSize = new Vector2Int(6, 9), weight = 4f, floor = carpetFloor, wall = plasterWall };
            office.props.Add(R(OfficeProp.Workstation, PropPlacement.AgainstWall, 0.1f, 1, 4));
            office.props.Add(R(OfficeProp.Workstation, PropPlacement.Centre, 0.025f, 0, 2, 0.8f));
            office.props.Add(R(OfficeProp.FilingCabinet, PropPlacement.AgainstWall, 0.04f, 1, 2, 0.9f));
            office.props.Add(R(OfficeProp.Bookshelf, PropPlacement.AgainstWall, 0.03f, 0, 2, 0.8f));
            office.props.Add(R(OfficeProp.Plant, PropPlacement.Corner, 0f, 1, 2, 0.8f));
            office.props.Add(R(OfficeProp.Sideboard, PropPlacement.AgainstWall, 0f, 0, 1, 0.4f));
            office.props.Add(R(OfficeProp.Picture, PropPlacement.WallMounted, 0.05f, 1, 3, 0.9f));
            roomTypes.Add(office);

            var meeting = new RoomType { name = "Meeting Room", minSize = new Vector2Int(5, 6), maxSize = new Vector2Int(8, 9), weight = 1.4f, minCount = 1, maxCount = 2, floor = woodFloor, wall = greenWall };
            meeting.props.Add(R(OfficeProp.MeetingTable, PropPlacement.Centre, 0f, 1, 1));
            meeting.props.Add(R(OfficeProp.Whiteboard, PropPlacement.AgainstWall, 0f, 1, 1));
            meeting.props.Add(R(OfficeProp.Sideboard, PropPlacement.AgainstWall, 0f, 0, 1, 0.8f));
            meeting.props.Add(R(OfficeProp.Plant, PropPlacement.Corner, 0f, 1, 2, 0.9f));
            meeting.props.Add(R(OfficeProp.Picture, PropPlacement.WallMounted, 0f, 1, 2));
            roomTypes.Add(meeting);

            var archive = new RoomType { name = "Archive", minSize = new Vector2Int(3, 3), maxSize = new Vector2Int(5, 6), weight = 0.8f, maxCount = 1, floor = corridorFloor, wall = plasterWall };
            archive.props.Add(R(OfficeProp.Bookshelf, PropPlacement.AgainstWall, 0.14f, 2, 6));
            archive.props.Add(R(OfficeProp.FilingCabinet, PropPlacement.AgainstWall, 0.06f, 1, 3));
            archive.props.Add(R(OfficeProp.Plant, PropPlacement.Corner, 0f, 0, 1, 0.4f));
            roomTypes.Add(archive);
        }
    }
}
