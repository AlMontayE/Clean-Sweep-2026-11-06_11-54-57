using System.Collections.Generic;
using UnityEngine;

namespace Roomwright.Lite
{
    /// <summary>A room of a generated office: its type name and where it is.</summary>
    public sealed class LiteRoom
    {
        /// <summary>The room type: Corridor, Office, Meeting Room, Lounge or Archive.</summary>
        public string Name { get; internal set; }
        /// <summary>True for the corridor.</summary>
        public bool IsCorridor { get; internal set; }
        /// <summary>The room's volume in the building's local space (min.y = the floor, size.y = the wall height).</summary>
        public Bounds LocalBounds { get; internal set; }
        internal LiteBuilding owner;

        /// <summary>The room's volume in world space.</summary>
        public Bounds WorldBounds
        {
            get
            {
                var t = owner.transform;
                var lb = LocalBounds;
                var b = new Bounds(t.TransformPoint(lb.center), Vector3.zero);
                var e = lb.extents;
                for (int i = 0; i < 8; i++)
                    b.Encapsulate(t.TransformPoint(lb.center + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z)));
                return b;
            }
        }

        /// <summary>The middle of the floor, in world space.</summary>
        public Vector3 Centre => owner.transform.TransformPoint(new Vector3(LocalBounds.center.x, LocalBounds.min.y, LocalBounds.center.z));

        public override string ToString() => Name;
    }

    /// <summary>
    /// The root of an office made by <see cref="RoomwrightLiteGenerator"/>: its seed, a fingerprint of its plan, its rooms
    /// and its lights.
    /// </summary>
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    public class LiteBuilding : MonoBehaviour
    {
        readonly List<LiteRoom> rooms = new List<LiteRoom>();

        /// <summary>The seed the office was made from.</summary>
        public int Seed { get; private set; }
        /// <summary>A fingerprint of the plan (rooms, doorways, windows): the same seed gives the same value on every machine.</summary>
        public ulong PlanHash { get; private set; }
        /// <summary>The rooms, the corridor first.</summary>
        public IReadOnlyList<LiteRoom> Rooms => rooms;
        /// <summary>The ceiling lamps' lights.</summary>
        public readonly List<Light> lights = new List<Light>();
        /// <summary>Doorways, the entrance included.</summary>
        public int DoorwayCount { get; private set; }
        public int WindowCount { get; private set; }

        /// <summary>The flags of what is made for one building: meshes, and the objects of an edit-mode preview (not saved).</summary>
        internal const HideFlags Unsaved = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;

        internal OfficePlan Plan { get; private set; }

        internal void Init(OfficePlan plan, OfficeTheme theme)
        {
            Plan = plan;
            Seed = plan.seed;
            PlanHash = plan.Hash();
            DoorwayCount = plan.doors.Count;
            WindowCount = plan.windows.Count;
            rooms.Clear();
            float cs = theme.cellSize;
            foreach (var r in plan.rooms)
            {
                var type = theme.roomTypes[Mathf.Clamp(r.type, 0, theme.roomTypes.Count - 1)];
                var min = new Vector3(r.rect.xMin * cs, 0f, r.rect.yMin * cs);
                var max = new Vector3(r.rect.xMax * cs, theme.wallHeight, r.rect.yMax * cs);
                rooms.Add(new LiteRoom { Name = type.name, IsCorridor = r.corridor, LocalBounds = new Bounds((min + max) * 0.5f, max - min), owner = this });
            }
        }

        /// <summary>
        /// Destroys the meshes made for this building (the generator calls it before removing a building, so rebuilding
        /// never piles up meshes).
        /// </summary>
        internal void ReleaseMeshes()
        {
            var dead = new HashSet<Mesh>();
            foreach (var mf in GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null && mf.sharedMesh.hideFlags == Unsaved) dead.Add(mf.sharedMesh);
            foreach (var mc in GetComponentsInChildren<MeshCollider>(true))
                if (mc.sharedMesh != null && mc.sharedMesh.hideFlags == Unsaved) dead.Add(mc.sharedMesh);
            foreach (var m in dead)
            {
                if (Application.isPlaying) Destroy(m);
                else DestroyImmediate(m);
            }
        }
    }
}
