using UnityEngine;

// Objeto solto (cone) que pode ser derrubado e volta para o lugar quando a corrida recomeça.
[RequireComponent(typeof(Rigidbody))]
public class ResettableProp : MonoBehaviour
{
    Vector3 position;
    Quaternion rotation;
    Rigidbody body;
    RaceManager race;
    void Awake()
    {
        body = GetComponent<Rigidbody>();
        position = transform.position; rotation = transform.rotation;
    }
    void OnEnable()
    {
        race = RaceManager.Instance;
        if (race) race.StateChanged += OnRaceState;
    }
    void OnDisable() { if (race) race.StateChanged -= OnRaceState; }
    void OnRaceState(RaceManager.RaceState state) { if (state == RaceManager.RaceState.Countdown) ResetPose(); }
    void FixedUpdate()
    {
        // Caiu para fora do mapa (o terreno não tem colisor): volta para o lugar.
        if (body.position.y < position.y - 25) ResetPose();
    }
    public void ResetPose()
    {
        if (!body.isKinematic) body.linearVelocity = body.angularVelocity = Vector3.zero;
        body.position = position; body.rotation = rotation;
        transform.SetPositionAndRotation(position, rotation);
        body.Sleep();
    }
}
