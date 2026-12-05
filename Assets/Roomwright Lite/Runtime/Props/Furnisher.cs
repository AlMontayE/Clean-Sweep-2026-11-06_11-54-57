using System.Collections.Generic;
using UnityEngine;

namespace Roomwright.Lite
{
    /// <summary>
    /// Places furniture by the room types' rules: backs against walls, into corners, free-standing in rows, or on the
    /// wall above the furniture; never in front of a doorway, never tall pieces in front of a window, always leaving the
    /// space in front of each piece free, and never walling off part of a room. The pieces are merged into one mesh per
    /// room patch, with box colliders.
    /// </summary>
    internal static class Furnisher
    {
        const float Cell = 0.25f;

        /// <summary>Pieces asked for and pieces placed since the counters were last zeroed (for the tests).</summary>
        public static int Requested, Placed;
        /// <summary>The pieces that found no place since the list was last cleared, as "Room type #id: piece".</summary>
        public static readonly List<string> Missed = new List<string>();

        public static void Furnish(OfficePlan plan, OfficeTheme th, Transform parent, bool colliders)
        {
            var patches = new OfficeBuilder.Patches();
            var root = new GameObject("Furniture");
            root.transform.SetParent(parent, false);
            GameObject collidersGo = null;
            if (colliders)
            {
                collidersGo = new GameObject("Furniture Colliders");
                collidersGo.transform.SetParent(root.transform, false);
            }
            var rnd = new System.Random(plan.seed * 15485863 + 7);
            foreach (var room in plan.rooms)
            {
                var type = th.roomTypes[Mathf.Clamp(room.type, 0, th.roomTypes.Count - 1)];
                var roomRnd = new System.Random(rnd.Next());
                var occ = new Occupancy(plan, th, room);
                foreach (var rule in type.props)
                {
                    if (roomRnd.NextDouble() >= rule.chance) continue;
                    // by floor area when a density is set, otherwise anywhere between min and max
                    int max = Mathf.Max(rule.min, rule.max);
                    int count = rule.perSquareMetre > 0f ? Mathf.Clamp(Mathf.RoundToInt(occ.Area * rule.perSquareMetre), rule.min, max) : roomRnd.Next(rule.min, max + 1);
                    for (int i = 0; i < count; i++)
                    {
                        var piece = Place(th, rule, occ, roomRnd);
                        if (piece != null) Emit(piece, room.id, patches, collidersGo);
                        else if (Missed.Count < 500) Missed.Add($"{type.name} #{room.id} ({room.rect.width}x{room.rect.height}): {rule.kind}");
                    }
                }
            }
            // merged per room patch, like the shell, so each piece is lit by its own room's lamps
            foreach (var (roomId, ix, iz, kit) in patches.All())
                OfficeBuilder.Emit(root.transform, $"Room {roomId} {ix},{iz}", kit, false, true);
        }

        // a piece that found its place
        sealed class Piece
        {
            public MeshKit kit;
            public Vector3 pos, size;
            public float yaw;
            public Rect foot;
            public bool mounted;
        }

        static Piece Place(OfficeTheme th, PropRule rule, Occupancy occ, System.Random rnd)
        {
            var spec = PropKit.SpecOf(rule.kind);
            var size = spec.size;
            float front = spec.front;
            bool mounted = rule.placement == PropPlacement.WallMounted;
            bool tall = size.y > th.windowSill - 0.05f;
            Requested++;
            for (int attempt = 0; attempt < 40; attempt++)
            {
                if (!occ.Candidate(rule.placement, size, front, rule.wallGap, rnd, attempt, out var pos, out var facingWall, out bool turned)) return null;
                var foot = Footprint(pos, size, facingWall, rule.placement, turned, out var frontZone, front);
                if (mounted ? !occ.CanMount(foot, facingWall, 1.15f) : !occ.CanPlace(foot, frontZone, tall)) continue;
                // a piece standing on the floor must leave every doorway reachable from the others (room to walk)
                if (!mounted)
                {
                    var before = occ.Snapshot();
                    occ.Mark(foot, frontZone, size.y);
                    if (!occ.DoorsConnected()) { occ.Restore(before); continue; }
                }
                else occ.MarkMounted(foot, facingWall);
                Placed++;
                return new Piece { kit = PropKit.Kit(rule.kind, rnd.Next(PropKit.Variants), th), pos = pos, size = size, yaw = Yaw(rule.placement, facingWall, turned), foot = foot, mounted = mounted };
            }
            return null;
        }

        // the piece as geometry, merged into its room's patch, with a box collider
        static void Emit(Piece p, int room, OfficeBuilder.Patches patches, GameObject colliders)
        {
            patches.At(room, p.pos.x, p.pos.z).Append(p.kit, p.pos, Quaternion.Euler(0f, p.yaw, 0f));
            if (p.mounted || colliders == null) return;
            var bc = colliders.AddComponent<BoxCollider>();
            bc.center = new Vector3((p.foot.xMin + p.foot.xMax) * 0.5f, p.size.y * 0.5f, (p.foot.yMin + p.foot.yMax) * 0.5f);
            bc.size = new Vector3(p.foot.width, p.size.y, p.foot.height);
        }

        // the yaw that puts a piece's back (-z) against the given wall, or turns a free-standing piece
        static float Yaw(PropPlacement p, Side wall, bool turned)
        {
            if (p == PropPlacement.Centre) return turned ? 90f : 0f;
            var n = wall.Normal();
            return Quaternion.LookRotation(-n).eulerAngles.y;
        }

        static Rect Footprint(Vector3 pos, Vector3 size, Side wall, PropPlacement p, bool turned, out Rect frontZone, float front)
        {
            bool alongZ = p == PropPlacement.Centre ? turned : wall == Side.East || wall == Side.West;
            float wx = alongZ ? size.z : size.x, wz = alongZ ? size.x : size.z;
            var foot = new Rect(pos.x - wx * 0.5f, pos.z - wz * 0.5f, wx, wz);
            frontZone = Rect.zero;
            if (front <= 0f) return foot;
            if (p == PropPlacement.Centre)
            {
                frontZone = new Rect(foot.xMin - front * 0.6f, foot.yMin - front * 0.6f, foot.width + front * 1.2f, foot.height + front * 1.2f);
                return foot;
            }
            var n = wall.Normal();      // points into the wall: the front is the other way
            if (n.x > 0.5f) frontZone = new Rect(foot.xMin - front, foot.yMin, front, foot.height);
            else if (n.x < -0.5f) frontZone = new Rect(foot.xMax, foot.yMin, front, foot.height);
            else if (n.z > 0.5f) frontZone = new Rect(foot.xMin, foot.yMin - front, foot.width, front);
            else frontZone = new Rect(foot.xMin, foot.yMax, foot.width, front);
            return foot;
        }

        /// <summary>A room's floor as a grid of 25 cm cells: free, kept clear, or taken.</summary>
        sealed class Occupancy
        {
            readonly float x0, z0, x1, z1;
            readonly int nx, nz;
            readonly byte[] state;        // 0 free, 1 keep clear (doorway approach, the front of a piece), 2 taken
            readonly bool[] lowOnly;      // in front of a window: only low pieces
            readonly bool[] doorZone;     // in front of a doorway
            readonly bool[] mounted;      // something hangs on the wall here
            readonly float[] height;      // tallest piece standing here
            readonly List<(Side side, float a0, float a1)> walls = new List<(Side, float, float)>();
            readonly List<List<int>> doorCells = new List<List<int>>();   // the cells in front of each doorway
            readonly bool[] startReached;
            public float Area => (x1 - x0) * (z1 - z0);

            public Occupancy(OfficePlan plan, OfficeTheme th, RoomInfo room)
            {
                float cs = th.cellSize, h = th.wallThickness * 0.5f + 0.015f;
                x0 = room.rect.xMin * cs + h; z0 = room.rect.yMin * cs + h;
                x1 = room.rect.xMax * cs - h; z1 = room.rect.yMax * cs - h;
                nx = Mathf.Max(1, Mathf.FloorToInt((x1 - x0) / Cell)); nz = Mathf.Max(1, Mathf.FloorToInt((z1 - z0) / Cell));
                state = new byte[nx * nz];
                lowOnly = new bool[nx * nz];
                doorZone = new bool[nx * nz];
                mounted = new bool[nx * nz];
                height = new float[nx * nz];
                walls.Add((Side.East, z0, z1)); walls.Add((Side.West, z0, z1)); walls.Add((Side.North, x0, x1)); walls.Add((Side.South, x0, x1));

                // keep the approach of every doorway clear, and windows free of tall pieces
                foreach (var d in plan.doors)
                {
                    if (d.roomA != room.id && d.roomB != room.id) continue;
                    var zone = OpeningZone(d.cell, d.side, d.width, room.id == d.roomA, cs, d.width * cs + 0.3f, 1.15f);
                    Fill(zone, 1, false);
                    Range(zone, out int di0, out int di1, out int dj0, out int dj1);
                    var cells = new List<int>();
                    for (int i = di0; i < di1; i++) for (int j = dj0; j < dj1; j++) { doorZone[j * nx + i] = true; cells.Add(j * nx + i); }
                    if (cells.Count > 0) doorCells.Add(cells);
                }
                foreach (var w in plan.windows)
                {
                    if (w.room != room.id) continue;
                    var zone = OpeningZone(w.cell, w.side, w.width, true, cs, w.width * cs + 0.2f, 0.7f);
                    Fill(zone, 0, true);
                }
                // the corridor keeps its middle free
                if (room.corridor)
                {
                    bool longX = (x1 - x0) > (z1 - z0);
                    float mid = longX ? (z0 + z1) * 0.5f : (x0 + x1) * 0.5f;
                    float half = Mathf.Max(0.4f, ((longX ? z1 - z0 : x1 - x0) - 1.0f) * 0.5f);
                    var r = longX ? new Rect(x0, mid - half, x1 - x0, half * 2) : new Rect(mid - half, z0, half * 2, z1 - z0);
                    Fill(r, 1, false);
                }
                startReached = ZonesReached();
            }

            // the strip inside the room in front of an opening on its wall
            static Rect OpeningZone(Vector2Int cell, Side side, int count, bool cellInRoom, float cs, float width, float depth)
            {
                bool vertical = side == Side.East || side == Side.West;
                float line = vertical ? (side == Side.East ? cell.x + 1 : cell.x) * cs : (side == Side.North ? cell.y + 1 : cell.y) * cs;
                float a0 = (vertical ? cell.y : cell.x) * cs, a1 = a0 + count * cs;
                float mid = (a0 + a1) * 0.5f;
                // into the room: away from the side the opening faces if the cell is ours, towards it otherwise
                var n = side.Normal();
                float sign = cellInRoom ? -1f : 1f;
                float dir = vertical ? n.x * sign : n.z * sign;
                float c0 = dir > 0 ? line : line - depth, c1 = dir > 0 ? line + depth : line;
                return vertical ? new Rect(c0, mid - width * 0.5f, c1 - c0, width) : new Rect(mid - width * 0.5f, c0, width, c1 - c0);
            }

            void Fill(Rect r, byte value, bool low)
            {
                Range(r, out int i0, out int i1, out int j0, out int j1);
                for (int i = i0; i < i1; i++)
                    for (int j = j0; j < j1; j++)
                    {
                        int k = j * nx + i;
                        if (low) lowOnly[k] = true;
                        else state[k] = (byte)Mathf.Max(state[k], value);
                    }
            }

            void Range(Rect r, out int i0, out int i1, out int j0, out int j1)
            {
                i0 = Mathf.Clamp(Mathf.FloorToInt((r.xMin - x0) / Cell + 0.001f), 0, nx);
                i1 = Mathf.Clamp(Mathf.CeilToInt((r.xMax - x0) / Cell - 0.001f), 0, nx);
                j0 = Mathf.Clamp(Mathf.FloorToInt((r.yMin - z0) / Cell + 0.001f), 0, nz);
                j1 = Mathf.Clamp(Mathf.CeilToInt((r.yMax - z0) / Cell - 0.001f), 0, nz);
            }

            bool Inside(Rect r) => r.xMin >= x0 - 0.001f && r.xMax <= x1 + 0.001f && r.yMin >= z0 - 0.001f && r.yMax <= z1 + 0.001f;

            public bool CanPlace(Rect foot, Rect front, bool tall)
            {
                if (!Inside(foot)) return false;
                Range(foot, out int i0, out int i1, out int j0, out int j1);
                for (int i = i0; i < i1; i++)
                    for (int j = j0; j < j1; j++)
                    {
                        int k = j * nx + i;
                        if (state[k] != 0 || (tall && lowOnly[k])) return false;
                    }
                if (front.width > 0f)
                {
                    // the space in front may overlap other clear zones but nothing placed (and must stay in the room)
                    var clipped = Rect.MinMaxRect(Mathf.Max(front.xMin, x0), Mathf.Max(front.yMin, z0), Mathf.Min(front.xMax, x1), Mathf.Min(front.yMax, z1));
                    if (clipped.width < front.width * 0.6f && clipped.height < front.height * 0.6f) return false;
                    Range(clipped, out i0, out i1, out j0, out j1);
                    for (int i = i0; i < i1; i++)
                        for (int j = j0; j < j1; j++)
                            if (state[j * nx + i] == 2) return false;
                }
                return true;
            }

            public void Mark(Rect foot, Rect front, float h)
            {
                Fill(foot, 2, false);
                if (front.width > 0f) Fill(front, 1, false);
                Range(foot, out int i0, out int i1, out int j0, out int j1);
                for (int i = i0; i < i1; i++) for (int j = j0; j < j1; j++) height[j * nx + i] = Mathf.Max(height[j * nx + i], h);
            }

            // the floor strip under a wall-mounted piece (35 cm deep from the wall)
            static Rect Strip(Rect foot, Side wall)
            {
                const float depth = 0.35f;
                switch (wall)
                {
                    case Side.East: return new Rect(foot.xMax - depth, foot.yMin, depth, foot.height);
                    case Side.West: return new Rect(foot.xMin, foot.yMin, depth, foot.height);
                    case Side.North: return new Rect(foot.xMin, foot.yMax - depth, foot.width, depth);
                    default: return new Rect(foot.xMin, foot.yMin, foot.width, depth);
                }
            }

            /// <summary>A wall spot is free for a picture: no doorway, no window, nothing hung, nothing taller than <paramref name="clearHeight"/> below.</summary>
            public bool CanMount(Rect foot, Side wall, float clearHeight)
            {
                if (!Inside(foot)) return false;
                Range(Strip(foot, wall), out int i0, out int i1, out int j0, out int j1);
                for (int i = i0; i < i1; i++)
                    for (int j = j0; j < j1; j++)
                    {
                        int k = j * nx + i;
                        if (doorZone[k] || lowOnly[k] || mounted[k] || height[k] > clearHeight) return false;
                    }
                return true;
            }

            public void MarkMounted(Rect foot, Side wall)
            {
                var s = Strip(foot, wall);
                // keep a little air between pictures
                s = new Rect(s.xMin - 0.3f, s.yMin - 0.3f, s.width + 0.6f, s.height + 0.6f);
                Range(s, out int i0, out int i1, out int j0, out int j1);
                for (int i = i0; i < i1; i++) for (int j = j0; j < j1; j++) mounted[j * nx + i] = true;
            }

            public (byte[] state, float[] height) Snapshot() => ((byte[])state.Clone(), (float[])height.Clone());

            public void Restore((byte[] state, float[] height) s)
            {
                System.Array.Copy(s.state, state, state.Length);
                System.Array.Copy(s.height, height, height.Length);
            }

            // a person fits here: nothing taken within one cell (so a gap needs three free cells, 75 cm)
            bool Walkable(int i, int j)
            {
                for (int a = i - 1; a <= i + 1; a++)
                    for (int b = j - 1; b <= j + 1; b++)
                        if (a < 0 || b < 0 || a >= nx || b >= nz || state[b * nx + a] == 2) return false;
                return true;
            }

            // the cells a person can walk to from the first doorway that has room to stand in
            bool[] Reach()
            {
                var seen = new bool[nx * nz];
                var queue = new Queue<int>();
                foreach (var zone in doorCells)
                {
                    foreach (int k in zone) if (!seen[k] && Walkable(k % nx, k / nx)) { seen[k] = true; queue.Enqueue(k); }
                    if (queue.Count > 0) break;
                }
                while (queue.Count > 0)
                {
                    int k = queue.Dequeue(), i = k % nx, j = k / nx;
                    for (int s = 0; s < 4; s++)
                    {
                        int a = i + (s == 0 ? 1 : s == 1 ? -1 : 0), b = j + (s == 2 ? 1 : s == 3 ? -1 : 0);
                        if (a < 0 || b < 0 || a >= nx || b >= nz) continue;
                        int n = b * nx + a;
                        if (seen[n] || !Walkable(a, b)) continue;
                        seen[n] = true;
                        queue.Enqueue(n);
                    }
                }
                return seen;
            }

            bool[] ZonesReached()
            {
                var seen = Reach();
                var reached = new bool[doorCells.Count];
                for (int z = 0; z < doorCells.Count; z++)
                    foreach (int k in doorCells[z]) if (seen[k]) { reached[z] = true; break; }
                return reached;
            }

            /// <summary>
            /// Every doorway that could be walked to in the empty room still can be, from the others, and most of the free
            /// floor (four fifths) is still reached from the doorways: no pieces walling off the room.
            /// </summary>
            public bool DoorsConnected()
            {
                if (doorCells.Count == 0) return true;
                var seen = Reach();
                for (int z = 0; z < doorCells.Count; z++)
                {
                    if (!startReached[z]) continue;
                    bool reached = false;
                    foreach (int k in doorCells[z]) if (seen[k]) { reached = true; break; }
                    if (!reached) return false;
                }
                int walkable = 0, got = 0;
                for (int j = 0; j < nz; j++)
                    for (int i = 0; i < nx; i++)
                        if (Walkable(i, j)) { walkable++; if (seen[j * nx + i]) got++; }
                return got >= walkable * 0.8f;
            }

            /// <summary>A position (floor centre of the piece) for a placement, with the wall it backs against.</summary>
            public bool Candidate(PropPlacement p, Vector3 size, float front, float gap, System.Random rnd, int attempt, out Vector3 pos, out Side wall, out bool turned)
            {
                pos = default; wall = Side.North; turned = false;
                float w = size.x, d = size.z;
                switch (p)
                {
                    case PropPlacement.AgainstWall:
                    case PropPlacement.WallMounted:
                    {
                        // a wall weighted by its length, a spot along it
                        float total = 0;
                        foreach (var wl in walls) total += Mathf.Max(0, wl.a1 - wl.a0 - w);
                        if (total <= 0) return false;
                        double pick = rnd.NextDouble() * total;
                        foreach (var wl in walls)
                        {
                            float len = Mathf.Max(0, wl.a1 - wl.a0 - w);
                            if (len <= 0) continue;
                            if (pick > len) { pick -= len; continue; }
                            float along = wl.a0 + w * 0.5f + Snap((float)pick);
                            wall = wl.side;
                            pos = AtWall(wl.side, along, d, gap);
                            return true;
                        }
                        return false;
                    }
                    case PropPlacement.Corner:
                    {
                        int corner = rnd.Next(4);
                        bool east = (corner & 1) == 1, north = (corner & 2) == 2;
                        // back against the east/west wall or the north/south wall
                        if (rnd.Next(2) == 0)
                        {
                            wall = east ? Side.East : Side.West;
                            float along = north ? z1 - w * 0.5f - 0.02f : z0 + w * 0.5f + 0.02f;
                            pos = AtWall(wall, along, d, gap);
                        }
                        else
                        {
                            wall = north ? Side.North : Side.South;
                            float along = east ? x1 - w * 0.5f - 0.02f : x0 + w * 0.5f + 0.02f;
                            pos = AtWall(wall, along, d, gap);
                        }
                        return true;
                    }
                    default:
                    {
                        // free-standing, some air to the walls: turned the way that fits more of them in rows (else the
                        // long side along the room's long side), the other way on some tries
                        float margin = Mathf.Max(0.45f, front), between = Mathf.Max(0.9f, front * 1.2f);
                        bool along = (x1 - x0 >= z1 - z0) != (w >= d);
                        turned = (Nodes(!along) > Nodes(along) ? !along : along) ^ (attempt % 4 == 3);
                        float ax, bx, az, bz;
                        if (!Span(turned, out ax, out bx, out az, out bz))
                        {
                            turned = !turned;
                            if (!Span(turned, out ax, out bx, out az, out bz)) return false;
                        }
                        float fx = turned ? d : w, fz = turned ? w : d;
                        if (attempt >= 12)
                        {
                            pos = new Vector3(Snap(Mathf.Lerp(ax, bx, (float)rnd.NextDouble())), 0f, Snap(Mathf.Lerp(az, bz, (float)rnd.NextDouble())));
                            return true;
                        }
                        // on a grid centred in the room; the first tries take the node nearest the middle
                        float sx = fx + between, sz = fz + between;
                        int gx = 1 + Mathf.FloorToInt((bx - ax) / sx), gz = 1 + Mathf.FloorToInt((bz - az) / sz);
                        int gi = attempt < 2 ? (gx - 1) / 2 : rnd.Next(gx), gj = attempt < 2 ? (gz - 1) / 2 : rnd.Next(gz);
                        pos = new Vector3(Snap((ax + bx) * 0.5f + (gi - (gx - 1) * 0.5f) * sx), 0f, Snap((az + bz) * 0.5f + (gj - (gz - 1) * 0.5f) * sz));
                        return true;

                        bool Span(bool t, out float a0, out float a1, out float b0, out float b1)
                        {
                            float ex = t ? d : w, ez = t ? w : d;
                            a0 = x0 + margin + ex * 0.5f; a1 = x1 - margin - ex * 0.5f; b0 = z0 + margin + ez * 0.5f; b1 = z1 - margin - ez * 0.5f;
                            return a1 >= a0 && b1 >= b0;
                        }

                        int Nodes(bool t)
                        {
                            if (!Span(t, out float a0, out float a1, out float b0, out float b1)) return 0;
                            float ex = t ? d : w, ez = t ? w : d;
                            return (1 + Mathf.FloorToInt((a1 - a0) / (ex + between))) * (1 + Mathf.FloorToInt((b1 - b0) / (ez + between)));
                        }
                    }
                }
            }

            static float Snap(float v) => Mathf.Round(v / 0.05f) * 0.05f;

            Vector3 AtWall(Side side, float along, float depth, float gap)
            {
                switch (side)
                {
                    case Side.East: return new Vector3(x1 - gap - depth * 0.5f, 0f, along);
                    case Side.West: return new Vector3(x0 + gap + depth * 0.5f, 0f, along);
                    case Side.North: return new Vector3(along, 0f, z1 - gap - depth * 0.5f);
                    default: return new Vector3(along, 0f, z0 + gap + depth * 0.5f);
                }
            }
        }
    }
}
