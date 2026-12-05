using System.Collections.Generic;
using UnityEngine;

namespace Roomwright.Lite
{
    /// <summary>
    /// The layout of a Roomwright Lite office: a fixed 20 x 13 m footprint on one floor, a corridor along its length with
    /// an open entrance at the west end, three or four rooms on each side (eight at most), connecting doorways between
    /// some neighbours, and windows along the outside walls.
    /// </summary>
    internal static class OfficeLayout
    {
        /// <summary>Footprint in cells (one cell = 1 m).</summary>
        public const int Width = 20, Depth = 13;
        public const int CorridorWidth = 2, SouthDepth = 5;
        /// <summary>Most rooms besides the corridor.</summary>
        public const int MaxRooms = 8;
        const float ConnectingDoors = 0.25f;
        const int MinRoomWidth = 3, MaxRoomWidth = 8;

        public static OfficePlan Generate(int seed, OfficeTheme theme)
        {
            var rnd = new System.Random(seed);
            var plan = new OfficePlan { seed = seed, grid = new FloorGrid(new RectInt(0, 0, Width, Depth)) };
            int yc = SouthDepth, north = Depth - CorridorWidth - SouthDepth;
            int corridor = AddRoom(plan, new RectInt(0, yc, Width, CorridorWidth), OfficeTheme.CorridorType, true);
            // three or four rooms on each side
            int southRooms = 3 + rnd.Next(2), northRooms = 3 + rnd.Next(2);
            FillStrip(plan, rnd, new RectInt(0, 0, Width, SouthDepth), Side.North, corridor, southRooms);
            FillStrip(plan, rnd, new RectInt(0, yc + CorridorWidth, Width, north), Side.South, corridor, northRooms);
            // the entrance: a double doorway at the west end of the corridor
            plan.AddDoor(new DoorInfo { cell = new Vector2Int(0, yc), side = Side.West, width = CorridorWidth, roomA = corridor, roomB = -1, entrance = true });
            if (theme.windows) Windows(plan, theme);
            plan.ComputeDepths();
            TypePicker.Assign(plan, theme, new System.Random(seed * 131 + 5));
            return plan;
        }

        static int AddRoom(OfficePlan plan, RectInt rect, int type, bool corridor)
        {
            int id = plan.rooms.Count;
            plan.rooms.Add(new RoomInfo { id = id, rect = rect, type = corridor ? type : -1, corridor = corridor });
            plan.grid.Fill(rect, id);
            return id;
        }

        // room widths along a strip: every room at least 3 cells, at most 8, the rest handed out in random lumps
        static int[] Widths(System.Random rnd, int total, int n)
        {
            var w = new int[n];
            for (int i = 0; i < n; i++) w[i] = MinRoomWidth;
            int left = total - MinRoomWidth * n;
            for (int guard = 0; left > 0 && guard < 1000; guard++)
            {
                int i = rnd.Next(n);
                int add = Mathf.Min(left, Mathf.Min(1 + rnd.Next(3), MaxRoomWidth - w[i]));
                if (add <= 0) continue;
                w[i] += add;
                left -= add;
            }
            if (left > 0) w[n - 1] += left;
            return w;
        }

        // splits a strip along x into rooms, each with a doorway onto the corridor (towards corridorSide)
        static void FillStrip(OfficePlan plan, System.Random rnd, RectInt strip, Side corridorSide, int corridor, int count)
        {
            var widths = Widths(rnd, strip.width, count);
            int x = strip.xMin, prev = -1;
            foreach (int w in widths)
            {
                var rect = new RectInt(x, strip.yMin, w, strip.height);
                x += w;
                int room = AddRoom(plan, rect, -1, false);
                // the doorway onto the corridor, away from the corners; wide rooms may get a double one
                int width = rect.width >= 7 && rnd.NextDouble() < 0.5 ? 2 : 1;
                int dx = rect.xMin + 1 + rnd.Next(Mathf.Max(1, rect.width - 1 - width));
                int dy = corridorSide == Side.North ? rect.yMax - 1 : rect.yMin;
                plan.AddDoor(new DoorInfo { cell = new Vector2Int(dx, dy), side = corridorSide, width = width, roomA = room, roomB = corridor });
                // a connecting doorway to the room before it, now and then
                if (prev >= 0 && rnd.NextDouble() < ConnectingDoors) SideDoor(plan, plan.rooms[prev].rect, rect, prev, room, rnd);
                prev = room;
            }
        }

        // a doorway in the wall between two rooms side by side along x (a to the west of b)
        static void SideDoor(OfficePlan plan, RectInt a, RectInt b, int ra, int rb, System.Random rnd)
        {
            int y0 = Mathf.Max(a.yMin, b.yMin) + 1, y1 = Mathf.Min(a.yMax, b.yMax) - 1;
            if (y1 - y0 < 1) return;
            int y = y0 + rnd.Next(y1 - y0);
            plan.AddDoor(new DoorInfo { cell = new Vector2Int(a.xMax - 1, y), side = Side.East, width = 1, roomA = ra, roomB = rb });
        }

        // windows along every outside wall, evenly spaced and kept off the room corners and doorways
        static void Windows(OfficePlan plan, OfficeTheme theme)
        {
            int ww = Mathf.Max(1, theme.windowWidth), gap = Mathf.Max(1, theme.windowSpacing);
            foreach (var r in plan.rooms)
            {
                var rc = r.rect;
                if (rc.yMin == 0) Run(plan, r, new Vector2Int(rc.xMin, 0), Side.South, rc.width, ww, gap);
                if (rc.yMax == Depth) Run(plan, r, new Vector2Int(rc.xMin, Depth - 1), Side.North, rc.width, ww, gap);
                if (rc.xMin == 0) Run(plan, r, new Vector2Int(0, rc.yMin), Side.West, rc.height, ww, gap);
                if (rc.xMax == Width) Run(plan, r, new Vector2Int(Width - 1, rc.yMin), Side.East, rc.height, ww, gap);
            }
        }

        static void Run(OfficePlan plan, RoomInfo room, Vector2Int start, Side side, int length, int ww, int gap)
        {
            if (room.corridor)
            {
                // corridor ends: one window as wide as the corridor (unless the entrance is there)
                if (plan.DoorAt(start, side) >= 0) return;
                plan.AddWindow(new WindowInfo { cell = start, side = side, width = length, room = room.id });
                return;
            }
            int usable = length - 2;                              // keep one cell clear at each corner
            if (usable < 1) return;
            int w = Mathf.Min(ww, usable);
            int n = Mathf.Max(1, (usable + gap) / (w + gap));
            int total = n * w + (n - 1) * gap;
            while (total > usable && n > 1) { n--; total = n * w + (n - 1) * gap; }
            int offset = 1 + (usable - total) / 2;
            var along = side.Along();
            for (int k = 0; k < n; k++)
            {
                var cell = start + along * (offset + k * (w + gap));
                bool blocked = false;
                for (int j = 0; j < w; j++) if (plan.DoorAt(cell + along * j, side) >= 0) blocked = true;
                if (!blocked) plan.AddWindow(new WindowInfo { cell = cell, side = side, width = w, room = room.id });
            }
        }
    }

    /// <summary>Gives room types to the rooms: the entrance type first, then the minimum counts, then by weight among the types that fit.</summary>
    internal static class TypePicker
    {
        public static bool Fits(RoomType t, RectInt r, int slack = 0)
        {
            int a = Mathf.Min(r.width, r.height), b = Mathf.Max(r.width, r.height);
            int ta = Mathf.Min(t.minSize.x, t.minSize.y), tb = Mathf.Max(t.minSize.x, t.minSize.y);
            int ua = Mathf.Min(t.maxSize.x, t.maxSize.y), ub = Mathf.Max(t.maxSize.x, t.maxSize.y);
            return a >= ta && b >= tb && a <= ua + slack && b <= ub + slack;
        }

        // how far a room is from a type's size range (0 = fits)
        static int Misfit(RoomType t, RectInt r)
        {
            int a = Mathf.Min(r.width, r.height), b = Mathf.Max(r.width, r.height);
            int ta = Mathf.Min(t.minSize.x, t.minSize.y), tb = Mathf.Max(t.minSize.x, t.minSize.y);
            int ua = Mathf.Min(t.maxSize.x, t.maxSize.y), ub = Mathf.Max(t.maxSize.x, t.maxSize.y);
            return Mathf.Max(0, ta - a) + Mathf.Max(0, tb - b) + Mathf.Max(0, a - ua) + Mathf.Max(0, b - ub);
        }

        /// <summary>Assigns a type to every room that is not the corridor. Depths must be computed first.</summary>
        public static void Assign(OfficePlan plan, OfficeTheme theme, System.Random rnd)
        {
            var types = theme.roomTypes;
            var count = new int[types.Count];
            var open = new List<RoomInfo>();
            foreach (var r in plan.rooms)
            {
                if (r.corridor) continue;
                if (r.type >= 0 && r.type < types.Count) count[r.type]++;
                else open.Add(r);
            }
            if (open.Count == 0) return;

            // 1: the entrance type goes to the shallowest room that fits (the first one along the corridor)
            for (int t = 0; t < types.Count; t++)
            {
                var ty = types[t];
                if (ty.corridor || !ty.atEntrance || Full(ty, count[t])) continue;
                RoomInfo best = null;
                foreach (var r in open) if (Fits(ty, r.rect, 2) && (best == null || Depth(r) < Depth(best))) best = r;
                if (best != null) { best.type = t; count[t]++; open.Remove(best); }
            }

            // 2: minimum counts
            for (int t = 0; t < types.Count; t++)
            {
                var ty = types[t];
                if (ty.corridor) continue;
                while (count[t] < ty.minCount && !Full(ty, count[t]))
                {
                    var fitting = open.FindAll(r => Fits(ty, r.rect, 1));
                    if (fitting.Count == 0) break;
                    var pick = fitting[rnd.Next(fitting.Count)];
                    pick.type = t; count[t]++; open.Remove(pick);
                }
            }

            // 3: the rest by weight among the types that fit
            foreach (var r in open)
            {
                float total = 0;
                var weights = new float[types.Count];
                for (int t = 0; t < types.Count; t++)
                {
                    var ty = types[t];
                    if (ty.corridor || ty.atEntrance || Full(ty, count[t]) || !Fits(ty, r.rect)) continue;
                    // every room already of this type lowers its chance a little: a mix, not eight offices
                    float w = ty.weight / (1f + 0.35f * count[t]);
                    weights[t] = w; total += w;
                }
                int chosen = -1;
                if (total > 0)
                {
                    double pickW = rnd.NextDouble() * total;
                    for (int t = 0; t < types.Count; t++) { if (weights[t] <= 0) continue; pickW -= weights[t]; if (pickW <= 0) { chosen = t; break; } }
                    if (chosen < 0) for (int t = types.Count - 1; t >= 0; t--) if (weights[t] > 0) { chosen = t; break; }
                }
                if (chosen < 0)
                {
                    // nothing fits exactly: the closest size (limits ignored)
                    int best = int.MaxValue;
                    for (int t = 0; t < types.Count; t++)
                    {
                        if (types[t].corridor) continue;
                        int m = Misfit(types[t], r.rect) * 4 + (Full(types[t], count[t]) ? 1 : 0);
                        if (m < best) { best = m; chosen = t; }
                    }
                }
                r.type = Mathf.Max(0, chosen);
                count[r.type]++;
            }
        }

        static bool Full(RoomType t, int n) => t.maxCount > 0 && n >= t.maxCount;
        static int Depth(RoomInfo r) => r.depth < 0 ? 999 : r.depth;
    }
}
