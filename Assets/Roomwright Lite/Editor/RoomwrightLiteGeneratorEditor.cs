using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Roomwright.Lite.Editor
{
    /// <summary>
    /// The generator's inspector: seed with a dice button, Generate and Clear, live preview (regenerates as you change
    /// values) and statistics of the current office.
    /// </summary>
    [CustomEditor(typeof(RoomwrightLiteGenerator))]
    public class RoomwrightLiteGeneratorEditor : UnityEditor.Editor
    {
        const string LiveKey = "RoomwrightLite.LivePreview";
        bool pending;
        GUIStyle note;

        public override void OnInspectorGUI()
        {
            var gen = (RoomwrightLiteGenerator)target;
            serializedObject.Update();

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PropertyField(serializedObject.FindProperty("seed"));
                if (GUILayout.Button(new GUIContent("Dice", "A random seed"), GUILayout.Width(46)))
                {
                    serializedObject.FindProperty("seed").intValue = Random.Range(1, 999999);
                    pending = true;
                }
            }
            EditorGUILayout.PropertyField(serializedObject.FindProperty("randomSeedOnStart"));
            EditorGUILayout.Space(4);
            foreach (var p in new[] { "generateOnStart", "lights", "furniture", "colliders" })
                EditorGUILayout.PropertyField(serializedObject.FindProperty(p));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("onGenerated"));

            bool changed = serializedObject.ApplyModifiedProperties();
            if (changed && EditorPrefs.GetBool(LiveKey, true) && gen.Building != null) pending = true;

            EditorGUILayout.Space(8);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Generate", GUILayout.Height(28))) Regenerate(gen);
                GUI.enabled = gen.Building != null;
                if (GUILayout.Button("Clear", GUILayout.Height(28), GUILayout.Width(70))) { gen.Clear(); SceneView.RepaintAll(); }
                GUI.enabled = true;
            }
            bool live = EditorPrefs.GetBool(LiveKey, true);
            bool nl = EditorGUILayout.ToggleLeft("Live preview (regenerate when values change)", live);
            if (nl != live) EditorPrefs.SetBool(LiveKey, nl);

            if (gen.Building != null) Stats(gen);
            else EditorGUILayout.HelpBox("Edit-mode offices are a preview: they are not saved with the scene (the seed is). At run time the generator builds the same office again from the seed.", MessageType.None);

            EditorGUILayout.Space(6);
            note ??= new GUIStyle(EditorStyles.miniLabel) { wordWrap = true };
            EditorGUILayout.LabelField("Roomwright Lite: one Modern Office floor. The full Roomwright adds 4 themes, houses with roofs, multi-floor, abandoned mode, doors, NavMesh and a room graph.", note);
            if (GUILayout.Button("Roomwright on the Asset Store", EditorStyles.miniButton, GUILayout.Width(190))) Application.OpenURL(RoomwrightLiteMenu.StoreUrl);

            if (pending)
            {
                pending = false;
                EditorApplication.delayCall += () => { if (gen != null) Regenerate(gen); };
            }
        }

        static void Regenerate(RoomwrightLiteGenerator gen)
        {
            gen.Generate();
            SceneView.RepaintAll();
        }

        static void Stats(RoomwrightLiteGenerator gen)
        {
            var b = gen.Building;
            int verts = b.GetComponentsInChildren<MeshFilter>().Sum(m => m.sharedMesh != null ? m.sharedMesh.vertexCount : 0);
            int draws = b.GetComponentsInChildren<MeshRenderer>().Sum(r => r.sharedMaterials.Length);
            string types = string.Join(", ", b.Rooms.Where(r => !r.IsCorridor).GroupBy(r => r.Name).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}"));
            EditorGUILayout.HelpBox(
                $"{b.Rooms.Count} rooms (corridor included), {b.DoorwayCount} doorways, {b.WindowCount} windows, {b.lights.Count} lights\n" +
                $"{types}\n" +
                $"{verts / 1000}k vertices, ~{draws} draw calls • built in {gen.LastMilliseconds:F0} ms • plan {b.PlanHash:X}",
                MessageType.None);
        }
    }
}
