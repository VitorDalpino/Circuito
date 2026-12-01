using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Carros: carroceria nova (perfil "loftado"), cockpit, aerofólio, rodas que giram e esterçam,
// faróis, luz de freio, número e pintura por jogador. A física e o colisor continuam os mesmos.
public static partial class VisualBuilder
{
    struct CarMeshes { public Mesh body, canopy, details, tail, wheel, disc; }

    static void BuildCars()
    {
        var meshes = new CarMeshes
        {
            body = SaveMesh(Loft("Carroceria", new[] {
                new Vector4(2.28f, .34f, -.46f, -.28f), new Vector4(2.10f, .66f, -.48f, -.14f), new Vector4(1.80f, .92f, -.49f, .04f),
                new Vector4(1.45f, 1.00f, -.49f, .20f), new Vector4(1.10f, 1.01f, -.49f, .26f), new Vector4(.72f, .96f, -.49f, .20f),
                new Vector4(.25f, .90f, -.49f, .18f), new Vector4(-.30f, .92f, -.49f, .20f), new Vector4(-.75f, 1.00f, -.49f, .26f),
                new Vector4(-1.12f, 1.04f, -.49f, .32f), new Vector4(-1.50f, 1.02f, -.48f, .34f), new Vector4(-1.88f, .96f, -.45f, .34f),
                new Vector4(-2.05f, .92f, -.42f, .32f) }, 5f), "Carro carroceria"),
            canopy = SaveMesh(Loft("Cockpit", new[] {
                new Vector4(.95f, .10f, .10f, .16f), new Vector4(.65f, .44f, .08f, .44f), new Vector4(.10f, .50f, .10f, .58f),
                new Vector4(-.50f, .46f, .12f, .56f), new Vector4(-1.0f, .30f, .14f, .40f), new Vector4(-1.30f, .12f, .16f, .24f) }, 4f), "Carro cockpit"),
            details = SaveMesh(CarDetails(), "Carro detalhes"),
            tail = SaveMesh(CarTaillights(), "Carro lanternas"),
            wheel = SaveMesh(Wheel(), "Carro roda"),
            disc = SaveMesh(Disc(), "Carro disco do número")
        };
        var mini = GameObject.Find("Mini Circuito").transform;
        string[] names = { "Carro", "Carro J2" };
        for (int i = 0; i < names.Length; i++)
        {
            var car = mini.Find(names[i]);
            if (car) DressCar(car, i, meshes);
        }
    }

    // Carroceria lisa a partir de seções (z, meia-largura, base, topo) com formato de superelipse.
    // UV: U dá a volta (0 = embaixo, 0.5 = em cima) e V vai da frente para trás, para a pintura.
    static Mesh Loft(string name, Vector4[] sections, float exponent)
    {
        const int ring = 24;
        var vertices = new List<Vector3>(); var uvs = new List<Vector2>(); var triangles = new List<int>();
        float zMax = sections[0].x, zMin = sections[sections.Length - 1].x;
        foreach (var s in sections)
            for (int i = 0; i <= ring; i++)
            {
                vertices.Add(SectionPoint(s, i / (float)ring, exponent));
                uvs.Add(new Vector2(i / (float)ring, Mathf.InverseLerp(zMax, zMin, s.x)));
            }
        for (int k = 0; k < sections.Length - 1; k++)
            for (int i = 0; i < ring; i++)
            {
                int a = k * (ring + 1) + i, b = a + 1, c = a + ring + 1, d = c + 1;
                triangles.AddRange(new[] { a, c, b, b, c, d });
            }
        // Corrige o sentido dos triângulos para a normal apontar para fora.
        Vector3 p0 = vertices[triangles[0]], p1 = vertices[triangles[1]], p2 = vertices[triangles[2]];
        var mid = (p0 + p1 + p2) / 3; var axis = new Vector3(0, (sections[0].z + sections[0].w) / 2, mid.z);
        if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), mid - axis) < 0)
            for (int t = 0; t < triangles.Count; t += 3) { int x = triangles[t + 1]; triangles[t + 1] = triangles[t + 2]; triangles[t + 2] = x; }
        // Tampas da frente e de trás.
        foreach (int end in new[] { 0, sections.Length - 1 })
        {
            var s = sections[end];
            var center = new Vector3(0, (s.z + s.w) / 2, s.x);
            int ci = vertices.Count; vertices.Add(center); uvs.Add(new Vector2(.5f, end == 0 ? 0 : 1));
            int start = vertices.Count;
            for (int i = 0; i <= ring; i++) { vertices.Add(SectionPoint(s, i / (float)ring, exponent)); uvs.Add(new Vector2(i / (float)ring, end == 0 ? 0 : 1)); }
            Vector3 outward = end == 0 ? Vector3.forward : Vector3.back;
            for (int i = 0; i < ring; i++)
            {
                int a = start + i, b = start + i + 1;
                if (Vector3.Dot(Vector3.Cross(vertices[a] - center, vertices[b] - center), outward) >= 0) triangles.AddRange(new[] { ci, a, b });
                else triangles.AddRange(new[] { ci, b, a });
            }
        }
        var mesh = new Mesh { name = name };
        mesh.SetVertices(vertices); mesh.SetUVs(0, uvs); mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
        return mesh;
    }
    static Vector3 SectionPoint(Vector4 s, float u, float n)
    {
        float angle = -Mathf.PI / 2 + u * Mathf.PI * 2;
        float c = Mathf.Cos(angle), sn = Mathf.Sin(angle);
        float x = s.y * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 2 / n);
        float y = (s.z + s.w) / 2 + (s.w - s.z) / 2 * Mathf.Sign(sn) * Mathf.Pow(Mathf.Abs(sn), 2 / n);
        return new Vector3(x, y, s.x);
    }

    static Mesh CarDetails()
    {
        // 0 = carbono, 1 = faróis, 2 = metal
        var mb = new MeshBuilder(3);
        mb.Box(0, Matrix4x4.TRS(new Vector3(0, .86f, -1.82f), Quaternion.Euler(8, 0, 0), Vector3.one), new Vector3(2.05f, .06f, .44f));
        mb.Box(0, Matrix4x4.TRS(new Vector3(0, .97f, -1.64f), Quaternion.Euler(18, 0, 0), Vector3.one), new Vector3(2.05f, .04f, .2f));
        foreach (float x in new[] { -1.04f, 1.04f })
        {
            mb.Box(0, Matrix4x4.Translate(new Vector3(x, .8f, -1.78f)), new Vector3(.04f, .5f, .7f));
            mb.Box(0, Matrix4x4.Translate(new Vector3(x * .37f, .58f, -1.84f)), new Vector3(.07f, .5f, .14f));
            mb.Box(0, Matrix4x4.Translate(new Vector3(x * .6f, .38f, .6f)), new Vector3(.2f, .1f, .07f));            // retrovisor
            mb.Box(0, Matrix4x4.Translate(new Vector3(x * .53f, .3f, .6f)), new Vector3(.12f, .04f, .04f));           // haste
            mb.Box(0, Matrix4x4.Translate(new Vector3(x * .905f, -.14f, -.45f)), new Vector3(.03f, .2f, .75f));      // entrada de ar
            // Faróis deitados sobre o bico, acompanhando a inclinação da carroceria.
            mb.Box(1, Matrix4x4.TRS(new Vector3(x * .46f, -.055f, 1.94f), Quaternion.Euler(31, 0, 0), Vector3.one), new Vector3(.36f, .06f, .3f));
            mb.Cylinder(2, Matrix4x4.TRS(new Vector3(x * .28f, -.3f, -2.1f), Quaternion.Euler(90, 0, 0), Vector3.one), .06f, .16f, 10, true);
        }
        mb.Box(0, Matrix4x4.Translate(new Vector3(0, -.5f, 1.98f)), new Vector3(1.96f, .04f, .52f));                // splitter
        mb.Box(0, Matrix4x4.Translate(new Vector3(0, -.43f, -2.03f)), new Vector3(1.7f, .12f, .34f));               // difusor
        for (int i = -2; i <= 2; i++) mb.Box(0, Matrix4x4.Translate(new Vector3(i * .32f, -.36f, -2.05f)), new Vector3(.03f, .16f, .34f));
        return mb.ToMesh("Detalhes");
    }
    static Mesh CarTaillights()
    {
        var mb = new MeshBuilder();
        foreach (float x in new[] { -.56f, .56f }) mb.Box(0, Matrix4x4.Translate(new Vector3(x, .17f, -2.07f)), new Vector3(.5f, .07f, .05f));
        mb.Box(0, Matrix4x4.Translate(new Vector3(0, .23f, -2.07f)), new Vector3(.32f, .04f, .05f));
        return mb.ToMesh("Lanternas");
    }
    // Roda com eixo em X; a face com o aro fica no lado +X.
    static Mesh Wheel()
    {
        var mb = new MeshBuilder(3); // 0 pneu, 1 aro, 2 cubo
        var axle = Quaternion.Euler(0, 0, 90);
        mb.Cylinder(0, Matrix4x4.TRS(Vector3.zero, axle, Vector3.one), .39f, .32f, 24, true);
        mb.Cylinder(1, Matrix4x4.TRS(new Vector3(.165f, 0, 0), axle, Vector3.one), .27f, .02f, 24, true);
        for (int i = 0; i < 5; i++)
            mb.Box(2, Matrix4x4.TRS(new Vector3(.18f, 0, 0), Quaternion.Euler(i * 72, 0, 0), Vector3.one) * Matrix4x4.Translate(new Vector3(0, .13f, 0)), new Vector3(.03f, .24f, .06f));
        mb.Cylinder(2, Matrix4x4.TRS(new Vector3(.18f, 0, 0), axle, Vector3.one), .07f, .05f, 10, true);
        return mb.ToMesh("Roda");
    }
    static Mesh Disc()
    {
        var mb = new MeshBuilder();
        mb.Cylinder(0, Matrix4x4.identity, .25f, .012f, 28, true);
        return mb.ToMesh("Disco");
    }

    static void DressCar(Transform car, int index, CarMeshes meshes)
    {
        // As peças antigas ficam guardadas (desligadas) em "Visual antigo".
        var legacy = car.Find("Visual antigo");
        if (!legacy)
        {
            legacy = new GameObject("Visual antigo").transform;
            legacy.SetParent(car, false);
            var old = new List<Transform>();
            foreach (Transform child in car) if (child != legacy && child.name != "Visual") old.Add(child);
            foreach (var child in old) child.SetParent(legacy, true);
            legacy.gameObject.SetActive(false);
        }
        var previous = car.Find("Visual");
        if (previous) Object.DestroyImmediate(previous.gameObject);
        var visual = new GameObject("Visual").transform;
        visual.SetParent(car, false);

        var paint = Mat("Pintura J" + (index + 1), Color.white, liveryTex[index], 1, .78f, null, .35f);
        var carbon = Mat("Carbono", new Color(.07f, .07f, .08f), null, 1, .55f, null, .2f);
        var glass = Mat("Vidro do carro", new Color(.05f, .07f, .1f), null, 1, .96f, null, .5f);
        var headlight = Mat("Farol", new Color(1, .97f, .9f), null, 1, .9f, null, 0, new Color(2.2f, 2.1f, 1.8f));
        var taillight = Mat("Lanterna", new Color(.6f, .02f, .02f), null, 1, .8f, null, 0, new Color(1.2f, .05f, .02f));
        var metal = Mat("Metal", new Color(.75f, .76f, .78f), null, 1, .85f, null, .9f);
        var rubber = Mat("Pneu", new Color(.06f, .06f, .065f), null, 1, .12f);
        var rim = Mat("Aro", new Color(.82f, .83f, .86f), null, 1, .8f, null, .85f);
        var white = Mat("Branco do número", new Color(.96f, .96f, .96f), null, 1, .6f);

        Part("Carroceria", visual, meshes.body, paint);
        Part("Cockpit", visual, meshes.canopy, glass);
        Part("Detalhes", visual, meshes.details, carbon, headlight, metal);
        var tail = Part("Lanternas", visual, meshes.tail, taillight);

        // Número do carro nas laterais e no capô.
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/TitilliumWeb/TitilliumWeb-Black SDF.asset");
        string number = (index + 1).ToString();
        var plates = new[] {
            (pos: new Vector3(.915f, -.12f, .02f), disc: Quaternion.Euler(0, 0, 90), text: Quaternion.Euler(0, -90, 0)),
            (pos: new Vector3(-.915f, -.12f, .02f), disc: Quaternion.Euler(0, 0, 90), text: Quaternion.Euler(0, 90, 0)),
            (pos: new Vector3(0, .215f, 1.45f), disc: Quaternion.Euler(17, 0, 0), text: Quaternion.Euler(107, 0, 0)) };
        foreach (var plate in plates)
        {
            var disc = Part("Número", visual, meshes.disc, white);
            disc.transform.localPosition = plate.pos; disc.transform.localRotation = plate.disc;
            var label = new GameObject("Número " + number).AddComponent<TextMeshPro>();
            label.transform.SetParent(visual, false);
            label.transform.localPosition = plate.pos + plate.text * Vector3.back * .012f;
            label.transform.localRotation = plate.text;
            label.rectTransform.sizeDelta = new Vector2(.5f, .5f);
            if (font) { label.font = font; label.fontSharedMaterial = font.material; }
            label.text = number; label.fontSize = 4.2f; label.color = new Color(.08f, .08f, .1f);
            label.alignment = TextAlignmentOptions.Center;
        }

        // Rodas: pivô (esterço) > giro > malha.
        var steer = new List<Transform>(); var spin = new List<Transform>();
        Vector3[] wheelPositions = { new Vector3(-.94f, -.24f, 1.10f), new Vector3(.94f, -.24f, 1.10f), new Vector3(-.94f, -.24f, -1.10f), new Vector3(.94f, -.24f, -1.10f) };
        string[] wheelNames = { "Roda dianteira esquerda", "Roda dianteira direita", "Roda traseira esquerda", "Roda traseira direita" };
        for (int i = 0; i < 4; i++)
        {
            var pivot = new GameObject(wheelNames[i]).transform;
            pivot.SetParent(visual, false); pivot.localPosition = wheelPositions[i];
            var spinner = new GameObject("Giro").transform; spinner.SetParent(pivot, false);
            var mesh = Part("Malha", spinner, meshes.wheel, rubber, rim, metal);
            if (wheelPositions[i].x < 0) mesh.transform.localRotation = Quaternion.Euler(0, 180, 0);
            if (i < 2) steer.Add(pivot);
            spin.Add(spinner);
        }
        var contacts = new List<Transform>();
        foreach (float x in new[] { -.94f, .94f })
        {
            var contact = new GameObject(x < 0 ? "Pneu no chão esquerdo" : "Pneu no chão direito").transform;
            contact.SetParent(visual, false); contact.localPosition = new Vector3(x, -.6f, -1.1f);
            contacts.Add(contact);
        }

        var visuals = car.GetComponent<CarVisuals>();
        if (!visuals) visuals = car.gameObject.AddComponent<CarVisuals>();
        var so = new SerializedObject(visuals);
        SetArray(so.FindProperty("steerPivots"), steer);
        SetArray(so.FindProperty("spinners"), spin);
        SetArray(so.FindProperty("contacts"), contacts);
        var lights = so.FindProperty("brakeLights"); lights.arraySize = 1; lights.GetArrayElementAtIndex(0).objectReferenceValue = tail.GetComponent<Renderer>();
        so.FindProperty("skidMaterial").objectReferenceValue = ParticleMat("Marca de pneu", skidTex, new Color(.05f, .05f, .05f, .6f));
        so.FindProperty("smokeMaterial").objectReferenceValue = ParticleMat("Fumaça de pneu", smokeTex, new Color(.9f, .9f, .9f, .55f));
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(car.gameObject);
    }
    static GameObject Part(string name, Transform parent, Mesh mesh, params Material[] materials)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = materials;
        return go;
    }
    static void SetArray(SerializedProperty property, List<Transform> items)
    {
        property.arraySize = items.Count;
        for (int i = 0; i < items.Count; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }
}
