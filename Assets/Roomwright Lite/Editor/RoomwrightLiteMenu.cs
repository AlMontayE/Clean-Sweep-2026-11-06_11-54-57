using UnityEditor;
using UnityEngine;

namespace Roomwright.Lite.Editor
{
    /// <summary>Menu commands: add a generator to the scene, open the manual, the full version's store page.</summary>
    public static class RoomwrightLiteMenu
    {
        /// <summary>The full Roomwright on the Unity Asset Store.</summary>
        public const string StoreUrl = "https://u3d.as/4gDa";

        [MenuItem("GameObject/Roomwright Lite/Office Generator", false, 10)]
        static void CreateGenerator(MenuCommand command)
        {
            var go = new GameObject("Roomwright Lite Generator");
            GameObjectUtility.SetParentAndAlign(go, command.context as GameObject);
            var gen = go.AddComponent<RoomwrightLiteGenerator>();
            Undo.RegisterCreatedObjectUndo(go, "Create Roomwright Lite Generator");
            Selection.activeObject = go;
            gen.Generate();
        }

        [MenuItem("Tools/Roomwright Lite/Manual", false, 40)]
        static void Manual()
        {
            foreach (var g in AssetDatabase.FindAssets("Roomwright Lite Manual"))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                if (p.EndsWith(".pdf") || p.EndsWith(".md")) { EditorUtility.OpenWithDefaultApp(p); return; }
            }
            EditorUtility.DisplayDialog("Roomwright Lite", "The manual is in Roomwright Lite/Documentation.", "OK");
        }

        [MenuItem("Tools/Roomwright Lite/Full Version on the Asset Store", false, 60)]
        static void Store() => Application.OpenURL(StoreUrl);
    }
}
