using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Cenário: terreno com morros, arquibancadas com torcida, árvores, prédios ao fundo, boxes e céu.
public static partial class VisualBuilder
{
    struct Footprint { public Matrix4x4 worldToLocal; public Vector2 min, max; }
    static readonly List<Footprint> blocked = new List<Footprint>();
    static Bounds pitBounds;

    static void BuildScenery()
    {
        blocked.Clear();
        var concrete = Mat("Concreto", Color.white, concreteTex, 1 / 4f, .1f);
        var grass = Mat("Grama", Color.white, grassTex, 1 / 6f, .05f);
        BuildTerrain(grass);
        BuildPits(concrete);
        BuildStands(concrete);
        BuildSkyline();
        BuildTrees();
        BuildAtmosphere();
    }
    static bool IsBlocked(Vector3 p, float margin)
    {
        if (pitBounds.size != Vector3.zero)
        {
            var b = pitBounds; b.Expand(new Vector3(margin * 2, 1000, margin * 2));
            if (b.Contains(new Vector3(p.x, b.center.y, p.z))) return true;
        }
        foreach (var f in blocked)
        {
            var l = f.worldToLocal.MultiplyPoint3x4(p);
            if (l.x > f.min.x - margin && l.x < f.max.x + margin && l.z > f.min.y - margin && l.z < f.max.y + margin) return true;
        }
        return false;
    }

    // ---------- Terreno ----------
    static List<float> Axis(float center, float inner, float outer)
    {
        var list = new List<float>();
        for (float d = -inner; d <= inner + .01f; d += 2) list.Add(center + d);
        float step = 3, pos = inner;
        while (pos < outer) { pos += step; step *= 1.16f; list.Add(center + pos); list.Insert(0, center - pos); }
        return list;
    }
    static void BuildTerrain(Material grass)
    {
        var group = VisualGroup("Terreno");
        Vector3 c = TrackCenter();
        var xs = Axis(Mathf.Round(c.x), 230, 520);
        var zs = Axis(Mathf.Round(c.z), 230, 520);
        int nx = xs.Count, nz = zs.Count;
        var vertices = new Vector3[nx * nz];
        var uvs = new Vector2[nx * nz];
        for (int j = 0; j < nz; j++)
        {
            if (j % 20 == 0) EditorUtility.DisplayProgressBar("Gerando terreno", "Calculando relevo...", j / (float)nz);
            for (int i = 0; i < nx; i++)
            {
                float x = xs[i], z = zs[j];
                vertices[j * nx + i] = new Vector3(x, GroundHeight(x, z), z);
                uvs[j * nx + i] = new Vector2(x, z);
            }
        }
        EditorUtility.ClearProgressBar();
        var triangles = new int[(nx - 1) * (nz - 1) * 6];
        int t = 0;
        for (int j = 0; j < nz - 1; j++)
            for (int i = 0; i < nx - 1; i++)
            {
                int a = j * nx + i, b = a + 1, d = a + nx, e = d + 1;
                triangles[t++] = a; triangles[t++] = d; triangles[t++] = e;
                triangles[t++] = a; triangles[t++] = e; triangles[t++] = b;
            }
        var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
        mesh.vertices = vertices; mesh.uv = uvs; mesh.triangles = triangles;
        mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
        var go = Draw("Terreno", group, SaveMesh(mesh, "Terreno"), grass);
        go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        // A laje plana antiga fica desligada (o terreno novo segue o relevo da pista).
        var old = GameObject.Find("Mini Circuito/Interlagos inspirado - Waypoints/Paisagem");
        if (old) old.SetActive(false);
    }

    // ---------- Boxes ----------
    static void BuildPits(Material concrete)
    {
        var group = VisualGroup("Boxes");
        var waypoints = GameObject.Find("Mini Circuito/Interlagos inspirado - Waypoints").transform;
        bool any = false; pitBounds = new Bounds();
        var doors = new List<Transform>();
        foreach (Transform child in waypoints)
        {
            if (child.name.StartsWith("Box ") && child.GetComponent<Renderer>())
            {
                var b = child.GetComponent<Renderer>().bounds;
                if (!any) { pitBounds = b; any = true; } else pitBounds.Encapsulate(b);
            }
            if (child.name.StartsWith("Porta box")) doors.Add(child);
        }
        if (!any) return;
        var glass = Mat("Vidro", new Color(.16f, .24f, .34f), null, 1, .92f, null, .2f);
        var steel = Mat("Metal escuro", new Color(.18f, .19f, .22f), null, 1, .45f, null, .4f);
        var roof = Mat("Telhado branco", new Color(.92f, .92f, .93f), null, 1, .25f);
        var red = Mat("Vermelho F1", new Color32(225, 6, 0, 255), null, 1, .35f);
        var b0 = pitBounds;
        var mb = new MeshBuilder(4);
        float length = b0.size.z + 2, top = b0.max.y;
        // Andar de cima envidraçado, laje do teto com beiral e faixa vermelha voltada para a pista (lado -X).
        mb.Box(0, Matrix4x4.Translate(new Vector3(b0.center.x + .8f, top + 1.6f, b0.center.z)), new Vector3(b0.size.x - 1.6f, 3.2f, length));
        mb.Box(1, Matrix4x4.Translate(new Vector3(b0.center.x - .6f, top + 3.38f, b0.center.z)), new Vector3(b0.size.x + 2.8f, .36f, length + 2));
        mb.Box(2, Matrix4x4.Translate(new Vector3(b0.min.x - 1.95f, top + 3.05f, b0.center.z)), new Vector3(.22f, 1f, length + 2));
        for (float z = b0.min.z - .5f; z <= b0.max.z + .6f; z += 6)
            mb.Box(3, Matrix4x4.Translate(new Vector3(b0.min.x - 1.6f, top + 1.6f, z)), new Vector3(.18f, 3.2f, .18f));
        Color[] teams = { new Color(.85f, .1f, .1f), new Color(.15f, .4f, .9f), new Color(1f, .78f, .05f), new Color(.1f, .6f, .3f) };
        var stripes = new MeshBuilder(4);
        for (int i = 0; i < doors.Count; i++)
        {
            var d = doors[i];
            stripes.Box(i % 4, Matrix4x4.Translate(d.position + new Vector3(-.04f, 1.45f, 0)), new Vector3(.06f, .3f, 3.9f));
        }
        Draw("Prédio dos boxes", group, SaveMesh(mb.ToMesh("Boxes"), "Boxes"), glass, roof, red, steel);
        var teamMats = new Material[4];
        for (int i = 0; i < 4; i++) teamMats[i] = Mat("Equipe " + (i + 1), teams[i], null, 1, .4f);
        Draw("Faixas das equipes", group, SaveMesh(stripes.ToMesh("Faixas"), "Faixas das equipes"), teamMats);
        Sign(group, "BOXES  ·  INTERLAGOS", new Vector3(b0.min.x - 2.08f, top + 3.05f, b0.center.z), Quaternion.Euler(0, 90, 0), new Vector2(length, .9f));
        // Torre de largada: topo escuro com faixa e nome.
        var tower = waypoints.Find("Torre de largada");
        if (tower)
        {
            var tb = tower.GetComponent<Renderer>().bounds;
            var cap = new MeshBuilder(2);
            cap.Box(0, Matrix4x4.Translate(new Vector3(tb.center.x, tb.max.y + .8f, tb.center.z)), new Vector3(tb.size.x + .8f, 1.6f, tb.size.z + .8f));
            cap.Box(1, Matrix4x4.Translate(new Vector3(tb.center.x, tb.max.y + .05f, tb.center.z)), new Vector3(tb.size.x + .9f, .22f, tb.size.z + .9f));
            Draw("Topo da torre", group, SaveMesh(cap.ToMesh("Torre"), "Topo da torre"), steel, red);
            Sign(group, "INTERLAGOS", new Vector3(tb.min.x - .42f, tb.max.y + .8f, tb.center.z), Quaternion.Euler(0, 90, 0), new Vector2(tb.size.z + .6f, 1.2f));
        }
        // Área reservada: boxes + torre de largada, com folga (árvores e arquibancadas ficam fora).
        var pad = pitBounds;
        if (tower) pad.Encapsulate(tower.GetComponent<Renderer>().bounds);
        pad.Expand(new Vector3(6, 0, 4)); pitBounds = pad;
    }
    static void Sign(Transform parent, string text, Vector3 position, Quaternion rotation, Vector2 size)
    {
        var label = new GameObject("Letreiro " + text).AddComponent<TextMeshPro>();
        label.transform.SetParent(parent, false);
        label.transform.SetPositionAndRotation(position, rotation);
        label.rectTransform.sizeDelta = size;
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/TitilliumWeb/TitilliumWeb-Black SDF.asset");
        if (font) { label.font = font; label.fontSharedMaterial = font.material; }
        label.text = text; label.color = Color.white; label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true; label.fontSizeMin = 1; label.fontSizeMax = 40; label.characterSpacing = 8;
    }

    // ---------- Arquibancadas ----------
    static void BuildStands(Material concrete)
    {
        var group = VisualGroup("Arquibancadas");
        var crowd = Mat("Torcida", Color.white, crowdTex, 1, .1f);
        var roof = Mat("Telhado branco", new Color(.92f, .92f, .93f), null, 1, .25f);
        var steel = Mat("Metal escuro", new Color(.18f, .19f, .22f), null, 1, .45f, null, .4f);
        var ads = Mat("Placas de publicidade", Color.white, adsTex, 1, .3f);
        var mb = new MeshBuilder(5);
        var finish = GameObject.Find("Mini Circuito/Interlagos inspirado - Waypoints/Generated track/Finish");
        // Alvos: reta principal (maior, com letreiro) e algumas curvas famosas.
        var targets = new List<(Vector3 point, float length, bool main)>();
        // A reta principal tenta vários pontos (antes e depois da largada) dos dois lados; fica a primeira que couber.
        if (finish) foreach (float k in new[] { 22f, 0f, -20f, -38f, 44f })
            targets.Add((finish.transform.position + finish.transform.forward * k, 64, true));
        foreach (var name in new[] { "Checkpoint 1", "Checkpoint 4", "Checkpoint 10", "Checkpoint 3", "Checkpoint 8" })
        {
            var cp = FindChildStarting(GameObject.Find("Mini Circuito/Interlagos inspirado - Waypoints/Generated track").transform, name);
            if (cp) targets.Add((cp.position, 38, false));
        }
        int built = 0;
        bool mainPlaced = false;
        foreach (var target in targets)
        {
            if (target.main && mainPlaced) continue;
            TrackDistance(target.point, out var s);
            bool placed = false;
            float[] lengths = target.main ? new[] { 64f, 48f, 36f } : new[] { target.length, target.length * .7f };
            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float offset in new[] { 18f, 21f, 25f })
                    foreach (float length in lengths)
                    {
                        if (placed) break;
                        Vector3 away = s.right * side;
                        Vector3 origin = s.p + away * offset;
                        origin.y = GroundHeight(origin.x, origin.z);
                        var rotation = Quaternion.LookRotation(away, Vector3.up);
                        var toWorld = Matrix4x4.TRS(origin, rotation, Vector3.one);
                        if (!StandFits(toWorld, length, 13)) continue;
                        BuildStand(mb, toWorld, length);
                        blocked.Add(new Footprint { worldToLocal = toWorld.inverse, min = new Vector2(-length / 2 - 1, -1), max = new Vector2(length / 2 + 1, 13) });
                        if (target.main) Sign(group, "INTERLAGOS", toWorld.MultiplyPoint3x4(new Vector3(0, 11.1f, -1.1f)), rotation, new Vector2(length * .6f, 1.5f));
                        placed = true; built++;
                        if (target.main) mainPlaced = true;
                    }
                if (placed) break;
            }
        }
        if (built > 0) Draw("Arquibancadas", group, SaveMesh(mb.ToMesh("Arquibancadas"), "Arquibancadas"), concrete, crowd, ads, roof, steel);
        Debug.Log("Arquibancadas criadas: " + built);
    }
    static Transform FindChildStarting(Transform parent, string prefix)
    {
        foreach (Transform c in parent) if (c.name.StartsWith(prefix + " ") || c.name == prefix) return c;
        return null;
    }
    static bool StandFits(Matrix4x4 toWorld, float length, float clearance)
    {
        for (float x = -length / 2; x <= length / 2 + .1f; x += 4)
            for (float z = 0; z <= 12; z += 3)
            {
                var p = toWorld.MultiplyPoint3x4(new Vector3(x, 0, z));
                if (TrackDistance(p) < clearance || IsBlocked(p, 2)) return false;
            }
        return true;
    }
    static void BuildStand(MeshBuilder mb, Matrix4x4 m, float length)
    {
        const int rows = 10; const float rise = .55f, tread = .95f, front = 1.4f;
        float half = length / 2, depth = .3f + rows * tread, topY = front + rows * rise;
        Vector3 P(float x, float y, float z) => m.MultiplyPoint3x4(new Vector3(x, y, z));
        Vector3 toTrack = m.MultiplyVector(Vector3.back), up = m.MultiplyVector(Vector3.up);
        // Muro da frente (concreto) com placas de publicidade.
        mb.Box(0, m * Matrix4x4.Translate(new Vector3(0, (front - 3) / 2, .15f)), new Vector3(length, front + 3, .3f), .25f);
        mb.Quad(2, P(-half, .25f, -.02f), P(-half, front - .15f, -.02f), P(half, front - .15f, -.02f), P(half, .25f, -.02f),
            new Vector2(0, 0), new Vector2(0, 1), new Vector2(length / 16, 1), new Vector2(length / 16, 0), toTrack);
        for (int r = 0; r < rows; r++)
        {
            float y = front + r * rise, z = .3f + r * tread;
            mb.Quad(1, P(-half, y, z), P(-half, y + rise, z), P(half, y + rise, z), P(half, y, z),
                new Vector2(0, 0), new Vector2(0, 1), new Vector2(length / 2.4f, 1), new Vector2(length / 2.4f, 0), toTrack);
            mb.Quad(0, P(-half, y + rise, z), P(-half, y + rise, z + tread), P(half, y + rise, z + tread), P(half, y + rise, z), up, length / 4, tread / 4);
        }
        // Laterais e fundo.
        foreach (float x in new[] { -half - .15f, half + .15f })
            mb.Box(0, m * Matrix4x4.Translate(new Vector3(x, (topY - 3) / 2 + .3f, depth / 2)), new Vector3(.3f, topY + 3.6f, depth + .3f), .25f);
        mb.Box(0, m * Matrix4x4.Translate(new Vector3(0, (topY + 3.6f - 3) / 2, depth + .15f)), new Vector3(length + .6f, topY + 6.6f, .3f), .25f);
        // Cobertura com pilares.
        float roofY = topY + 3.2f;
        mb.Box(3, m * Matrix4x4.TRS(new Vector3(0, roofY, depth / 2 - .6f), Quaternion.Euler(-4, 0, 0), Vector3.one), new Vector3(length + 1.2f, .28f, depth + 2.4f));
        for (float x = -half; x <= half + .1f; x += 8)
            mb.Box(4, m * Matrix4x4.Translate(new Vector3(x, (topY + roofY) / 2, depth - .2f)), new Vector3(.3f, roofY - topY + .4f, .3f));
    }

    // ---------- Prédios ao fundo (São Paulo) ----------
    static void BuildSkyline()
    {
        var group = VisualGroup("Cidade ao fundo");
        var rnd = new System.Random(2026);
        Vector3 c = TrackCenter();
        var mb = new MeshBuilder(3);
        for (int i = 0; i < 90; i++)
        {
            float angle = (float)rnd.NextDouble() * Mathf.PI * 2;
            float radius = 360 + (float)rnd.NextDouble() * 90;
            float x = c.x + Mathf.Cos(angle) * radius, z = c.z + Mathf.Sin(angle) * radius;
            float w = 14 + (float)rnd.NextDouble() * 18, d = 14 + (float)rnd.NextDouble() * 18, h = 24 + (float)(rnd.NextDouble() * rnd.NextDouble()) * 90;
            float y = GroundHeight(x, z) - 3;
            var m = Matrix4x4.TRS(new Vector3(x, y + h / 2, z), Quaternion.Euler(0, (float)rnd.NextDouble() * 90, 0), Vector3.one);
            mb.Box(rnd.Next(3), m, new Vector3(w, h, d), 1 / 6f);
        }
        var go = Draw("Prédios", group, SaveMesh(mb.ToMesh("Cidade"), "Cidade ao fundo"),
            Mat("Prédio claro", new Color(.92f, .92f, .9f), windowTex, 1, .3f),
            Mat("Prédio azulado", new Color(.72f, .8f, .9f), windowTex, 1, .45f),
            Mat("Prédio bege", new Color(.88f, .8f, .68f), windowTex, 1, .25f));
        go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    // ---------- Árvores ----------
    static void BuildTrees()
    {
        var group = VisualGroup("Árvores");
        var rnd = new System.Random(77);
        Vector3 c = TrackCenter();
        var mb = new MeshBuilder(3);
        int count = 0;
        for (int attempt = 0; attempt < 2600 && count < 620; attempt++)
        {
            bool hill = attempt % 3 == 0;
            float x, z;
            if (hill)
            {
                float angle = (float)rnd.NextDouble() * Mathf.PI * 2, radius = 200 + (float)rnd.NextDouble() * 140;
                x = c.x + Mathf.Cos(angle) * radius; z = c.z + Mathf.Sin(angle) * radius;
            }
            else { x = c.x + ((float)rnd.NextDouble() - .5f) * 440; z = c.z + ((float)rnd.NextDouble() - .5f) * 440; }
            var p = new Vector3(x, 0, z);
            float clearance = TrackDistance(p);
            if (clearance < 18 || IsBlocked(p, 3)) continue;
            // Mais árvores longe da pista; perto dela ficam espaçadas.
            if (clearance < 35 && rnd.NextDouble() < .5) continue;
            p.y = GroundHeight(x, z) - .15f;
            float s = (.8f + (float)rnd.NextDouble() * .7f) * (hill ? 1.4f : 1);
            var m = Matrix4x4.TRS(p, Quaternion.Euler(0, (float)rnd.NextDouble() * 360, 0), Vector3.one * s);
            if (rnd.NextDouble() < .45) Pine(mb, m); else RoundTree(mb, m, rnd.Next());
            count++;
        }
        Draw("Árvores", group, SaveMesh(mb.ToMesh("Arvores"), "Árvores"),
            Mat("Tronco", new Color(.36f, .25f, .16f), null, 1, .05f),
            Mat("Folhagem", new Color(.27f, .5f, .18f), null, 1, .08f),
            Mat("Pinheiro", new Color(.13f, .33f, .17f), null, 1, .08f));
        Debug.Log("Árvores criadas: " + count);
    }
    static void RoundTree(MeshBuilder mb, Matrix4x4 m, int seed)
    {
        mb.Cylinder(0, m * Matrix4x4.Translate(new Vector3(0, 1.2f, 0)), .22f, 2.4f, 6, false, 0, .16f);
        mb.Blob(1, m * Matrix4x4.TRS(new Vector3(0, 3.4f, 0), Quaternion.identity, new Vector3(2.1f, 1.8f, 2.1f)), .18f, seed);
        mb.Blob(1, m * Matrix4x4.TRS(new Vector3(.7f, 4.4f, .3f), Quaternion.Euler(0, 40, 0), new Vector3(1.3f, 1.2f, 1.3f)), .2f, seed + 1);
    }
    static void Pine(MeshBuilder mb, Matrix4x4 m)
    {
        mb.Cylinder(0, m * Matrix4x4.Translate(new Vector3(0, .9f, 0)), .2f, 1.8f, 6, false);
        float[] radius = { 2f, 1.55f, 1.05f }, height = { 2.6f, 2.3f, 2f };
        float y = 1.6f;
        for (int i = 0; i < 3; i++)
        {
            mb.Cylinder(2, m * Matrix4x4.Translate(new Vector3(0, y + height[i] / 2, 0)), radius[i], height[i], 7, true, 2, 0);
            y += height[i] * .55f;
        }
    }

    // ---------- Céu ----------
    static void BuildAtmosphere()
    {
        string path = MatDir + "/Ceu.mat";
        var sky = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!sky) { sky = new Material(Shader.Find("Skybox/Procedural")); AssetDatabase.CreateAsset(sky, path); }
        sky.SetFloat("_SunSize", .035f); sky.SetFloat("_AtmosphereThickness", .9f);
        sky.SetColor("_SkyTint", new Color(.48f, .55f, .66f)); sky.SetColor("_GroundColor", new Color(.42f, .45f, .42f));
        sky.SetFloat("_Exposure", 1.2f);
        EditorUtility.SetDirty(sky);
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 130; RenderSettings.fogEndDistance = 680;
        RenderSettings.fogColor = new Color(.7f, .78f, .86f);
        var sun = Object.FindAnyObjectByType<Light>();
        if (sun && sun.type == LightType.Directional) RenderSettings.sun = sun;
        foreach (var cam in Resources.FindObjectsOfTypeAll<Camera>())
            if (cam.gameObject.scene.IsValid() && cam.gameObject.scene == sun.gameObject.scene) { cam.clearFlags = CameraClearFlags.Skybox; EditorUtility.SetDirty(cam); }
        DynamicGI.UpdateEnvironment();
    }
}
