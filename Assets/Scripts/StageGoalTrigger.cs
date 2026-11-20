using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
public sealed class StageGoalTrigger : MonoBehaviour
{
    public StageManager manager;
    public GameObject readyIndicator;
    public bool RequiresExit { get; private set; }
    public bool Ready { get; private set; }
    readonly HashSet<Collider> occupants = new HashSet<Collider>();
    readonly Collider[] overlapBuffer = new Collider[64];
    BoxCollider volume;
    void Awake()
    {
        volume = GetComponent<BoxCollider>(); volume.isTrigger = true;
        var body = GetComponent<Rigidbody>(); body.isKinematic = true; body.useGravity = false;
        if (readyIndicator != null) readyIndicator.SetActive(false);
    }
    bool IsPlayer(Collider other) => manager != null && manager.player != null &&
        other != null && other.GetComponentInParent<PlayerHealth>() == manager.player;
    bool PlayerOverlaps()
    {
        if (volume == null) volume = GetComponent<BoxCollider>();
        var scale = transform.lossyScale;
        var half = Vector3.Scale(volume.size * .5f,new Vector3(Mathf.Abs(scale.x),Mathf.Abs(scale.y),Mathf.Abs(scale.z)));
        var count = Physics.OverlapBoxNonAlloc(transform.TransformPoint(volume.center),half,overlapBuffer,
            transform.rotation,Physics.AllLayers,QueryTriggerInteraction.Collide);
        if (count == overlapBuffer.Length) return true; // Fail closed in unusually dense geometry.
        for (int i = 0; i < count; i++) if (IsPlayer(overlapBuffer[i])) return true;
        return false;
    }
    public void SetReady(bool ready)
    {
        if (Ready == ready) return;
        Ready = ready;
        if (readyIndicator != null) readyIndicator.SetActive(ready);
        // Include physical overlap before Trigger callbacks have run in this frame.
        Physics.SyncTransforms();
        RequiresExit = ready && (occupants.Count > 0 || PlayerOverlaps());
    }
    void FixedUpdate()
    {
        // Handles disabled child colliders/teleports that may not deliver an exit callback.
        if ((RequiresExit || occupants.Count > 0) && !PlayerOverlaps())
        {
            occupants.Clear(); RequiresExit = false;
        }
    }
    void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other)) return;
        var wasInside = occupants.Count > 0;
        occupants.Add(other);
        if (!wasInside && Ready && !RequiresExit) manager.RequestGoalEntry(this, manager.player);
    }
    void OnTriggerExit(Collider other)
    {
        if (!IsPlayer(other)) return;
        occupants.Remove(other);
        if (!PlayerOverlaps()) { occupants.Clear(); RequiresExit = false; }
    }
    void OnDisable() { occupants.Clear(); }
    void OnEnable()
    {
        if (!Ready) return;
        Physics.SyncTransforms();
        RequiresExit = PlayerOverlaps();
    }
}
