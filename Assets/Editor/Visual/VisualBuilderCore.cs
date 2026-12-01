using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Gera o visual do Mini Circuito (pista, cenário e carros) por código.
// Tudo fica salvo em Assets/Generated/Visual e pode ser gerado de novo pelo menu
// "Mini Circuito > Visual" (por exemplo, depois de usar "Rebuild track").
public static partial class VisualBuilder
{
    const string Root = "Assets/Generated/Visual";
    const string TexDir = Root + "/Textures", MeshDir = Root + "/Meshes", MatDir = Root + "/Materials";
    const int GroundLayer = 8;

    [MenuItem("Mini Circuito/Visual/Gerar tudo (pista, cenário e carros)")]
    public static void BuildAll()
    {
        if (!Prepare()) return;
        BuildTextures(); BuildTrack(); BuildScenery(); BuildCars(); BuildObstacles(); Finish();
    }
    [MenuItem("Mini Circuito/Visual/Só a pista")]
    public static void BuildTrackOnly() { if (!Prepare()) return; BuildTextures(); BuildTrack(); Finish(); }
    [MenuItem("Mini Circuito/Visual/Só o cenário")]
    public static void BuildSceneryOnly() { if (!Prepare()) return; BuildTextures(); BuildScenery(); Finish(); }
    [MenuItem("Mini Circuito/Visual/Só os carros")]
    public static void BuildCarsOnly() { if (!Prepare()) return; BuildTextures(); BuildCars(); Finish(); }

    static bool Prepare()
    {
        if (Application.isPlaying) { Debug.LogWarning("Saia do modo Play antes de gerar o visual."); return false; }
        if (!Object.FindAnyObjectByType<InterlagosTrack>()) { Debug.LogWarning("Abra a cena MiniCircuito antes de gerar o visual."); return false; }
        Directory.CreateDirectory(TexDir); Directory.CreateDirectory(MeshDir); Directory.CreateDirectory(MatDir);
        samples = null; center = null;
        return true;
    }
    static void Finish()
    {
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(Object.FindAnyObjectByType<InterlagosTrack>().gameObject.scene);
    }

    // ---------- Hierarquia ----------
    static Transform VisualGroup(string name)
    {
        var mini = GameObject.Find("Mini Circuito");
        var root = mini.transform.Find("Visual");
        if (!root) { root = new GameObject("Visual").transform; root.SetParent(mini.transform, false); }
        var old = root.Find(name);
        if (old) Object.DestroyImmediate(old.gameObject);
        var group = new GameObject(name).transform;
        group.SetParent(root, false);
        return group;
    }
    static GameObject Draw(string name, Transform parent, Mesh mesh, params Material[] materials)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = materials;
        go.isStatic = true;
        return go;
    }

    // ---------- Assets ----------
    static Material Mat(string name, Color color, Texture2D map = null, float tile = 1, float smooth = .2f, Texture2D normal = null, float metallic = 0, Color? emission = null)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", color);
        m.SetTexture("_BaseMap", map);
        m.SetTextureScale("_BaseMap", Vector2.one * tile);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metallic);
        if (normal) { m.SetTexture("_BumpMap", normal); m.SetFloat("_BumpScale", 1); m.EnableKeyword("_NORMALMAP"); }
        else { m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); }
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }
    // Material transparente de partículas (fumaça e marcas de pneu).
    static Material ParticleMat(string name, Texture2D map, Color color)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, path); }
        m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        m.SetTexture("_BaseMap", map); m.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(m);
        return m;
    }
    static Mesh SaveMesh(Mesh mesh, string name)
    {
        string path = MeshDir + "/" + name + ".asset";
        mesh.name = name;
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing)
        {
            existing.Clear();
            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(existing);
            return existing;
        }
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    // ---------- Amostras do traçado ----------
    struct Sample { public Vector3 p, fwd, right; public float dist; }
    static List<Sample> samples;
    static List<Sample> Samples
    {
        get
        {
            if (samples != null) return samples;
            var track = Object.FindAnyObjectByType<InterlagosTrack>();
            samples = new List<Sample>();
            int per = 10; float dist = 0; Vector3 previous = Vector3.zero;
            for (int s = 0; s < track.waypoints.Count; s++)
                for (int k = 0; k < per; k++)
                {
                    var p = track.transform.TransformPoint(track.Evaluate(s, k / (float)per));
                    var f = track.transform.TransformDirection(track.Tangent(s, k / (float)per));
                    if (samples.Count > 0) dist += Vector3.Distance(previous, p);
                    previous = p;
                    samples.Add(new Sample { p = p, fwd = f, right = Vector3.Cross(Vector3.up, f).normalized, dist = dist });
                }
            return samples;
        }
    }
    static float TrackDistance(Vector3 point, out Sample nearest)
    {
        float best = float.MaxValue; nearest = Samples[0];
        int n = Samples.Count;
        for (int i = 0; i < n; i++)
        {
            Vector3 a = Samples[i].p, b = Samples[(i + 1) % n].p;
            Vector2 p2 = new Vector2(point.x, point.z), a2 = new Vector2(a.x, a.z), b2 = new Vector2(b.x, b.z);
            Vector2 ab = b2 - a2;
            float t = Mathf.Clamp01(Vector2.Dot(p2 - a2, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
            float d = (p2 - (a2 + ab * t)).sqrMagnitude;
            if (d < best)
            {
                best = d;
                nearest = Samples[i];
                nearest.p = Vector3.Lerp(a, b, t);
            }
        }
        return Mathf.Sqrt(best);
    }
    static float TrackDistance(Vector3 point) => TrackDistance(point, out _);
    static Vector3? center;
    static Vector3 TrackCenter()
    {
        if (center.HasValue) return center.Value;
        Vector3 min = Samples[0].p, max = Samples[0].p;
        foreach (var s in Samples) { min = Vector3.Min(min, s.p); max = Vector3.Max(max, s.p); }
        center = (min + max) * .5f;
        return center.Value;
    }
    // Altura do chão: colado logo abaixo da pista perto dela, suave longe, com morros ao fundo.
    static float GroundHeight(float x, float z)
    {
        var point = new Vector3(x, 0, z);
        float d = TrackDistance(point, out var nearest);
        float near = nearest.p.y - .14f;
        float sum = 0, weight = 0;
        foreach (var s in Samples)
        {
            float dx = s.p.x - x, dz = s.p.z - z;
            float w = 1f / (dx * dx + dz * dz + 400f);
            sum += s.p.y * w; weight += w;
        }
        float far = sum / weight;
        Vector3 c = TrackCenter();
        float r = new Vector2(x - c.x, z - c.z).magnitude;
        float hills = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(190, 340, r)) * (18 + 34 * Mathf.PerlinNoise(x * .006f + 13, z * .006f + 7));
        float roll = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(20, 90, d)) * (Mathf.PerlinNoise(x * .02f + 3, z * .02f + 9) - .5f) * 5f;
        float blend = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(13, 40, d));
        return Mathf.Lerp(near, far + roll, blend) + hills;
    }
    static float SurfaceHeight(Vector3 point, float fallback)
    {
        if (Physics.Raycast(point + Vector3.up * 30, Vector3.down, out var hit, 80, 1 << GroundLayer, QueryTriggerInteraction.Ignore)) return hit.point.y;
        return fallback;
    }

    // ---------- Montagem de malhas ----------
    class MeshBuilder
    {
        public readonly List<Vector3> v = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        readonly List<List<int>> subs = new List<List<int>>();
        public MeshBuilder(int submeshes = 1) { for (int i = 0; i < submeshes; i++) subs.Add(new List<int>()); }
        public int Vert(Vector3 p, Vector2 t) { v.Add(p); uv.Add(t); return v.Count - 1; }
        // Triângulo virado para "outward" (corrige a ordem se precisar).
        public void Tri(int s, Vector3 a, Vector3 b, Vector3 c, Vector2 ta, Vector2 tb, Vector2 tc, Vector3 outward)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0) { var t = b; b = c; c = t; var tt = tb; tb = tc; tc = tt; }
            int i = Vert(a, ta); Vert(b, tb); Vert(c, tc);
            subs[s].Add(i); subs[s].Add(i + 1); subs[s].Add(i + 2);
        }
        public void Quad(int s, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ta, Vector2 tb, Vector2 tc, Vector2 td, Vector3 outward)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0) { Swap(ref b, ref d); Swap(ref tb, ref td); }
            int i = Vert(a, ta); Vert(b, tb); Vert(c, tc); Vert(d, td);
            var list = subs[s];
            list.Add(i); list.Add(i + 1); list.Add(i + 2); list.Add(i); list.Add(i + 2); list.Add(i + 3);
        }
        public void Quad(int s, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, float uScale = 1, float vScale = 1)
            => Quad(s, a, b, c, d, new Vector2(0, 0), new Vector2(0, vScale), new Vector2(uScale, vScale), new Vector2(uScale, 0), outward);
        static void Swap<T>(ref T x, ref T y) { var t = x; x = y; y = t; }
        // Caixa com UV em metros (bom para texturas que se repetem).
        public void Box(int s, Matrix4x4 m, Vector3 size, float uvPerMeter = 0)
        {
            Vector3 h = size * .5f;
            Vector3[] normals = { Vector3.up, Vector3.down, Vector3.forward, Vector3.back, Vector3.right, Vector3.left };
            foreach (var n in normals)
            {
                Vector3 up = Mathf.Abs(n.y) > .5f ? Vector3.forward : Vector3.up;
                Vector3 right = Vector3.Cross(n, up);
                float hr = Mathf.Abs(Vector3.Dot(right, h)), hu = Mathf.Abs(Vector3.Dot(up, h)), hn = Mathf.Abs(Vector3.Dot(n, h));
                Vector3 c = n * hn;
                Vector3 a = m.MultiplyPoint3x4(c - right * hr - up * hu), b = m.MultiplyPoint3x4(c - right * hr + up * hu);
                Vector3 cc = m.MultiplyPoint3x4(c + right * hr + up * hu), d = m.MultiplyPoint3x4(c + right * hr - up * hu);
                float us = uvPerMeter > 0 ? hr * 2 * uvPerMeter : 1, vs = uvPerMeter > 0 ? hu * 2 * uvPerMeter : 1;
                Quad(s, a, b, cc, d, new Vector2(0, 0), new Vector2(0, vs), new Vector2(us, vs), new Vector2(us, 0), m.MultiplyVector(n));
            }
        }
        // Cilindro ao longo do eixo Y local.
        public void Cylinder(int s, Matrix4x4 m, float radius, float height, int sides, bool caps, int capSub = -1, float radiusTop = -1)
        {
            if (radiusTop < 0) radiusTop = radius;
            if (capSub < 0) capSub = s;
            Vector3 top = m.MultiplyPoint3x4(Vector3.up * height * .5f), bottom = m.MultiplyPoint3x4(Vector3.down * height * .5f);
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2 / sides, a1 = (i + 1) * Mathf.PI * 2 / sides;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                Vector3 b0 = m.MultiplyPoint3x4(d0 * radius + Vector3.down * height * .5f), b1 = m.MultiplyPoint3x4(d1 * radius + Vector3.down * height * .5f);
                Vector3 t0 = m.MultiplyPoint3x4(d0 * radiusTop + Vector3.up * height * .5f), t1 = m.MultiplyPoint3x4(d1 * radiusTop + Vector3.up * height * .5f);
                Vector3 outward = m.MultiplyVector((d0 + d1) * .5f);
                Quad(s, b0, t0, t1, b1, new Vector2(i / (float)sides, 0), new Vector2(i / (float)sides, 1), new Vector2((i + 1f) / sides, 1), new Vector2((i + 1f) / sides, 0), outward);
                if (caps)
                {
                    if (radiusTop > 0) Tri(capSub, top, t0, t1, new Vector2(.5f, .5f), new Vector2(.5f + d0.x * .5f, .5f + d0.z * .5f), new Vector2(.5f + d1.x * .5f, .5f + d1.z * .5f), m.MultiplyVector(Vector3.up));
                    Tri(capSub, bottom, b0, b1, new Vector2(.5f, .5f), new Vector2(.5f + d0.x * .5f, .5f + d0.z * .5f), new Vector2(.5f + d1.x * .5f, .5f + d1.z * .5f), m.MultiplyVector(Vector3.down));
                }
            }
        }
        // Bola low-poly (icosaedro facetado) com leve irregularidade, para copas de árvore.
        public void Blob(int s, Matrix4x4 m, float jitter, int seed)
        {
            var rnd = new System.Random(seed);
            float t = (1 + Mathf.Sqrt(5)) / 2;
            var p = new List<Vector3> {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1) };
            int[] f = { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                        3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
            var scale = new float[p.Count];
            for (int i = 0; i < p.Count; i++) { p[i] = p[i].normalized; scale[i] = 1 + ((float)rnd.NextDouble() - .5f) * 2 * jitter; }
            Vector3 center = m.MultiplyPoint3x4(Vector3.zero);
            for (int i = 0; i < f.Length; i += 3)
            {
                Vector3 a = m.MultiplyPoint3x4(p[f[i]] * scale[f[i]]), b = m.MultiplyPoint3x4(p[f[i + 1]] * scale[f[i + 1]]), c = m.MultiplyPoint3x4(p[f[i + 2]] * scale[f[i + 2]]);
                Tri(s, a, b, c, Vector2.zero, Vector2.right, Vector2.up, (a + b + c) / 3 - center);
            }
        }
        public int Count => v.Count;
        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            if (v.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(v); mesh.SetUVs(0, uv);
            mesh.subMeshCount = subs.Count;
            for (int i = 0; i < subs.Count; i++) mesh.SetTriangles(subs[i], i);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
