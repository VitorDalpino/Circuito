using UnityEngine;

// Luz forte que acende num instante e vai se apagando tremulando.
public class ExplosionLight : MonoBehaviour
{
    public float peak = 14, duration = 1.8f;
    Light source; float time;
    void Awake() { source = GetComponent<Light>(); }
    void Update()
    {
        time += Time.deltaTime;
        float k = time < .06f ? time / .06f : Mathf.Exp(-(time - .06f) * 3f);
        source.intensity = peak * k * (.8f + .2f * Mathf.PerlinNoise(time * 20, 0));
        if (time > duration) Destroy(gameObject);
    }
}
