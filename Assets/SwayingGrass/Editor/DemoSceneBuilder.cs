using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SwayingGrass.EditorTools
{
    /// <summary>
    /// Creates the demo world: materials, meshes, prefabs and scene.
    /// Materials, meshes and prefabs that already exist are reused, so your edits survive.
    /// The scene itself is rebuilt from scratch.
    /// </summary>
    public static class DemoSceneBuilder
    {
        const string Root = ProjectSetup.Root;
        public const string ScenePath = Root + "/Scenes/Demo.unity";
        const float GroundSize = 100f;

        [MenuItem("Tools/SwayingGrass/Rebuild Demo Scene")]
        static void RebuildFromMenu()
        {
            if (EditorApplication.isPlaying) return;
            if (!EditorUtility.DisplayDialog("Rebuild demo scene?",
                    "This overwrites Demo.unity, including anything you placed in it.", "Rebuild", "Cancel")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ProjectSetup.SetUpRendering();
            Build();
        }

        public static void Build()
        {
            foreach (string folder in new[] { "Scenes", "Materials", "Meshes", "Prefabs", "Settings" })
                ProjectSetup.EnsureFolder(Root + "/" + folder);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var random = new System.Random(7);
            float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

            // ---- Materials ----
            Material ground = Toon("Ground", new Color(0.24f, 0.45f, 0.12f), rim: 0f);
            Material rock = Toon("Rock", new Color(0.52f, 0.52f, 0.50f), rim: 0.4f);
            Material wood = Toon("Wood", new Color(0.42f, 0.28f, 0.16f), rim: 0.2f);
            Material leaves = Toon("Leaves", new Color(0.30f, 0.55f, 0.20f), rim: 0.35f);
            Material dirt = Toon("Dirt", new Color(0.50f, 0.38f, 0.22f), rim: 0f);
            Material player = Toon("Player", new Color(0.20f, 0.52f, 0.80f), rim: 0.8f);
            Material lamp = Toon("LampGlass", new Color(1f, 0.85f, 0.55f), rim: 0f);
            Material firefly = Toon("Firefly", new Color(0.8f, 1f, 0.4f), rim: 0f, emission: new Color(1.8f, 2.4f, 0.8f));
            Material grass = LoadOrCreateMaterial("Grass", "SwayingGrass/Grass");
            Material sky = LoadOrCreateMaterial("Sky", "SwayingGrass/Sky");

            // ---- Ground ----
            Mesh groundMesh = LoadOrCreateMesh("Ground", CreateGroundMesh);
            var groundObject = MeshObject("Ground", groundMesh, ground);
            var groundCollider = groundObject.AddComponent<MeshCollider>();
            groundCollider.sharedMesh = groundMesh;
            Physics.SyncTransforms();

            float HeightAt(float x, float z) =>
                groundCollider.Raycast(new Ray(new Vector3(x, 100f, z), Vector3.down), out var hit, 200f) ? hit.point.y : 0f;

            // ---- Lighting, sky, time ----
            var sun = new GameObject("Sun and Moon").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;

            RenderSettings.skybox = sky;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 40f;
            RenderSettings.fogEndDistance = 170f;

            var cycle = new GameObject("Day Night Cycle").AddComponent<DayNightCycle>();
            cycle.sunLight = sun;
            cycle.Apply();

            CreatePostProcessing();

            // ---- Player and camera ----
            var playerObject = new GameObject("Player");
            playerObject.transform.position = new Vector3(0, 0.1f, 0);
            var controller = playerObject.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.4f;
            controller.center = new Vector3(0, 0.9f, 0);
            var body = Primitive(PrimitiveType.Cube, "Body (replace with your model)", playerObject.transform,
                new Vector3(0, 0.9f, 0), new Vector3(0.7f, 1.8f, 0.5f), player, keepCollider: false);
            body.transform.localRotation = Quaternion.identity;
            var movement = playerObject.AddComponent<PlayerController>();
            playerObject.AddComponent<GrassInteractor>();

            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.farClipPlane = 500f;
            cameraObject.AddComponent<AudioListener>();
            var cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            cameraObject.transform.SetPositionAndRotation(new Vector3(0, 3.6f, -6.6f), Quaternion.Euler(18, 0, 0));
            cameraObject.AddComponent<ThirdPersonCamera>().target = playerObject.transform;
            movement.cameraTransform = cameraObject.transform;

            // ---- Prefabs ----
            Mesh rockMesh = LoadOrCreateMesh("Rock", CreateRockMesh);
            GameObject rockPrefab = LoadOrCreatePrefab("Rock", () =>
            {
                var go = MeshObject("Rock", rockMesh, rock);
                go.AddComponent<MeshCollider>().sharedMesh = rockMesh;
                return go;
            });

            GameObject treePrefab = LoadOrCreatePrefab("Tree", () =>
            {
                var tree = new GameObject("Tree");
                Primitive(PrimitiveType.Cylinder, "Trunk", tree.transform, new Vector3(0, 1.5f, 0), new Vector3(0.5f, 1.7f, 0.5f), wood, true);
                Primitive(PrimitiveType.Sphere, "Leaves", tree.transform, new Vector3(0, 3.9f, 0), new Vector3(3f, 2.4f, 3f), leaves, false);
                Primitive(PrimitiveType.Sphere, "Leaves", tree.transform, new Vector3(0.9f, 3.2f, 0.3f), new Vector3(1.8f, 1.5f, 1.8f), leaves, false);
                Primitive(PrimitiveType.Sphere, "Leaves", tree.transform, new Vector3(-0.8f, 3.4f, -0.4f), new Vector3(1.9f, 1.6f, 1.9f), leaves, false);
                return tree;
            });

            GameObject lanternPrefab = LoadOrCreatePrefab("Lantern", () =>
            {
                var lantern = new GameObject("Lantern");
                Primitive(PrimitiveType.Cylinder, "Post", lantern.transform, new Vector3(0, 0.8f, 0), new Vector3(0.14f, 0.8f, 0.14f), wood, true);
                var glass = Primitive(PrimitiveType.Cube, "Glass", lantern.transform, new Vector3(0, 1.75f, 0), new Vector3(0.3f, 0.36f, 0.3f), lamp, false);
                // The bulb sits inside the glass, so the glass must not block its light or the sun.
                glass.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                var light = PointLight(lantern.transform, new Vector3(0, 1.9f, 0), 9f, 8f);
                var night = lantern.AddComponent<NightOnly>();
                night.lights = new[] { light };
                night.glowing = new Renderer[] { glass.GetComponent<MeshRenderer>() };
                return lantern;
            });

            var props = new GameObject("Props").transform;

            foreach (var spot in new[] { new Vector2(-5, 5), new Vector2(5, 12), new Vector2(-9, -6), new Vector2(11, -3) })
                Place(lanternPrefab, props, new Vector3(spot.x, HeightAt(spot.x, spot.y), spot.y), 0f, 1f);

            for (int i = 0; i < 28; i++)
            {
                float angle = Range(0, Mathf.PI * 2f), radius = Range(17f, 44f);
                float x = Mathf.Cos(angle) * radius, z = Mathf.Sin(angle) * radius;
                Place(treePrefab, props, new Vector3(x, HeightAt(x, z) - 0.15f, z), Range(0, 360), Range(0.8f, 1.35f));
            }

            for (int i = 0; i < 22; i++)
            {
                float angle = Range(0, Mathf.PI * 2f), radius = Range(10f, 40f);
                float x = Mathf.Cos(angle) * radius, z = Mathf.Sin(angle) * radius;
                Place(rockPrefab, props, new Vector3(x, HeightAt(x, z), z), Range(0, 360), Range(0.4f, 1.6f));
            }

            // ---- Camp clearing (shows how to stop grass growing somewhere) ----
            var camp = new GameObject("Camp").transform;
            camp.position = new Vector3(7f, HeightAt(7f, 5f), 5f);
            camp.gameObject.AddComponent<GrassExclusionZone>().radius = 2.6f;
            Primitive(PrimitiveType.Cylinder, "Dirt", camp, new Vector3(0, 0.01f, 0), new Vector3(5.2f, 0.02f, 5.2f), dirt, false);
            for (int i = 0; i < 7; i++)
            {
                float a = i / 7f * Mathf.PI * 2f;
                Place(rockPrefab, camp, camp.position + new Vector3(Mathf.Cos(a) * 0.7f, 0.05f, Mathf.Sin(a) * 0.7f), a * 57f, 0.22f);
            }
            var flame = Primitive(PrimitiveType.Cube, "Flame", camp, new Vector3(0, 0.35f, 0), new Vector3(0.3f, 0.45f, 0.3f), lamp, false);
            flame.transform.localRotation = Quaternion.Euler(0, 45, 0);
            flame.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            var fire = camp.gameObject.AddComponent<NightOnly>();
            fire.lights = new[] { PointLight(camp, new Vector3(0, 0.9f, 0), 11f, 10f) };
            fire.glowing = new Renderer[] { flame.GetComponent<MeshRenderer>() };
            fire.glowColor = new Color(2.8f, 1.3f, 0.3f);

            // ---- Fireflies ----
            var fireflyRoot = new GameObject("Fireflies (night)");
            var swarm = new GameObject("Swarm");
            swarm.transform.SetParent(fireflyRoot.transform, false);
            swarm.AddComponent<Fireflies>();
            for (int i = 0; i < 60; i++)
            {
                float x = Range(-18f, 18f), z = Range(-18f, 18f);
                var fly = Primitive(PrimitiveType.Sphere, "Firefly", swarm.transform,
                    new Vector3(x, HeightAt(x, z) + Range(0.7f, 2f), z), Vector3.one * 0.05f, firefly, false);
                fly.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            fireflyRoot.AddComponent<NightOnly>().objects = new[] { swarm };

            // ---- Grass ----
            var system = new GameObject("Grass System").AddComponent<GrassSystem>();
            system.trailShader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "/Shaders/GrassTrail.shader");
            system.follow = playerObject.transform;

            var field = new GameObject("Grass Field").AddComponent<GrassField>();
            field.material = grass;
            field.size = new Vector2(75, 75);
            field.density = 7f;
            field.surfaces = new List<Collider> { groundCollider };
            Physics.SyncTransforms();
            field.Generate();

            new GameObject("Demo HUD").AddComponent<DemoHud>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("SwayingGrass: demo scene built. Press Play.");
        }

        // ---------------- helpers ----------------

        static Material LoadOrCreateMaterial(string name, string shaderName)
        {
            string path = $"{Root}/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find(shaderName));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static Material Toon(string name, Color color, float rim, Color? emission = null)
        {
            bool isNew = AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Materials/{name}.mat") == null;
            var material = LoadOrCreateMaterial(name, "SwayingGrass/Toon");
            if (!isNew) return material;
            material.SetColor("_BaseColor", color);
            material.SetFloat("_RimStrength", rim);
            if (emission.HasValue) material.SetColor("_EmissionColor", emission.Value);
            material.enableInstancing = true;
            return material;
        }

        static Mesh LoadOrCreateMesh(string name, System.Func<Mesh> create)
        {
            string path = $"{Root}/Meshes/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            mesh = create();
            mesh.name = name;
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static GameObject LoadOrCreatePrefab(string name, System.Func<GameObject> create)
        {
            string path = $"{Root}/Prefabs/{name}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null) return prefab;
            var temp = create();
            prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            return prefab;
        }

        static void Place(GameObject prefab, Transform parent, Vector3 position, float yaw, float scale)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.SetParent(parent, false);
            instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            instance.transform.localScale = Vector3.one * scale;
        }

        static GameObject MeshObject(string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 position,
            Vector3 scale, Material material, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static Light PointLight(Transform parent, Vector3 position, float range, float intensity)
        {
            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = position;
            light.type = LightType.Point;
            light.color = new Color(1f, 0.66f, 0.30f);
            light.range = range;
            light.intensity = intensity;
            light.enabled = false; // NightOnly turns it on after dark
            return light;
        }

        static void CreatePostProcessing()
        {
            string path = Root + "/Settings/PostProcessing.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);

                var bloom = AddEffect<Bloom>(profile);
                bloom.threshold.value = 1.05f;
                bloom.intensity.value = 0.9f;
                bloom.scatter.value = 0.7f;

                AddEffect<Tonemapping>(profile).mode.value = TonemappingMode.Neutral;

                var colors = AddEffect<ColorAdjustments>(profile);
                colors.saturation.value = 10f;
                colors.contrast.value = 6f;

                var vignette = AddEffect<Vignette>(profile);
                vignette.intensity.value = 0.2f;
                vignette.smoothness.value = 0.4f;
                EditorUtility.SetDirty(profile);
            }

            var volume = new GameObject("Post Processing").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        static T AddEffect<T>(VolumeProfile profile) where T : VolumeComponent
        {
            var effect = profile.Add<T>(true);
            effect.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(effect, profile); // without this it is not saved
            return effect;
        }

        static Mesh CreateGroundMesh()
        {
            const int cells = 100;
            var vertices = new Vector3[(cells + 1) * (cells + 1)];
            var triangles = new List<int>();

            for (int z = 0; z <= cells; z++)
            for (int x = 0; x <= cells; x++)
            {
                float wx = (x / (float)cells - 0.5f) * GroundSize;
                float wz = (z / (float)cells - 0.5f) * GroundSize;
                float distance = new Vector2(wx, wz).magnitude;
                float hills = (Mathf.PerlinNoise(wx * 0.06f + 11f, wz * 0.06f + 5f) - 0.45f) * 4.5f;
                float flatCentre = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(9f, 22f, distance));
                float rim = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(34f, 50f, distance)) * 6f;
                vertices[z * (cells + 1) + x] = new Vector3(wx, hills * flatCentre + rim, wz);
            }

            for (int z = 0; z < cells; z++)
            for (int x = 0; x < cells; x++)
            {
                int a = z * (cells + 1) + x, b = a + cells + 1;
                triangles.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
            }

            var mesh = new Mesh { vertices = vertices, triangles = triangles.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // A lumpy low-poly sphere with flat faces.
        static Mesh CreateRockMesh()
        {
            const int around = 9, down = 6;
            var points = new Vector3[around, down + 1];
            var random = new System.Random(3);
            for (int j = 0; j <= down; j++)
            {
                float lat = Mathf.PI * j / down - Mathf.PI * 0.5f;
                float shared = 0.8f + (float)random.NextDouble() * 0.4f;
                for (int i = 0; i < around; i++)
                {
                    float lon = Mathf.PI * 2f * i / around;
                    float r = (j == 0 || j == down) ? shared : 0.75f + (float)random.NextDouble() * 0.45f;
                    points[i, j] = new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat) * 0.75f,
                        Mathf.Cos(lat) * Mathf.Sin(lon)) * r;
                }
            }

            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            void Face(Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 normal = Vector3.Cross(b - a, c - a);
                if (normal.sqrMagnitude < 1e-8f) return; // collapsed triangle at a pole
                if (Vector3.Dot(normal, a + b + c) < 0f) (b, c) = (c, b); // face outwards
                int start = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
            }

            for (int j = 0; j < down; j++)
            for (int i = 0; i < around; i++)
            {
                int k = (i + 1) % around;
                Face(points[i, j], points[i, j + 1], points[k, j]);
                Face(points[k, j], points[i, j + 1], points[k, j + 1]);
            }

            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
