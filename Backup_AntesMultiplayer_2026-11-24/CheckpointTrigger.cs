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
    Rigidbody trackedBody;
    Vector3 previousPosition;
    bool crossed;
    public void Configure(RaceManager manager, int checkpointIndex)
    { race = manager; index = checkpointIndex; GetComponent<BoxCollider>().isTrigger = true; }
    public void ResetCrossing() { trackedBody = null; crossed = false; }
    void OnTriggerEnter(Collider other)
    {
        var body = other.attachedRigidbody;
        if (!race || !body || !race.Car || body.gameObject != race.Car.gameObject) return;
        if (trackedBody == body) return;
        trackedBody = body; crossed = false;
        previousPosition = body.position - body.linearVelocity * Time.fixedDeltaTime;
        SampleCrossing();
    }
    void OnTriggerStay(Collider other)
    { if (other.attachedRigidbody == trackedBody && trackedBody) SampleCrossing(); }
    void OnTriggerExit(Collider other)
    { if (other.attachedRigidbody == trackedBody && trackedBody) { SampleCrossing(); trackedBody = null; } }
    void SampleCrossing()
    {
        Vector3 position = trackedBody.position;
        float before = Vector3.Dot(previousPosition - transform.position, transform.forward);
        float after = Vector3.Dot(position - transform.position, transform.forward);
        Vector3 crossing = after != before ? Vector3.Lerp(previousPosition, position, Mathf.Clamp01(-before / (after - before))) : position;
        Vector3 local = transform.InverseTransformPoint(crossing);
        var box = GetComponent<BoxCollider>();
        bool onRoad = Mathf.Abs(local.x - box.center.x) <= box.size.x * .5f
            && Mathf.Abs(local.y) <= crossingHeightTolerance
            && (index == race.NextCheckpoint || Vector3.Dot(trackedBody.rotation * Vector3.up, transform.up) >= minimumUprightDot);
        if (!crossed && race.CanReceiveCheckpoints && onRoad && before < 0 && after >= 0 && (position - previousPosition).sqrMagnitude < 100f
            && Vector3.Dot(trackedBody.linearVelocity, transform.forward) > .1f)
        { crossed = true; race.ReceiveCheckpoint(this); }
        previousPosition = position;
    }
}
