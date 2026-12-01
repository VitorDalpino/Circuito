using UnityEngine;

[RequireComponent(typeof(SimpleCarGame), typeof(Rigidbody))]
public class CarExplosion : MonoBehaviour
{
    public RaceMenu menu;
    public Material fireMaterial, smokeMaterial, debrisMaterial;
    [Header("Explosion")]
    [SerializeField, Range(4, 20)] int debrisCount = 12;
    [SerializeField] float debrisImpulse = 8f;
    public bool IsDestroyed { get; private set; }
    SimpleCarGame car;
    Rigidbody body;
    Renderer[] visuals;
    Collider[] colliders;
    bool[] rendererStates, colliderStates;
    ExplosiveBarrel[] barrels;
    GameObject effect;

    void Awake()
    {
        car = GetComponent<SimpleCarGame>(); body = GetComponent<Rigidbody>();
        visuals = GetComponentsInChildren<Renderer>(); colliders = GetComponentsInChildren<Collider>();
        rendererStates = new bool[visuals.Length]; colliderStates = new bool[colliders.Length];
        for (int i = 0; i < visuals.Length; i++) rendererStates[i] = visuals[i].enabled;
        for (int i = 0; i < colliders.Length; i++) colliderStates[i] = colliders[i].enabled;
        barrels = FindObjectsByType<ExplosiveBarrel>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    }
    void OnCollisionEnter(Collision collision)
    {
        var barrel = collision.collider.GetComponentInParent<ExplosiveBarrel>();
        if (barrel) TryExplode(barrel);
    }
    public void TryExplode(ExplosiveBarrel barrel)
    {
        if (IsDestroyed || !car.ControlsEnabled || !barrel || barrel.Detonated) return;
        IsDestroyed = true; barrel.Detonate(); car.ControlsEnabled = false;
        Vector3 position = body.position;
        body.linearVelocity = body.angularVelocity = Vector3.zero; body.isKinematic = true;
        foreach (var visual in visuals) visual.enabled = false;
        foreach (var collider in colliders) collider.enabled = false;
        effect = new GameObject("Explosion effect"); effect.transform.position = position;
        CreateParticles("Fire", 75, 1.1f, 9f, 1.4f, new Color(1f, .4f, .05f), fireMaterial);
        CreateParticles("Smoke", 32, 3.5f, 2.4f, 2.2f, new Color(.25f, .27f, .3f, .8f), smokeMaterial);
        var flash = new GameObject("Flash"); flash.transform.SetParent(effect.transform, false);
        var light = flash.AddComponent<Light>(); light.type = LightType.Point; light.color = new Color(1, .4f, .05f);
        light.range = 12; light.intensity = 8; Destroy(flash, .18f);
        for (int i = 0; i < debrisCount; i++)
        {
            var piece = GameObject.CreatePrimitive(PrimitiveType.Cube); piece.name = "Car debris"; piece.layer = 11;
            piece.transform.SetParent(effect.transform, false); piece.transform.localPosition = Random.insideUnitSphere * .6f;
            piece.transform.localScale = new Vector3(Random.Range(.18f, .5f), .16f, Random.Range(.3f, .8f));
            piece.GetComponent<Renderer>().sharedMaterial = debrisMaterial;
            // Cosmetic fragments never change the track or block the restarted car.
            var fragmentCollider = piece.GetComponent<Collider>(); fragmentCollider.enabled = false; Destroy(fragmentCollider);
            var rigidbody = piece.AddComponent<Rigidbody>(); rigidbody.mass = 1f;
            rigidbody.AddExplosionForce(debrisImpulse, position - Vector3.up, 6f, 2f, ForceMode.VelocityChange);
            rigidbody.AddTorque(Random.insideUnitSphere * 5, ForceMode.VelocityChange);
        }
        Destroy(effect, 5f);
        if (menu) menu.ShowCrash();
    }
    void CreateParticles(string name, int count, float lifetime, float speed, float size, Color color, Material material)
    {
        var go = new GameObject(name); go.transform.SetParent(effect.transform, false);
        var particles = go.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main; main.playOnAwake = false; main.loop = false; main.duration = .15f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * .5f, lifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .3f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * .5f, size);
        main.startColor = color; main.gravityModifier = name == "Fire" ? .15f : -.12f;
        main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = count;
        var emission = particles.emission; emission.enabled = false;
        var shape = particles.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = .7f;
        var fade = particles.colorOverLifetime; fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(color, 0), new GradientColorKey(name == "Fire" ? Color.red : color, 1) },
            new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
        fade.color = gradient;
        var renderer = particles.GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial = material;
        particles.Play(); particles.Emit(count);
    }
    public void RestoreCar()
    {
        if (!body) return; // Safe when reset happens before this component's Awake.
        if (effect) Destroy(effect);
        body.isKinematic = false;
        for (int i = 0; i < visuals.Length; i++) if (visuals[i]) visuals[i].enabled = rendererStates[i];
        for (int i = 0; i < colliders.Length; i++) if (colliders[i]) colliders[i].enabled = colliderStates[i];
        foreach (var barrel in barrels) if (barrel) barrel.Restore();
        IsDestroyed = false;
    }
}
