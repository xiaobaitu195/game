using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Qingming
{
    /// <summary>
    /// P1-A 视觉基线：出生点山台 + 青石长阶 + 四层远山剪影 + 线性雾 + 三层云海。
    /// 全部几何在运行时程序化生成，不依赖任何外部模型资产。
    /// </summary>
    public sealed class QingmingBootstrap : MonoBehaviour
    {
        public const int StepCount = 96;
        public const int StepsAcross = 3;
        public const float StepWidth = 1.8f;
        public const float StepHeight = 0.28f;
        public const float StepDepth = 0.55f;
        public const float StairStartZ = -5.76f;
        public const float StairTopY = 12f;
        public const float FogStart = 120f;
        public const float FogEnd = 900f;

        private static readonly float[] MountainDistances = { 300f, 600f, 1200f, 2400f };
        private static readonly float[] MountainHeights = { 120f, 200f, 320f, 480f };
        // 山脊绝对高度逐层抬升，但距离增长更快，因此仰角逐层下降，形成"层层退去"
        private static readonly float[] MountainRidges = { 85f, 120f, 165f, 220f };
        private static readonly float[] CloudSizes = { 420f, 660f, 900f };
        private static readonly float[] CloudOpacity = { 0.15f, 0.10f, 0.07f };
        private static readonly float[] CloudHeights = { 0.15f, 0.47f, 0.79f };
        private const float CloudForwardOffset = 130f;

        public GameObject GeneratedRoot { get; private set; }
        public int GeneratedTriangles { get; private set; }
        public int EstimatedRenderedTriangles { get; private set; }
        public int EstimatedDrawCalls { get; private set; }

        private void Awake()
        {
            Build();
        }

        public void Build()
        {
            if (GeneratedRoot != null)
            {
                return;
            }

            Application.targetFrameRate = 30;
            QualitySettings.vSyncCount = 0;
            QualitySettings.shadowDistance = 60f;

            GeneratedRoot = new GameObject("P1A_Generated");
            GeneratedRoot.transform.SetParent(transform, false);

            ConfigureAtmosphere();
            Camera viewCamera = CreateCamera();
            CreateDirectionalLight();

            Material surfaceMaterial = CreateMaterial("Shaders/InkSurface");
            CreateTerrain(surfaceMaterial);
            CreateStaircase(surfaceMaterial);
            CreateMountains(viewCamera);
            CreateCloudSea(viewCamera);
            CalculateBudget();
        }

        private void ConfigureAtmosphere()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = FogStart;
            RenderSettings.fogEndDistance = FogEnd;
            RenderSettings.fogColor = Palette.Paper;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Palette.Ambient;
            RenderSettings.ambientIntensity = 0.85f;

            Material sky = CreateMaterial("Shaders/GradientSkybox");
            sky.SetColor("_ZenithColor", Palette.Zenith);
            sky.SetColor("_HorizonColor", Palette.Paper);
            sky.SetColor("_GroundColor", Palette.CloudWhite);
            RenderSettings.skybox = sky;
        }

        private Camera CreateCamera()
        {
            GameObject cameraObject = new GameObject("Camera_BirthPoint");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(GeneratedRoot.transform, false);
            cameraObject.transform.position = new Vector3(0f, 14.5f, -10.5f);
            cameraObject.transform.rotation = Quaternion.LookRotation(
                new Vector3(0f, 11f, 30f) - cameraObject.transform.position, Vector3.up);

            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.fieldOfView = 50f;
            camera.nearClipPlane = 0.5f;
            camera.farClipPlane = 4000f;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            camera.useOcclusionCulling = false;

            UniversalAdditionalCameraData cameraData = cameraObject.GetComponent<UniversalAdditionalCameraData>();
            if (cameraData == null)
            {
                cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            }
            cameraData.renderPostProcessing = false;
            cameraData.antialiasing = AntialiasingMode.None;
            cameraData.requiresDepthTexture = true;
            cameraData.requiresColorTexture = false;
            return camera;
        }

        private void CreateDirectionalLight()
        {
            GameObject lightObject = new GameObject("Light_Morning");
            lightObject.transform.SetParent(GeneratedRoot.transform, false);
            lightObject.transform.rotation = Quaternion.Euler(38f, -28f, 0f);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = Palette.CloudWhite;
            light.intensity = 1f;
            light.shadows = LightShadows.None;
            RenderSettings.sun = light;
        }

        private void CreateTerrain(Material material)
        {
            const int cells = 48;
            const float cellSize = 3f;
            MeshBuilder builder = new MeshBuilder();
            for (int zIndex = 0; zIndex < cells; zIndex++)
            {
                for (int xIndex = 0; xIndex < cells; xIndex++)
                {
                    float x0 = -72f + xIndex * cellSize;
                    float z0 = -32f + zIndex * cellSize;
                    float x1 = x0 + cellSize;
                    float z1 = z0 + cellSize;
                    Vector3 p00 = new Vector3(x0, TerrainHeight(x0, z0), z0);
                    Vector3 p01 = new Vector3(x0, TerrainHeight(x0, z1), z1);
                    Vector3 p10 = new Vector3(x1, TerrainHeight(x1, z0), z0);
                    Vector3 p11 = new Vector3(x1, TerrainHeight(x1, z1), z1);
                    builder.AddTriangle(p00, p01, p11, TerrainColor(p00, p01, p11));
                    builder.AddTriangle(p00, p11, p10, TerrainColor(p00, p11, p10));
                }
            }
            CreateMeshObject("NearTerrain_144x144m", builder.Build("NearTerrain_4608Tris"), material, GeneratedRoot.transform);
        }

        /// <summary>山道走廊保持平缓，两侧起伏压在相机高度之下，避免遮挡远景。</summary>
        private float TerrainHeight(float x, float z)
        {
            float absX = Mathf.Abs(x);
            float pathHeight;
            if (z <= StairStartZ + StepCount * StepDepth)
            {
                int step = Mathf.Clamp(Mathf.FloorToInt((z - StairStartZ) / StepDepth), 0, StepCount - 1);
                pathHeight = StairTopY - step * StepHeight - 0.34f;
            }
            else
            {
                pathHeight = (StairTopY - (StepCount - 1) * StepHeight - 0.34f)
                    - (z - (StairStartZ + StepCount * StepDepth)) * 0.32f;
            }

            if (z < StairStartZ && z > -11.2f && absX < 4f)
            {
                pathHeight = 11.65f;
            }

            float side = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(5f, 30f, absX));
            float broadNoise = Mathf.PerlinNoise(x * 0.035f + 12.7f, z * 0.035f + 31.2f);
            float smallNoise = Mathf.PerlinNoise(x * 0.11f + 4.1f, z * 0.11f + 8.3f);
            float ridge = side * (3f + broadNoise * 5f + smallNoise * 1.5f);
            // 台阶走廊下压，避免地形格插值盖住青石阶
            float corridor = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.9f, 4.6f, absX));
            return pathHeight - 0.45f + ridge - corridor * 2.2f;
        }

        private Color TerrainColor(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
            float slope = Vector3.Angle(normal, Vector3.up);
            Vector3 center = (a + b + c) / 3f;
            float variation = Mathf.PerlinNoise(center.x * 0.17f + 2.4f, center.z * 0.17f + 7.8f);
            Color color;
            if (Mathf.Abs(center.x) < 2.9f || slope > 45f)
            {
                color = Palette.StoneBlue;
            }
            else if (slope < 25f && normal.z < -0.1f)
            {
                color = Palette.StoneGreen;
            }
            else
            {
                color = Color.Lerp(Palette.StoneGreen, Palette.StoneBlue, 0.38f);
                if (variation > 0.84f)
                {
                    color = Color.Lerp(color, Palette.Ochre, 0.28f);
                }
            }
            return Palette.Shade(color, Mathf.Lerp(0.9f, 1.08f, variation));
        }

        private void CreateStaircase(Material material)
        {
            MeshBuilder steps = new MeshBuilder();
            MeshBuilder curbs = new MeshBuilder();
            for (int i = 0; i < StepCount; i++)
            {
                float topY = StairTopY - i * StepHeight;
                float z = StairStartZ + (i + 0.5f) * StepDepth;
                for (int xIndex = 0; xIndex < StepsAcross; xIndex++)
                {
                    float x = (xIndex - 1) * StepWidth;
                    float tint = 0.94f + 0.025f * ((i + xIndex) % 4);
                    steps.AddBeveledPrism(
                        new Vector3(x, topY - StepHeight * 0.5f, z),
                        new Vector3(StepWidth - 0.018f, StepHeight, StepDepth - 0.008f),
                        0.025f, Palette.Shade(Palette.StoneBlue, tint));
                }

                for (int side = -1; side <= 1; side += 2)
                {
                    curbs.AddBeveledPrism(
                        new Vector3(side * 3f, topY + 0.12f, z),
                        new Vector3(0.28f, 0.42f, StepDepth - 0.008f),
                        0.035f, Palette.Shade(Palette.StoneBlue, 1.08f));
                }
            }

            CreateMeshObject($"StoneSteps_{StepCount * StepsAcross}Units",
                steps.Build($"StoneSteps_{StepCount * StepsAcross * 32}Tris"), material, GeneratedRoot.transform);
            CreateMeshObject($"StoneCurbs_{StepCount * 2}Units",
                curbs.Build($"StoneCurbs_{StepCount * 2 * 32}Tris"), material, GeneratedRoot.transform);

            // 平台收窄到与长阶同宽，避免前沿遮住台阶
            MeshBuilder landing = new MeshBuilder();
            landing.AddBeveledPrism(
                new Vector3(0f, StairTopY - 0.3f, StairStartZ - 2.7f),
                new Vector3(5.6f, 0.6f, 5.4f), 0.12f, Palette.StoneBlue);
            CreateMeshObject("BirthPoint_Landing", landing.Build("Landing_32Tris"), material, GeneratedRoot.transform);
        }

        private void CreateMountains(Camera viewCamera)
        {
            Transform[] layers = new Transform[MountainDistances.Length];
            for (int i = 0; i < MountainDistances.Length; i++)
            {
                GameObject layer = new GameObject($"FarMountain_{i + 1}_{MountainDistances[i]}m");
                layer.transform.SetParent(GeneratedRoot.transform, false);
                float baseY = MountainRidges[i] - MountainHeights[i];
                layer.transform.position = new Vector3(
                    viewCamera.transform.position.x, baseY,
                    viewCamera.transform.position.z + MountainDistances[i]);
                layers[i] = layer.transform;

                Material material = CreateMaterial("Shaders/FarMountain");
                Texture2D silhouette = Resources.Load<Texture2D>($"Mountains/Far_{i + 1:00}");
                if (silhouette == null)
                {
                    throw new InvalidOperationException($"Missing local silhouette texture: Mountains/Far_{i + 1:00}");
                }
                material.SetTexture("_SilhouetteTex", silhouette);
                material.SetColor("_BaseColor", Palette.FarMountain(i));
                // 宽度留足 2.6 倍，保证 20:9 宽屏与左右环视都不露边
                CreateMeshObject(
                    $"SilhouettePlane_{i + 1}",
                    MeshBuilder.VerticalQuad($"FarPlane_{i + 1}_2Tris", MountainDistances[i] * 2.6f, MountainHeights[i]),
                    material, layer.transform);
            }
            FarMountainFollow follow = GeneratedRoot.AddComponent<FarMountainFollow>();
            follow.Initialize(viewCamera.transform, layers);
        }

        private void CreateCloudSea(Camera viewCamera)
        {
            Texture2D noise = Resources.Load<Texture2D>("Clouds/CloudNoise_256");
            if (noise == null)
            {
                throw new InvalidOperationException("Missing local cloud texture: Clouds/CloudNoise_256");
            }

            for (int i = 0; i < CloudSizes.Length; i++)
            {
                Material material = CreateMaterial("Shaders/CloudSea");
                material.SetColor("_Color", Palette.CloudWhite);
                material.SetTexture("_NoiseTex", noise);
                material.SetFloat("_Opacity", CloudOpacity[i]);
                material.SetFloat("_DepthFade", 6f);
                material.SetFloat("_Tiling", 0.006f);
                material.SetFloat("_Seed", i * 0.173f);
                GameObject cloud = CreateMeshObject(
                    $"CloudSea_Layer_{i + 1}",
                    MeshBuilder.HorizontalQuad($"CloudQuad_{i + 1}_2Tris", CloudSizes[i]),
                    material, GeneratedRoot.transform);
                cloud.transform.position = new Vector3(
                    viewCamera.transform.position.x, CloudHeights[i],
                    viewCamera.transform.position.z + CloudForwardOffset);
            }
        }

        private void CalculateBudget()
        {
            MeshFilter[] filters = GeneratedRoot.GetComponentsInChildren<MeshFilter>();
            int opaqueTriangles = 0;
            int opaqueRenderers = 0;
            int transparentRenderers = 0;
            GeneratedTriangles = 0;
            foreach (MeshFilter filter in filters)
            {
                if (filter.sharedMesh == null)
                {
                    continue;
                }
                int triangles = filter.sharedMesh.triangles.Length / 3;
                GeneratedTriangles += triangles;
                MeshRenderer renderer = filter.GetComponent<MeshRenderer>();
                if (renderer != null && renderer.sharedMaterial != null &&
                    renderer.sharedMaterial.shader.name == "Qingming/Ink Surface")
                {
                    opaqueTriangles += triangles;
                    opaqueRenderers++;
                }
                else
                {
                    transparentRenderers++;
                }
            }
            EstimatedRenderedTriangles = GeneratedTriangles + opaqueTriangles + 12;
            EstimatedDrawCalls = opaqueRenderers * 2 + transparentRenderers + 1;
            Debug.Log($"[青冥 P1-A] 网格 {GeneratedTriangles} tris；含 DepthOnly 与天空估算 {EstimatedRenderedTriangles} tris；Draw Call 估算 {EstimatedDrawCalls}。以 Game Stats / Frame Debugger 实测为准。");
        }

        private static Material CreateMaterial(string shaderResourcePath)
        {
            Shader shader = Resources.Load<Shader>(shaderResourcePath);
            if (shader == null)
            {
                throw new InvalidOperationException($"Missing local shader: {shaderResourcePath}");
            }
            return new Material(shader);
        }

        private static GameObject CreateMeshObject(string name, Mesh mesh, Material material, Transform parent)
        {
            GameObject gameObject = new GameObject(name);
            gameObject.transform.SetParent(parent, false);
            MeshFilter filter = gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return gameObject;
        }
    }
}
