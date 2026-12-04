using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SwayingGrass
{
    /// <summary>
    /// Grows grass inside a rectangle by dropping rays onto the colliders below.
    /// Works on meshes, planes and Unity Terrain. The blades are built when the scene
    /// loads and are never saved into the scene file.
    /// </summary>
    [ExecuteAlways]
    public class GrassField : MonoBehaviour
    {
        public Material material;

        [Header("Area")]
        public Vector2 size = new Vector2(20, 20);
        [Tooltip("Colliders that grass may grow on. Empty = any collider.")]
        public List<Collider> surfaces = new List<Collider>();
        [Range(0, 90)] public float maxSlope = 40f;
        public float rayHeight = 30f;

        [Header("Blades")]
        [Tooltip("Clumps per square metre.")]
        [Range(0.5f, 30)] public float density = 8f;
        [Range(1, 6)] public int bladesPerClump = 3;
        public Vector2 heightRange = new Vector2(0.35f, 0.65f);
        public float bladeWidth = 0.09f;
        public int seed = 1;

        [Header("Rendering")]
        public float chunkSize = 10f;
        [Tooltip("Grass casting its own shadows costs performance. It receives shadows either way.")]
        public bool castShadows;

        public int BladeCount { get; private set; }

        const string ChunkName = "GrassChunk (generated)";
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly RaycastHit[] hits = new RaycastHit[32];

        class ChunkData
        {
            public readonly List<Vector3> positions = new List<Vector3>();
            public readonly List<Vector3> normals = new List<Vector3>();
            public readonly List<Vector2> uvs = new List<Vector2>();
            public readonly List<Vector4> roots = new List<Vector4>();
            public readonly List<int> triangles = new List<int>();
        }

        void Start()
        {
            if (Application.isPlaying) Generate();
        }

        void OnEnable()
        {
#if UNITY_EDITOR
            // In edit mode, wait one tick so colliders and exclusion zones are ready.
            if (!Application.isPlaying)
                UnityEditor.EditorApplication.delayCall += () =>
                {
                    if (this != null && isActiveAndEnabled && !Application.isPlaying) Generate();
                };
#endif
        }

        void OnDisable() => Clear();

        public void Clear()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                if (child.name == ChunkName) Remove(child);
            }
            foreach (var mesh in meshes) Remove(mesh);
            meshes.Clear();
            BladeCount = 0;
        }

        static void Remove(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }

        public void Generate()
        {
            Clear();
            if (material == null) return;
            Physics.SyncTransforms();

            var random = new System.Random(seed);
            float Next() => (float)random.NextDouble();

            float spacing = 1f / Mathf.Sqrt(density);
            int columns = Mathf.FloorToInt(size.x / spacing);
            int rows = Mathf.FloorToInt(size.y / spacing);
            var chunks = new Dictionary<Vector2Int, ChunkData>();

            for (int x = 0; x < columns; x++)
            for (int z = 0; z < rows; z++)
            {
                // Jittered grid: even coverage without visible rows.
                float lx = -size.x * 0.5f + (x + Next()) * spacing;
                float lz = -size.y * 0.5f + (z + Next()) * spacing;
                Vector3 above = transform.TransformPoint(new Vector3(lx, 0, lz)) + Vector3.up * rayHeight;

                if (!FindGround(above, out RaycastHit ground)) continue;
                if (Vector3.Angle(ground.normal, Vector3.up) > maxSlope) continue;
                if (GrassExclusionZone.Contains(ground.point)) continue;

                var key = new Vector2Int(Mathf.FloorToInt(lx / chunkSize), Mathf.FloorToInt(lz / chunkSize));
                if (!chunks.TryGetValue(key, out ChunkData data)) chunks[key] = data = new ChunkData();

                for (int b = 0; b < bladesPerClump; b++)
                {
                    Vector3 jitter = new Vector3(Next() - 0.5f, 0, Next() - 0.5f) * spacing * 0.7f;
                    // Keep the root on the slope.
                    jitter = Vector3.ProjectOnPlane(jitter, ground.normal);
                    AddBlade(data, ground.point + jitter, ground.normal,
                        Mathf.Lerp(heightRange.x, heightRange.y, Next()),
                        bladeWidth * Mathf.Lerp(0.7f, 1.3f, Next()),
                        Next() * Mathf.PI * 2f, Next() - 0.5f, Next());
                    BladeCount++;
                }
            }

            foreach (var data in chunks.Values) CreateChunk(data);
        }

        bool FindGround(Vector3 from, out RaycastHit ground)
        {
            ground = default;
            int count = Physics.RaycastNonAlloc(from, Vector3.down, hits, rayHeight * 2f, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (hits[i].distance >= nearest) continue;
                // Things that walk around must not leave bald spots where they spawn.
                if (hits[i].collider.GetComponentInParent<GrassInteractor>() != null) continue;
                nearest = hits[i].distance;
                ground = hits[i];
            }
            if (nearest == float.MaxValue) return false;
            return surfaces.Count == 0 || surfaces.Contains(ground.collider);
        }

        // A tapered strip: three pairs of vertices and one tip.
        void AddBlade(ChunkData d, Vector3 rootWS, Vector3 groundNormal, float height, float width,
                      float angle, float lean, float random)
        {
            int start = d.positions.Count;
            Vector3 right = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            Vector3 forward = new Vector3(-right.z, 0, right.x);
            Vector3 rootLocal = transform.InverseTransformPoint(rootWS);
            Vector3 normalLocal = transform.InverseTransformDirection(groundNormal);
            Vector4 root = new Vector4(rootLocal.x, rootLocal.y, rootLocal.z, random);

            void Vertex(float side, float h)
            {
                float halfWidth = width * 0.5f * (1f - h * h * 0.75f);
                if (h >= 1f) halfWidth = 0f;
                Vector3 p = rootWS + right * (side * halfWidth) + Vector3.up * (height * h)
                            + forward * (lean * height * h * h);
                d.positions.Add(transform.InverseTransformPoint(p));
                d.normals.Add(normalLocal);
                d.uvs.Add(new Vector2(side, h));
                d.roots.Add(root);
            }

            Vertex(-1, 0f);    Vertex(1, 0f);
            Vertex(-1, 0.4f);  Vertex(1, 0.4f);
            Vertex(-1, 0.75f); Vertex(1, 0.75f);
            Vertex(0, 1f);

            int[] shape = { 0, 2, 1, 1, 2, 3, 2, 4, 3, 3, 4, 5, 4, 6, 5 };
            foreach (int index in shape) d.triangles.Add(start + index);
        }

        void CreateChunk(ChunkData d)
        {
            var mesh = new Mesh { name = "GrassChunk", indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(d.positions);
            mesh.SetNormals(d.normals);
            mesh.SetUVs(0, d.uvs);
            mesh.SetUVs(1, d.roots);
            mesh.SetTriangles(d.triangles, 0);
            mesh.RecalculateBounds();
            Bounds bounds = mesh.bounds;
            bounds.Expand(heightRange.y * 2f); // bending must not cause popping at screen edges
            mesh.bounds = bounds;
            meshes.Add(mesh);

            var chunk = new GameObject(ChunkName) { hideFlags = HideFlags.DontSave, layer = gameObject.layer };
            chunk.transform.SetParent(transform, false);
            chunk.AddComponent<MeshFilter>().sharedMesh = mesh;
            var meshRenderer = chunk.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            meshRenderer.lightProbeUsage = LightProbeUsage.Off;
            meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(size.x, 1f, size.y));
        }
    }
}
