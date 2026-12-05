using System.Collections.Generic;
using UnityEngine;

namespace Roomwright.Lite
{
    /// <summary>
    /// Builds the scene objects of an <see cref="OfficePlan"/>: walls with real thickness, open doorways with frames,
    /// windows, floors, ceilings and the flat roof, the facade, ceiling lamps and the furniture. Geometry is merged per
    /// room in patches of at most 6 x 6 m (one renderer per patch, a submesh per surface): few draw calls, and every patch
    /// is close enough to its own lamps for forward rendering's per-object light limit.
    /// </summary>
    internal static class OfficeBuilder
    {
        public sealed class Options
        {
            public bool lights = true;
            public bool furniture = true;
            public bool colliders = true;
        }

        const float FrameDepth = 0.05f;       // doorway and window frames inside the opening
        const float Casing = 0.07f;           // architrave width on the wall faces
        const float CasingProud = 0.012f;
        public const float PatchSize = 6f;

        public static LiteBuilding Build(OfficePlan plan, OfficeTheme theme, Transform parent, Options options)
        {
            var root = new GameObject("Roomwright Lite Office");
            root.transform.SetParent(parent, false);
            var building = root.AddComponent<LiteBuilding>();
            building.Init(plan, theme);
            var c = new Context(plan, theme, options, building);

            var shell = new Patches();
            var lamps = new MeshKit();
            Walls(c, shell);
            FloorsAndCeilings(c, shell);
            Canopy(c, shell);
            RoofUnits(c, shell);
            EmitPatches(c, root.transform, "Shell", shell, options.colliders);
            if (options.lights) Lamps(c, lamps, root.transform);
            Emit(root.transform, "Lamps", lamps, false, false);
            if (options.furniture) Furnisher.Furnish(plan, theme, root.transform, options.colliders);
            return building;
        }

        sealed class Context
        {
            public readonly OfficePlan plan;
            public readonly OfficeTheme th;
            public readonly Options options;
            public readonly LiteBuilding building;
            public readonly float cs, H, ti, te;
            public Context(OfficePlan p, OfficeTheme t, Options o, LiteBuilding b)
            {
                plan = p; th = t; options = o; building = b;
                cs = t.cellSize; H = t.wallHeight; ti = t.wallThickness; te = Mathf.Max(t.exteriorThickness, t.wallThickness);
            }
            public RoomType Type(int room) => th.roomTypes[Mathf.Clamp(plan.rooms[room].type, 0, th.roomTypes.Count - 1)];
            public SurfaceStyle WallOf(int room) => room < 0 ? th.facade : Type(room).wall;
            public SurfaceStyle FloorOf(int room) => Type(room).floor;
        }

        /// <summary>Mesh kits per (room, 6 m patch); room -1 is the outside (facade and roof).</summary>
        internal sealed class Patches
        {
            readonly Dictionary<long, (int room, int ix, int iz, MeshKit kit)> map = new Dictionary<long, (int, int, int, MeshKit)>();

            public MeshKit At(int room, float x, float z)
            {
                int ix = Mathf.FloorToInt(x / PatchSize), iz = Mathf.FloorToInt(z / PatchSize);
                long key = ((long)(room + 2) << 40) | ((long)(ix + 50000) << 20) | (long)(iz + 50000);
                if (!map.TryGetValue(key, out var e)) map[key] = e = (room, ix, iz, new MeshKit());
                return e.kit;
            }

            public IEnumerable<(int room, int ix, int iz, MeshKit kit)> All()
            {
                var keys = new List<long>(map.Keys);
                keys.Sort();
                foreach (var k in keys) yield return map[k];
            }
        }

        static void EmitPatches(Context c, Transform parent, string name, Patches patches, bool collider)
        {
            GameObject group = null;
            foreach (var (room, ix, iz, kit) in patches.All())
            {
                if (kit.Empty) continue;
                if (group == null) { group = new GameObject(name); group.transform.SetParent(parent, false); }
                Emit(group.transform, room < 0 ? $"Facade {ix},{iz}" : $"Room {room} {ix},{iz}", kit, collider, true);
            }
        }

        internal static GameObject Emit(Transform parent, string name, MeshKit kit, bool collider, bool shadows)
        {
            if (kit.Empty) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mesh = kit.ToMesh(name, out var surfaces);
            mesh.hideFlags = LiteBuilding.Unsaved;     // made for this building only: released with it
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            var mats = new Material[surfaces.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = SurfaceMaterials.Get(surfaces[i]);
            mr.sharedMaterials = mats;
            mr.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.isStatic = !Application.isPlaying;
            return go;
        }

        // ------------------------------------------------------------------------------------------------ walls

        // one wall run along a grid line: cells on the low side belong to room a, on the high side to room b
        struct Segment
        {
            public bool vertical;     // the line is x = const (wall runs along z)
            public int line;          // x (vertical) or y (horizontal) of the grid line
            public int from, to;      // cell range along the line [from, to)
            public int a, b;
            public int door, window;  // -1 or index
        }

        static void Walls(Context c, Patches kit)
        {
            var b = c.plan.grid.bounds;
            var segs = new List<Segment>();
            int patchCells = Mathf.Max(1, Mathf.RoundToInt(PatchSize / c.cs));
            for (int x = b.xMin; x <= b.xMax; x++) Collect(c, true, x, b.yMin, b.yMax, patchCells, segs);
            for (int y = b.yMin; y <= b.yMax; y++) Collect(c, false, y, b.xMin, b.xMax, patchCells, segs);
            foreach (var s in segs) Wall(c, s, kit);
        }

        static void Edge(Context c, bool vertical, int line, int k, out int a, out int b, out int door, out int window)
        {
            var grid = c.plan.grid;
            var low = vertical ? new Vector2Int(line - 1, k) : new Vector2Int(k, line - 1);
            var high = vertical ? new Vector2Int(line, k) : new Vector2Int(k, line);
            a = grid[low]; b = grid[high];
            door = -1; window = -1;
            if (a == b) return;
            var side = vertical ? Side.East : Side.North;
            var cell = a >= 0 ? low : high;
            var sd = a >= 0 ? side : side.Opposite();
            door = c.plan.DoorAt(cell, sd);
            window = door < 0 ? c.plan.WindowAt(cell, sd) : -1;
        }

        // runs of identical edges; runs also break at patch boundaries so long walls are split between patches
        static void Collect(Context c, bool vertical, int line, int lo, int hi, int patchCells, List<Segment> segs)
        {
            Segment cur = default;
            bool open = false;
            for (int k = lo; k <= hi; k++)
            {
                int a = -1, bb = -1, door = -1, window = -1;
                bool wall = false;
                if (k < hi) { Edge(c, vertical, line, k, out a, out bb, out door, out window); wall = a != bb; }
                bool patchBreak = ((k % patchCells) + patchCells) % patchCells == 0 && door < 0 && window < 0 && cur.door < 0 && cur.window < 0;
                bool same = open && wall && !patchBreak && cur.a == a && cur.b == bb && cur.door == door && cur.window == window;
                if (open && !same) { cur.to = k; segs.Add(cur); open = false; }
                if (wall && !open)
                {
                    cur = new Segment { vertical = vertical, line = line, from = k, a = a, b = bb, door = door, window = window };
                    open = true;
                }
            }
        }

        static void Wall(Context c, Segment s, Patches kit)
        {
            float cs = c.cs, ti = c.ti;
            bool exterior = s.a < 0 || s.b < 0;
            // across the line: interior walls straddle it, exterior walls grow outwards
            float l = s.line * cs;
            float lo = l - ti * 0.5f, hi = l + ti * 0.5f;
            if (s.a < 0) lo = l - (c.te - ti * 0.5f);
            if (s.b < 0) hi = l + (c.te - ti * 0.5f);
            // outside walls rise past the roof slab as a parapet
            float wallTop = exterior ? c.H + c.th.slabThickness + 0.25f : c.H;
            float a0 = s.from * cs, a1 = s.to * cs;

            if (s.door >= 0)
            {
                float dh = c.th.doorHeight;
                Piece(c, kit, s, lo, hi, a0, a1, dh, wallTop, Faces.Sides | Faces.Top | Faces.Bottom, null);
                Frame(c, kit, s, lo, hi, a0, a1, 0f, dh);
                if (exterior) FacadeDetails(c, kit, s, lo, hi, a0, a1, false, 0f, true);
                return;
            }
            if (s.window >= 0)
            {
                float sill = Mathf.Min(c.th.windowSill, c.H - 0.6f), wt = Mathf.Min(c.th.windowTop, c.H - 0.15f);
                Piece(c, kit, s, lo, hi, a0, a1, 0f, sill, Faces.Sides, null);
                Piece(c, kit, s, lo, hi, a0, a1, wt, wallTop, Faces.Sides | Faces.Top | Faces.Bottom, null);
                Window(c, kit, s, lo, hi, a0, a1, sill, wt);
                RoomDetails(c, kit, s, a0, a1, lo, hi, sill);
                if (exterior) FacadeDetails(c, kit, s, lo, hi, a0, a1, true, sill, false);
                return;
            }
            // a plain run: extended at the ends to close corners and junctions, except next to openings
            float e0 = End(c, s, s.from, true), e1 = End(c, s, s.to, false);
            bool jam0 = e0 < 0, jam1 = e1 < 0;
            var faces = Faces.Sides | Faces.Top | (jam0 ? Faces.EndLow : 0) | (jam1 ? Faces.EndHigh : 0);
            float x0 = a0 - Mathf.Max(0, e0), x1 = a1 + Mathf.Max(0, e1);
            Piece(c, kit, s, lo, hi, x0, x1, 0f, wallTop, faces, null);
            RoomDetails(c, kit, s, a0 - (jam0 ? 0 : ti * 0.5f), a1 + (jam1 ? 0 : ti * 0.5f), lo, hi, c.H);
            if (exterior) FacadeDetails(c, kit, s, lo, hi, x0, x1, false, 0f, false);
        }

        // how far a plain run extends past its end at grid position 'at' (negative = an opening is next: no extension, show the jamb)
        static float End(Context c, Segment s, int at, bool start)
        {
            int k = start ? at - 1 : at;
            Edge(c, s.vertical, s.line, k, out int a, out int b, out int door, out int window);
            if (a != b && (door >= 0 || window >= 0)) return -1f;
            // the same wall continues (split only for patches): butt the pieces, no overlap
            if (a == s.a && b == s.b) return 0f;
            bool exterior = s.a < 0 || s.b < 0;
            if (!exterior) return c.ti * 0.5f;
            // the four cells round the vertex: one inside = a convex corner of the outline (close it with the full thickness)
            var grid = c.plan.grid;
            var v = s.vertical ? new Vector2Int(s.line, at) : new Vector2Int(at, s.line);
            int inside = 0;
            if (grid[v.x - 1, v.y - 1] >= 0) inside++;
            if (grid[v.x, v.y - 1] >= 0) inside++;
            if (grid[v.x - 1, v.y] >= 0) inside++;
            if (grid[v.x, v.y] >= 0) inside++;
            return inside == 1 ? c.te - c.ti * 0.5f : c.ti * 0.5f;
        }

        [System.Flags]
        enum Faces { Low = 1, High = 2, Top = 4, Bottom = 8, EndLow = 16, EndHigh = 32, Sides = Low | High }

        // a box of wall across [lo, hi], along [a0, a1], height [y0, y1]; each face goes to the patch of the room it faces
        // (the outside for facade faces); 'all' forces one surface on every face (frames, trim)
        static void Piece(Context c, Patches kit, Segment s, float lo, float hi, float a0, float a1, float y0, float y1, Faces faces, SurfaceStyle all)
        {
            if (a1 - a0 < 1e-4f || y1 - y0 < 1e-4f || hi - lo < 1e-5f) return;
            var lowFace = all ?? c.WallOf(s.a);
            var highFace = all ?? c.WallOf(s.b);
            var topFace = all ?? c.th.wallTop;
            var endFace = all ?? (s.a >= 0 ? c.WallOf(s.a) : c.WallOf(s.b));
            int main = s.a >= 0 ? s.a : s.b;
            float mid = (a0 + a1) * 0.5f, across = (lo + hi) * 0.5f;
            Vector3 min = s.vertical ? new Vector3(lo, y0, a0) : new Vector3(a0, y0, lo);
            Vector3 max = s.vertical ? new Vector3(hi, y1, a1) : new Vector3(a1, y1, hi);
            void Put(int room, float x, float z, SurfaceStyle px, SurfaceStyle nx, SurfaceStyle py, SurfaceStyle ny, SurfaceStyle pz, SurfaceStyle nz)
                => kit.At(room, x, z).Box(min, max, px, nx, py, ny, pz, nz);
            float px0 = s.vertical ? hi : mid, pz0 = s.vertical ? mid : hi, nx0 = s.vertical ? lo : mid, nz0 = s.vertical ? mid : lo;
            if ((faces & Faces.High) != 0)
            {
                if (s.vertical) Put(s.b, px0, pz0, highFace, null, null, null, null, null);
                else Put(s.b, px0, pz0, null, null, null, null, highFace, null);
            }
            if ((faces & Faces.Low) != 0)
            {
                if (s.vertical) Put(s.a, nx0, nz0, null, lowFace, null, null, null, null);
                else Put(s.a, nx0, nz0, null, null, null, null, null, lowFace);
            }
            float cx = s.vertical ? across : mid, cz = s.vertical ? mid : across;
            if ((faces & Faces.Top) != 0) Put(main, cx, cz, null, null, topFace, null, null, null);
            if ((faces & Faces.Bottom) != 0) Put(main, cx, cz, null, null, null, all ?? lowFace, null, null);
            if ((faces & Faces.EndLow) != 0)
            {
                if (s.vertical) Put(main, cx, a0, null, null, null, null, null, endFace);
                else Put(main, a0, cz, null, endFace, null, null, null, null);
            }
            if ((faces & Faces.EndHigh) != 0)
            {
                if (s.vertical) Put(main, cx, a1, null, null, null, null, endFace, null);
                else Put(main, a1, cz, endFace, null, null, null, null, null);
            }
        }

        // frame posts and head inside a doorway, plus architraves on both faces
        static void Frame(Context c, Patches kit, Segment s, float lo, float hi, float a0, float a1, float y0, float y1)
        {
            var trim = c.th.trim;
            float d = FrameDepth;
            var all = Faces.Sides | Faces.Top | Faces.Bottom | Faces.EndLow | Faces.EndHigh;
            Piece(c, kit, s, lo - 0.004f, hi + 0.004f, a0, a0 + d, y0, y1, Faces.Sides | Faces.EndHigh, trim);
            Piece(c, kit, s, lo - 0.004f, hi + 0.004f, a1 - d, a1, y0, y1, Faces.Sides | Faces.EndLow, trim);
            Piece(c, kit, s, lo - 0.004f, hi + 0.004f, a0, a1, y1 - d, y1, Faces.Sides | Faces.Bottom, trim);
            foreach (bool lowSide in new[] { true, false })
            {
                float f0 = lowSide ? lo - CasingProud : hi, f1 = lowSide ? lo : hi + CasingProud;
                Piece(c, kit, s, f0, f1, a0 - Casing, a0, y0, y1 + Casing, all, trim);
                Piece(c, kit, s, f0, f1, a1, a1 + Casing, y0, y1 + Casing, all, trim);
                Piece(c, kit, s, f0, f1, a0 - Casing, a1 + Casing, y1, y1 + Casing, all, trim);
            }
        }

        static void Window(Context c, Patches kit, Segment s, float lo, float hi, float a0, float a1, float sill, float wt)
        {
            var trim = c.th.trim;
            float d = FrameDepth;
            var all = Faces.Sides | Faces.Top | Faces.Bottom | Faces.EndLow | Faces.EndHigh;
            Piece(c, kit, s, lo, hi, a0, a0 + d, sill, wt, Faces.Sides | Faces.EndHigh, trim);
            Piece(c, kit, s, lo, hi, a1 - d, a1, sill, wt, Faces.Sides | Faces.EndLow, trim);
            Piece(c, kit, s, lo, hi, a0, a1, wt - d, wt, Faces.Sides | Faces.Bottom, trim);
            Piece(c, kit, s, lo, hi, a0, a1, sill, sill + d, Faces.Sides | Faces.Top, trim);
            // a mullion every metre and a half
            int bays = Mathf.Max(1, Mathf.RoundToInt((a1 - a0) / 1.4f));
            for (int k = 1; k < bays; k++)
            {
                float m = Mathf.Lerp(a0, a1, k / (float)bays);
                Piece(c, kit, s, lo + 0.03f, hi - 0.03f, m - 0.025f, m + 0.025f, sill, wt, all, trim);
            }
            // inside window board on the room side(s)
            float mid = (lo + hi) * 0.5f;
            if (s.a >= 0) Piece(c, kit, s, lo - 0.04f, mid, a0 - 0.05f, a1 + 0.05f, sill - 0.03f, sill, all, trim);
            if (s.b >= 0) Piece(c, kit, s, mid, hi + 0.04f, a0 - 0.05f, a1 + 0.05f, sill - 0.03f, sill, all, trim);
            // the pane
            Piece(c, kit, s, mid - 0.006f, mid + 0.006f, a0 + d, a1 - d, sill + d, wt - d, Faces.Sides, c.th.glass);
        }

        // skirting on the room faces of a run
        static void RoomDetails(Context c, Patches kit, Segment s, float a0, float a1, float lo, float hi, float maxHeight)
        {
            var th = c.th;
            const float t = 0.014f;
            var all = Faces.Sides | Faces.Top | Faces.EndLow | Faces.EndHigh;
            for (int side = 0; side < 2; side++)
            {
                int room = side == 0 ? s.a : s.b;
                if (room < 0) continue;
                float f0 = side == 0 ? lo - t : hi, f1 = side == 0 ? lo : hi + t;
                if (th.skirtingHeight > 0f) Piece(c, kit, Assign(s, room), f0, f1, a0, a1, 0f, Mathf.Min(th.skirtingHeight, maxHeight), all, th.skirting);
            }
        }

        // a copy of a run whose faces all belong to one room (details stuck on one side of a wall)
        static Segment Assign(Segment s, int room) { s.a = room; s.b = room; return s; }

        // outside the building: base course, window sills, parapet cap, all on the facade faces
        static void FacadeDetails(Context c, Patches kit, Segment s, float lo, float hi, float a0, float a1, bool window, float sill, bool door)
        {
            var th = c.th;
            bool outsideLow = s.a < 0;
            float face = outsideLow ? lo : hi;
            float F(float proud) => outsideLow ? face - proud : face + proud;
            var all = Faces.Sides | Faces.Top | Faces.Bottom | Faces.EndLow | Faces.EndHigh;
            var o = Assign(s, -1);
            if (th.plinthHeight > 0f && !door)
                Piece(c, kit, o, Mathf.Min(face, F(0.03f)), Mathf.Max(face, F(0.03f)), a0, a1, -0.3f, Mathf.Min(th.plinthHeight, window ? sill - 0.1f : th.plinthHeight), all, th.plinth);
            if (window)
                Piece(c, kit, o, Mathf.Min(face, F(0.07f)), Mathf.Max(face, F(0.07f)), a0 - 0.04f, a1 + 0.04f, sill - 0.06f, sill, all, th.facadeTrim);
            float capTop = c.H + th.slabThickness + 0.25f;
            float l0 = Mathf.Min(lo, hi) - 0.03f, l1 = Mathf.Max(lo, hi) + 0.03f;
            Piece(c, kit, o, l0, l1, a0, a1, capTop, capTop + 0.05f, all, th.metal);
        }

        // ------------------------------------------------------------------------------------------------ floors

        // floors and ceilings in each room's patches; the flat roof on the slab with the facade
        static void FloorsAndCeilings(Context c, Patches shell)
        {
            float cs = c.cs, H = c.H;
            foreach (var r in c.plan.rooms)
            {
                var floorSurface = c.FloorOf(r.id);
                foreach (var p in Split(r.rect, cs))
                {
                    float cx = (p.xMin + p.width * 0.5f) * cs, cz = (p.yMin + p.height * 0.5f) * cs;
                    var kit = shell.At(r.id, cx, cz);
                    kit.Horizontal(p.xMin * cs, p.yMin * cs, p.xMax * cs, p.yMax * cs, 0f, true, floorSurface);
                    kit.Horizontal(p.xMin * cs, p.yMin * cs, p.xMax * cs, p.yMax * cs, H, false, c.th.ceiling);
                    shell.At(-1, cx, cz).Horizontal(p.xMin * cs, p.yMin * cs, p.xMax * cs, p.yMax * cs, H + c.th.slabThickness, true, c.th.roof);
                }
            }
        }

        // a rectangle cut along the patch grid
        static IEnumerable<RectInt> Split(RectInt r, float cs)
        {
            int p = Mathf.Max(1, Mathf.RoundToInt(PatchSize / cs));
            for (int x = r.xMin; x < r.xMax;)
            {
                int nx = Mathf.Min(r.xMax, (Mathf.FloorToInt(x / (float)p) + 1) * p);
                for (int y = r.yMin; y < r.yMax;)
                {
                    int ny = Mathf.Min(r.yMax, (Mathf.FloorToInt(y / (float)p) + 1) * p);
                    yield return new RectInt(x, y, nx - x, ny - y);
                    y = ny;
                }
                x = nx;
            }
        }

        // a slab over the entrance
        static void Canopy(Context c, Patches patches)
        {
            foreach (var d in c.plan.doors)
            {
                if (!d.entrance) continue;
                float cs = c.cs;
                bool vertical = d.side == Side.East || d.side == Side.West;
                float line = vertical ? (d.side == Side.East ? d.cell.x + 1 : d.cell.x) * cs : (d.side == Side.North ? d.cell.y + 1 : d.cell.y) * cs;
                float a0 = (vertical ? d.cell.y : d.cell.x) * cs - 0.6f, a1 = (vertical ? d.cell.y + d.width : d.cell.x + d.width) * cs + 0.6f;
                var n = d.side.Normal();
                float out0 = line + (vertical ? n.x : n.z) * (c.te - c.ti * 0.5f), out1 = out0 + (vertical ? n.x : n.z) * 1.5f;
                float y0 = c.th.doorHeight + 0.35f, y1 = y0 + 0.16f;
                float lo = Mathf.Min(out0, out1), hi = Mathf.Max(out0, out1);
                var min = vertical ? new Vector3(lo, y0, a0) : new Vector3(a0, y0, lo);
                var max = vertical ? new Vector3(hi, y1, a1) : new Vector3(a1, y1, hi);
                patches.At(-1, (min.x + max.x) * 0.5f, (min.z + max.z) * 0.5f).Box(min, max, c.th.facadeTrim);
            }
        }

        // two air-conditioning units and a roof hatch on the flat roof (a stream of their own, so the plan's are untouched)
        static void RoofUnits(Context c, Patches patches)
        {
            var b = c.plan.grid.bounds;
            var rnd = new System.Random(c.plan.seed * 92821 + 13);
            float y = c.H + c.th.slabThickness, cs = c.cs;
            float W = b.width * cs, D = b.height * cs;
            var grille = c.th.wallTop;
            // the units side by side along x, near one end, a little off the middle line
            bool east = rnd.Next(2) == 0;
            float x0 = east ? W - 3.6f - (float)rnd.NextDouble() * 2f : 1.6f + (float)rnd.NextDouble() * 2f;
            float z0 = D * 0.5f + (rnd.Next(2) == 0 ? 0.8f : -2.0f);
            for (int i = 0; i < 2; i++)
            {
                float ux = x0 + i * 1.3f;
                var min = new Vector3(ux, y, z0);
                var max = new Vector3(ux + 1.1f, y + 0.95f, z0 + 1.2f);
                var kit = patches.At(-1, (min.x + max.x) * 0.5f, (min.z + max.z) * 0.5f);
                kit.Box(new Vector3(min.x + 0.05f, y, min.z + 0.05f), new Vector3(max.x - 0.05f, y + 0.12f, max.z - 0.05f), grille);
                kit.Chamfer(new Vector3(min.x, y + 0.12f, min.z), max, 0.02f, c.th.metal);
                var fan = new Vector3((min.x + max.x) * 0.5f, max.y, (min.z + max.z) * 0.5f);
                kit.Cylinder(fan, fan + Vector3.up * 0.04f, 0.4f, 24, grille);
                kit.Cylinder(fan + Vector3.up * 0.04f, fan + Vector3.up * 0.07f, 0.08f, 12, c.th.metal);
            }
            // a hatch at the other end
            float hx = east ? 2.2f + (float)rnd.NextDouble() * 3f : W - 3.2f - (float)rnd.NextDouble() * 3f;
            float hz = D * 0.5f - 0.45f + (float)(rnd.NextDouble() - 0.5) * 3f;
            var hk = patches.At(-1, hx + 0.45f, hz + 0.45f);
            hk.Chamfer(new Vector3(hx, y, hz), new Vector3(hx + 0.9f, y + 0.4f, hz + 0.9f), 0.02f, c.th.facadeTrim);
            hk.Box(new Vector3(hx - 0.03f, y + 0.4f, hz - 0.03f), new Vector3(hx + 0.93f, y + 0.45f, hz + 0.93f), c.th.metal);
        }

        // ------------------------------------------------------------------------------------------------ lamps

        static void Lamps(Context c, MeshKit kit, Transform root)
        {
            var th = c.th;
            var lightsRoot = new GameObject("Lights").transform;
            lightsRoot.SetParent(root, false);
            foreach (var r in c.plan.rooms)
            {
                // fittings first, grouped by 6 m patch; then an evenly spread subset of each patch gets real lights
                var patchFittings = new Dictionary<long, List<Vector3>>();
                var order = new List<long>();
                foreach (var pos in LampSpots(c, r))
                {
                    Fixture(th, kit, pos);
                    long patch = ((long)Mathf.FloorToInt(pos.x / PatchSize) << 32) ^ (uint)Mathf.FloorToInt(pos.z / PatchSize);
                    if (!patchFittings.TryGetValue(patch, out var list)) { patchFittings[patch] = list = new List<Vector3>(); order.Add(patch); }
                    list.Add(pos);
                }
                foreach (long patch in order)
                {
                    var list = patchFittings[patch];
                    int limit = th.lightsPerPatch > 0 ? Mathf.Min(th.lightsPerPatch, list.Count) : list.Count;
                    float boost = Mathf.Sqrt(list.Count / (float)Mathf.Max(1, limit));
                    for (int k = 0; k < limit; k++)
                    {
                        var pos = list[Mathf.Min(list.Count - 1, Mathf.FloorToInt((k + 0.5f) * list.Count / limit))];
                        var lg = new GameObject("Lamp");
                        lg.transform.SetParent(lightsRoot, false);
                        lg.transform.localPosition = pos + Vector3.down * 0.35f;
                        var l = lg.AddComponent<Light>();
                        l.type = LightType.Point;
                        l.color = th.lightColour;
                        // the Built-in pipeline lights brighter at the same intensity and range (another falloff)
                        l.intensity = th.lightIntensity * boost * (SurfaceMaterials.Urp ? 1f : 0.6f);
                        l.range = th.lightRange * Mathf.Min(1.4f, boost);
                        l.shadows = LightShadows.None;
                        c.building.lights.Add(l);
                    }
                }
            }
        }

        /// <summary>Where a room's ceiling fittings go: a grid at the lamp spacing.</summary>
        static List<Vector3> LampSpots(Context c, RoomInfo r)
        {
            float spacing = c.th.lampSpacing;
            float w = r.rect.width * c.cs, d = r.rect.height * c.cs;
            int nx = Mathf.Max(1, Mathf.RoundToInt(w / spacing)), nz = Mathf.Max(1, Mathf.RoundToInt(d / spacing));
            var spots = new List<Vector3>();
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                    spots.Add(new Vector3((r.rect.xMin + (i + 0.5f) * r.rect.width / nx) * c.cs, c.H, (r.rect.yMin + (j + 0.5f) * r.rect.height / nz) * c.cs));
            return spots;
        }

        // a square recessed panel
        static void Fixture(OfficeTheme th, MeshKit kit, Vector3 p)
        {
            kit.Box(p + new Vector3(-0.32f, -0.025f, -0.32f), p + new Vector3(0.32f, 0f, 0.32f), th.trim, th.trim, null, null, th.trim, th.trim);
            kit.Box(p + new Vector3(-0.29f, -0.026f, -0.29f), p + new Vector3(0.29f, -0.025f, 0.29f), null, null, null, th.lampGlow, null, null);
        }
    }
}
