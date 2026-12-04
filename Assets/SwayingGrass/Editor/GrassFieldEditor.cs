using UnityEditor;
using UnityEngine;

namespace SwayingGrass.EditorTools
{
    [CustomEditor(typeof(GrassField))]
    public class GrassFieldEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var field = (GrassField)target;
            bool changed = DrawDefaultInspector();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Blades", field.BladeCount.ToString("N0"));
            if (field.material == null)
                EditorGUILayout.HelpBox("Assign a material that uses SwayingGrass/Grass.", MessageType.Warning);
            if (Object.FindAnyObjectByType<GrassSystem>() == null)
                EditorGUILayout.HelpBox("No GrassSystem in the scene: grass will not sway or bend.", MessageType.Warning);

            // Press the button after moving the ground, obstacles or exclusion zones.
            if (GUILayout.Button("Regenerate") || (changed && field.BladeCount < 60000))
                field.Generate();
        }
    }

    public static class GrassMenu
    {
        [MenuItem("GameObject/SwayingGrass/Grass Field", false, 10)]
        static void CreateField()
        {
            if (Object.FindAnyObjectByType<GrassSystem>() == null)
            {
                var system = new GameObject("Grass System").AddComponent<GrassSystem>();
                system.trailShader = AssetDatabase.LoadAssetAtPath<Shader>(ProjectSetup.Root + "/Shaders/GrassTrail.shader");
                Undo.RegisterCreatedObjectUndo(system.gameObject, "Create Grass System");
            }

            var field = new GameObject("Grass Field").AddComponent<GrassField>();
            field.material = AssetDatabase.LoadAssetAtPath<Material>(ProjectSetup.Root + "/Materials/Grass.mat");
            PlaceInView(field.gameObject);
            field.Generate();
        }

        [MenuItem("GameObject/SwayingGrass/Grass Exclusion Zone", false, 11)]
        static void CreateZone()
        {
            var zone = new GameObject("Grass Exclusion Zone").AddComponent<GrassExclusionZone>();
            PlaceInView(zone.gameObject);
        }

        static void PlaceInView(GameObject go)
        {
            if (SceneView.lastActiveSceneView != null)
                go.transform.position = SceneView.lastActiveSceneView.pivot;
            Undo.RegisterCreatedObjectUndo(go, "Create " + go.name);
            Selection.activeGameObject = go;
        }
    }
}
