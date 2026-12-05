using UnityEngine;

namespace Roomwright.Lite.Demo
{
    /// <summary>
    /// The Roomwright Lite showcase: generates small offices and lets you look at them, from outside with an orbit camera
    /// or on foot inside. Space builds a new office from a random seed.
    /// </summary>
    public class RoomwrightLiteDemo : MonoBehaviour
    {
        /// <summary>The full Roomwright on the Unity Asset Store.</summary>
        public const string StoreUrl = "https://u3d.as/4gDa";

        public RoomwrightLiteGenerator generator;
        public LiteOrbitCamera overview;
        public LiteWalker walker;
        [Tooltip("Ground under the office (its material is made at run time for the render pipeline in use).")]
        public Renderer ground;
        public Color groundColour = new Color(0.66f, 0.66f, 0.64f);
        [Tooltip("A flat quad laid under the office as a soft contact shadow.")]
        public Renderer groundShadow;
        public Texture2D groundShadowTexture;
        [Range(0f, 1f)] public float groundShadowStrength = 0.42f;
        public int startSeed = 7;

        bool walking, showHelp = true;
        Rect panelRect;

        public LiteBuilding Building => generator != null ? generator.Building : null;
        public bool Walking => walking;

        void Start()
        {
            if (walker != null) walker.gameObject.SetActive(false);
            if (ground != null) ground.sharedMaterial = SurfaceMaterials.Get(new SurfaceStyle(groundColour, 0.12f));
            if (groundShadow != null) groundShadow.sharedMaterial = SurfaceMaterials.Get(new SurfaceStyle(new Color(0f, 0f, 0f, groundShadowStrength), 0f) { texture = groundShadowTexture, transparent = true });
            Build(startSeed);
        }

        /// <summary>A new office from a seed (the same seed always gives the same office).</summary>
        public void Build(int seed)
        {
            if (generator == null) return;
            generator.Generate(seed);
            var b = Building;
            if (b == null) return;
            var foot = Footprint();
            if (groundShadow != null)
            {
                groundShadow.transform.SetPositionAndRotation(new Vector3(foot.center.x, foot.min.y - 0.012f, foot.center.z), Quaternion.Euler(90f, 0f, 0f));
                groundShadow.transform.localScale = new Vector3(foot.size.x + 9f, foot.size.z + 9f, 1f);
            }
            if (walking) walker.Place(StartPose());
            if (overview != null) overview.Frame(foot, !Application.isPlaying || Time.frameCount < 3);
        }

        /// <summary>Back to the overview, or inside through the entrance.</summary>
        public void SetWalking(bool on)
        {
            if (walker == null || Building == null) return;
            walking = on;
            walker.gameObject.SetActive(on);
            if (overview != null) overview.gameObject.SetActive(!on);
            if (on) walker.Place(StartPose());
            else if (overview != null) overview.Frame(Footprint(), false);
        }

        /// <summary>The office's floor area in world space (y = the floor).</summary>
        public Bounds Footprint()
        {
            var b = Building;
            var bb = new Bounds(b.transform.position, Vector3.one);
            bool any = false;
            foreach (var r in b.Rooms)
            {
                if (!any) { bb = r.WorldBounds; any = true; } else bb.Encapsulate(r.WorldBounds);
            }
            bb.center = new Vector3(bb.center.x, bb.min.y, bb.center.z);
            return bb;
        }

        /// <summary>Just outside the entrance, which is always at the west end of the corridor, looking in.</summary>
        public Pose StartPose()
        {
            var b = Building;
            LiteRoom corridor = null;
            foreach (var r in b.Rooms) if (r.IsCorridor) { corridor = r; break; }
            if (corridor == null) return new Pose(b.transform.position, b.transform.rotation);
            var lb = corridor.LocalBounds;
            var t = b.transform;
            return new Pose(t.TransformPoint(new Vector3(lb.min.x - 2.2f, lb.min.y, lb.center.z)), t.rotation * Quaternion.LookRotation(Vector3.right));
        }

        void Update()
        {
            if (generator == null) return;
            if (LiteDemoInput.Down(LiteDemoKey.Space)) Build(Random.Range(1, 1000000));
            if (LiteDemoInput.Down(LiteDemoKey.F) || (walking && LiteDemoInput.Down(LiteDemoKey.Escape))) SetWalking(!walking);
            if (LiteDemoInput.Down(LiteDemoKey.H)) showHelp = !showHelp;
            // no turning the camera while the mouse is over the panel (its button)
            if (overview != null)
            {
                var m = LiteDemoInput.MousePosition;
                overview.acceptInput = !panelRect.Contains(new Vector2(m.x, Screen.height - m.y));
            }
        }

        // ------------------------------------------------------------------------------------------------ panel

        GUIStyle panel, title, body, small, note, button;
        Texture2D panelTex, buttonTex, buttonHover;

        static Texture2D Pixel(Color c)
        {
            var t = new Texture2D(1, 1) { hideFlags = HideFlags.DontSave };
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        void Styles()
        {
            if (panel != null) return;
            panelTex = Pixel(new Color(0.07f, 0.075f, 0.085f, 0.86f));
            buttonTex = Pixel(new Color(0.85f, 0.63f, 0.25f, 1f));
            buttonHover = Pixel(new Color(0.93f, 0.71f, 0.32f, 1f));
            panel = new GUIStyle { normal = { background = panelTex }, padding = new RectOffset(18, 18, 14, 16) };
            title = new GUIStyle(GUI.skin.label) { fontSize = 19, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.95f, 0.95f, 0.93f) } };
            body = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true, normal = { textColor = new Color(0.86f, 0.87f, 0.86f) } };
            small = new GUIStyle(body) { fontSize = 12, normal = { textColor = new Color(0.62f, 0.65f, 0.66f) } };
            note = new GUIStyle(body) { fontSize = 12, normal = { textColor = new Color(0.9f, 0.82f, 0.62f) } };
            button = new GUIStyle(GUI.skin.button) { fontSize = 12, fontStyle = FontStyle.Bold, fixedHeight = 26, normal = { background = buttonTex, textColor = new Color(0.1f, 0.1f, 0.11f) }, hover = { background = buttonHover, textColor = new Color(0.1f, 0.1f, 0.11f) }, active = { background = buttonHover, textColor = Color.black } };
        }

        void OnGUI()
        {
            if (generator == null || Building == null) return;
            Styles();
            float scale = Mathf.Max(0.75f, Screen.height / 1080f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float h = Screen.height / scale;
            var b = Building;

            GUILayout.BeginArea(new Rect(20, 20, 330, h - 40));
            GUILayout.BeginVertical(panel);
            GUILayout.Label("ROOMWRIGHT LITE", title);
            GUILayout.Label("Procedural office interiors", small);
            GUILayout.Space(10);
            GUILayout.Label("Modern Office  ·  one floor", body);
            GUILayout.Label($"Seed {generator.seed}  ·  built in {generator.LastMilliseconds:F0} ms", body);
            GUILayout.Label($"{b.Rooms.Count} rooms, {b.DoorwayCount} doorways, {b.WindowCount} windows, {b.lights.Count} lights", body);
            if (showHelp)
            {
                GUILayout.Space(10);
                if (walking)
                    GUILayout.Label("WASD walk, mouse look, Shift hurry\nF or Esc back to the overview  ·  Space new office\nH hide help", small);
                else
                    GUILayout.Label("Drag to turn, scroll to zoom, middle-drag to pan\nSpace new office  ·  F walk inside  ·  H hide help", small);
            }
            GUILayout.Space(12);
            GUILayout.Label("Full version: 4 themes, houses with roofs, multi-floor, abandoned mode, doors, NavMesh, room graph", note);
            GUILayout.Space(4);
            if (GUILayout.Button("Roomwright on the Asset Store", button)) Application.OpenURL(StoreUrl);
            GUILayout.EndVertical();
            if (Event.current.type == EventType.Repaint)
            {
                var r = GUILayoutUtility.GetLastRect();
                panelRect = new Rect((20 + r.x) * scale, (20 + r.y) * scale, r.width * scale, r.height * scale);
            }
            GUILayout.EndArea();
        }

        void OnDestroy()
        {
            if (panelTex != null) Destroy(panelTex);
            if (buttonTex != null) Destroy(buttonTex);
            if (buttonHover != null) Destroy(buttonHover);
        }
    }
}
