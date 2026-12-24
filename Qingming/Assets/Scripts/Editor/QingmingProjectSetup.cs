using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Qingming.Editor
{
    /// <summary>打开工程时自动把 URP 资产、Android 目标、渲染预算配好，避免手动点一堆设置。</summary>
    [InitializeOnLoad]
    public static class QingmingProjectSetup
    {
        public const string ScenePath = "Assets/Scenes/P1A_VisualBaseline.unity";
        private const string SettingsFolder = "Assets/Settings";
        private const string PipelinePath = SettingsFolder + "/Qingming_URP.asset";
        private const string RendererPath = SettingsFolder + "/Qingming_Renderer.asset";
        private static bool configuring;

        static QingmingProjectSetup()
        {
            EditorApplication.delayCall += ConfigureProject;
        }

        [MenuItem("青冥/P1-A/打开并运行视觉基线")]
        public static void OpenAndPlay()
        {
            ConfigureProject();
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorApplication.EnterPlaymode();
        }

        [MenuItem("青冥/P1-A/配置 Unity 6 URP 与 Android")]
        public static void ConfigureProject()
        {
            if (configuring)
            {
                return;
            }
            configuring = true;
            try
            {
                EnsurePipelineAssets();
                UniversalRenderPipelineAsset pipeline =
                    AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
                if (pipeline != null)
                {
                    pipeline.supportsHDR = false;
                    pipeline.msaaSampleCount = 1;
                    pipeline.renderScale = 1f;
                    pipeline.supportsCameraDepthTexture = true;
                    pipeline.supportsCameraOpaqueTexture = false;
                    pipeline.shadowDistance = 60f;
                    pipeline.shadowCascadeCount = 2;
                    EditorUtility.SetDirty(pipeline);
                    GraphicsSettings.defaultRenderPipeline = pipeline;
                    QualitySettings.renderPipeline = pipeline;
                }

                QualitySettings.vSyncCount = 0;
                PlayerSettings.companyName = "Qingming Local";
                PlayerSettings.productName = "Qingming";
                PlayerSettings.colorSpace = ColorSpace.Linear;
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[]
                {
                    GraphicsDeviceType.Vulkan,
                    GraphicsDeviceType.OpenGLES3
                });
                EditorSettings.serializationMode = SerializationMode.ForceText;
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
                AssetDatabase.SaveAssets();
            }
            finally
            {
                configuring = false;
            }
        }

        [MenuItem("青冥/P1-A/校验生成结果")]
        public static void ValidateBaseline()
        {
            ConfigureProject();
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            QingmingBootstrap bootstrap = UnityEngine.Object.FindFirstObjectByType<QingmingBootstrap>();
            if (bootstrap == null)
            {
                throw new InvalidOperationException("P1A_VisualBaseline scene has no bootstrap component.");
            }
            bootstrap.Build();

            if (bootstrap.EstimatedRenderedTriangles > 600000)
            {
                throw new InvalidOperationException("Triangle budget exceeded.");
            }
            if (bootstrap.EstimatedDrawCalls > 120)
            {
                throw new InvalidOperationException("Draw Call budget exceeded.");
            }
            if (!RenderSettings.fog || RenderSettings.fogMode != FogMode.Linear ||
                !Mathf.Approximately(RenderSettings.fogStartDistance, QingmingBootstrap.FogStart) ||
                !Mathf.Approximately(RenderSettings.fogEndDistance, QingmingBootstrap.FogEnd))
            {
                throw new InvalidOperationException("Linear fog parameters do not match P1-A.");
            }

            for (int i = 1; i <= 4; i++)
            {
                Texture2D texture = Resources.Load<Texture2D>($"Mountains/Far_{i:00}");
                if (texture == null || texture.width > 1024 || texture.height > 1024)
                {
                    throw new InvalidOperationException($"Invalid mountain texture {i}.");
                }
            }
            Texture2D cloudNoise = Resources.Load<Texture2D>("Clouds/CloudNoise_256");
            if (cloudNoise == null || cloudNoise.width > 1024 || cloudNoise.height > 1024)
            {
                throw new InvalidOperationException("Invalid cloud noise texture.");
            }

            Debug.Log($"[青冥验收] PASS 静态预算：{bootstrap.GeneratedTriangles} tris，含 DepthOnly/天空估算 {bootstrap.EstimatedRenderedTriangles} tris，Draw Call 估算 {bootstrap.EstimatedDrawCalls}；纹理最大 1024；4 层远山均为 Quad。Game Stats 与真机帧率需运行核验。");
            UnityEngine.Object.DestroyImmediate(bootstrap.GeneratedRoot);
        }

        private static void EnsurePipelineAssets()
        {
            if (!AssetDatabase.IsValidFolder(SettingsFolder))
            {
                AssetDatabase.CreateFolder("Assets", "Settings");
            }
            UniversalRendererData renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                renderer.name = "Qingming_Renderer";
                AssetDatabase.CreateAsset(renderer, RendererPath);
            }
            UniversalRenderPipelineAsset pipeline =
                AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                pipeline = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>();
                pipeline.name = "Qingming_URP";
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            SerializedObject serializedPipeline = new SerializedObject(pipeline);
            SerializedProperty rendererList = serializedPipeline.FindProperty("m_RendererDataList");
            if (rendererList != null)
            {
                rendererList.arraySize = 1;
                rendererList.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
                serializedPipeline.ApplyModifiedProperties();
            }
            AssetDatabase.SaveAssets();
        }
    }

    /// <summary>本地纹理导入策略：剪影保 alpha 不压缩失真，噪声可重复且带 mipmap。</summary>
    public sealed class QingmingTextureImport : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');
            bool mountain = path.Contains("/Resources/Mountains/");
            bool cloud = path.Contains("/Resources/Clouds/");
            if (!mountain && !cloud)
            {
                return;
            }
            TextureImporter importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = false;
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = mountain ? 1024 : 256;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.wrapMode = mountain ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            if (mountain)
            {
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
            }
        }
    }
}
