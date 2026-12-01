using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;

// Pista: texturas, linhas pintadas, grid de largada, placas de publicidade e placas das curvas.
public static partial class VisualBuilder
{
    static Material whitePaint, darkPanel, redPanel, adsMat;
    static TMP_FontAsset blackFont;

    static void BuildTrack()
    {
        var track = Object.FindAnyObjectByType<InterlagosTrack>();
        var generated = track.GeneratedRoot;
        var asphalt = Mat("Asfalto texturizado", Color.white, asphaltTex, 1 / 8f, .25f, asphaltNormal);
        var gravel = Mat("Brita", Color.white, gravelTex, 1 / 4f, .08f, gravelNormal);
        var grass = Mat("Grama", Color.white, grassTex, 1 / 6f, .05f);
        whitePaint = Mat("Tinta branca", new Color(.93f, .93f, .93f), null, 1, .35f);
        darkPanel = Mat("Painel escuro", new Color32(21, 21, 30, 255), null, 1, .3f);
        redPanel = Mat("Painel vermelho", new Color32(225, 6, 0, 255), null, 1, .3f);
        adsMat = Mat("Placas de publicidade", Color.white, adsTex, 1, .3f);
        blackFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/TitilliumWeb/TitilliumWeb-Black SDF.asset");

        // UV em metros (plano XZ) nas malhas da pista, para as texturas se repetirem certinho.
        foreach (Transform child in generated)
        {
            var filter = child.GetComponent<MeshFilter>();
            if (!filter || !filter.sharedMesh) continue;
            if (child.name == "Asphalt" || child.name.StartsWith("Runoff") || child.name.StartsWith("Kerbs")) PlanarUV(filter.sharedMesh, child);
            var renderer = child.GetComponent<MeshRenderer>();
            if (child.name == "Asphalt") renderer.sharedMaterial = asphalt;
            if (child.name.StartsWith("Runoff")) renderer.sharedMaterial = gravel;
        }
        track.asphalt = asphalt; track.gravel = gravel; track.grass = grass;
        EditorUtility.SetDirty(track);

        var group = VisualGroup("Pista");
        BuildEdgeLines(track, group);
        BuildGrid(generated, group);
        BuildBarrierAds(group);
        BuildCornerSigns(generated);
    }
    static void PlanarUV(Mesh mesh, Transform owner)
    {
        var vertices = mesh.vertices;
        var uv = new Vector2[vertices.Length];
        for (int i = 0; i < vertices.Length; i++) { var w = owner.TransformPoint(vertices[i]); uv[i] = new Vector2(w.x, w.z); }
        mesh.uv = uv;
        mesh.RecalculateTangents();
        EditorUtility.SetDirty(mesh);
    }

    // Faixas brancas nas duas bordas do asfalto, a volta inteira.
    static void BuildEdgeLines(InterlagosTrack track, Transform group)
    {
        float half = track.Width * .5f;
        var mb = new MeshBuilder();
        int n = Samples.Count;
        foreach (float side in new[] { -1f, 1f })
            for (int i = 0; i < n; i++)
            {
                var a = Samples[i]; var b = Samples[(i + 1) % n];
                Vector3 lift = Vector3.up * .02f;
                Vector3 a0 = a.p + a.right * side * (half - .6f) + lift, a1 = a.p + a.right * side * (half - .28f) + lift;
                Vector3 b0 = b.p + b.right * side * (half - .6f) + lift, b1 = b.p + b.right * side * (half - .28f) + lift;
                mb.Quad(0, a0, a1, b1, b0, Vector3.up);
            }
        var mesh = SaveMesh(mb.ToMesh("Linhas"), "Linhas da pista");
        var go = Draw("Linhas brancas", group, mesh, whitePaint);
        go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // Caixas pintadas do grid, nas posições de largada dos carros.
    static void BuildGrid(Transform generated, Transform group)
    {
        var finish = generated.Find("Finish");
        if (!finish) return;
        Vector3 f = Vector3.ProjectOnPlane(finish.forward, Vector3.up).normalized, r = Vector3.Cross(Vector3.up, f);
        var slots = new List<Vector2>();
        var j1 = GameObject.Find("Mini Circuito/Carro");
        var j2 = FindInactive("Mini Circuito", "Carro J2");
        Vector2 Slot(Transform car) { var d = car.position - finish.position; return new Vector2(Vector3.Dot(d, r), -Vector3.Dot(d, f)); }
        Vector2 s0 = j1 ? Slot(j1.transform) : new Vector2(0, 4), s1 = j2 ? Slot(j2) : new Vector2(3.5f, 10);
        // Os lugares alternam de lado; a cada par o grid anda só para trás.
        Vector2 step = new Vector2(0, (s1.y - s0.y) * 2);
        for (int k = 0; k < 3; k++) { slots.Add(s0 + step * k); slots.Add(s1 + step * k); }
        var mb = new MeshBuilder();
        foreach (var slot in slots)
        {
            Vector3 c = finish.position + r * slot.x - f * slot.y;
            void Paint(Vector3 center, float across, float along)
            {
                Vector3 p = center; p.y = SurfaceHeight(center, center.y) + .022f;
                Vector3 a = p - r * across * .5f - f * along * .5f, b = p - r * across * .5f + f * along * .5f;
                Vector3 cc = p + r * across * .5f + f * along * .5f, d = p + r * across * .5f - f * along * .5f;
                mb.Quad(0, a, b, cc, d, Vector3.up);
            }
            Paint(c + f * 2.35f, 2.6f, .18f);
            Paint(c + f * 1.55f - r * 1.22f, .16f, 1.5f);
            Paint(c + f * 1.55f + r * 1.22f, .16f, 1.5f);
        }
        var go = Draw("Grid de largada", group, SaveMesh(mb.ToMesh("Grid"), "Grid de largada"), whitePaint);
        go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    static Transform FindInactive(string parent, string child)
    {
        var p = GameObject.Find(parent);
        return p ? p.transform.Find(child) : null;
    }

    // Placas de publicidade na frente das barreiras, a volta inteira (procura a barreira com raycast).
    static void BuildBarrierAds(Transform group)
    {
        var mb = new MeshBuilder();
        int n = Samples.Count;
        int barrierMask = 1 << 10;
        foreach (float side in new[] { -1f, 1f })
        {
            var hits = new Vector3?[n];
            for (int i = 0; i < n; i++)
            {
                var s = Samples[i];
                if (Physics.Raycast(s.p + Vector3.up * .5f, s.right * side, out var hit, 25, barrierMask, QueryTriggerInteraction.Ignore))
                    hits[i] = hit.point - s.right * side * .07f;
            }
            for (int i = 0; i < n; i++)
            {
                var a = hits[i]; var b = hits[(i + 1) % n];
                if (!a.HasValue || !b.HasValue || Vector3.Distance(a.Value, b.Value) > 8) continue;
                float baseA = Samples[i].p.y, baseB = Samples[(i + 1) % n].p.y;
                Vector3 a0 = new Vector3(a.Value.x, baseA + .12f, a.Value.z), a1 = new Vector3(a.Value.x, baseA + .92f, a.Value.z);
                Vector3 b0 = new Vector3(b.Value.x, baseB + .12f, b.Value.z), b1 = new Vector3(b.Value.x, baseB + .92f, b.Value.z);
                float ua = Samples[i].dist / 16f, ub = ua + Vector3.Distance(a.Value, b.Value) / 16f;
                Vector3 inward = -Samples[i].right * side;
                mb.Quad(0, a0, a1, b1, b0, new Vector2(ua, 0), new Vector2(ua, 1), new Vector2(ub, 1), new Vector2(ub, 0), inward);
            }
        }
        Draw("Placas de publicidade", group, SaveMesh(mb.ToMesh("Placas"), "Placas nas barreiras"), adsMat);
    }

    // Cada checkpoint ganha um pórtico sobre a pista (estilo F1): número num quadro vermelho e o nome
    // da curva, legível nos dois sentidos. Os pilares ficam fora das barreiras, longe dos carros.
    static void BuildCornerSigns(Transform generated)
    {
        var group = VisualGroup("Placas das curvas");
        var steel = Mat("Metal escuro", new Color(.18f, .19f, .22f), null, 1, .45f, null, .4f);
        int barrierMask = 1 << 10;
        foreach (Transform child in generated)
        {
            // As placas antigas (texto solto) ficam escondidas.
            if (child.GetComponent<TextMesh>()) { child.GetComponent<MeshRenderer>().enabled = false; continue; }
            if (!child.name.StartsWith("Checkpoint ")) continue;
            // "Checkpoint 4 - Descida do Lago / freada" -> número "4" e nome "DESCIDA DO LAGO".
            string label = child.name.Substring("Checkpoint ".Length);
            int dash = label.IndexOf(" - ");
            string number = dash > 0 ? label.Substring(0, dash) : "?";
            string name = dash > 0 ? label.Substring(dash + 3) : label;
            int slash = name.IndexOf('/');
            if (slash > 0) name = name.Substring(0, slash);
            name = CornerName(name.Trim());

            Vector3 forward = Vector3.ProjectOnPlane(child.forward, Vector3.up).normalized, right = Vector3.Cross(Vector3.up, forward);
            Vector3 origin = child.position;
            float surface = SurfaceHeight(origin, origin.y);
            var start = new Vector3(origin.x, surface + .5f, origin.z);
            float reachLeft = Physics.Raycast(start, -right, out var hitLeft, 30, barrierMask, QueryTriggerInteraction.Ignore) ? hitLeft.distance + 1.4f : 9f;
            float reachRight = Physics.Raycast(start, right, out var hitRight, 30, barrierMask, QueryTriggerInteraction.Ignore) ? hitRight.distance + 1.4f : 9f;
            float span = reachLeft + reachRight;
            Vector3 center = new Vector3(origin.x, surface, origin.z) + right * (reachRight - reachLeft) * .5f;
            var root = new GameObject("Pórtico " + number + " - " + name).transform;
            root.SetParent(group, false);
            root.SetPositionAndRotation(center, Quaternion.LookRotation(forward, Vector3.up));

            const float beamY = 6.2f, beamH = 1.3f, badge = 1.3f;
            var mb = new MeshBuilder(3); // 0 metal, 1 painel escuro, 2 vermelho
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 world = root.TransformPoint(new Vector3(s * span * .5f, 0, 0));
                float bottom = Mathf.Min(GroundHeight(world.x, world.z), surface) - .5f - surface;
                float height = beamY + beamH * .5f - bottom;
                mb.Box(0, Matrix4x4.Translate(new Vector3(s * span * .5f, bottom + height * .5f, 0)), new Vector3(.4f, height, .4f));
            }
            mb.Box(1, Matrix4x4.Translate(new Vector3(0, beamY, 0)), new Vector3(span + .4f, beamH, .3f));
            mb.Box(2, Matrix4x4.Translate(new Vector3(0, beamY + beamH * .5f + .09f, 0)), new Vector3(span + .4f, .18f, .34f));
            float badgeX = -span * .5f + badge * .5f + .5f;
            mb.Box(2, Matrix4x4.Translate(new Vector3(badgeX, beamY, 0)), new Vector3(badge, beamH + .1f, .38f));
            Draw("Estrutura", root, SaveMesh(mb.ToMesh("Portico " + number), "Pórtico " + number), steel, darkPanel, redPanel);

            float nameLeft = badgeX + badge * .5f + .3f, nameRight = span * .5f - .4f;
            foreach (float face in new[] { -1f, 1f })
            {
                Label3D(root, number, new Vector3(badgeX, beamY, face * .21f), face, new Vector2(badge, badge), 2, 12);
                Label3D(root, name, new Vector3((nameLeft + nameRight) * .5f, beamY, face * .17f), face, new Vector2(nameRight - nameLeft, 1.05f), 1, 14);
            }
        }
    }
    static void Label3D(Transform parent, string text, Vector3 local, float face, Vector2 size, float min, float max)
    {
        var label = new GameObject("Texto " + text).AddComponent<TextMeshPro>();
        label.transform.SetParent(parent, false);
        label.transform.localPosition = local;
        // Frente (-Z) para quem chega; o verso (+Z) é girado para também ficar legível.
        label.transform.localRotation = Quaternion.Euler(0, face < 0 ? 0 : 180, 0);
        label.rectTransform.sizeDelta = size;
        if (blackFont) { label.font = blackFont; label.fontSharedMaterial = blackFont.material; }
        label.text = text; label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true; label.fontSizeMin = min; label.fontSizeMax = max;
        label.characterSpacing = 4;
    }
    static string CornerName(string raw)
    {
        return raw.ToUpperInvariant().Replace("SAIDA", "SAÍDA").Replace("JUNCAO", "JUNÇÃO").Replace("SUBIDA PARA OS BOXES", "SUBIDA DOS BOXES");
    }
}
