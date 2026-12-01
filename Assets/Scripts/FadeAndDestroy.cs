using UnityEngine;

// Some aos poucos (encolhendo ou ficando transparente) e depois é destruído.
public class FadeAndDestroy : MonoBehaviour
{
    public float delay = 5, duration = 1;
    public bool shrink = true;
    float time; Vector3 startScale; Renderer view; Color startColor;
    void Start()
    {
        startScale = transform.localScale;
        view = GetComponent<Renderer>();
        if (!shrink && view) { view.material = new Material(view.sharedMaterial); startColor = view.material.HasProperty("_BaseColor") ? view.material.GetColor("_BaseColor") : Color.white; }
    }
    void Update()
    {
        time += Time.deltaTime;
        if (time < delay) return;
        float k = Mathf.Clamp01(1 - (time - delay) / duration);
        if (shrink) transform.localScale = startScale * k;
        else if (view && view.material.HasProperty("_BaseColor")) { var c = startColor; c.a *= k; view.material.SetColor("_BaseColor", c); }
        if (k <= 0) Destroy(gameObject);
    }
    void OnDestroy() { if (!shrink && view && view.material) Destroy(view.material); }
}
