using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class CheckpointTrigger : MonoBehaviour
{
    [SerializeField] RaceManager race;
    [SerializeField, Min(0)] int index;
    [Header("Crossing validation")]
    [SerializeField, Range(0, 1)] float minimumUprightDot = .3f;
    [SerializeField, Min(.1f)] float crossingHeightTolerance = 3f;
    public int Index => index;
    // Cada carro é acompanhado separadamente, para dois jogadores poderem cruzar juntos.
    class Crossing { public Vector3 previousPosition; public bool crossed; }
    readonly Dictionary<Rigidbody, Crossing> tracked = new Dictionary<Rigidbody, Crossing>();
    BoxCollider box;
    public void Configure(RaceManager manager, int checkpointIndex)
    { race = manager; index = checkpointIndex; GetComponent<BoxCollider>().isTrigger = true; }
    public void ResetCrossing() { tracked.Clear(); }
    public void ResetCrossing(Rigidbody body) { if (body) tracked.Remove(body); }
    void OnTriggerEnter(Collider other)
    {
        var body = other.attachedRigidbody;
        if (!race || !body || race.RacerFor(body) == null) return;
        if (tracked.ContainsKey(body)) return;
        var state = new Crossing { previousPosition = body.position - body.linearVelocity * Time.fixedDeltaTime };
        tracked[body] = state;
        SampleCrossing(body, state);
    }
    void OnTriggerStay(Collider other)
    {
        var body = other.attachedRigidbody;
        if (body && tracked.TryGetValue(body, out var state)) SampleCrossing(body, state);
    }
    void OnTriggerExit(Collider other)
    {
        var body = other.attachedRigidbody;
        if (body && tracked.TryGetValue(body, out var state)) { SampleCrossing(body, state); tracked.Remove(body); }
    }
    void SampleCrossing(Rigidbody body, Crossing state)
    {
        var racer = race.RacerFor(body);
        if (racer == null) return;
        if (!box) box = GetComponent<BoxCollider>();
        Vector3 position = body.position;
        float before = Vector3.Dot(state.previousPosition - transform.position, transform.forward);
        float after = Vector3.Dot(position - transform.position, transform.forward);
        Vector3 crossing = after != before ? Vector3.Lerp(state.previousPosition, position, Mathf.Clamp01(-before / (after - before))) : position;
        Vector3 local = transform.InverseTransformPoint(crossing);
        bool onRoad = Mathf.Abs(local.x - box.center.x) <= box.size.x * .5f
            && Mathf.Abs(local.y) <= crossingHeightTolerance
            && (index == racer.NextCheckpoint || Vector3.Dot(body.rotation * Vector3.up, transform.up) >= minimumUprightDot);
        if (!state.crossed && race.CanReceiveCheckpointsFor(racer) && onRoad && before < 0 && after >= 0 && (position - state.previousPosition).sqrMagnitude < 100f
            && Vector3.Dot(body.linearVelocity, transform.forward) > .1f)
        { state.crossed = true; race.ReceiveCheckpoint(this, racer); }
        state.previousPosition = position;
    }
}
