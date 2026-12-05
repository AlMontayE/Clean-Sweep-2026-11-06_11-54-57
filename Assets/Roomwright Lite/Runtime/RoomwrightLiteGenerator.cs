using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Roomwright.Lite
{
    /// <summary>
    /// Generates a small furnished office under this object from a seed: in the editor (Generate button) or at run time
    /// (<see cref="generateOnStart"/>, or call <see cref="Generate(int)"/>). One floor, a corridor and up to eight rooms
    /// (offices, meeting rooms, a lounge, an archive) with open doorways, windows, ceiling lamps and furniture, in the
    /// Modern Office look. The same seed gives the same office on every machine, so a multiplayer game only needs to
    /// share the seed.
    /// </summary>
    [AddComponentMenu("Roomwright Lite/Roomwright Lite Generator")]
    [DisallowMultipleComponent]
    public class RoomwrightLiteGenerator : MonoBehaviour
    {
        [Tooltip("The same seed always gives the same office.")]
        public int seed = 1;
        [Tooltip("Pick a new seed every time the game starts.")]
        public bool randomSeedOnStart;

        [Header("Build")]
        [Tooltip("Generate when the game starts (edit-mode previews are not saved with the scene; the seed is).")]
        public bool generateOnStart = true;
        [Tooltip("Ceiling lamps with real lights.")]
        public bool lights = true;
        public bool furniture = true;
        [Tooltip("Mesh colliders on walls and floors, box colliders on the furniture.")]
        public bool colliders = true;

        [Header("Events")]
        public UnityEvent<LiteBuilding> onGenerated = new UnityEvent<LiteBuilding>();

        /// <summary>The current office (null until generated).</summary>
        public LiteBuilding Building { get; private set; }
        /// <summary>Time the last generation took (plan, meshes, lamps, furniture), in milliseconds.</summary>
        public float LastMilliseconds { get; private set; }

        void Start()
        {
            if (!generateOnStart) return;
            if (randomSeedOnStart) seed = Environment.TickCount & 0x7FFFFFFF;
            Generate();
        }

        /// <summary>Generates with a new seed.</summary>
        public LiteBuilding Generate(int newSeed)
        {
            seed = newSeed;
            return Generate();
        }

        /// <summary>Removes the current office and builds a new one from the current seed.</summary>
        public LiteBuilding Generate()
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            Clear();
            var theme = OfficeTheme.Get();
            var plan = OfficeLayout.Generate(seed, theme);
            Building = OfficeBuilder.Build(plan, theme, transform, new OfficeBuilder.Options { lights = lights, furniture = furniture, colliders = colliders });
            // an edit-mode office is a preview: the whole hierarchy is left out of the saved scene (the seed is saved)
            if (!Application.isPlaying) foreach (var t in Building.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = LiteBuilding.Unsaved;
            watch.Stop();
            LastMilliseconds = (float)watch.Elapsed.TotalMilliseconds;
            onGenerated?.Invoke(Building);
            return Building;
        }

        /// <summary>Removes the generated office.</summary>
        public void Clear()
        {
            var old = new List<GameObject>();
            foreach (Transform t in transform) if (t.GetComponent<LiteBuilding>() != null) old.Add(t.gameObject);
            foreach (var g in old)
            {
                g.GetComponent<LiteBuilding>().ReleaseMeshes();
                if (Application.isPlaying) Destroy(g); else DestroyImmediate(g);
            }
            Building = null;
        }
    }
}
