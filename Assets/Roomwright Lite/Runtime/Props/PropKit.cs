using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roomwright.Lite
{
    /// <summary>The office furniture of Roomwright Lite.</summary>
    internal enum OfficeProp
    {
        /// <summary>A desk with a monitor, keyboard and a few things, and an office chair.</summary>
        Workstation,
        FilingCabinet,
        Bookshelf,
        Sideboard,
        Plant,
        Sofa,
        CoffeeTable,
        /// <summary>A long table with office chairs on both sides.</summary>
        MeetingTable,
        Whiteboard,
        WaterCooler,
        /// <summary>A framed print on the wall.</summary>
        Picture,
    }

    /// <summary>
    /// Makes the furniture as meshes (cached per piece and variant): chamfered boxes and cylinders in the office
    /// finishes. Local space: the footprint is centred on the origin, the back faces -z (the wall), the front +z (the room).
    /// </summary>
    internal static class PropKit
    {
        /// <summary>Footprint (x = width, z = depth), height, and the free space wanted in front (metres).</summary>
        public struct Spec
        {
            public Vector3 size;
            public float front;
            public Spec(float w, float h, float d, float frontSpace) { size = new Vector3(w, h, d); front = frontSpace; }
        }

        public static Spec SpecOf(OfficeProp k)
        {
            switch (k)
            {
                case OfficeProp.Workstation: return new Spec(1.4f, 1.25f, 1.35f, 0.4f);
                case OfficeProp.FilingCabinet: return new Spec(0.5f, 1.32f, 0.62f, 0.7f);
                case OfficeProp.Bookshelf: return new Spec(1.0f, 2.0f, 0.36f, 0.6f);
                case OfficeProp.Sideboard: return new Spec(1.4f, 0.8f, 0.46f, 0.6f);
                case OfficeProp.Plant: return new Spec(0.5f, 1.35f, 0.5f, 0.1f);
                case OfficeProp.Sofa: return new Spec(2.0f, 0.82f, 0.9f, 0.7f);
                case OfficeProp.CoffeeTable: return new Spec(1.1f, 0.42f, 0.6f, 0.3f);
                case OfficeProp.MeetingTable: return new Spec(3.4f, 0.96f, 2.5f, 0.5f);
                case OfficeProp.Whiteboard: return new Spec(1.8f, 2.05f, 0.08f, 0.9f);
                case OfficeProp.WaterCooler: return new Spec(0.36f, 1.15f, 0.36f, 0.5f);
                case OfficeProp.Picture: return new Spec(0.9f, 1.88f, 0.04f, 0f);
                default: return new Spec(1, 1, 1, 0.5f);
            }
        }

        /// <summary>Number of different looks made for each piece.</summary>
        public const int Variants = 3;

        static readonly Dictionary<int, MeshKit> kits = new Dictionary<int, MeshKit>();
        static int kitsVersion = -1;

        /// <summary>The geometry of a piece as a kit (to merge into a room's furniture mesh).</summary>
        public static MeshKit Kit(OfficeProp k, int variant, OfficeTheme th)
        {
            if (kitsVersion != OfficeTheme.Version) { kits.Clear(); kitsVersion = OfficeTheme.Version; }
            int key = (int)k * 16 + variant;
            if (kits.TryGetValue(key, out var kit)) return kit;
            kit = new MeshKit();
            var b = new Builder(kit, th, new System.Random((int)k * 7919 + variant * 104729 + 1));
            Make(k, b, SpecOf(k));
            kits[key] = kit;
            return kit;
        }

        /// <summary>Forgets the cached furniture.</summary>
        public static void ClearCache() => kits.Clear();

        // ---------------------------------------------------------------------------------------- building blocks

        sealed class Builder
        {
            public readonly MeshKit k;
            public readonly OfficeTheme th;
            public readonly System.Random rnd;
            public readonly SurfaceStyle wood, fabric, plastic, accent, metal, dark, screen, white, paper, soil, leaf;
            public Builder(MeshKit kit, OfficeTheme theme, System.Random r)
            {
                k = kit; th = theme; rnd = r;
                wood = th.furnitureWood; fabric = th.furnitureFabric; plastic = th.furniturePlastic; accent = th.furnitureAccent; metal = th.metal;
                dark = Shared("dark", () => new SurfaceStyle(new Color(0.08f, 0.085f, 0.09f), 0.55f));
                screen = Shared("screen", () => new SurfaceStyle(new Color(0.05f, 0.06f, 0.07f), 0.9f) { emission = new Color(0.1f, 0.14f, 0.19f) });
                white = Shared("white", () => new SurfaceStyle(new Color(0.93f, 0.93f, 0.91f), 0.6f));
                paper = Shared("paper", () => new SurfaceStyle(new Color(0.86f, 0.84f, 0.78f), 0.1f));
                soil = Shared("soil", () => new SurfaceStyle(new Color(0.18f, 0.13f, 0.1f), 0.05f));
                leaf = Shared("leaf", () => new SurfaceStyle(new Color(0.22f, 0.36f, 0.2f), 0.25f));
            }

            static readonly Dictionary<string, SurfaceStyle> shared = new Dictionary<string, SurfaceStyle>();
            static SurfaceStyle Shared(string name, Func<SurfaceStyle> make) { if (!shared.TryGetValue(name, out var s)) shared[name] = s = make(); return s; }

            // a chamfered block from (x0,y0,z0) to (x1,y1,z1)
            public void B(float x0, float y0, float z0, float x1, float y1, float z1, SurfaceStyle s, float bevel = 0.008f)
                => k.Chamfer(new Vector3(Mathf.Min(x0, x1), Mathf.Min(y0, y1), Mathf.Min(z0, z1)), new Vector3(Mathf.Max(x0, x1), Mathf.Max(y0, y1), Mathf.Max(z0, z1)), bevel, s);
            // a plain block (small parts)
            public void P(float x0, float y0, float z0, float x1, float y1, float z1, SurfaceStyle s)
                => k.Box(new Vector3(Mathf.Min(x0, x1), Mathf.Min(y0, y1), Mathf.Min(z0, z1)), new Vector3(Mathf.Max(x0, x1), Mathf.Max(y0, y1), Mathf.Max(z0, z1)), s);
            public void Leg(float x, float z, float y0, float y1, float r, SurfaceStyle s) => k.Cylinder(new Vector3(x, y0, z), new Vector3(x, y1, z), r, 10, s);
            public void Rod(Vector3 a, Vector3 b, float r, SurfaceStyle s) => k.Cylinder(a, b, r, 8, s);
            public float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            public int I(int n) => rnd.Next(n);
        }

        static SurfaceStyle waterSurface;
        static SurfaceStyle Water => waterSurface ??= new SurfaceStyle(new Color(0.55f, 0.75f, 0.9f, 0.55f), 0.9f) { transparent = true };

        // ---------------------------------------------------------------------------------------- pieces

        static void Make(OfficeProp kind, Builder b, Spec spec)
        {
            float W = spec.size.x, H = spec.size.y, D = spec.size.z, w = W / 2, d = D / 2;
            switch (kind)
            {
                case OfficeProp.Workstation:
                    Desk(b, 0f, W, 0.7f, -d);
                    OfficeChair(b, b.R(-0.15f, 0.15f), -d + 0.95f, b.R(-25f, 25f));
                    break;
                case OfficeProp.Bookshelf: Bookshelf(b, W, H, D); break;
                case OfficeProp.Sideboard:
                    b.B(-w, 0.06f, -d, w, H, d, b.wood);
                    b.P(-w + 0.04f, 0f, -d + 0.04f, w - 0.04f, 0.06f, d - 0.06f, b.dark);
                    for (int i = 1; i < 3; i++) b.P(-w + W * i / 3f - 0.003f, 0.1f, d, -w + W * i / 3f + 0.003f, H - 0.04f, d + 0.004f, b.dark);
                    for (int i = 0; i < 3; i++) b.P(-w + W * (i + 0.5f) / 3f - 0.08f, H - 0.12f, d, -w + W * (i + 0.5f) / 3f + 0.08f, H - 0.1f, d + 0.02f, b.metal);
                    Clutter(b, -w + 0.1f, w - 0.1f, H, -d + 0.08f, d - 0.08f, 2);
                    break;
                case OfficeProp.FilingCabinet:
                    b.B(-w, 0f, -d, w, H, d, b.plastic);
                    for (int i = 0; i < 4; i++)
                    {
                        float y0 = 0.04f + i * (H - 0.06f) / 4f, y1 = y0 + (H - 0.06f) / 4f - 0.02f;
                        b.B(-w + 0.025f, y0, d - 0.01f, w - 0.025f, y1, d + 0.008f, b.plastic, 0.004f);
                        b.P(-0.07f, y1 - 0.08f, d + 0.008f, 0.07f, y1 - 0.06f, d + 0.03f, b.metal);
                    }
                    break;
                case OfficeProp.Sofa: Sofa(b, W, D, 0.82f); break;
                case OfficeProp.CoffeeTable:
                    b.B(-w, H - 0.04f, -d, w, H, d, b.wood, 0.01f);
                    b.B(-w + 0.05f, 0.1f, -d + 0.05f, w - 0.05f, 0.13f, d - 0.05f, b.wood, 0.005f);
                    foreach (var (x, z) in Corners(w - 0.06f, d - 0.06f)) b.Leg(x, z, 0f, H - 0.04f, 0.022f, b.metal);
                    Clutter(b, -w + 0.15f, w - 0.15f, H, -d + 0.1f, d - 0.1f, 2);
                    break;
                case OfficeProp.MeetingTable: MeetingTable(b, 2.4f, 1.1f, 3); break;
                case OfficeProp.Whiteboard:
                    b.B(-w, 0.86f, -d, w, 2.05f, d - 0.02f, b.metal, 0.006f);
                    b.P(-w + 0.03f, 0.89f, d - 0.02f, w - 0.03f, 2.02f, d - 0.012f, b.white);
                    b.P(-w + 0.1f, 0.84f, -d, w - 0.1f, 0.86f, d + 0.05f, b.metal);
                    for (int i = 0; i < 4; i++) b.P(-w + 0.3f + i * 0.12f, 0.86f, d, -w + 0.4f + i * 0.12f, 0.875f, d + 0.015f, i % 2 == 0 ? b.accent : b.dark);
                    break;
                case OfficeProp.Plant: Plant(b); break;
                case OfficeProp.WaterCooler:
                    b.B(-0.17f, 0f, -0.17f, 0.17f, 0.9f, 0.17f, b.white, 0.02f);
                    b.k.Cylinder(new Vector3(0f, 0.9f, 0f), new Vector3(0f, 1.15f, 0f), 0.13f, 14, Water);
                    b.P(-0.06f, 0.62f, 0.17f, 0.06f, 0.7f, 0.2f, b.accent);
                    break;
                case OfficeProp.Picture: Picture(b, d); break;
            }
        }

        static SurfaceStyle[] artPalette;

        // a framed abstract print: a thin frame, a mat, and a few colour fields
        static void Picture(Builder b, float d)
        {
            artPalette ??= new[]
            {
                new SurfaceStyle(new Color(0.78f, 0.6f, 0.32f), 0.2f), new SurfaceStyle(new Color(0.68f, 0.36f, 0.28f), 0.2f),
                new SurfaceStyle(new Color(0.5f, 0.6f, 0.5f), 0.2f), new SurfaceStyle(new Color(0.2f, 0.27f, 0.4f), 0.2f),
                new SurfaceStyle(new Color(0.86f, 0.82f, 0.72f), 0.2f), new SurfaceStyle(new Color(0.12f, 0.13f, 0.14f), 0.2f),
            };
            float w = b.R(0.32f, 0.45f), h = b.R(0.26f, 0.36f), cy = 1.55f;
            if (b.I(3) == 0) { float tmp = w; w = h * 0.9f; h = tmp; }
            var frame = b.I(2) == 0 ? b.dark : b.wood;
            b.B(-w, cy - h, -d, w, cy + h, d, frame, 0.004f);
            b.P(-w + 0.03f, cy - h + 0.03f, d, w - 0.03f, cy + h - 0.03f, d + 0.002f, b.white);
            float ax0 = -w + 0.08f, ax1 = w - 0.08f, ay0 = cy - h + 0.08f, ay1 = cy + h - 0.08f;
            int fields = 2 + b.I(3);
            for (int i = 0; i < fields; i++)
            {
                var col = artPalette[b.I(artPalette.Length)];
                float x0 = Mathf.Lerp(ax0, ax1, b.R(0f, 0.6f)), x1 = Mathf.Lerp(x0, ax1, b.R(0.4f, 1f));
                float y0 = Mathf.Lerp(ay0, ay1, b.R(0f, 0.6f)), y1 = Mathf.Lerp(y0, ay1, b.R(0.4f, 1f));
                b.P(x0, y0, d + 0.002f + i * 0.0015f, x1, y1, d + 0.0035f + i * 0.0015f, col);
            }
        }

        static IEnumerable<(float, float)> Corners(float x, float z) { yield return (-x, -z); yield return (x, -z); yield return (-x, z); yield return (x, z); }

        // a desk with side panels, a monitor, keyboard, mouse and a few things
        static void Desk(Builder b, float cx, float width, float depth, float back)
        {
            float w = width / 2, z0 = back, z1 = back + depth, top = 0.74f;
            b.B(cx - w, top, z0, cx + w, top + 0.025f, z1, b.wood, 0.006f);
            foreach (float x in new[] { cx - w + 0.03f, cx + w - 0.05f }) b.B(x, 0f, z0 + 0.03f, x + 0.02f, top, z1 - 0.03f, b.metal, 0.004f);
            b.B(cx - w + 0.05f, 0.32f, z0 + 0.05f, cx + w - 0.05f, top, z0 + 0.065f, b.metal, 0.004f);
            float mx = cx + b.R(-0.2f, 0.2f);
            b.B(mx - 0.28f, top + 0.12f, z0 + 0.14f, mx + 0.28f, top + 0.46f, z0 + 0.165f, b.dark, 0.006f);
            b.P(mx - 0.265f, top + 0.135f, z0 + 0.165f, mx + 0.265f, top + 0.445f, z0 + 0.167f, b.screen);
            b.P(mx - 0.025f, top + 0.025f, z0 + 0.12f, mx + 0.025f, top + 0.13f, z0 + 0.14f, b.dark);
            b.P(mx - 0.1f, top + 0.025f, z0 + 0.06f, mx + 0.1f, top + 0.035f, z0 + 0.2f, b.dark);
            b.B(mx - 0.22f, top + 0.025f, z0 + 0.33f, mx + 0.22f, top + 0.04f, z0 + 0.47f, b.dark, 0.003f);
            b.B(mx + 0.3f, top + 0.025f, z0 + 0.36f, mx + 0.36f, top + 0.045f, z0 + 0.46f, b.dark, 0.008f);
            Clutter(b, cx - w + 0.08f, mx - 0.35f, top + 0.025f, z0 + 0.1f, z1 - 0.1f, 2);
        }

        static void OfficeChair(Builder b, float x, float z, float yaw)
        {
            var kit = new MeshKit();
            var cb = new Builder(kit, b.th, b.rnd);
            // five-star base, gas column, seat, backrest
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f;
                var tip = new Vector3(Mathf.Cos(a) * 0.3f, 0.06f, Mathf.Sin(a) * 0.3f);
                cb.Rod(new Vector3(0f, 0.08f, 0f), tip, 0.016f, cb.dark);
                kit.Cylinder(tip + new Vector3(0, -0.06f, 0), tip + new Vector3(0, -0.02f, 0), 0.025f, 8, cb.dark);
            }
            kit.Cylinder(new Vector3(0f, 0.08f, 0f), new Vector3(0f, 0.44f, 0f), 0.025f, 10, cb.metal);
            cb.B(-0.25f, 0.44f, -0.24f, 0.25f, 0.52f, 0.25f, cb.fabric, 0.03f);
            cb.B(-0.23f, 0.58f, 0.2f, 0.23f, 0.98f, 0.26f, cb.fabric, 0.03f);
            cb.P(-0.03f, 0.48f, 0.18f, 0.03f, 0.64f, 0.24f, cb.dark);
            // armrests: a post and a pad
            foreach (float s in new[] { -1f, 1f })
            {
                cb.P(s * 0.25f, 0.5f, -0.02f, s * 0.27f, 0.66f, 0.02f, cb.dark);
                cb.B(s * 0.235f, 0.66f, -0.15f, s * 0.285f, 0.69f, 0.08f, cb.dark, 0.008f);
            }
            b.k.Append(kit, new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f));
        }

        static void Bookshelf(Builder b, float W, float H, float D)
        {
            float w = W / 2, d = D / 2;
            b.B(-w, 0f, -d, -w + 0.025f, H, d, b.wood, 0.004f);
            b.B(w - 0.025f, 0f, -d, w, H, d, b.wood, 0.004f);
            b.B(-w, H - 0.025f, -d, w, H, d, b.wood, 0.004f);
            b.P(-w + 0.025f, 0f, -d, w - 0.025f, H - 0.025f, -d + 0.01f, b.wood);
            int shelves = 5;
            for (int s = 0; s < shelves; s++)
            {
                float y = 0.06f + s * (H - 0.1f) / shelves;
                b.B(-w + 0.025f, y, -d + 0.01f, w - 0.025f, y + 0.022f, d, b.wood, 0.003f);
                if (s == 0 && b.I(2) == 0) continue;
                // books: runs of spines of different heights and colours, sometimes a gap
                float x = -w + 0.04f, end = w - 0.04f;
                while (x < end - 0.03f)
                {
                    if (b.I(9) == 0) { x += b.R(0.08f, 0.2f); continue; }
                    float bw = b.R(0.022f, 0.05f), bh = b.R(0.18f, 0.29f), bd = b.R(0.18f, 0.25f);
                    if (x + bw > end) break;
                    var col = b.I(5) switch { 0 => b.accent, 1 => b.dark, 2 => b.paper, 3 => b.fabric, _ => b.wood };
                    b.P(x, y + 0.022f, -d + 0.03f, x + bw, y + 0.022f + bh, -d + 0.03f + bd, col);
                    x += bw + 0.002f;
                }
            }
        }

        static void Sofa(Builder b, float W, float D, float H)
        {
            float w = W / 2, d = D / 2;
            b.B(-w, 0.08f, -d, w, 0.44f, d, b.fabric, 0.04f);
            b.B(-w, 0.08f, -d, w, H, -d + 0.22f, b.fabric, 0.05f);
            foreach (float s in new[] { -1f, 1f }) b.B(s * w - (s > 0 ? 0.18f : 0f), 0.08f, -d, s * w + (s < 0 ? 0.18f : 0f), 0.62f, d, b.fabric, 0.05f);
            int seats = W > 1.4f ? 2 : 1;
            for (int i = 0; i < seats; i++)
            {
                float x0 = -w + 0.19f + i * (W - 0.38f) / seats, x1 = x0 + (W - 0.38f) / seats - 0.01f;
                b.B(x0, 0.44f, -d + 0.22f, x1, 0.56f, d - 0.02f, b.fabric, 0.045f);
                b.B(x0 + 0.02f, 0.5f, -d + 0.2f, x1 - 0.02f, H - 0.04f, -d + 0.36f, b.fabric, 0.05f);
            }
            foreach (var (x, z) in Corners(w - 0.08f, d - 0.08f)) b.P(x - 0.025f, 0f, z - 0.025f, x + 0.025f, 0.08f, z + 0.025f, b.dark);
        }

        static void MeetingTable(Builder b, float tw, float td, int perSide)
        {
            float w = tw / 2, d = td / 2, top = 0.74f;
            b.B(-w, top, -d, w, top + 0.035f, d, b.wood, 0.01f);
            b.B(-w + 0.25f, 0f, -0.08f, w - 0.25f, top, 0.08f, b.metal, 0.01f);
            b.B(-w + 0.2f, 0f, -d + 0.2f, -w + 0.4f, 0.03f, d - 0.2f, b.metal, 0.005f);
            b.B(w - 0.4f, 0f, -d + 0.2f, w - 0.2f, 0.03f, d - 0.2f, b.metal, 0.005f);
            for (int i = 0; i < perSide; i++)
            {
                float x = -w + tw * (i + 0.5f) / perSide;
                OfficeChair(b, x + b.R(-0.05f, 0.05f), -d - 0.42f, 180f + b.R(-12f, 12f));
                OfficeChair(b, x + b.R(-0.05f, 0.05f), d + 0.42f, b.R(-12f, 12f));
            }
            Clutter(b, -w + 0.2f, w - 0.2f, top + 0.035f, -d + 0.15f, d - 0.15f, 3, false);
        }

        static void Plant(Builder b)
        {
            b.k.Cylinder(new Vector3(0f, 0f, 0f), new Vector3(0f, 0.42f, 0f), 0.2f, 16, b.plastic);
            b.k.Cylinder(new Vector3(0f, 0.38f, 0f), new Vector3(0f, 0.4f, 0f), 0.185f, 16, b.soil);
            b.Rod(new Vector3(0f, 0.4f, 0f), new Vector3(0.02f, 0.8f, 0f), 0.015f, b.wood);
            // leaves: flat blades fanning out and up
            int n = 14;
            for (int i = 0; i < n; i++)
            {
                float a = i * 137.5f * Mathf.Deg2Rad, h = 0.55f + (i / (float)n) * 0.7f, len = 0.22f + 0.16f * Mathf.Sin(i * 1.7f);
                var dir = new Vector3(Mathf.Cos(a), 0.55f, Mathf.Sin(a)).normalized;
                var p0 = new Vector3(0f, h, 0f);
                var p1 = p0 + dir * len;
                var side = Vector3.Cross(dir, Vector3.up).normalized * 0.07f;
                var mid = (p0 + p1) * 0.5f + Vector3.up * 0.03f;
                var nrm = Vector3.Cross(side, dir).normalized;
                b.k.Quad(p0, mid + side, p1, mid - side, nrm, b.leaf);
                b.k.Quad(p0, mid - side, p1, mid + side, -nrm, b.leaf);
            }
        }

        // a few things on a surface: mugs, papers, folders, now and then a desk lamp
        static void Clutter(Builder b, float x0, float x1, float y, float z0, float z1, int count, bool lamps = true)
        {
            if (x1 - x0 < 0.2f || z1 - z0 < 0.1f) return;
            for (int i = 0; i < count; i++)
            {
                float x = b.R(x0, x1), z = b.R(z0, z1);
                switch (lamps && b.I(5) == 0 ? 3 : b.I(3))
                {
                    case 0: b.k.Cylinder(new Vector3(x, y, z), new Vector3(x, y + 0.1f, z), 0.04f, 10, b.I(2) == 0 ? b.white : b.accent); break;
                    case 1: b.P(x - 0.11f, y, z - 0.15f, x + 0.11f, y + 0.012f, z + 0.15f, b.paper); break;
                    case 2: b.P(x - 0.1f, y, z - 0.07f, x + 0.1f, y + b.R(0.03f, 0.09f), z + 0.07f, b.I(2) == 0 ? b.dark : b.accent); break;
                    default:
                        b.k.Cylinder(new Vector3(x, y, z), new Vector3(x, y + 0.02f, z), 0.07f, 12, b.dark);
                        b.Rod(new Vector3(x, y + 0.02f, z), new Vector3(x, y + 0.36f, z), 0.008f, b.metal);
                        b.k.Cylinder(new Vector3(x, y + 0.3f, z), new Vector3(x, y + 0.42f, z), 0.09f, 12, b.plastic, true);
                        break;
                }
            }
        }
    }
}
