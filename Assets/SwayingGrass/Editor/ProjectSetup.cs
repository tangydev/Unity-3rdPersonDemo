using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SwayingGrass.EditorTools
{
    /// <summary>
    /// Runs once, the first time the project is opened: configures the render pipeline
    /// and builds the demo scene. After the scene exists it never runs by itself again.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        public const string Root = "Assets/SwayingGrass";

        static ProjectSetup()
        {
            EditorApplication.delayCall += FirstRun;
        }

        static void FirstRun()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(DemoSceneBuilder.ScenePath)) return;

            // Wait until Unity has finished importing, shaders included.
            if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
                AssetDatabase.LoadAssetAtPath<Shader>(Root + "/Shaders/Grass.shader") == null)
            {
                EditorApplication.delayCall += FirstRun;
                return;
            }

            SetUpRendering();
            DemoSceneBuilder.Build();
        }

        [MenuItem("Tools/SwayingGrass/Set Up Render Pipeline")]
        public static void SetUpRendering()
        {
            PlayerSettings.colorSpace = ColorSpace.Linear;
            EnsureFolder(Root + "/Settings");

            string assetPath = Root + "/Settings/URP_Asset.asset";
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create();
                AssetDatabase.CreateAsset(pipeline, assetPath);

                var renderer = (UniversalRendererData)pipeline.LoadBuiltinRendererData();
                renderer.renderingMode = UnityEngine.Rendering.Universal.RenderingMode.ForwardPlus; // many lanterns
                EditorUtility.SetDirty(renderer);
                AssetDatabase.MoveAsset(AssetDatabase.GetAssetPath(renderer), Root + "/Settings/URP_Renderer.asset");

                pipeline.supportsHDR = true;               // needed for bloom
                pipeline.msaaSampleCount = 4;              // smooths grass edges
                pipeline.shadowDistance = 70f;
                pipeline.shadowCascadeCount = 3;
                pipeline.mainLightShadowmapResolution = 2048;

                // Soft shadows has no public setter, so write the serialized field.
                var serialized = new SerializedObject(pipeline);
                serialized.FindProperty("m_SoftShadowsSupported").boolValue = true;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(pipeline);
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            int level = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(level, true);
            AssetDatabase.SaveAssets();
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
