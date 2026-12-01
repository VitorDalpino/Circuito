using UnityEngine;

// Luz de alerta que pisca (nas barreiras dos obstáculos).
public class BlinkingLight : MonoBehaviour
{
    [SerializeField, ColorUsage(false, true)] Color on = new Color(5f, 2f, 0f);
    [SerializeField, ColorUsage(false, true)] Color off = new Color(.12f, .04f, 0f);
    [SerializeField, Min(.1f)] float period = .9f;
    [SerializeField, Range(0, 1)] float offset;
    Renderer view;
    MaterialPropertyBlock block;
    void Awake() { view = GetComponent<Renderer>(); block = new MaterialPropertyBlock(); }
    void Update()
    {
        if (!view) return;
        bool lit = Mathf.Repeat(Time.time / period + offset, 1) < .5f;
        view.GetPropertyBlock(block);
        block.SetColor("_EmissionColor", lit ? on : off);
        view.SetPropertyBlock(block);
    }
    public void SetOffset(float value) { offset = value; }
}
