using System.Collections.Generic;
using UnityEngine;

// Quando o carro bate num barril: esconde o carro e dispara a explosão em camadas (ExplosionFX).
[RequireComponent(typeof(SimpleCarGame), typeof(Rigidbody))]
public class CarExplosion : MonoBehaviour
{
    public RaceMenu menu;
    public Material fireMaterial, smokeMaterial, debrisMaterial;
    [Header("Efeitos extras (preenchidos pelo menu Mini Circuito > Visual)")]
    public Material sparkMaterial, shockwaveMaterial, scorchMaterial;
    [Header("Explosion")]
    [SerializeField, Range(4, 20)] int debrisCount = 12;
    [SerializeField, Min(.3f)] float explosionScale = 1f;
    [SerializeField, Min(0)] float cameraShake = .55f;
    public bool IsDestroyed { get; private set; }
    SimpleCarGame car;
    Rigidbody body;
    Renderer[] visuals;
    Collider[] colliders;
    bool[] rendererStates, colliderStates;
    ExplosiveBarrel[] barrels;
    GameObject effect, scorch;

    void Awake()
    {
        car = GetComponent<SimpleCarGame>(); body = GetComponent<Rigidbody>();
        visuals = GetComponentsInChildren<Renderer>(); colliders = GetComponentsInChildren<Collider>();
        rendererStates = new bool[visuals.Length]; colliderStates = new bool[colliders.Length];
        for (int i = 0; i < visuals.Length; i++) rendererStates[i] = visuals[i].enabled;
        for (int i = 0; i < colliders.Length; i++) colliderStates[i] = colliders[i].enabled;
        barrels = FindObjectsByType<ExplosiveBarrel>(FindObjectsInactive.Include);
    }
    void OnCollisionEnter(Collision collision)
    {
        var barrel = collision.collider.GetComponentInParent<ExplosiveBarrel>();
        if (barrel) TryExplode(barrel);
    }
    public void TryExplode(ExplosiveBarrel barrel)
    {
        if (IsDestroyed || !car.ControlsEnabled || !barrel || barrel.Detonated) return;
        IsDestroyed = true;
        Vector3 position = body.position, velocity = body.linearVelocity, barrelPosition = barrel.transform.position;
        var barrelMaterials = Materials(barrel.GetComponentsInChildren<Renderer>(true), 2);
        var paint = Materials(visuals, 4);
        var wheel = FindWheel(out var wheelMaterials);
        barrel.Detonate(); car.ControlsEnabled = false;
        body.linearVelocity = body.angularVelocity = Vector3.zero; body.isKinematic = true;
        foreach (var visual in visuals) if (visual) visual.enabled = false;
        foreach (var collider in colliders) if (collider) collider.enabled = false;

        if (effect) Destroy(effect);
        if (scorch) Destroy(scorch);
        var materials = new ExplosionFX.Materials { fire = fireMaterial, smoke = smokeMaterial, spark = sparkMaterial, shockwave = shockwaveMaterial, scorch = scorchMaterial, debris = debrisMaterial };
        effect = ExplosionFX.Spawn(position, materials, explosionScale, out scorch);
        ExplosionFX.CarDebris(effect.transform, position, velocity, paint.Length > 0 ? paint : new[] { debrisMaterial }, wheel, wheelMaterials, debrisCount, explosionScale, smokeMaterial);
        ExplosionFX.BarrelDebris(effect.transform, barrelPosition, barrelMaterials, explosionScale, smokeMaterial);
        car.Shake(cameraShake, .7f);

        // Com 2 jogadores, o RaceManager só tira este carro por alguns segundos.
        var race = RaceManager.Instance;
        if (race && race.HandleCarExploded(car)) return;
        if (menu) menu.ShowCrash();
    }
    // Materiais únicos das peças (sem os de texto), para os destroços terem a cor do carro/barril.
    static Material[] Materials(Renderer[] renderers, int max)
    {
        var list = new List<Material>();
        foreach (var r in renderers)
        {
            if (!r || !(r is MeshRenderer)) continue;
            foreach (var m in r.sharedMaterials)
                if (m && !m.shader.name.Contains("TextMeshPro") && !list.Contains(m) && list.Count < max) list.Add(m);
        }
        return list.ToArray();
    }
    Mesh FindWheel(out Material[] materials)
    {
        materials = null;
        foreach (var r in visuals)
            if (r && r.name == "Malha" && r.GetComponent<MeshFilter>()) { materials = r.sharedMaterials; return r.GetComponent<MeshFilter>().sharedMesh; }
        return null;
    }
    public void RestoreCar() => RestoreCar(true);
    // No modo 2 jogadores o carro volta sem repor os barris que já explodiram
    // (e a fumaça termina naturalmente); no reinício da corrida tudo é limpo.
    public void RestoreCar(bool restoreBarrels)
    {
        if (!body) return; // Safe when reset happens before this component's Awake.
        if (restoreBarrels)
        {
            if (effect) Destroy(effect);
            if (scorch) Destroy(scorch);
        }
        body.isKinematic = false;
        for (int i = 0; i < visuals.Length; i++) if (visuals[i]) visuals[i].enabled = rendererStates[i];
        for (int i = 0; i < colliders.Length; i++) if (colliders[i]) colliders[i].enabled = colliderStates[i];
        if (restoreBarrels) foreach (var barrel in barrels) if (barrel) barrel.Restore();
        IsDestroyed = false;
    }
}
