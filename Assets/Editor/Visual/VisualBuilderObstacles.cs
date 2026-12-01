using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Obstáculos (tambores, barreiras New Jersey com luzes, cones derrubáveis) e materiais da explosão.
public static partial class VisualBuilder
{
    static Texture2D glowTex, ringTex, scorchTex, barrelTex, chevronTex, coneTex;

    [MenuItem("Mini Circuito/Visual/Só obstáculos e explosão")]
    public static void BuildObstaclesOnly() { if (!Prepare()) return; BuildTextures(); BuildObstacles(); Finish(); }

    static void BuildObstacles()
    {
        glowTex = Glow(64); ringTex = RingTex(128); scorchTex = ScorchTex(128);
        barrelTex = BarrelLabel(256); chevronTex = Chevron(256, 128); coneTex = ConeTex(64, 128);

        var drumMat = Mat("Tambor", Color.white, barrelTex, 1, .45f, null, .3f);
        var rimMat = Mat("Tambor aro", new Color(.35f, .05f, .04f), null, 1, .5f, null, .5f);
        var metal = Mat("Metal", new Color(.75f, .76f, .78f), null, 1, .85f, null, .9f);
        var concrete = Mat("Concreto", Color.white, concreteTex, 1 / 4f, .1f);
        var chevron = Mat("Divisas amarelas", Color.white, chevronTex, 1, .35f);
        var housing = Mat("Metal escuro", new Color(.18f, .19f, .22f), null, 1, .45f, null, .4f);
        var lamp = Mat("Luz de alerta", new Color(1f, .6f, .1f), null, 1, .8f, null, 0, new Color(5f, 2f, 0f));
        var coneMat = Mat("Cone", Color.white, coneTex, 1, .4f);
        var coneBase = Mat("Base do cone", new Color(.12f, .12f, .13f), null, 1, .2f);

        var drumMesh = SaveMesh(DrumMesh(), "Tambor");
        var jerseyMesh = SaveMesh(JerseyMesh(2.3f), "Barreira New Jersey");
        var coneMesh = SaveMesh(ConeMesh(), "Cone");
        var lampMesh = SaveMesh(LampMesh(), "Luz de alerta");

        var obstacles = GameObject.Find("Mini Circuito/Interlagos inspirado - Waypoints/Obstaculos");
        int cones = 0, drums = 0, walls = 0;
        if (obstacles)
            foreach (Transform group in obstacles.transform)
            {
                var old = group.Find("Visual novo");
                if (old) Object.DestroyImmediate(old.gameObject);
                var visual = new GameObject("Visual novo").transform;
                visual.SetParent(group, false);
                float halfWidth = 1.2f;
                Transform block = null;
                foreach (Transform child in group)
                {
                    var barrel = child.GetComponent<ExplosiveBarrel>();
                    var renderer = child.GetComponent<MeshRenderer>();
                    if (barrel)
                    {
                        // Tambor novo dentro do barril (some junto quando ele explode). Compensa a escala do barril.
                        if (renderer) renderer.enabled = false;
                        if (barrel.decorations != null)
                            foreach (var d in barrel.decorations) if (d && d.GetComponent<Renderer>()) d.GetComponent<Renderer>().enabled = false;
                        var previous = child.Find("Tambor");
                        if (previous) Object.DestroyImmediate(previous.gameObject);
                        var drum = Draw("Tambor", child, drumMesh, drumMat, rimMat, metal);
                        drum.isStatic = false;
                        var s = child.localScale;
                        drum.transform.localScale = new Vector3(1 / s.x, 1 / s.y, 1 / s.z);
                        drum.transform.localRotation = Quaternion.Euler(0, Random.Range(0, 360f), 0);
                        halfWidth = Mathf.Max(halfWidth, Mathf.Abs(child.localPosition.x) + .4f);
                        drums++;
                    }
                    else if (child.name == "Bloqueio") { block = child; if (renderer) renderer.enabled = false; halfWidth = child.localScale.x * .5f; }
                    else if (child.name.StartsWith("Faixa preta") && renderer) renderer.enabled = false;
                }
                if (block)
                {
                    float bottom = block.localPosition.y - block.localScale.y * .5f;
                    var wall = Draw("Barreira", visual, jerseyMesh, concrete, chevron, housing);
                    wall.transform.localPosition = new Vector3(block.localPosition.x, bottom, block.localPosition.z);
                    for (int i = 0; i < 2; i++)
                    {
                        var light = Draw("Luz de alerta", visual, lampMesh, lamp);
                        light.isStatic = false;
                        light.transform.localPosition = wall.transform.localPosition + new Vector3(i == 0 ? -.85f : .85f, 1.24f, 0);
                        light.AddComponent<BlinkingLight>().SetOffset(i * .5f);
                    }
                    walls++;
                }
                // Cones em volta do obstáculo (com física: dá para derrubar; voltam ao lugar na largada).
                foreach (var local in new[] { new Vector3(-halfWidth - .7f, 0, -1f), new Vector3(halfWidth + .7f, 0, -1f), new Vector3(-halfWidth - .7f, 0, 1f), new Vector3(halfWidth + .7f, 0, 1f) })
                {
                    Vector3 world = group.TransformPoint(local);
                    if (!Physics.Raycast(world + Vector3.up * 3, Vector3.down, out var hit, 8, 1 << GroundLayer, QueryTriggerInteraction.Ignore)) continue;
                    var cone = Draw("Cone", visual, coneMesh, coneMat, coneBase);
                    cone.isStatic = false;
                    cone.transform.SetPositionAndRotation(hit.point, Quaternion.FromToRotation(Vector3.up, hit.normal) * Quaternion.Euler(0, group.eulerAngles.y + Random.Range(0, 90f), 0));
                    var box = cone.AddComponent<BoxCollider>(); box.center = new Vector3(0, .39f, 0); box.size = new Vector3(.4f, .78f, .4f);
                    var rb = cone.AddComponent<Rigidbody>();
                    rb.mass = 4; rb.linearDamping = .2f; rb.angularDamping = .5f;
                    rb.interpolation = RigidbodyInterpolation.Interpolate;
                    rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                    cone.AddComponent<ResettableProp>();
                    cones++;
                }
            }

        // Materiais da explosão para os dois carros.
        var fire = AdditiveMat("Explosão fogo", smokeTex, new Color(1, .95f, .9f, 1));
        var smoke = ParticleMat("Explosão fumaça", smokeTex, Color.white);
        var spark = AdditiveMat("Explosão faísca", glowTex, Color.white);
        var wave = AdditiveMat("Explosão onda", ringTex, Color.white);
        var scorch = ParticleMat("Marca queimada", scorchTex, Color.white);
        var carbon = Mat("Carbono", new Color(.07f, .07f, .08f), null, 1, .55f, null, .2f);
        foreach (var car in Object.FindObjectsByType<CarExplosion>(FindObjectsInactive.Include))
        {
            var so = new SerializedObject(car);
            so.FindProperty("fireMaterial").objectReferenceValue = fire;
            so.FindProperty("smokeMaterial").objectReferenceValue = smoke;
            so.FindProperty("sparkMaterial").objectReferenceValue = spark;
            so.FindProperty("shockwaveMaterial").objectReferenceValue = wave;
            so.FindProperty("scorchMaterial").objectReferenceValue = scorch;
            so.FindProperty("debrisMaterial").objectReferenceValue = carbon;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        Debug.Log("Obstáculos: " + drums + " tambores, " + walls + " barreiras, " + cones + " cones.");
    }
    static Material AdditiveMat(string name, Texture2D map, Color color)
    {
        var m = ParticleMat(name, map, color);
        m.SetFloat("_Blend", 2);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.One);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- Malhas ----------
    static Mesh DrumMesh()
    {
        var mb = new MeshBuilder(3); // 0 corpo, 1 aros/tampas, 2 metal
        mb.Cylinder(0, Matrix4x4.identity, .35f, 1.2f, 22, true, 1);
        foreach (float y in new[] { -.3f, .3f }) mb.Cylinder(1, Matrix4x4.Translate(new Vector3(0, y, 0)), .362f, .05f, 22, false);
        foreach (float y in new[] { -.585f, .585f }) mb.Cylinder(1, Matrix4x4.Translate(new Vector3(0, y, 0)), .358f, .035f, 22, false);
        mb.Cylinder(2, Matrix4x4.Translate(new Vector3(.17f, .615f, .05f)), .045f, .04f, 8, true);
        mb.Cylinder(2, Matrix4x4.Translate(new Vector3(-.2f, .608f, -.08f)), .03f, .03f, 8, true);
        return mb.ToMesh("Tambor");
    }
    static Mesh JerseyMesh(float length)
    {
        var mb = new MeshBuilder(3); // 0 concreto, 1 divisas, 2 suporte das luzes
        var profile = new[] { new Vector2(-.5f, 0), new Vector2(-.5f, .08f), new Vector2(-.22f, .3f), new Vector2(-.15f, 1.05f),
                              new Vector2(.15f, 1.05f), new Vector2(.22f, .3f), new Vector2(.5f, .08f), new Vector2(.5f, 0) };
        var mid = new Vector2(0, .45f);
        float h = length * .5f;
        for (int i = 0; i < profile.Length - 1; i++)
        {
            Vector2 a = profile[i], b = profile[i + 1];
            Vector2 n = new Vector2(b.y - a.y, -(b.x - a.x));
            if (Vector2.Dot(n, (a + b) * .5f - mid) < 0) n = -n;
            mb.Quad(0, new Vector3(-h, a.y, a.x), new Vector3(-h, b.y, b.x), new Vector3(h, b.y, b.x), new Vector3(h, a.y, a.x), new Vector3(0, n.y, n.x), length / 4, Vector2.Distance(a, b) / 4);
        }
        foreach (float side in new[] { -1f, 1f })
            for (int i = 0; i < profile.Length - 1; i++)
                mb.Tri(0, new Vector3(side * h, mid.y, mid.x), new Vector3(side * h, profile[i].y, profile[i].x), new Vector3(side * h, profile[i + 1].y, profile[i + 1].x),
                    Vector2.zero, Vector2.right, Vector2.up, Vector3.right * side);
        // Painéis de divisas nas duas faces inclinadas de cima.
        foreach (float face in new[] { -1f, 1f })
        {
            Vector2 a = new Vector2(.22f * face, .3f), b = new Vector2(.15f * face, 1.05f);
            Vector2 n = new Vector2(b.y - a.y, -(b.x - a.x)).normalized;
            if (Vector2.Dot(n, (a + b) * .5f - mid) < 0) n = -n;
            Vector2 p0 = Vector2.Lerp(a, b, .1f) + n * .012f, p1 = Vector2.Lerp(a, b, .92f) + n * .012f;
            float x0 = -h + .08f, x1 = h - .08f;
            mb.Quad(1, new Vector3(x0, p0.y, p0.x), new Vector3(x0, p1.y, p1.x), new Vector3(x1, p1.y, p1.x), new Vector3(x1, p0.y, p0.x),
                new Vector2(0, 0), new Vector2(0, 1), new Vector2(2, 1), new Vector2(2, 0), new Vector3(0, n.y, n.x));
        }
        foreach (float x in new[] { -.85f, .85f }) mb.Cylinder(2, Matrix4x4.Translate(new Vector3(x, 1.12f, 0)), .07f, .14f, 10, true);
        return mb.ToMesh("Jersey");
    }
    static Mesh ConeMesh()
    {
        var mb = new MeshBuilder(2);
        mb.Cylinder(0, Matrix4x4.Translate(new Vector3(0, .41f, 0)), .19f, .74f, 14, false, 0, .035f);
        mb.Box(1, Matrix4x4.Translate(new Vector3(0, .02f, 0)), new Vector3(.44f, .04f, .44f));
        return mb.ToMesh("Cone");
    }
    static Mesh LampMesh()
    {
        var mb = new MeshBuilder();
        mb.Blob(0, Matrix4x4.Scale(Vector3.one * .1f), 0, 1);
        return mb.ToMesh("Luz");
    }

    // ---------- Texturas ----------
    static Texture2D Glow(int size)
    {
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(size / 2f, size / 2f)) / (size / 2f);
                float a = Mathf.Clamp01(1 - d); a *= a;
                px[y * size + x] = new Color(1, 1, 1, a);
            }
        return SaveTex("Brilho", px, size, size, false, true);
    }
    static Texture2D RingTex(int size)
    {
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(size / 2f, size / 2f)) / (size / 2f);
                float a = Mathf.Exp(-Mathf.Pow((d - .82f) / .07f, 2)) + Mathf.Clamp01(.82f - d) * .15f;
                px[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(a) * (d < 1 ? 1 : 0));
            }
        return SaveTex("Onda de choque", px, size, size, false, true);
    }
    static Texture2D ScorchTex(int size)
    {
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size, v = y / (float)size;
                float d = Vector2.Distance(new Vector2(u, v), new Vector2(.5f, .5f)) * 2;
                float angle = Mathf.Atan2(v - .5f, u - .5f);
                float streaks = .5f + .5f * Mathf.Sin(angle * 9 + Fbm(u, v, 4, 2, 5) * 6);
                float a = Mathf.Clamp01((1 - d * 1.1f) * 1.6f + (Fbm(u, v, 8, 3, 7) - .5f) * .8f - streaks * d * .5f) * .9f;
                float g = .03f + Fbm(u, v, 16, 2, 9) * .05f;
                px[y * size + x] = new Color(g, g * .9f, g * .8f, a);
            }
        return SaveTex("Marca queimada", px, size, size, false, true);
    }
    // Rótulo do tambor: vermelho gasto, faixa amarela com o símbolo de perigo (triângulo com "!").
    static Texture2D BarrelLabel(int size)
    {
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size, v = y / (float)size;
                float wear = Fbm(u, v, 8, 3, 13);
                Color c = new Color(.72f, .07f, .05f) * (.8f + wear * .35f);
                if (Fbm(u, v, 32, 2, 17) > .72f) c = Color.Lerp(c, new Color(.35f, .28f, .25f), .5f); // arranhões
                if (v > .41f && v < .61f)
                {
                    c = new Color(1f, .8f, .05f) * (.9f + wear * .15f);
                    foreach (float center in new[] { .25f, .75f })
                    {
                        float lx = (u - center) / .075f, ly = (v - .425f) / .17f; // triângulo: base em ly=0, topo em ly=1
                        bool inside = ly > 0 && ly < 1 && Mathf.Abs(lx) < 1 - ly;
                        bool inner = ly > .14f && ly < .82f && Mathf.Abs(lx) < (1 - ly) - .2f;
                        bool mark = Mathf.Abs(lx) < .09f && ((ly > .33f && ly < .62f) || (ly > .2f && ly < .27f));
                        if (inside && (!inner || mark)) c = new Color(.06f, .06f, .06f);
                    }
                }
                px[y * size + x] = c;
            }
        return SaveTex("Tambor", px, size, size);
    }
    static Texture2D Chevron(int w, int h)
    {
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w, v = y / (float)h;
                bool yellow = Mathf.Repeat(u * 4 + Mathf.Abs(v - .5f) * 1.6f, 1) < .5f;
                Color c = yellow ? new Color(1f, .78f, 0f) : new Color(.06f, .06f, .07f);
                c *= .9f + Fbm(u, v, 8, 2, 23) * .15f; c.a = 1;
                px[y * w + x] = c;
            }
        return SaveTex("Divisas", px, w, h);
    }
    static Texture2D ConeTex(int w, int h)
    {
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float v = y / (float)h;
                bool band = (v > .4f && v < .52f) || (v > .64f && v < .73f);
                px[y * w + x] = band ? new Color(.95f, .95f, .95f) : new Color(1f, .4f, .04f);
            }
        return SaveTex("Cone", px, w, h);
    }
}
