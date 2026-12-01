using UnityEngine;

[DisallowMultipleComponent]
public class ExplosiveBarrel : MonoBehaviour
{
    public GameObject[] decorations;
    public bool Detonated { get; private set; }
    public void Detonate()
    {
        if (Detonated) return;
        Detonated = true;
        if (decorations != null) foreach (var decoration in decorations) if (decoration) decoration.SetActive(false);
        gameObject.SetActive(false);
    }
    public void Restore()
    {
        Detonated = false; gameObject.SetActive(true);
        if (decorations != null) foreach (var decoration in decorations) if (decoration) decoration.SetActive(true);
    }
}
