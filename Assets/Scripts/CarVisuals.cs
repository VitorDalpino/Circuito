using UnityEngine;

// Parte visual do carro durante a corrida: rodas girando e esterçando, luz de freio,
// marcas de pneu e fumaça quando o carro escorrega ou freia forte.
// As referências são preenchidas pelo menu "Mini Circuito > Visual".
[RequireComponent(typeof(SimpleCarGame))]
public class CarVisuals : MonoBehaviour
{
    [Header("Rodas")]
    [SerializeField] Transform[] steerPivots;
    [SerializeField] Transform[] spinners;
    [SerializeField] float wheelRadius = .39f, maxSteerAngle = 26f;
    [Header("Pneus traseiros no chão")]
    [SerializeField] Transform[] contacts;
    [SerializeField] Material skidMaterial, smokeMaterial;
    [SerializeField] LayerMask groundLayers = 1 << 8;
    [SerializeField, Tooltip("Escorregada lateral (m/s) a partir da qual o pneu marca o asfalto.")] float slideThreshold = 3.2f;
    [Header("Luz de freio")]
    [SerializeField] Renderer[] brakeLights;
    [SerializeField, ColorUsage(false, true)] Color tailGlow = new Color(1.2f, .05f, .02f);
    [SerializeField, ColorUsage(false, true)] Color brakeGlow = new Color(7f, .25f, .1f);

    SimpleCarGame car;
    Rigidbody body;
    TrailRenderer[] trails;
    ParticleSystem[] smokes;
    MaterialPropertyBlock block;
    float spin, steer, glow;
    Vector3 lastPosition;

    void Awake()
    {
        car = GetComponent<SimpleCarGame>();
        body = GetComponent<Rigidbody>();
        block = new MaterialPropertyBlock();
        int n = contacts != null ? contacts.Length : 0;
        trails = new TrailRenderer[n]; smokes = new ParticleSystem[n];
        for (int i = 0; i < n; i++)
        {
            if (!contacts[i]) continue;
            trails[i] = MakeTrail(contacts[i]);
            smokes[i] = MakeSmoke(contacts[i]);
        }
        lastPosition = transform.position;
    }

    TrailRenderer MakeTrail(Transform parent)
    {
        var go = new GameObject("Marca de pneu");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.up * .03f;
        go.transform.localRotation = Quaternion.Euler(-90, 0, 0); // deitada no chão
        var trail = go.AddComponent<TrailRenderer>();
        trail.alignment = LineAlignment.TransformZ;
        trail.time = 8; trail.minVertexDistance = .2f; trail.widthMultiplier = .3f;
        trail.numCapVertices = 0; trail.emitting = false; trail.autodestruct = false;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; trail.receiveShadows = false;
        trail.textureMode = LineTextureMode.Stretch;
        if (skidMaterial) trail.sharedMaterial = skidMaterial;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(new Color(.05f, .05f, .05f), 0), new GradientColorKey(new Color(.05f, .05f, .05f), 1) },
                         new[] { new GradientAlphaKey(.6f, 0), new GradientAlphaKey(.45f, .7f), new GradientAlphaKey(0, 1) });
        trail.colorGradient = gradient;
        return trail;
    }
    ParticleSystem MakeSmoke(Transform parent)
    {
        var go = new GameObject("Fumaça");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.up * .2f;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true; main.playOnAwake = true; main.duration = 1;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(.4f, 1.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(.7f, 1.3f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
        main.startColor = new Color(.88f, .88f, .9f, .5f);
        main.gravityModifier = -.04f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 140;
        var emission = ps.emission; emission.rateOverTime = 0;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = .2f;
        var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .6f, 1, 2.6f));
        var color = ps.colorOverLifetime; color.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                     new[] { new GradientAlphaKey(.55f, 0), new GradientAlphaKey(.3f, .5f), new GradientAlphaKey(0, 1) });
        color.color = fade;
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sortMode = ParticleSystemSortMode.Distance;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (smokeMaterial) renderer.sharedMaterial = smokeMaterial;
        ps.Play();
        return ps;
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0 || !car) return;
        Vector3 velocity = body ? body.linearVelocity : Vector3.zero;
        float forward = Vector3.Dot(velocity, transform.forward), sideways = Vector3.Dot(velocity, transform.right);
        spin = Mathf.Repeat(spin + forward / wheelRadius * Mathf.Rad2Deg * dt, 360);
        steer = Mathf.MoveTowards(steer, car.SteerInput * maxSteerAngle, 160 * dt);
        if (spinners != null) foreach (var s in spinners) if (s) s.localRotation = Quaternion.Euler(spin, 0, 0);
        if (steerPivots != null) foreach (var p in steerPivots) if (p) p.localRotation = Quaternion.Euler(0, steer, 0);

        // Um salto grande de posição é um teleporte (reset/checkpoint): apaga as marcas para não riscar a pista.
        bool teleported = (transform.position - lastPosition).sqrMagnitude > 25;
        lastPosition = transform.position;
        bool driving = car.ControlsEnabled && body && !body.isKinematic;
        bool braking = car.BrakeInput > .6f || car.ThrottleInput * forward < -2f;
        float slide = Mathf.Abs(sideways);
        bool hard = slide > slideThreshold || (braking && Mathf.Abs(forward) > 9f);
        for (int i = 0; i < trails.Length; i++)
        {
            if (!trails[i]) continue;
            var c = contacts[i];
            bool grounded = Physics.Raycast(c.position + transform.up * .3f, -transform.up, .7f, groundLayers, QueryTriggerInteraction.Ignore);
            bool mark = driving && grounded && hard && !teleported;
            if (teleported) trails[i].Clear();
            trails[i].emitting = mark;
            var emission = smokes[i].emission;
            float intensity = Mathf.InverseLerp(slideThreshold, 12, slide + (braking ? Mathf.Abs(forward) * .25f : 0));
            emission.rateOverTime = mark ? Mathf.Lerp(10, 50, intensity) : 0;
        }

        glow = Mathf.MoveTowards(glow, braking && car.ControlsEnabled ? 1 : 0, dt * 10);
        if (brakeLights != null)
            foreach (var r in brakeLights)
            {
                if (!r) continue;
                r.GetPropertyBlock(block);
                block.SetColor("_EmissionColor", Color.Lerp(tailGlow, brakeGlow, glow));
                r.SetPropertyBlock(block);
            }
    }
}
