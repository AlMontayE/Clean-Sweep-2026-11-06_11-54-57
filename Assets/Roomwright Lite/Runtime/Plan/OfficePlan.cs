using System.Collections.Generic;
using UnityEngine;

namespace Roomwright.Lite
{
    /// <summary>The four sides of a grid cell. East is +x, North is +z (grid y).</summary>
    internal enum Side { East = 0, North = 1, West = 2, South = 3 }

    internal static class SideUtil
    {
        static readonly Vector2Int[] Steps = { new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(-1, 0), new Vector2Int(0, -1) };

        /// <summary>The step to the neighbouring cell on this side.</summary>
        public static Vector2Int Step(this Side s) => Steps[(int)s];
        public static Side Opposite(this Side s) => (Side)(((int)s + 2) & 3);
        /// <summary>The direction along an edge on this side (+y for east/west edges, +x for north/south edges).</summary>
        public static Vector2Int Along(this Side s) => s == Side.East || s == Side.West ? new Vector2Int(0, 1) : new Vector2Int(1, 0);
        /// <summary>Outward normal in world space (x, z).</summary>
        public static Vector3 Normal(this Side s) { var v = Steps[(int)s]; return new Vector3(v.x, 0f, v.y); }
    }

    /// <summary>A room: a rectangle of cells with a room type of the office theme.</summary>
    internal sealed class RoomInfo
    {
        public int id;
        public RectInt rect;
        /// <summary>Index into the theme's room types.</summary>
        public int type = -1;
        public bool corridor;
        /// <summary>Doorways walked from the entrance (0 = the corridor). Used to put the lounge by the entrance.</summary>
        public int depth = -1;
        public int Area => rect.width * rect.height;
    }

    /// <summary>
    /// An open doorway on the boundary of <see cref="cell"/> towards <see cref="side"/>, <see cref="width"/> cells long
    /// (running along <see cref="SideUtil.Along"/> from the cell). <see cref="roomB"/> = -1 is the outside.
    /// </summary>
    internal sealed class DoorInfo
    {
        public Vector2Int cell;
        public Side side;
        public int width = 1;
        public int roomA, roomB;
        public bool entrance;
    }

    /// <summary>A window in an outside wall, like a doorway but with a sill.</summary>
    internal sealed class WindowInfo
    {
        public Vector2Int cell;
        public Side side;
        public int width = 1;
        public int room;
    }

    /// <summary>The floor grid: which room owns each cell (-1 = outside).</summary>
    internal sealed class FloorGrid
    {
        public readonly RectInt bounds;
        readonly int[] cells;

        public FloorGrid(RectInt bounds)
        {
            this.bounds = bounds;
            cells = new int[Mathf.Max(1, bounds.width * bounds.height)];
            for (int i = 0; i < cells.Length; i++) cells[i] = -1;
        }

        public int this[int x, int y]
        {
            get => bounds.Contains(new Vector2Int(x, y)) ? cells[(y - bounds.yMin) * bounds.width + x - bounds.xMin] : -1;
            set { if (bounds.Contains(new Vector2Int(x, y))) cells[(y - bounds.yMin) * bounds.width + x - bounds.xMin] = value; }
        }

        public int this[Vector2Int c] { get => this[c.x, c.y]; set => this[c.x, c.y] = value; }

        public void Fill(RectInt r, int id)
        {
            for (int x = r.xMin; x < r.xMax; x++)
                for (int y = r.yMin; y < r.yMax; y++) this[x, y] = id;
        }
    }

    /// <summary>
    /// The layout of one small office floor: rooms, doorways and windows. Pure data made from a seed with System.Random
    /// only, so every machine computes exactly the same plan from the same seed.
    /// </summary>
    internal sealed class OfficePlan
    {
        public int seed;
        public FloorGrid grid;
        public readonly List<RoomInfo> rooms = new List<RoomInfo>();
        public readonly List<DoorInfo> doors = new List<DoorInfo>();
        public readonly List<WindowInfo> windows = new List<WindowInfo>();

        // lookup of every cell edge a doorway or window covers (both sides of a boundary share one key)
        readonly Dictionary<long, int> doorEdges = new Dictionary<long, int>();
        readonly Dictionary<long, int> windowEdges = new Dictionary<long, int>();

        public int CellOwner(Vector2Int cell) => grid[cell];

        static long EdgeKey(Vector2Int cell, Side side)
        {
            // normalise to the east/north edge of a cell
            if (side == Side.West) { cell += Vector2Int.left; side = Side.East; }
            else if (side == Side.South) { cell += Vector2Int.down; side = Side.North; }
            return ((long)((cell.x + 100000) & 0x3FFFFFF) << 27) | ((long)((cell.y + 100000) & 0x3FFFFFF) << 1) | (long)(side == Side.North ? 1 : 0);
        }

        public int AddDoor(DoorInfo d)
        {
            int index = doors.Count;
            doors.Add(d);
            var along = d.side.Along();
            for (int k = 0; k < d.width; k++) doorEdges[EdgeKey(d.cell + along * k, d.side)] = index;
            return index;
        }

        public int AddWindow(WindowInfo w)
        {
            int index = windows.Count;
            windows.Add(w);
            var along = w.side.Along();
            for (int k = 0; k < w.width; k++) windowEdges[EdgeKey(w.cell + along * k, w.side)] = index;
            return index;
        }

        /// <summary>The doorway covering this cell edge, or -1.</summary>
        public int DoorAt(Vector2Int cell, Side side) => doorEdges.TryGetValue(EdgeKey(cell, side), out int i) ? i : -1;
        public int WindowAt(Vector2Int cell, Side side) => windowEdges.TryGetValue(EdgeKey(cell, side), out int i) ? i : -1;

        /// <summary>Works out <see cref="RoomInfo.depth"/> by walking the doorways from the entrance.</summary>
        public void ComputeDepths()
        {
            foreach (var r in rooms) r.depth = -1;
            var queue = new Queue<int>();
            foreach (var d in doors)
                if (d.entrance && d.roomA >= 0 && rooms[d.roomA].depth < 0) { rooms[d.roomA].depth = 0; queue.Enqueue(d.roomA); }
            if (queue.Count == 0 && rooms.Count > 0) { rooms[0].depth = 0; queue.Enqueue(0); }
            var links = new List<int>[rooms.Count];
            for (int i = 0; i < links.Length; i++) links[i] = new List<int>();
            foreach (var d in doors) if (d.roomA >= 0 && d.roomB >= 0) { links[d.roomA].Add(d.roomB); links[d.roomB].Add(d.roomA); }
            while (queue.Count > 0)
            {
                int r = queue.Dequeue();
                foreach (int n in links[r])
                    if (rooms[n].depth < 0) { rooms[n].depth = rooms[r].depth + 1; queue.Enqueue(n); }
            }
        }

        /// <summary>True when every room can be walked to from the entrance.</summary>
        public bool AllReachable()
        {
            foreach (var r in rooms) if (r.depth < 0) return false;
            return true;
        }

        /// <summary>A stable fingerprint of the plan (rooms, doorways, windows), for determinism checks.</summary>
        public ulong Hash()
        {
            ulong h = 1469598103934665603UL;
            void Mix(int v) { unchecked { h ^= (uint)v; h *= 1099511628211UL; } }
            Mix(seed);
            foreach (var r in rooms) { Mix(r.rect.x); Mix(r.rect.y); Mix(r.rect.width); Mix(r.rect.height); Mix(r.type); Mix(r.corridor ? 1 : 0); Mix(r.depth); }
            foreach (var d in doors) { Mix(d.cell.x); Mix(d.cell.y); Mix((int)d.side); Mix(d.width); Mix(d.roomA); Mix(d.roomB); Mix(d.entrance ? 1 : 0); }
            foreach (var w in windows) { Mix(w.cell.x); Mix(w.cell.y); Mix((int)w.side); Mix(w.width); }
            return h;
        }
    }
}
