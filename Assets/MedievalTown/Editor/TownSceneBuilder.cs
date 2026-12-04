using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using SwayingGrass;
using SwayingGrass.EditorTools;

namespace MedievalTown
{
    /// <summary>
    /// Builds Town.unity from Models/rpg_town.fbx using the SwayingGrass player, grass and day/night.
    /// Runs by itself once (while Town.unity does not exist). Rebuild from Tools > Medieval Town.
    /// </summary>
    [InitializeOnLoad]
    public static class TownSceneBuilder
    {
        const string Root = "Assets/MedievalTown";
        const string ModelPath = Root + "/Models/rpg_town.fbx";
        const string ScenePath = Root + "/Scenes/Town.unity";

        static TownSceneBuilder() { EditorApplication.delayCall += FirstRun; }

        static void FirstRun()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(ScenePath)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
                AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath) == null)
            {
                EditorApplication.delayCall += FirstRun;
                return;
            }
            Build();
        }

        [MenuItem("Tools/Medieval Town/Rebuild Town Scene")]
        static void RebuildFromMenu()
        {
            if (EditorApplication.isPlaying) return;
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Rebuild town scene?",
                    "This overwrites Town.unity, including anything you placed in it.", "Rebuild", "Cancel")) return;
            Build();
        }

        // Map pixel coordinates (from the hand-drawn map) to world space.
        static Vector3 At(float px, float py, float y = 0f) => new Vector3((px - 576f) / 16f, y, (324f - py) / 16f);

        static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            foreach (string f in new[] { "Scenes", "Materials" }) ProjectSetup.EnsureFolder(Root + "/" + f);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var grassMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/SwayingGrass/Materials/Grass.mat");
            var skyMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/SwayingGrass/Materials/Sky.mat");

            // ---- Town model ----
            var town = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath));
            town.name = "Town";
            // Make sure north on the map is +Z: the sea serpent lives in the north-west.
            var serpent = FindRenderer(town, "Bob_SeaSerpent");
            if (serpent != null && serpent.bounds.center.x > 0f) town.transform.Rotate(0f, 180f, 0f, Space.World);

            var materials = new Dictionary<string, Material>();
            foreach (var renderer in town.GetComponentsInChildren<MeshRenderer>())
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                    if (slots[i] != null) slots[i] = Toon(slots[i].name, materials, grassMaterial);
                renderer.sharedMaterials = slots;
            }

            // ---- Colliders ----
            Collider land = null;
            foreach (var filter in town.GetComponentsInChildren<MeshFilter>())
            {
                var go = filter.gameObject;
                string n = go.name;
                var b = filter.sharedMesh.bounds;
                if (n.StartsWith("Pine_") || n.StartsWith("Tree_"))
                {
                    var trunk = go.AddComponent<CapsuleCollider>();
                    trunk.radius = 0.2f; trunk.height = 1.6f; trunk.center = new Vector3(0, 0.8f, 0);
                }
                else if (n.StartsWith("Cow_") || n.StartsWith("Horse_") || n.StartsWith("Pig_") || n.StartsWith("Chicken_"))
                {
                    go.AddComponent<BoxCollider>();
                    var trample = go.AddComponent<GrassInteractor>();
                    trample.radius = n.StartsWith("Chicken_") ? 0.3f : 0.8f;
                }
                else if (n == "Water" || n == "SeaBed" || n == "BushesRocksFlowers" || n == "FarmCrops" ||
                         n == "Bob_SeaSerpent" || n.StartsWith("Label_")) continue;
                else if (go.GetComponent<MeshRenderer>().sharedMaterials.Length > 0 && IsPerson(n))
                {
                    var capsule = go.AddComponent<CapsuleCollider>();
                    capsule.center = new Vector3(0, b.center.y, 0);
                    capsule.height = b.size.y; capsule.radius = 0.3f;
                    go.AddComponent<GrassInteractor>().radius = 0.5f;
                }
                else
                {
                    var mesh = go.AddComponent<MeshCollider>();
                    mesh.sharedMesh = filter.sharedMesh;
                    if (n == "Land") land = mesh;
                }
            }

            // Pasture grows grass; crop beds and the pig mud do not.
            var extra = new GameObject("Invisible Colliders").transform;
            var pasture = Box(extra, "Farm Ground", At(521, 387), At(674, 648), -0.15f, 0.05f);
            Box(extra, "Crop Bed Greens", At(535, 406), At(558, 480), 0f, 0.17f);
            Box(extra, "Crop Bed Wheat", At(566, 410), At(592, 478), 0f, 0.17f);
            Box(extra, "Crop Bed Carrots", At(602, 411), At(643, 480), 0f, 0.17f);
            Box(extra, "Pig Mud", At(524, 615), At(572, 642), 0f, 0.09f);
            Box(extra, "Wading Floor", At(0, 0), At(200, 648), -1.0f, -0.6f);
            Box(extra, "Edge North", At(0, -8), At(1152, 0), -1f, 5f);
            Box(extra, "Edge South", At(0, 648), At(1152, 656), -1f, 5f);
            Box(extra, "Edge West", At(-8, 0), At(0, 648), -1f, 5f);
            Box(extra, "Edge East", At(1152, 0), At(1160, 648), -1f, 5f);

            // ---- Lighting, sky, time ----
            var sun = new GameObject("Sun and Moon").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            RenderSettings.skybox = skyMaterial;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 40f;
            RenderSettings.fogEndDistance = 170f;
            var cycle = new GameObject("Day Night Cycle").AddComponent<DayNightCycle>();
            cycle.sunLight = sun;
            cycle.timeOfDay = 10f;
            cycle.dayLengthSeconds = 600f;
            cycle.Apply();

            var volume = new GameObject("Post Processing").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/SwayingGrass/Settings/PostProcessing.asset");

            var lanterns = new GameObject("Lantern Lights");
            var lights = new List<Light>();
            foreach (var p in new[] { new Vector2(555,300), new Vector2(665,278), new Vector2(795,300), new Vector2(900,262),
                         new Vector2(735,345), new Vector2(720,455), new Vector2(470,360), new Vector2(292,100), new Vector2(292,300) })
            {
                var light = new GameObject("Lantern Light").AddComponent<Light>();
                light.transform.SetParent(lanterns.transform, false);
                light.transform.position = At(p.x, p.y, 1.9f);
                light.type = LightType.Point;
                light.color = new Color(1f, 0.66f, 0.30f);
                light.range = 8f; light.intensity = 7f; light.enabled = false;
                lights.Add(light);
            }
            lanterns.AddComponent<NightOnly>().lights = lights.ToArray();

            // ---- Player (wears the "You" villager) and camera ----
            var player = new GameObject("Player");
            player.transform.position = At(640, 290, 0.15f);
            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f; controller.radius = 0.35f;
            controller.center = new Vector3(0, 0.9f, 0);
            controller.stepOffset = 0.4f;

            var you = FindRenderer(town, "You");
            if (you != null)
            {
                var body = Object.Instantiate(you.gameObject, player.transform);
                body.name = "Body";
                body.transform.localPosition = Vector3.zero;
                body.transform.localRotation = Quaternion.identity;
                body.transform.localScale = you.transform.lossyScale;
                Object.DestroyImmediate(body.GetComponent<Collider>());
                Object.DestroyImmediate(body.GetComponent<GrassInteractor>());
                you.gameObject.SetActive(false);
            }
            var movement = player.AddComponent<PlayerController>();
            movement.walkSpeed = 3.8f; movement.runSpeed = 7f;
            player.AddComponent<GrassInteractor>();

            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.farClipPlane = 500f;
            cameraObject.AddComponent<AudioListener>();
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            cameraObject.transform.SetPositionAndRotation(player.transform.position + new Vector3(0, 3.6f, -6.6f), Quaternion.Euler(18, 0, 0));
            var follow = cameraObject.AddComponent<ThirdPersonCamera>();
            follow.target = player.transform;
            movement.cameraTransform = cameraObject.transform;

            // ---- Swaying grass ----
            var system = new GameObject("Grass System").AddComponent<GrassSystem>();
            system.trailShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/SwayingGrass/Shaders/GrassTrail.shader");
            system.follow = player.transform;

            var field = new GameObject("Grass Field").AddComponent<GrassField>();
            field.material = grassMaterial;
            field.size = new Vector2(72f, 40.5f);
            field.density = 9f;
            field.heightRange = new Vector2(0.18f, 0.38f);
            field.bladeWidth = 0.08f;
            field.surfaces = new List<Collider> { land, pasture };
            Physics.SyncTransforms();
            field.Generate();

            new GameObject("Demo HUD").AddComponent<DemoHud>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"Medieval Town: scene built with {field.BladeCount} grass blades. Press Play.");
        }

        static bool IsPerson(string n)
        {
            if (n.StartsWith("Vendor_") || n.StartsWith("Shopper_") || n.StartsWith("Dock_") && n != "DockCargo") return true;
            switch (n)
            {
                case "Child": case "Traveler": case "Odin": case "Odins_Wife": case "Farmer":
                case "You": case "Your_Wife": case "Bob": case "Blacksmith": case "Stablehand": return true;
                default: return false;
            }
        }

        static MeshRenderer FindRenderer(GameObject root, string name)
        {
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                if (r.name == name) return r;
            return null;
        }

        static Collider Box(Transform parent, string name, Vector3 a, Vector3 b, float bottom, float top)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3((a.x + b.x) / 2f, (bottom + top) / 2f, (a.z + b.z) / 2f);
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(Mathf.Abs(b.x - a.x), top - bottom, Mathf.Abs(b.z - a.z));
            return box;
        }

        // Same colours as the Blender file, using the project's toon shader.

        static Material Toon(string name, Dictionary<string, Material> cache, Material grass)
        {
            if (cache.TryGetValue(name, out var material)) return material;
            string path = $"{Root}/Materials/{name}.mat";
            material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("SwayingGrass/Toon"));
                string key = name.StartsWith("T_") ? name.Substring(2) : name;
                if (!ColorUtility.TryParseHtmlString("#" + Hex(key), out var colour)) colour = Color.magenta;
                // Match the ground to the grass roots so the two blend.
                if (key == "grass" && grass != null) colour = grass.GetColor("_BaseColor");
                material.SetColor("_BaseColor", colour);
                material.SetFloat("_RimStrength", 0.15f);
                if (key == "water") material.SetFloat("_SpecStrength", 0.8f);
                if (key == "fire") material.SetColor("_EmissionColor", new Color(2.4f, 0.9f, 0.2f));
                if (key == "glass") material.SetColor("_EmissionColor", colour * 0.25f);
                material.enableInstancing = true;
                AssetDatabase.CreateAsset(material, path);
            }
            cache[name] = material;
            return material;
        }

        static string Hex(string key)
        {
            const string table = "grass:8DBB3F dirt:8A6444 farmgrass:4E9A45 water:4FA9C9 stone:A9A8A2 stone2:8C8B86 stonedark:6B6A67 " +
                "dock:7A2E26 dock2:8F3A2C wood:8B5A33 woodlight:B98250 timber:4A2E1C ochre:E8B53A plaster:EADFC4 greywall:B4B2AC " +
                "bluewall:5F86B8 thatch:B8893C roofred:9C3F2E roofslate:4D5560 roofblue:2F4A73 roofbrown:6E4128 glass:F6D77A " +
                "leaf:3F9B45 leaf2:58AD3E pine:25713F pine2:2F8348 trunk:6A452A white:F2EEE4 black:222222 red:B83A32 blue:33589E " +
                "green:3E7D4A purple:6D4A8E yellow:E6C23C orange:E07A28 pink:E59A93 skin:E7B48D skin2:B9805A hairb:4B2F1D " +
                "hairy:C99A45 hairr:9E4A22 grey:8E8E8E iron:3B3F45 wheat:E8C64A cow:EEE9DF brown:7A4B2B serpent:2E8C7A " +
                "belly:C9D98A fire:FF7A1A silver:B9C6CE";
            foreach (string entry in table.Split(' '))
            {
                var parts = entry.Split(':');
                if (parts.Length == 2 && parts[0] == key) return parts[1];
            }
            return "";
        }
    }
}
