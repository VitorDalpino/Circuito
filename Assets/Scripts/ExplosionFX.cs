using System.Collections.Generic;
using UnityEngine;

// Explosão em camadas: clarão, bola de fogo, fogo no destroço, fumaça, faíscas, onda de choque no chão,
// destroços (com as rodas voando) e marca queimada no asfalto. Tudo é criado na hora e se apaga sozinho.
public static class ExplosionFX
{
    public struct Materials { public Material fire, smoke, spark, shockwave, scorch, debris; }

    public static GameObject Spawn(Vector3 position, Materials m, float scale, out GameObject scorch)
    {
        var root = new GameObject("Explosão");
        root.transform.position = position;
        Vector3 ground = position + Vector3.down * .6f, groundNormal = Vector3.up;
        bool hasGround = Physics.Raycast(position + Vector3.up, Vector3.down, out var hit, 6, 1 << 8, QueryTriggerInteraction.Ignore);
        if (hasGround) { ground = hit.point; groundNormal = hit.normal; }

        Light(root.transform, scale);
        // Clarão: uma "bola" branca que cresce e some em um instante.
        var flash = NewSystem(root.transform, "Clarão", m.fire, Vector3.zero);
        Setup(flash, .35f, .35f, 0, 0, 7f * scale, 7f * scale, 0);
        SetColor(flash, Grad(new[] { (new Color(1, 1, .9f), 0f), (new Color(1, .8f, .4f), 1f) }, new[] { (1f, 0f), (0f, 1f) }));
        SetSize(flash, .3f, 2.2f);
        Burst(flash, 1);

        // Bola de fogo turbulenta.
        var fire = NewSystem(root.transform, "Bola de fogo", m.fire, Vector3.zero);
        Setup(fire, .8f, 1.7f, 3f * scale, 10f * scale, 2.4f * scale, 4.8f * scale, -.08f);
        Sphere(fire, .6f * scale);
        SetColor(fire, FireGradient());
        SetSize(fire, .8f, 1.9f);
        Drag(fire, 2.5f);
        Noise(fire, .6f, .8f);
        Burst(fire, 70);

        // Fogo que continua queimando no lugar por alguns segundos.
        var burn = NewSystem(root.transform, "Fogo no destroço", m.fire, Vector3.zero);
        Setup(burn, .5f, 1.1f, .8f, 2.6f, 1f * scale, 2.1f * scale, -.4f);
        var burnMain = burn.main; burnMain.duration = 4f;
        var burnShape = burn.shape; burnShape.shapeType = ParticleSystemShapeType.Cone; burnShape.angle = 15; burnShape.radius = .8f * scale;
        burnShape.rotation = new Vector3(-90, 0, 0);
        SetColor(burn, FireGradient());
        SetSize(burn, 1f, .3f);
        Rate(burn, 42);

        // Fumaça escura subindo.
        var smoke = NewSystem(root.transform, "Fumaça", m.smoke, Vector3.zero);
        Setup(smoke, 3f, 6f, 1f, 3f, 2.8f * scale, 5f * scale, -.14f);
        var smokeMain = smoke.main; smokeMain.duration = 4.5f; smokeMain.startColor = new Color(.12f, .12f, .13f, .85f);
        Sphere(smoke, 1f * scale);
        SetColor(smoke, Grad(new[] { (new Color(.35f, .3f, .28f), 0f), (new Color(.13f, .13f, .14f), .3f), (new Color(.25f, .25f, .27f), 1f) },
                             new[] { (0f, 0f), (.85f, .12f), (.55f, .5f), (0f, 1f) }));
        SetSize(smoke, .6f, 2.8f);
        Noise(smoke, .4f, .3f);
        Rate(smoke, 24); Burst(smoke, 26, .05f);
        smoke.GetComponent<ParticleSystemRenderer>().sortMode = ParticleSystemSortMode.Distance;

        // Faíscas que quicam no chão.
        var sparks = NewSystem(root.transform, "Faíscas", m.spark ? m.spark : m.fire, Vector3.zero);
        Setup(sparks, .4f, 1.1f, 7f * scale, 18f * scale, .06f, .14f, 1.2f);
        Sphere(sparks, .3f);
        SetColor(sparks, Grad(new[] { (new Color(1, .95f, .7f), 0f), (new Color(1, .5f, .1f), 1f) }, new[] { (1f, 0f), (1f, .6f), (0f, 1f) }));
        var sparkRenderer = sparks.GetComponent<ParticleSystemRenderer>();
        sparkRenderer.renderMode = ParticleSystemRenderMode.Stretch; sparkRenderer.velocityScale = .05f; sparkRenderer.lengthScale = 1.5f;
        var collision = sparks.collision;
        collision.enabled = true; collision.type = ParticleSystemCollisionType.World; collision.mode = ParticleSystemCollisionMode.Collision3D;
        collision.bounce = .4f; collision.lifetimeLoss = .3f; collision.quality = ParticleSystemCollisionQuality.Medium;
        Burst(sparks, 70);

        // Onda de choque: um anel deitado no asfalto que se espalha.
        var wave = NewSystem(root.transform, "Onda de choque", m.shockwave ? m.shockwave : m.fire, root.transform.InverseTransformPoint(ground + groundNormal * .08f));
        Setup(wave, .5f, .5f, 0, 0, 18f * scale, 18f * scale, 0);
        wave.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
        SetColor(wave, Grad(new[] { (new Color(1, .85f, .6f), 0f), (new Color(1, .5f, .2f), 1f) }, new[] { (.9f, 0f), (0f, 1f) }));
        SetSize(wave, .08f, 1f);
        Burst(wave, 1);

        // Marca queimada no chão (dura mais que o resto).
        scorch = null;
        if (hasGround && m.scorch)
        {
            scorch = GameObject.CreatePrimitive(PrimitiveType.Quad);
            scorch.name = "Marca queimada";
            Object.Destroy(scorch.GetComponent<Collider>());
            scorch.transform.position = ground + groundNormal * .035f;
            scorch.transform.rotation = Quaternion.LookRotation(-groundNormal) * Quaternion.Euler(0, 0, Random.Range(0, 360f));
            scorch.transform.localScale = Vector3.one * 5f * scale;
            var r = scorch.GetComponent<MeshRenderer>();
            r.sharedMaterial = m.scorch; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var fade = scorch.AddComponent<FadeAndDestroy>(); fade.delay = 18; fade.duration = 4; fade.shrink = false;
        }
        Object.Destroy(root, 13);
        return root;
    }

    // Destroços do carro: pedaços na cor da pintura e as rodas saindo, todos com rastro de fumaça.
    public static void CarDebris(Transform parent, Vector3 position, Vector3 inherit, Material[] paint, Mesh wheel, Material[] wheelMaterials, int count, float scale, Material trail)
    {
        var ignore = CarColliders();
        for (int i = 0; i < count; i++)
        {
            var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = "Destroço";
            piece.transform.SetParent(parent, true);
            piece.transform.position = position + Random.insideUnitSphere * .7f + Vector3.up * .3f;
            piece.transform.rotation = Random.rotation;
            piece.transform.localScale = new Vector3(Random.Range(.15f, .65f), Random.Range(.05f, .16f), Random.Range(.2f, .75f)) * scale;
            if (paint != null && paint.Length > 0) piece.GetComponent<MeshRenderer>().sharedMaterial = paint[Random.Range(0, paint.Length)];
            Launch(piece, inherit, ignore, 15, 6, 13, scale, trail);
        }
        if (wheel)
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject("Roda solta");
                go.transform.SetParent(parent, true);
                go.transform.position = position + new Vector3(i == 0 ? -.9f : .9f, -.1f, Random.Range(-1f, 1f));
                go.transform.rotation = Random.rotation;
                go.AddComponent<MeshFilter>().sharedMesh = wheel;
                go.AddComponent<MeshRenderer>().sharedMaterials = wheelMaterials;
                go.AddComponent<SphereCollider>().radius = .38f;
                Launch(go, inherit, ignore, 25, 7, 12, scale, trail);
            }
    }
    // Pedaços do barril que explodiu (tampa voando alto).
    public static void BarrelDebris(Transform parent, Vector3 position, Material[] materials, float scale, Material trail)
    {
        var ignore = CarColliders();
        for (int i = 0; i < 7; i++)
        {
            var piece = GameObject.CreatePrimitive(i == 0 ? PrimitiveType.Cylinder : PrimitiveType.Cube);
            piece.name = i == 0 ? "Tampa do barril" : "Pedaço do barril";
            piece.transform.SetParent(parent, true);
            piece.transform.position = position + Random.insideUnitSphere * .3f;
            piece.transform.rotation = Random.rotation;
            piece.transform.localScale = i == 0 ? new Vector3(.7f, .02f, .7f) : new Vector3(.32f, .7f, .04f);
            if (i == 0) { Object.Destroy(piece.GetComponent<Collider>()); piece.AddComponent<BoxCollider>().size = new Vector3(1, 1, 1); }
            if (materials != null && materials.Length > 0) piece.GetComponent<MeshRenderer>().sharedMaterial = materials[i == 0 && materials.Length > 1 ? 1 : 0];
            Launch(piece, Vector3.zero, ignore, 6, i == 0 ? 14 : 6, i == 0 ? 18 : 12, scale, trail);
        }
    }
    static void Launch(GameObject go, Vector3 inherit, Collider[] ignore, float mass, float minSpeed, float maxSpeed, float scale, Material trail)
    {
        go.layer = 0;
        var collider = go.GetComponent<Collider>();
        foreach (var c in ignore) if (c && collider) Physics.IgnoreCollision(collider, c);
        var rb = go.AddComponent<Rigidbody>();
        rb.mass = mass; rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        Vector3 dir = Random.onUnitSphere; dir.y = Mathf.Abs(dir.y) + .6f;
        rb.linearVelocity = inherit * .5f + dir.normalized * Random.Range(minSpeed, maxSpeed) * scale;
        rb.angularVelocity = Random.insideUnitSphere * 12;
        if (trail)
        {
            // O rastro fica num objeto filho: um GameObject não pode ter MeshRenderer e TrailRenderer juntos.
            var holder = new GameObject("Rastro de fumaça");
            holder.transform.SetParent(go.transform, false);
            var t = holder.AddComponent<TrailRenderer>();
            t.time = .7f; t.minVertexDistance = .15f; t.widthCurve = AnimationCurve.Linear(0, .35f, 1, 0);
            t.sharedMaterial = trail; t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            t.colorGradient = Grad(new[] { (new Color(.2f, .18f, .16f), 0f), (new Color(.3f, .3f, .3f), 1f) }, new[] { (.7f, 0f), (0f, 1f) });
        }
        var fade = go.AddComponent<FadeAndDestroy>();
        fade.delay = Random.Range(4.5f, 6.5f); fade.duration = 1; fade.shrink = true;
    }
    static Collider[] CarColliders()
    {
        var list = new List<Collider>();
        foreach (var car in Object.FindObjectsByType<SimpleCarGame>(FindObjectsInactive.Include))
            list.AddRange(car.GetComponentsInChildren<Collider>(true));
        return list.ToArray();
    }

    static void Light(Transform parent, float scale)
    {
        var go = new GameObject("Luz da explosão");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.up * .8f;
        var light = go.AddComponent<Light>();
        light.type = LightType.Point; light.color = new Color(1, .55f, .2f); light.range = 28 * scale; light.intensity = 0;
        light.shadows = LightShadows.None;
        go.AddComponent<ExplosionLight>().peak = 20;
    }

    // ---------- Ajudantes de partículas ----------
    static ParticleSystem NewSystem(Transform parent, string name, Material material, Vector3 localPosition)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false; main.loop = false; main.duration = 1;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
        main.maxParticles = 200;
        var emission = ps.emission; emission.rateOverTime = 0;
        var shape = ps.shape; shape.enabled = false;
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return ps;
    }
    static void Setup(ParticleSystem ps, float lifeMin, float lifeMax, float speedMin, float speedMax, float sizeMin, float sizeMax, float gravity)
    {
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.gravityModifier = gravity;
    }
    static void Sphere(ParticleSystem ps, float radius)
    { var shape = ps.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = radius; }
    static void SetColor(ParticleSystem ps, Gradient gradient)
    { var c = ps.colorOverLifetime; c.enabled = true; c.color = gradient; }
    static void SetSize(ParticleSystem ps, float from, float to)
    { var s = ps.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, from, 1, to)); }
    static void Drag(ParticleSystem ps, float drag)
    { var l = ps.limitVelocityOverLifetime; l.enabled = true; l.drag = drag; l.multiplyDragByParticleSize = false; }
    static void Noise(ParticleSystem ps, float strength, float frequency)
    { var n = ps.noise; n.enabled = true; n.strength = strength; n.frequency = frequency; n.scrollSpeed = .5f; }
    static void Burst(ParticleSystem ps, int count, float time = 0)
    {
        var e = ps.emission; e.enabled = true;
        var bursts = new ParticleSystem.Burst[e.burstCount + 1];
        e.GetBursts(bursts);
        bursts[bursts.Length - 1] = new ParticleSystem.Burst(time, (short)count);
        e.SetBursts(bursts);
        if (!ps.isPlaying) ps.Play();
    }
    static void Rate(ParticleSystem ps, float rate)
    { var e = ps.emission; e.enabled = true; e.rateOverTime = rate; if (!ps.isPlaying) ps.Play(); }
    static Gradient FireGradient() => Grad(
        new[] { (new Color(1, 1, .85f), 0f), (new Color(1, .62f, .15f), .25f), (new Color(.8f, .2f, .05f), .6f), (new Color(.25f, .06f, .02f), 1f) },
        new[] { (1f, 0f), (1f, .4f), (0f, 1f) });
    static Gradient Grad((Color c, float t)[] colors, (float a, float t)[] alphas)
    {
        var g = new Gradient();
        var ck = new GradientColorKey[colors.Length]; var ak = new GradientAlphaKey[alphas.Length];
        for (int i = 0; i < colors.Length; i++) ck[i] = new GradientColorKey(colors[i].c, colors[i].t);
        for (int i = 0; i < alphas.Length; i++) ak[i] = new GradientAlphaKey(alphas[i].a, alphas[i].t);
        g.SetKeys(ck, ak);
        return g;
    }
}

// ExplosionLight e FadeAndDestroy ficam em arquivos próprios (exigência do Unity para componentes).
