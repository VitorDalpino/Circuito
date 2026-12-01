using System;
using System.Collections.Generic;
using UnityEngine;

// Closed cubic B-spline controlled by Inspector waypoints. No package dependency.
public class InterlagosTrack : MonoBehaviour
{
    [Serializable]
    public struct Waypoint
    {
        public string section;
        public Vector3 position;
        public bool kerbs;
        public bool runoff;
        public Waypoint(string name, Vector3 point, bool curb = true, bool escape = true)
        { section = name; position = point; kerbs = curb; runoff = escape; }
    }
    [Header("Closed route / driving order")]
    public List<Waypoint> waypoints = new List<Waypoint>();
    [Tooltip("Control points of a smooth B-spline; the road approximates them.")]
    [SerializeField, Range(8, 32)] int samplesPerWaypoint = 16;
    [SerializeField] float trackWidth = 12f;
    [SerializeField] float shoulderWidth = 1f;
    [SerializeField] float runoffWidth = 4f;
    [SerializeField] float kerbWidth = 0.8f;
    [SerializeField] float barrierHeight = 1.1f;
    [SerializeField] float barrierThickness = 0.25f;
    [Header("Materials")]
    public Material asphalt, grass, gravel, red, white, black;
    public PhysicsMaterial surfacePhysics, barrierPhysics;
    [Header("Race references")]
    public SimpleCarGame car;
    public List<int> checkpointWaypoints = new List<int>();
    [Header("Baked geometry (generated in Editor)")]
    [SerializeField] Transform generatedRoot;
    [SerializeField] float circuitLength;
    [SerializeField] int surfaceTriangles;
    public float CircuitLength => circuitLength;
    public float Width => trackWidth;
    public int SurfaceTriangles => surfaceTriangles;
    public int SampleCount => waypoints.Count * samplesPerWaypoint;
    public Transform GeneratedRoot => generatedRoot;

    public Vector3 Evaluate(int segment, float t)
    {
        int n = waypoints.Count;
        Vector3 p0 = waypoints[(segment - 1 + n) % n].position;
        Vector3 p1 = waypoints[segment % n].position;
        Vector3 p2 = waypoints[(segment + 1) % n].position;
        Vector3 p3 = waypoints[(segment + 2) % n].position;
        float t2 = t * t, t3 = t2 * t;
        return (p0 * Mathf.Pow(1 - t, 3) + p1 * (3 * t3 - 6 * t2 + 4)
            + p2 * (-3 * t3 + 3 * t2 + 3 * t + 1) + p3 * t3) / 6f;
    }
    public Vector3 Tangent(int segment, float t)
    {
        int n = waypoints.Count;
        Vector3 p0 = waypoints[(segment - 1 + n) % n].position;
        Vector3 p1 = waypoints[segment % n].position;
        Vector3 p2 = waypoints[(segment + 1) % n].position;
        Vector3 p3 = waypoints[(segment + 2) % n].position;
        return (-p0 * (1 - t) * (1 - t) + p1 * (3 * t * t - 4 * t)
            + p2 * (-3 * t * t + 2 * t + 1) + p3 * t * t).normalized;
    }
    public float MeasureLength()
    {
        float length = 0;
        Vector3 previous = Evaluate(0, 0);
        for (int i = 1; i <= SampleCount; i++)
        {
            Vector3 p = Evaluate((i / samplesPerWaypoint) % waypoints.Count, (i % samplesPerWaypoint) / (float)samplesPerWaypoint);
            length += Vector3.Distance(previous, p); previous = p;
        }
        return length;
    }
    [ContextMenu("Normalize length to 861.8 m (1:5)")]
    public void NormalizeLength()
    {
        if (waypoints.Count < 4) return;
        float scale = 861.8f / Mathf.Max(1, MeasureLength());
        for (int i = 0; i < waypoints.Count; i++)
        { Waypoint p = waypoints[i]; p.position *= scale; waypoints[i] = p; }
    }
    [ContextMenu("Rebuild track")]
    public void Rebuild()
    {
#if UNITY_EDITOR
        if (Application.isPlaying) { Debug.LogWarning("Stop Play mode before rebuilding.", this); return; }
        if (waypoints.Count < 4 || !asphalt || !grass || !red || !white || !black)
            throw new InvalidOperationException("Provide at least four waypoints and the track materials.");
        if (generatedRoot) UnityEngine.Object.DestroyImmediate(generatedRoot.gameObject);
        generatedRoot = new GameObject("Generated track").transform;
        generatedRoot.SetParent(transform, false);
        int count = SampleCount;
        Vector3[] centers = new Vector3[count + 1], forwards = new Vector3[count + 1], rights = new Vector3[count + 1];
        float[] leftEdges = new float[count + 1], rightEdges = new float[count + 1];
        bool[] curves = new bool[count];
        for (int i = 0; i <= count; i++)
        {
            int segment = (i / samplesPerWaypoint) % waypoints.Count;
            float t = (i % samplesPerWaypoint) / (float)samplesPerWaypoint;
            centers[i] = Evaluate(segment, t); forwards[i] = Tangent(segment, t);
            rights[i] = Vector3.Cross(Vector3.up, forwards[i]).normalized;
        }
        for (int i = 0; i < count; i++)
        {
            Vector3 before = forwards[(i - 2 + count) % count], after = forwards[(i + 2) % count];
            float curvature = Vector3.SignedAngle(before, after, Vector3.up) * Mathf.Deg2Rad /
                Mathf.Max(0.1f, Vector3.Distance(centers[(i - 2 + count) % count], centers[(i + 2) % count]));
            int segment = i / samplesPerWaypoint;
            bool escape = waypoints[segment].runoff;
            curves[i] = waypoints[segment].kerbs && Mathf.Abs(curvature) > 0.008f;
            // Widen only the outside of a bend; the inside radius stays safe.
            leftEdges[i] = trackWidth * 0.5f + shoulderWidth + (escape ? Mathf.Clamp01(curvature / 0.035f) * runoffWidth : 0);
            rightEdges[i] = trackWidth * 0.5f + shoulderWidth + (escape ? Mathf.Clamp01(-curvature / 0.035f) * runoffWidth : 0);
        }
        leftEdges[count] = leftEdges[0]; rightEdges[count] = rightEdges[0];
        circuitLength = MeasureLength();
        var surface = MakeRibbon("SurfaceCollider", centers, rights, leftEdges, rightEdges, 0);
        surfaceTriangles = surface.triangles.Length / 3;
        var collisionObject = new GameObject("Smooth surface collider"); collisionObject.transform.SetParent(generatedRoot, false);
        collisionObject.layer = 8;
        var collider = collisionObject.AddComponent<MeshCollider>();
        collider.cookingOptions = MeshColliderCookingOptions.CookForFasterSimulation | MeshColliderCookingOptions.EnableMeshCleaning
            | MeshColliderCookingOptions.WeldColocatedVertices | MeshColliderCookingOptions.UseFastMidphase;
        collider.sharedMesh = surface; collider.sharedMaterial = surfacePhysics;
        float[] halfWidths = new float[count + 1];
        for (int i = 0; i <= count; i++) halfWidths[i] = trackWidth * 0.5f;
        Render("Asphalt", MakeRibbon("Asphalt", centers, rights, halfWidths, halfWidths, 0.005f), new[] { asphalt });
        for (int side = -1; side <= 1; side += 2)
        {
            var shoulders = MakeSideStrip("Runoff" + side, centers, rights, halfWidths, side < 0 ? leftEdges : rightEdges, side, 0.007f, null);
            Render("Runoff " + side, shoulders, new[] { gravel ? gravel : grass });
            float[] curbOuter = new float[count + 1];
            for (int i = 0; i <= count; i++) curbOuter[i] = halfWidths[i] + kerbWidth;
            Render("Kerbs " + side, MakeSideStrip("Kerbs" + side, centers, rights, halfWidths, curbOuter, side, 0.014f, curves), new[] { red, white });
            var wall = MakeWall("Barrier" + side, centers, rights, side < 0 ? leftEdges : rightEdges, side);
            var go = Render("Barrier " + side, wall, new[] { red, white });
            go.layer = 10;
            var wallCollider = go.AddComponent<MeshCollider>(); wallCollider.sharedMesh = wall;
            wallCollider.sharedMaterial = barrierPhysics;
        }
        CreateRace(centers, forwards, rights);
        var race = UnityEngine.Object.FindFirstObjectByType<RaceManager>();
        if (race) { race.BindTrackCheckpoints(); UnityEditor.EditorUtility.SetDirty(race); }
        if (car)
        {
            Vector3 start = centers[0] + Vector3.up * 0.65f - forwards[0] * 4f;
            car.transform.position = transform.TransformPoint(start);
            car.transform.rotation = transform.rotation * Quaternion.LookRotation(forwards[0], Vector3.up);
            if (car.followCamera) { car.followCamera.position = car.transform.position - car.transform.forward * 8 + Vector3.up * 4.5f; car.followCamera.LookAt(car.transform.position + car.transform.forward * 4 + Vector3.up); }
            UnityEditor.EditorUtility.SetDirty(car);
        }
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        UnityEditor.AssetDatabase.SaveAssets();
#endif
    }
#if UNITY_EDITOR
    Mesh SaveMesh(string name, Vector3[] vertices, List<int>[] triangles)
    {
        string folder = "Assets/Tracks/InterlagosGenerated";
        System.IO.Directory.CreateDirectory(folder);
        string path = folder + "/" + name + ".asset";
        Mesh mesh = UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!mesh) { mesh = new Mesh(); UnityEditor.AssetDatabase.CreateAsset(mesh, path); }
        mesh.Clear(); mesh.name = name; mesh.vertices = vertices; mesh.subMeshCount = triangles.Length;
        for (int i = 0; i < triangles.Length; i++) mesh.SetTriangles(triangles[i], i);
        // UV em metros no plano XZ: as texturas de asfalto, brita e grama se repetem sem esticar.
        var uv = new Vector2[vertices.Length];
        for (int i = 0; i < vertices.Length; i++) uv[i] = new Vector2(vertices[i].x, vertices[i].z);
        mesh.uv = uv;
        mesh.RecalculateNormals(); mesh.RecalculateBounds(); mesh.RecalculateTangents();
        UnityEditor.EditorUtility.SetDirty(mesh);
        return mesh;
    }
    Mesh MakeRibbon(string name, Vector3[] centers, Vector3[] rights, float[] left, float[] right, float lift)
    {
        Vector3[] vertices = new Vector3[centers.Length * 2];
        var tri = new List<int>();
        for (int i = 0; i < centers.Length; i++)
        { vertices[i * 2] = centers[i] - rights[i] * left[i] + Vector3.up * lift; vertices[i * 2 + 1] = centers[i] + rights[i] * right[i] + Vector3.up * lift; }
        for (int i = 0; i < centers.Length - 1; i++) Quad(tri, i * 2, i * 2 + 2, i * 2 + 3, i * 2 + 1);
        return SaveMesh(name, vertices, new[] { tri });
    }
    Mesh MakeSideStrip(string name, Vector3[] centers, Vector3[] rights, float[] inner, float[] outer, int side, float lift, bool[] mask)
    {
        Vector3[] vertices = new Vector3[centers.Length * 2];
        var triangles = mask == null ? new[] { new List<int>() } : new[] { new List<int>(), new List<int>() };
        for (int i = 0; i < centers.Length; i++)
        {
            float left = side < 0 ? outer[i] : inner[i], right = side < 0 ? inner[i] : outer[i];
            vertices[i * 2] = centers[i] + rights[i] * side * left + Vector3.up * lift;
            vertices[i * 2 + 1] = centers[i] + rights[i] * side * right + Vector3.up * lift;
        }
        for (int i = 0; i < centers.Length - 1; i++)
        {
            if (mask != null && !mask[i]) continue;
            Quad(triangles[mask == null ? 0 : (i / 2) % 2], i * 2, i * 2 + 2, i * 2 + 3, i * 2 + 1);
        }
        return SaveMesh(name, vertices, triangles);
    }
    Mesh MakeWall(string name, Vector3[] centers, Vector3[] rights, float[] edges, int side)
    {
        Vector3[] vertices = new Vector3[centers.Length * 4];
        var triangles = new[] { new List<int>(), new List<int>() };
        for (int i = 0; i < centers.Length; i++)
        {
            Vector3 inner = centers[i] + rights[i] * side * edges[i], outer = inner + rights[i] * side * barrierThickness;
            vertices[i * 4] = inner - Vector3.up * 0.2f; vertices[i * 4 + 1] = inner + Vector3.up * barrierHeight;
            vertices[i * 4 + 2] = outer + Vector3.up * barrierHeight; vertices[i * 4 + 3] = outer - Vector3.up * 0.2f;
        }
        for (int i = 0; i < centers.Length - 1; i++)
        {
            var tri = triangles[(i / 3) % 2];
            for (int face = 0; face < 4; face++)
            {
                int next = (face + 1) % 4;
                if (side > 0) Quad(tri, i * 4 + face, (i + 1) * 4 + face, (i + 1) * 4 + next, i * 4 + next);
                else Quad(tri, i * 4 + next, (i + 1) * 4 + next, (i + 1) * 4 + face, i * 4 + face);
            }
        }
        return SaveMesh(name, vertices, triangles);
    }
    static void Quad(List<int> tri, int a, int b, int c, int d)
    { tri.Add(a); tri.Add(b); tri.Add(c); tri.Add(a); tri.Add(c); tri.Add(d); }
    GameObject Render(string name, Mesh mesh, Material[] materials)
    {
        var go = new GameObject(name); go.transform.SetParent(generatedRoot, false); go.layer = 11;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = materials;
        return go;
    }
    void CreateRace(Vector3[] centers, Vector3[] forwards, Vector3[] rights)
    {
        var gates = new List<Transform>();
        for (int g = 0; g <= checkpointWaypoints.Count; g++)
        {
            int index = g == checkpointWaypoints.Count ? 0 : Mathf.Clamp(checkpointWaypoints[g], 1, waypoints.Count - 1);
            int sample = index * samplesPerWaypoint;
            var gate = new GameObject(g == checkpointWaypoints.Count ? "Finish" : "Checkpoint " + (g + 1) + " - " + waypoints[index].section).transform;
            gate.SetParent(generatedRoot, false); gate.localPosition = centers[sample]; gate.localRotation = Quaternion.LookRotation(forwards[sample], Vector3.up);
            gates.Add(gate);
            if (g != checkpointWaypoints.Count)
            {
                var sign = new GameObject("Section sign").transform; sign.SetParent(generatedRoot, false);
                sign.localPosition = centers[sample] + rights[sample] * (trackWidth * 0.5f + 1.5f) + Vector3.up * 2.3f;
                sign.localRotation = Quaternion.LookRotation(forwards[sample], Vector3.up);
                var text = sign.gameObject.AddComponent<TextMesh>(); text.text = waypoints[index].section; text.fontSize = 48; text.characterSize = 0.1f;
                text.anchor = TextAnchor.MiddleCenter; text.color = Color.white; sign.gameObject.layer = 11;
            }
        }
        if (car) car.checkpoints = gates.ToArray();
        // Thin visual paint uses the existing smooth collider, never raised physical tiles.
        var vertices = new List<Vector3>(); var triangles = new[] { new List<int>(), new List<int>() };
        for (int row = 0; row < 2; row++) for (int column = 0; column < 12; column++)
        {
            float x0 = -trackWidth / 2 + column * trackWidth / 12, x1 = x0 + trackWidth / 12;
            float z0 = (row - 1) * 0.6f, z1 = z0 + 0.6f; int v = vertices.Count;
            Vector3 p = centers[0] + Vector3.up * 0.02f;
            vertices.Add(p + rights[0] * x0 + forwards[0] * z0); vertices.Add(p + rights[0] * x0 + forwards[0] * z1);
            vertices.Add(p + rights[0] * x1 + forwards[0] * z1); vertices.Add(p + rights[0] * x1 + forwards[0] * z0);
            Quad(triangles[(row + column) % 2], v, v + 1, v + 2, v + 3);
        }
        Render("Start finish line", SaveMesh("FinishPaint", vertices.ToArray(), triangles), new[] { white, black });
    }
#endif
    void OnDrawGizmosSelected()
    {
        if (waypoints == null || waypoints.Count < 4) return;
        Gizmos.color = Color.cyan;
        Vector3 previous = transform.TransformPoint(Evaluate(0, 0));
        for (int i = 1; i <= SampleCount; i++)
        {
            Vector3 p = transform.TransformPoint(Evaluate((i / samplesPerWaypoint) % waypoints.Count, (i % samplesPerWaypoint) / (float)samplesPerWaypoint));
            Gizmos.DrawLine(previous, p); previous = p;
        }
        Gizmos.color = Color.yellow;
        foreach (var waypoint in waypoints) Gizmos.DrawSphere(transform.TransformPoint(waypoint.position), 0.6f);
    }
}
